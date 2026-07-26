namespace SteamGameExplorer.Models;

public sealed class FeaturedCategory
{
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<GameSummary> Games { get; init; } = [];
}
