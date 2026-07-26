using SteamGameExplorer.Models;

namespace SteamGameExplorer.Persistence;

public sealed class RecentGamesRepository : JsonFileRepository<RecentGame>
{
    private const int MaximumRecentGames = 20;

    public RecentGamesRepository() : base("recent-games.json") { }

    public async Task AddAsync(GameDetails game)
    {
        var recent = await LoadAsync();
        recent.RemoveAll(item => item.AppId == game.AppId);

        recent.Insert(0, new RecentGame
        {
            AppId = game.AppId,
            Name = game.Name,
            ViewedAt = DateTimeOffset.Now
        });

        await SaveAsync(recent.Take(MaximumRecentGames));
    }

    public async Task<IReadOnlyList<RecentGame>> GetAllAsync()
    {
        return (await LoadAsync())
            .OrderByDescending(game => game.ViewedAt)
            .Take(MaximumRecentGames)
            .ToList();
    }

    public async Task ClearAsync()
    {
        await SaveAsync([]);
    }
}
