
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace MyCar;

public class NewsApi
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static readonly SemaphoreSlim LoadLock = new(1, 1);
    private static readonly SemaphoreSlim ImageLock = new(3, 3);

    private const string ApiUrl =
        "https://xn--80ahcnr.xn--p1ai/api/v1/topics/avto/items?limit=100";

    private static readonly string[] FeedUrls =
    {
        "https://www.zr.ru/rss-news/",
        "https://www.drom.ru/export/xml/news.rss"
    };

    private static List<NewsArticle> CachedArticles = new();

    private static DateTime LastUpdate = DateTime.MinValue;

    private static readonly TimeSpan CacheDuration =
        TimeSpan.FromMinutes(10);

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 MyCar/1.0");

        return client;
    }

    public async Task<List<NewsArticle>> GetNewsAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        await LoadLock.WaitAsync(cancellationToken);

        try
        {
            if (CachedArticles.Count == 0 ||
                DateTime.UtcNow - LastUpdate > CacheDuration)
            {
                List<NewsArticle> loaded;

                try
                {
                    loaded = await LoadFromApiAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Ошибка API новостей: {ex.Message}");

                    loaded = new List<NewsArticle>();
                }

                if (loaded.Count == 0)
                {
                    loaded = await LoadFromRssAsync(cancellationToken);
                }

                if (loaded.Count > 0)
                {
                    CachedArticles = loaded;
                    LastUpdate = DateTime.UtcNow;
                }
                else if (CachedArticles.Count == 0)
                {
                    throw new Exception(
                        "Не удалось загрузить новости. Проверь подключение к интернету.");
                }
            }

            return FilterNews(CachedArticles, category);
        }
        finally
        {
            LoadLock.Release();
        }
    }

    // Загрузка новостей из основного API
    private static async Task<List<NewsArticle>> LoadFromApiAsync(
        CancellationToken cancellationToken)
    {
        var result = new List<NewsArticle>();

        string? nextUrl = ApiUrl;

        DateTime monthAgo = DateTime.UtcNow.AddDays(-30);

        for (int page = 0;
             page < 10 && !string.IsNullOrEmpty(nextUrl);
             page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var response = await Http.GetAsync(
                nextUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            await using var stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using var document = await JsonDocument.ParseAsync(
                stream,
                cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("data", out JsonElement data) ||
                data.ValueKind != JsonValueKind.Array)
            {
                break;
            }

            DateTime oldestDate = DateTime.MaxValue;

            foreach (JsonElement item in data.EnumerateArray())
            {
                string title = GetString(item, "title");
                string url = GetString(item, "url");
                string date = GetString(item, "published_at");
                string image = GetString(item, "image");

                string source = "";

                if (item.TryGetProperty(
                    "source", out JsonElement sourceElement))
                {
                    source = GetString(sourceElement, "host");
                }

                if (!DateTimeOffset.TryParse(
                    date,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal |
                    DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset published))
                {
                    continue;
                }

                DateTime publishedAt = published.UtcDateTime;

                if (publishedAt < oldestDate)
                    oldestDate = publishedAt;

                if (publishedAt < monthAgo)
                    continue;

                if (string.IsNullOrWhiteSpace(source) &&
                    Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
                {
                    source = uri.Host.Replace("www.", "");
                }

                if (string.IsNullOrWhiteSpace(title) ||
                    !Uri.TryCreate(
                        url,
                        UriKind.Absolute,
                        out Uri? articleUri) ||
                    (articleUri.Scheme != Uri.UriSchemeHttp &&
                     articleUri.Scheme != Uri.UriSchemeHttps))
                {
                    continue;
                }

                result.Add(new NewsArticle
                {
                    Title = title.Trim(),
                    Url = url,
                    Source = source,
                    ImageUrl = image,
                    PublishedAt = publishedAt,
                    Category = "Автоновости"
                });
            }

            if (oldestDate < monthAgo)
                break;

            nextUrl = null;

            if (root.TryGetProperty("meta", out JsonElement meta) &&
                meta.TryGetProperty("next_url", out JsonElement next))
            {
                nextUrl = next.GetString();
            }
        }

        return RemoveDuplicates(result);
    }

    // Получение строки из JSON
    private static string GetString(
        JsonElement element,
        string property)
    {
        if (element.TryGetProperty(
            property, out JsonElement value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }

        return "";
    }

    // Фоновое получение фотографии со страницы статьи
    public async Task<string> GetArticleImageAsync(
        string articleUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(
            articleUrl,
            UriKind.Absolute,
            out Uri? uri))
        {
            return "";
        }

        await ImageLock.WaitAsync(cancellationToken);

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                uri);

            request.Headers.UserAgent.ParseAdd(
                "Mozilla/5.0 (Linux; Android 10) AppleWebKit/537.36 Chrome/120.0 Mobile Safari/537.36");

            using var response = await Http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                return "";

            string html = await response.Content.ReadAsStringAsync(
                cancellationToken);

            string[] patterns =
            {
                "<meta[^>]+property=[\"']og:image[\"'][^>]+content=[\"']([^\"']+)",
                "<meta[^>]+content=[\"']([^\"']+)[\"'][^>]+property=[\"']og:image[\"']",
                "<meta[^>]+name=[\"']twitter:image[\"'][^>]+content=[\"']([^\"']+)",
                "<meta[^>]+content=[\"']([^\"']+)[\"'][^>]+name=[\"']twitter:image[\"']"
            };

            foreach (string pattern in patterns)
            {
                Match match = Regex.Match(
                    html,
                    pattern,
                    RegexOptions.IgnoreCase);

                if (!match.Success)
                    continue;

                string imageUrl =
                    System.Net.WebUtility.HtmlDecode(
                        match.Groups[1].Value);

                if (Uri.TryCreate(
                    uri,
                    imageUrl,
                    out Uri? absoluteImage) &&
                    (absoluteImage.Scheme == Uri.UriSchemeHttps ||
                     absoluteImage.Scheme == Uri.UriSchemeHttp))
                {
                    return absoluteImage.AbsoluteUri;
                }
            }

            return "";
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Ошибка получения изображения: {articleUrl}. {ex.Message}");

            return "";
        }
        finally
        {
            ImageLock.Release();
        }
    }

    // Резервная загрузка RSS
    private static async Task<List<NewsArticle>> LoadFromRssAsync(
        CancellationToken cancellationToken)
    {
        var result = new List<NewsArticle>();

        foreach (string feedUrl in FeedUrls)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var response = await Http.GetAsync(
                    feedUrl,
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                await using var stream =
                    await response.Content.ReadAsStreamAsync(
                        cancellationToken);

                var document = await XDocument.LoadAsync(
                    stream,
                    LoadOptions.None,
                    cancellationToken);

                XNamespace media =
                    "http://search.yahoo.com/mrss/";

                foreach (var item in document.Descendants("item"))
                {
                    string title = item.Element("title")?.Value ?? "";
                    string url = item.Element("link")?.Value ?? "";
                    string date = item.Element("pubDate")?.Value ?? "";

                    string image =
                        item.Element("enclosure")?.Attribute("url")?.Value ??
                        item.Element(media + "thumbnail")?.Attribute("url")?.Value ??
                        "";

                    AddRssArticle(
                        result,
                        title,
                        url,
                        date,
                        image);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Ошибка RSS {feedUrl}: {ex.Message}");
            }
        }

        DateTime monthAgo = DateTime.UtcNow.AddDays(-30);

        return RemoveDuplicates(result)
            .Where(article =>
                article.PublishedAt != DateTime.MinValue &&
                article.PublishedAt >= monthAgo)
            .ToList();
    }

    private static void AddRssArticle(
        List<NewsArticle> result,
        string title,
        string url,
        string date,
        string image)
    {
        title = title.Trim();
        url = url.Trim();

        if (string.IsNullOrWhiteSpace(title) ||
            !Uri.TryCreate(
                url,
                UriKind.Absolute,
                out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        DateTime published = DateTime.MinValue;

        if (DateTimeOffset.TryParse(
            date,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal |
            DateTimeStyles.AdjustToUniversal,
            out DateTimeOffset parsed))
        {
            published = parsed.UtcDateTime;
        }

        result.Add(new NewsArticle
        {
            Title = title,
            Url = url,
            Source = uri.Host.Replace("www.", ""),
            ImageUrl = image,
            PublishedAt = published,
            Category = "Автоновости"
        });
    }

    // Удаление дубликатов
    private static List<NewsArticle> RemoveDuplicates(
        List<NewsArticle> articles)
    {
        return articles
            .Where(article =>
                !string.IsNullOrWhiteSpace(article.Url))
            .GroupBy(
                article => article.Url.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(article => article.PublishedAt)
            .ToList();
    }

    // Фильтрация по категориям
    private static List<NewsArticle> FilterNews(
        List<NewsArticle> articles,
        string category)
    {
        if (category == "Все")
            return articles.ToList();

        string[] keywords = category switch
        {
            "Автоновости" => new[]
            {
                "автомобиль", "машины", "авто", "автопром",
                "модель", "двигатель", "кроссовер", "седан"
            },

            "ПДД" => new[]
            {
                "пдд", "правил дорожного движения",
                "дорожное", "гибдд", "гаи"
            },

            "Штрафы" => new[]
            {
                "штраф", "камера", "нарушение",
                "лишение прав", "скорость"
            },

            "ОСАГО" => new[]
            {
                "осаго", "страхование", "полис",
                "страховщик", "автострахование"
            },

            "Дороги" => new[]
            {
                "дороги", "трасса", "ремонт дорог",
                "пробки", "движение"
            },

            "Топливо" => new[]
            {
                "бензин", "дизель", "топливо",
                "азс", "заправка"
            },

            _ => Array.Empty<string>()
        };

        if (keywords.Length == 0)
            return articles.ToList();

        return articles
            .Where(article =>
                keywords.Any(keyword =>
                    article.Title.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}
