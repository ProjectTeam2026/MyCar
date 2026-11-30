
using System.Globalization;
using System.Text.Json;

namespace MyCar;

public class ServiceApi
{
    private static readonly HttpClient Http = CreateHttpClient();

    private const int SearchRadiusMeters = 15000;
    private const int ResultsLimit = 200;

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(45)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd("MyCar/1.0");

        return client;
    }

    private static readonly Dictionary<string, (double Lat, double Lon)> Cities = new()
    {
        ["Москва"] = (55.7558, 37.6173),
        ["Санкт-Петербург"] = (59.9343, 30.3351),
        ["Казань"] = (55.7961, 49.1064),
        ["Сочи"] = (43.5855, 39.7231),
        ["Екатеринбург"] = (56.8389, 60.6057)
    };

    private static readonly Dictionary<string, string> Categories = new()
    {
        ["fuel"] = "service.vehicle.fuel",
        ["workshop"] = "service.vehicle.repair",
        ["wash"] = "service.vehicle.car_wash"
    };

    public async Task<List<ServicePlace>> GetPlacesAsync(
        string city,
        string type,
        CancellationToken cancellationToken = default)
    {
        if (!Cities.TryGetValue(city, out var center))
        {
            throw new ArgumentException($"Город не поддерживается: {city}");
        }

        if (!Categories.TryGetValue(type, out string? category))
        {
            throw new ArgumentException("Неизвестный тип объектов.");
        }

        string apiKey = GeoapifySettings.ApiKey;

        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey == "ВСТАВЬ_СЮДА_СВОЙ_GEOAPIFY_API_KEY")
        {
            throw new InvalidOperationException(
                "Не указан API-ключ Geoapify. Проверь файл GeoapifySettings.cs.");
        }

        string longitude = center.Lon.ToString(CultureInfo.InvariantCulture);
        string latitude = center.Lat.ToString(CultureInfo.InvariantCulture);

        string url =
            "https://api.geoapify.com/v2/places" +
            $"?categories={Uri.EscapeDataString(category)}" +
            $"&filter=circle:{longitude},{latitude},{SearchRadiusMeters}" +
            $"&bias=proximity:{longitude},{latitude}" +
            $"&limit={ResultsLimit}" +
            "&lang=ru" +
            $"&apiKey={Uri.EscapeDataString(apiKey)}";

        using var response = await Http.GetAsync(url, cancellationToken);

        string responseText = await response.Content.ReadAsStringAsync(
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Geoapify вернул ошибку {(int)response.StatusCode}: " +
                responseText);
        }

        using var document = JsonDocument.Parse(responseText);

        return ParsePlaces(document.RootElement, type, cancellationToken);
    }

    private static List<ServicePlace> ParsePlaces(
        JsonElement root,
        string type,
        CancellationToken cancellationToken)
    {
        var places = new List<ServicePlace>();
        var seen = new HashSet<string>();

        if (!root.TryGetProperty("features", out var features) ||
            features.ValueKind != JsonValueKind.Array)
        {
            return places;
        }

        long id = 1;

        foreach (var feature in features.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!feature.TryGetProperty("properties", out var properties))
                continue;

            string placeId = GetString(properties, "place_id");

            if (!string.IsNullOrWhiteSpace(placeId) &&
                !seen.Add(placeId))
            {
                continue;
            }

            string name = GetString(properties, "name");

            if (string.IsNullOrWhiteSpace(name))
            {
                name = type switch
                {
                    "fuel" => "Заправка без названия",
                    "workshop" => "СТО без названия",
                    "wash" => "Автомойка без названия",
                    _ => "Объект без названия"
                };
            }

            double lat = GetNumber(properties, "lat");
            double lon = GetNumber(properties, "lon");

            // Если координаты отсутствуют в properties,
            // пробуем получить их из GeoJSON geometry.
            if ((lat == 0 && lon == 0) &&
                feature.TryGetProperty("geometry", out var geometry) &&
                geometry.TryGetProperty("coordinates", out var coordinates) &&
                coordinates.ValueKind == JsonValueKind.Array &&
                coordinates.GetArrayLength() >= 2)
            {
                lon = coordinates[0].GetDouble();
                lat = coordinates[1].GetDouble();
            }

            if (lat == 0 && lon == 0)
                continue;

            string address = GetString(properties, "formatted");

            if (string.IsNullOrWhiteSpace(address))
            {
                string addressLine1 = GetString(properties, "address_line1");
                string addressLine2 = GetString(properties, "address_line2");

                address = string.Join(", ",
                    new[] { addressLine1, addressLine2 }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
            }

            if (string.IsNullOrWhiteSpace(address))
                address = "Адрес не указан";

            string phone = GetString(properties, "phone");

            places.Add(new ServicePlace
            {
                Id = id++,
                Name = name,
                Type = type,
                Address = address,
                Phone = phone,
                Latitude = lat,
                Longitude = lon
            });
        }

        return places
            .OrderBy(p => p.Name)
            .ToList();
    }

    private static string GetString(JsonElement element, string key)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(key, out var value) &&
            value.ValueKind != JsonValueKind.Null)
        {
            return value.ToString();
        }

        return "";
    }

    private static double GetNumber(JsonElement element, string key)
    {
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(key, out var value) &&
               value.TryGetDouble(out double number)
            ? number
            : 0;
    }
}
