namespace SteamGameExplorer.Models;

public sealed class ScreenshotInfo
{
    public int Id { get; init; }
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string FullSizeUrl { get; init; } = string.Empty;
}
