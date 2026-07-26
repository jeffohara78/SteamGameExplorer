namespace SteamGameExplorer.Models;

public sealed class GameSummary
{
    public int AppId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? ThumbnailUrl { get; init; }
    public string? PriceText { get; init; }
    public int? FinalPriceCents { get; init; }
    public int? OriginalPriceCents { get; init; }
    public int? DiscountPercent { get; init; }
    public string? Platforms { get; init; }
}
