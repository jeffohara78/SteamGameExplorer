namespace SteamGameExplorer.Models;

public sealed class GameNewsItem
{
    public string Title { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public DateTimeOffset PublishedAt { get; init; }
    public string Contents { get; init; } = string.Empty;
}
