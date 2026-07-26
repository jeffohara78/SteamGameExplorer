namespace SteamGameExplorer.Models;

public sealed class GameComparison
{
    public required GameDetails Left { get; init; }
    public required GameDetails Right { get; init; }
    public int? LeftCurrentPlayers { get; init; }
    public int? RightCurrentPlayers { get; init; }
}
