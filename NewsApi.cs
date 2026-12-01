
using System.Globalization;
using System.Text.Json;

namespace MyCar;

public class NewsApi
{
    private static readonly HttpClient Http = CreateHttpClient();

    private const string ApiUrl =
        "https://api.gdeltproject.org/api/v2/doc/doc";

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd("MyCar/1.0");

        return client;
    }

    private static readonly Dictionary<string, string> Queries = new()
    {
        ["Все"] =
            "(автомобиль OR автомобили OR автомобилист OR автоновости OR ПДД OR ОСАГО OR штрафы OR бензин OR дороги)",

        ["Автоновости"] =
            "(автомобиль OR автомобили OR автопром OR авторынок OR автоновинки)",

        ["ПДД"] =
            "(ПДД OR правила дорожного движения OR дорожные правила)",

        ["Штрафы"] =
            "(штрафы ГИБДД OR камеры ГИБДД OR штраф за нарушение ПДД)",

        ["ОСАГО"] =
            "(ОСАГО OR автострахование OR страховые выплаты автомобили)",

        ["Дороги"] =
            "(дороги России OR ремонт дорог OR трассы OR дорожное движение)",

        ["Топливо"] =
            "(цены на бензин OR цены на дизель OR топливо OR АЗС)"
    };

    public async Task<List<NewsArticle>> GetNewsAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        if (!Queries.TryGetValue(category, out string? searchQuery))
        {
            searchQuery = Queries["Все"];
        }

        string query = $"{searchQuery} sourcelang:russian";

        string url =
            $"{ApiUrl}?query={Uri.EscapeDataString(query)}" +
            "&mode=ArtList" +
            "&format=json" +
            "&maxrecords=30" +
            "&timespan=7d" +
            "&sort=DateDesc";

        using var response = await Http.GetAsync(url, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            if ((int)response.StatusCode == 429)
            {
                throw new HttpRequestException(
                    "GDELT временно ограничил количество запросов. " +
                    "Подожди немного и попробуй снова.");
            }

            throw new HttpRequestException(
                $"Ошибка GDELT: {(int)response.StatusCode} " +
                $"{response.ReasonPhrase}");
        }

        string json = await response.Content.ReadAsStringAsync(
            cancellationToken);

        using var document = JsonDocument.Parse(json);

        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("articles", out JsonElement articles) ||
            articles.ValueKind != JsonValueKind.Array)
        {
            throw new Exception(
                "Сервис новостей вернул ответ в неизвестном формате.");
        }

        var result = new List<NewsArticle>();
        var seenUrls = new HashSet<string>();

        foreach (JsonElement item in articles.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            string articleUrl = GetString(item, "url");
            string title = GetString(item, "title");

            if (string.IsNullOrWhiteSpace(articleUrl) ||
                string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            if (!Uri.TryCreate(articleUrl, UriKind.Absolute, out Uri? parsedUri) ||
                (parsedUri.Scheme != Uri.UriSchemeHttp &&
                 parsedUri.Scheme != Uri.UriSchemeHttps))
            {
                continue;
            }

            if (!seenUrls.Add(articleUrl))
                continue;

            string domain = GetString(item, "domain");
            string image = GetString(item, "socialimage");
            string date = GetString(item, "seendate");

            result.Add(new NewsArticle
            {
                Title = title,
                Url = articleUrl,
                Source = string.IsNullOrWhiteSpace(domain)
                    ? "Источник неизвестен"
                    : domain,
                ImageUrl = image,
                PublishedAt = ParseDate(date),
                Category = category
            });
        }

        return result
            .OrderByDescending(article => article.PublishedAt)
            .ToList();
    }

    private static string GetString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out JsonElement value) &&
               value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : "";
    }

    private static DateTime ParseDate(string value)
    {
        if (DateTime.TryParseExact(
            value,
            "yyyyMMdd'T'HHmmss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal |
            DateTimeStyles.AdjustToUniversal,
            out DateTime date))
        {
            return date;
        }

        if (DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out date))
        {
            return date;
        }

        return DateTime.MinValue;
    }
}
