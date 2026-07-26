namespace SteamGameExplorer.Models;

public sealed class RecentGame
{
    public int AppId { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset ViewedAt { get; init; }
}
