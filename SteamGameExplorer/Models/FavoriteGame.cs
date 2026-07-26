namespace SteamGameExplorer.Models;

public sealed class FavoriteGame
{
    public int AppId { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset SavedAt { get; init; }
}
