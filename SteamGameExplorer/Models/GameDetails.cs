namespace SteamGameExplorer.Models;

public sealed class GameDetails
{
    public int AppId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = "game";
    public bool IsFree { get; init; }
    public string ShortDescription { get; init; } = string.Empty;
    public string DetailedDescription { get; init; } = string.Empty;
    public string? HeaderImageUrl { get; init; }
    public string? Website { get; init; }
    public string? ReleaseDate { get; init; }
    public bool ComingSoon { get; init; }
    public string? PriceText { get; init; }
    public int? FinalPriceCents { get; init; }
    public int? OriginalPriceCents { get; init; }
    public int? DiscountPercent { get; init; }
    public int? MetacriticScore { get; init; }
    public string? MetacriticUrl { get; init; }
    public IReadOnlyList<string> Developers { get; init; } = [];
    public IReadOnlyList<string> Publishers { get; init; } = [];
    public IReadOnlyList<string> Genres { get; init; } = [];
    public IReadOnlyList<string> Categories { get; init; } = [];
    public IReadOnlyList<string> SupportedLanguages { get; init; } = [];
    public PlatformSupport Platforms { get; init; } = new();
    public PcRequirements? PcRequirements { get; init; }
    public IReadOnlyList<ScreenshotInfo> Screenshots { get; init; } = [];
    public IReadOnlyList<int> DlcAppIds { get; init; } = [];
}
