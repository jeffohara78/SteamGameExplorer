using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using SteamGameExplorer.Models;

namespace SteamGameExplorer.Services;

public sealed class SteamApiService
{
    private const string StoreBaseUrl = "https://store.steampowered.com";
    private const string WebApiBaseUrl = "https://api.steampowered.com";

    private readonly HttpClient _httpClient;
    private readonly Dictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(10);

    public SteamApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<GameSummary>> SearchGamesAsync(
        string searchTerm,
        string countryCode = "US",
        string language = "english",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return [];
        }

        var url =
            $"{StoreBaseUrl}/api/storesearch/?term={Uri.EscapeDataString(searchTerm.Trim())}" +
            $"&l={Uri.EscapeDataString(language)}&cc={Uri.EscapeDataString(countryCode)}";

        using var document = await GetJsonDocumentAsync(url, cancellationToken);

        if (!document.RootElement.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var results = new List<GameSummary>();

        foreach (var item in items.EnumerateArray())
        {
            if (!TryReadInt(item, "id", out var appId) || appId <= 0)
            {
                continue;
            }

            var priceText = (string?)null;
            int? finalPrice = null;
            int? originalPrice = null;
            int? discountPercent = null;

            if (item.TryGetProperty("price", out var priceElement))
            {
                if (priceElement.ValueKind == JsonValueKind.Object)
                {
                    priceText = ReadString(priceElement, "final_formatted");
                    finalPrice = ReadNullableInt(priceElement, "final");
                    originalPrice = ReadNullableInt(priceElement, "initial");
                    discountPercent = ReadNullableInt(priceElement, "discount_percent");
                }
                else if (priceElement.ValueKind == JsonValueKind.String)
                {
                    priceText = priceElement.GetString();
                }
            }

            results.Add(new GameSummary
            {
                AppId = appId,
                Name = ReadString(item, "name") ?? $"Steam App {appId}",
                ThumbnailUrl = ReadString(item, "tiny_image"),
                PriceText = priceText,
                FinalPriceCents = finalPrice,
                OriginalPriceCents = originalPrice,
                DiscountPercent = discountPercent,
                Platforms = ReadPlatforms(item)
            });
        }

        return results;
    }

    public async Task<IReadOnlyList<FeaturedCategory>> GetFeaturedCategoriesAsync(
        string countryCode = "US",
        string language = "english",
        CancellationToken cancellationToken = default)
    {
        var url =
            $"{StoreBaseUrl}/api/featuredcategories/?cc={Uri.EscapeDataString(countryCode)}" +
            $"&l={Uri.EscapeDataString(language)}";

        using var document = await GetJsonDocumentAsync(url, cancellationToken);
        var root = document.RootElement;
        var categories = new List<FeaturedCategory>();

        AddFeaturedCategory(root, "specials", "Special Offers", categories);
        AddFeaturedCategory(root, "top_sellers", "Top Sellers", categories);
        AddFeaturedCategory(root, "new_releases", "New Releases", categories);
        AddFeaturedCategory(root, "coming_soon", "Coming Soon", categories);

        return categories;
    }

