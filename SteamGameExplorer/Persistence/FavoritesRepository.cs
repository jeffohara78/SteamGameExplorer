using SteamGameExplorer.Models;

namespace SteamGameExplorer.Persistence;

public sealed class FavoritesRepository : JsonFileRepository<FavoriteGame>
{
    public FavoritesRepository() : base("favorites.json") { }

    public async Task<IReadOnlyList<FavoriteGame>> GetAllAsync()
    {
        return (await LoadAsync())
            .OrderBy(game => game.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<bool> AddAsync(GameDetails game)
    {
        var favorites = await LoadAsync();

        if (favorites.Any(item => item.AppId == game.AppId))
        {
            return false;
        }

        favorites.Add(new FavoriteGame
        {
            AppId = game.AppId,
            Name = game.Name,
            SavedAt = DateTimeOffset.Now
        });

        await SaveAsync(favorites);
        return true;
    }

    public async Task<bool> RemoveAsync(int appId)
    {
        var favorites = await LoadAsync();
        var removed = favorites.RemoveAll(game => game.AppId == appId) > 0;

        if (removed)
        {
            await SaveAsync(favorites);
        }

        return removed;
    }

    public async Task<bool> ContainsAsync(int appId)
    {
        return (await LoadAsync()).Any(game => game.AppId == appId);
    }
}
