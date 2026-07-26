using SteamGameExplorer.Persistence;
using SteamGameExplorer.Services;
using SteamGameExplorer.Utilities;

Console.OutputEncoding = System.Text.Encoding.UTF8;

using var httpClient = HttpClientFactory.Create();
var steamService = new SteamApiService(httpClient);
var favoritesRepository = new FavoritesRepository();
var recentRepository = new RecentGamesRepository();
var appManager = new AppManager(steamService, favoritesRepository, recentRepository);

await appManager.RunAsync();