    public async Task<GameDetails?> GetGameDetailsAsync(
        int appId,
        string countryCode = "US",
        string language = "english",
        CancellationToken cancellationToken = default)
    {
        if (appId <= 0)
        {
            return null;
        }

        var url =
            $"{StoreBaseUrl}/api/appdetails?appids={appId}" +
            $"&cc={Uri.EscapeDataString(countryCode)}&l={Uri.EscapeDataString(language)}";

        using var document = await GetJsonDocumentAsync(url, cancellationToken);
        var root = document.RootElement;

        if (!root.TryGetProperty(appId.ToString(CultureInfo.InvariantCulture), out var wrapper) ||
            wrapper.ValueKind != JsonValueKind.Object ||
            !ReadBool(wrapper, "success") ||
            !wrapper.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return ParseGameDetails(appId, data);
    }

    public async Task<int?> GetCurrentPlayersAsync(
        int appId,
        CancellationToken cancellationToken = default)
    {
        if (appId <= 0)
        {
            return null;
        }

        var url =
            $"{WebApiBaseUrl}/ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid={appId}";

        try
        {
            using var document = await GetJsonDocumentAsync(url, cancellationToken);

            if (document.RootElement.TryGetProperty("response", out var response) &&
                TryReadInt(response, "player_count", out var count))
            {
                return count;
            }
        }
        catch (SteamApiException)
        {
            return null;
        }

        return null;
    }

    public async Task<IReadOnlyList<GameNewsItem>> GetGameNewsAsync(
        int appId,
        int count = 5,
        CancellationToken cancellationToken = default)
    {
        if (appId <= 0)
        {
            return [];
        }

        count = Math.Clamp(count, 1, 10);
        var url =
            $"{WebApiBaseUrl}/ISteamNews/GetNewsForApp/v2/" +
            $"?appid={appId}&count={count}&maxlength=300&format=json";

        try
        {
            using var document = await GetJsonDocumentAsync(url, cancellationToken);

            if (!document.RootElement.TryGetProperty("appnews", out var appNews) ||
                !appNews.TryGetProperty("newsitems", out var newsItems) ||
                newsItems.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var results = new List<GameNewsItem>();

            foreach (var item in newsItems.EnumerateArray())
            {
                var timestamp = ReadNullableLong(item, "date") ?? 0;

                results.Add(new GameNewsItem
                {
                    Title = ReadString(item, "title") ?? "Untitled news item",
                    Author = ReadString(item, "author") ?? "Unknown",
                    Url = ReadString(item, "url") ?? string.Empty,
                    PublishedAt = DateTimeOffset.FromUnixTimeSeconds(Math.Max(0, timestamp)),
                    Contents = CleanText(ReadString(item, "contents") ?? string.Empty)
                });
            }

            return results;
        }
        catch (SteamApiException)
        {
            return [];
        }
    }

    private async Task<JsonDocument> GetJsonDocumentAsync(
        string url,
        CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(url, out var cached) &&
            DateTimeOffset.UtcNow - cached.StoredAt < _cacheDuration)
        {
            return JsonDocument.Parse(cached.Json);
        }

        HttpResponseMessage response;

        try
        {
            response = await _httpClient.GetAsync(url, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SteamApiException(
                "The Steam request timed out. Check your internet connection and try again.",
                ex);
        }
        catch (HttpRequestException ex)
        {
            throw new SteamApiException(
                "Steam could not be reached. Check your internet connection and try again.",
                ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new SteamApiException(
                    "Steam is temporarily limiting requests. Wait briefly and try again.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new SteamApiException(
                    $"Steam returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            try
            {
                using var validationDocument = JsonDocument.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new SteamApiException(
                    "Steam returned information in an unexpected format.",
                    ex);
            }

            _cache[url] = new CacheEntry(json, DateTimeOffset.UtcNow);
            return JsonDocument.Parse(json);
        }
    }

    private static GameDetails ParseGameDetails(int appId, JsonElement data)
    {
        var isFree = ReadBool(data, "is_free");
        var priceText = isFree ? "Free" : "Not listed";
        int? finalPrice = null;
        int? originalPrice = null;
        int? discountPercent = null;

        if (!isFree &&
            data.TryGetProperty("price_overview", out var price) &&
            price.ValueKind == JsonValueKind.Object)
        {
            priceText = ReadString(price, "final_formatted")
                ?? ReadString(price, "initial_formatted")
                ?? "Not listed";
            finalPrice = ReadNullableInt(price, "final");
            originalPrice = ReadNullableInt(price, "initial");
            discountPercent = ReadNullableInt(price, "discount_percent");
        }

        string? releaseDate = null;
        var comingSoon = false;

        if (data.TryGetProperty("release_date", out var release) &&
            release.ValueKind == JsonValueKind.Object)
        {
            releaseDate = ReadString(release, "date");
            comingSoon = ReadBool(release, "coming_soon");
        }

        int? metacriticScore = null;
        string? metacriticUrl = null;

        if (data.TryGetProperty("metacritic", out var metacritic) &&
            metacritic.ValueKind == JsonValueKind.Object)
        {
            metacriticScore = ReadNullableInt(metacritic, "score");
            metacriticUrl = ReadString(metacritic, "url");
        }

        return new GameDetails
        {
            AppId = appId,
            Name = ReadString(data, "name") ?? $"Steam App {appId}",
            Type = ReadString(data, "type") ?? "game",
            IsFree = isFree,
            ShortDescription = CleanText(ReadString(data, "short_description") ?? string.Empty),
            DetailedDescription = CleanText(
                ReadString(data, "detailed_description")
                ?? ReadString(data, "about_the_game")
                ?? string.Empty),
            HeaderImageUrl = ReadString(data, "header_image"),
            Website = ReadString(data, "website"),
            ReleaseDate = releaseDate,
            ComingSoon = comingSoon,
            PriceText = priceText,
            FinalPriceCents = finalPrice,
            OriginalPriceCents = originalPrice,
            DiscountPercent = discountPercent,
            MetacriticScore = metacriticScore,
            MetacriticUrl = metacriticUrl,
            Developers = ReadStringArray(data, "developers"),
            Publishers = ReadStringArray(data, "publishers"),
            Genres = ReadDescriptionArray(data, "genres"),
            Categories = ReadDescriptionArray(data, "categories"),
            SupportedLanguages = ParseSupportedLanguages(
                ReadString(data, "supported_languages") ?? string.Empty),
            Platforms = ParsePlatforms(data),
            PcRequirements = ParsePcRequirements(data),
            Screenshots = ParseScreenshots(data),
            DlcAppIds = ReadIntArray(data, "dlc")
        };
    }

    private static void AddFeaturedCategory(
        JsonElement root,
        string propertyName,
        string displayName,
        ICollection<FeaturedCategory> categories)
    {
        if (!root.TryGetProperty(propertyName, out var category) ||
            category.ValueKind != JsonValueKind.Object ||
            !category.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var games = new List<GameSummary>();

        foreach (var item in items.EnumerateArray())
        {
            if (!TryReadInt(item, "id", out var appId) || appId <= 0)
            {
                continue;
            }

            games.Add(new GameSummary
            {
                AppId = appId,
                Name = ReadString(item, "name") ?? $"Steam App {appId}",
                ThumbnailUrl = ReadString(item, "small_capsule_image")
                    ?? ReadString(item, "header_image")
                    ?? ReadString(item, "large_capsule_image"),
                FinalPriceCents = ReadNullableInt(item, "final_price"),
                OriginalPriceCents = ReadNullableInt(item, "original_price"),
                DiscountPercent = ReadNullableInt(item, "discount_percent"),
                PriceText = FormatFeaturedPrice(item),
                Platforms = ReadPlatforms(item)
            });
        }

        if (games.Count > 0)
        {
            categories.Add(new FeaturedCategory
            {
                Name = displayName,
                Games = games
            });
        }
    }

    private static string? FormatFeaturedPrice(JsonElement item)
    {
        var finalPrice = ReadNullableInt(item, "final_price");

        if (!finalPrice.HasValue)
        {
            return null;
        }

        return finalPrice.Value == 0
            ? "Free"
            : (finalPrice.Value / 100m).ToString(
                "C2",
                CultureInfo.GetCultureInfo("en-US"));
    }

    private static PlatformSupport ParsePlatforms(JsonElement data)
    {
        if (!data.TryGetProperty("platforms", out var platforms) ||
            platforms.ValueKind != JsonValueKind.Object)
        {
            return new PlatformSupport();
        }

        return new PlatformSupport
        {
            Windows = ReadBool(platforms, "windows"),
            Mac = ReadBool(platforms, "mac"),
            Linux = ReadBool(platforms, "linux")
        };
    }

    private static string? ReadPlatforms(JsonElement item)
    {
        var values = new List<string>();

        if (item.TryGetProperty("platforms", out var platforms) &&
            platforms.ValueKind == JsonValueKind.Object)
        {
            if (ReadBool(platforms, "windows")) values.Add("Windows");
            if (ReadBool(platforms, "mac")) values.Add("macOS");
            if (ReadBool(platforms, "linux")) values.Add("Linux");
        }
        else
        {
            if (ReadBool(item, "windows")) values.Add("Windows");
            if (ReadBool(item, "mac")) values.Add("macOS");
            if (ReadBool(item, "linux")) values.Add("Linux");
        }

        return values.Count == 0 ? null : string.Join(", ", values);
    }

    private static PcRequirements? ParsePcRequirements(JsonElement data)
    {
        if (!data.TryGetProperty("pc_requirements", out var requirements) ||
            requirements.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var minimum = CleanText(ReadString(requirements, "minimum") ?? string.Empty);
        var recommended = CleanText(ReadString(requirements, "recommended") ?? string.Empty);

        if (string.IsNullOrWhiteSpace(minimum) && string.IsNullOrWhiteSpace(recommended))
        {
            return null;
        }

        return new PcRequirements
        {
            Minimum = minimum,
            Recommended = recommended
        };
    }

    private static IReadOnlyList<ScreenshotInfo> ParseScreenshots(JsonElement data)
    {
        if (!data.TryGetProperty("screenshots", out var screenshots) ||
            screenshots.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var results = new List<ScreenshotInfo>();

        foreach (var screenshot in screenshots.EnumerateArray())
        {
            results.Add(new ScreenshotInfo
            {
                Id = ReadNullableInt(screenshot, "id") ?? 0,
                ThumbnailUrl = ReadString(screenshot, "path_thumbnail") ?? string.Empty,
                FullSizeUrl = ReadString(screenshot, "path_full") ?? string.Empty
            });
        }

        return results;
    }

    private static IReadOnlyList<string> ParseSupportedLanguages(string html)
    {
        return CleanText(html)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(language => Regex.Replace(language, @"\*", string.Empty).Trim())
            .Where(language => !string.IsNullOrWhiteSpace(language))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IReadOnlyList<string> ReadStringArray(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var array) ||
            array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return array
            .EnumerateArray()
            .Where(value => value.ValueKind == JsonValueKind.String)
            .Select(value => value.GetString())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToList();
    }

    private static IReadOnlyList<int> ReadIntArray(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var array) ||
            array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var values = new List<int>();

        foreach (var value in array.EnumerateArray())
        {
            if (value.TryGetInt32(out var number))
            {
                values.Add(number);
            }
        }

        return values;
    }

    private static IReadOnlyList<string> ReadDescriptionArray(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var array) ||
            array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return array
            .EnumerateArray()
            .Select(value => ReadString(value, "description"))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToList();
    }

    private static string CleanText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var withoutTags = Regex.Replace(value, "<[^>]+>", " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return Regex.Replace(decoded, @"\s+", " ").Trim();
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }

    private static bool ReadBool(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var value) &&
               value.ValueKind is JsonValueKind.True or JsonValueKind.False &&
               value.GetBoolean();
    }

    private static int? ReadNullableInt(JsonElement element, string propertyName)
    {
        return TryReadInt(element, propertyName, out var value) ? value : null;
    }

    private static long? ReadNullableLong(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String &&
            long.TryParse(value.GetString(), out number))
        {
            return number;
        }

        return null;
    }

    private static bool TryReadInt(
        JsonElement element,
        string propertyName,
        out int result)
    {
        result = 0;

        if (!element.TryGetProperty(propertyName, out var value))
        {
            return false;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out result))
        {
            return true;
        }

        return value.ValueKind == JsonValueKind.String &&
               int.TryParse(value.GetString(), out result);
    }

    private sealed record CacheEntry(string Json, DateTimeOffset StoredAt);
}
