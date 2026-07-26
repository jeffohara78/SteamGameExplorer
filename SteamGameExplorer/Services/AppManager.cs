using SteamGameExplorer.Models;
using SteamGameExplorer.Persistence;
using SteamGameExplorer.Utilities;

namespace SteamGameExplorer.Services;

public sealed class AppManager
{
    private readonly SteamApiService _steamService;
    private readonly FavoritesRepository _favoritesRepository;
    private readonly RecentGamesRepository _recentRepository;

    public AppManager(
        SteamApiService steamService,
        FavoritesRepository favoritesRepository,
        RecentGamesRepository recentRepository)
    {
        _steamService = steamService;
        _favoritesRepository = favoritesRepository;
        _recentRepository = recentRepository;
    }

    public async Task RunAsync()
    {
        var running = true;

        while (running)
        {
            ConsoleDisplay.ShowMainMenu();
            var choice = InputReader.ReadInt("Choose an option: ", 0, 8);

            try
            {
                switch (choice)
                {
                    case 1:
                        await SearchGamesAsync();
                        break;
                    case 2:
                        await BrowseCategoriesAsync();
                        break;
                    case 3:
                        await ExploreGenreAsync();
                        break;
                    case 4:
                        await InspectByAppIdAsync();
                        break;
                    case 5:
                        await CompareGamesAsync();
                        break;
                    case 6:
                        await ManageFavoritesAsync();
                        break;
                    case 7:
                        await ViewRecentGamesAsync();
                        break;
                    case 8:
                        ShowAboutData();
                        break;
                    case 0:
                        running = false;
                        break;
                }
            }
            catch (SteamApiException ex)
            {
                ConsoleDisplay.WriteError(ex.Message);
                ConsoleDisplay.Pause();
            }
            catch (IOException ex)
            {
                ConsoleDisplay.WriteError(
                    $"The app could not read or save its local data: {ex.Message}");
                ConsoleDisplay.Pause();
            }
        }

        Console.Clear();
        ConsoleDisplay.WriteSuccess("Thanks for exploring Steam games!");
    }

    private async Task SearchGamesAsync()
    {
        ConsoleDisplay.ShowHeader("SEARCH FOR A GAME");
        var searchTerm = InputReader.ReadRequiredString(
            "Enter a game title or keyword (0 to return): ");

        if (searchTerm == "0")
        {
            return;
        }

        var results = await _steamService.SearchGamesAsync(searchTerm);
        await SelectGameFromResultsAsync(results, $"SEARCH RESULTS: {searchTerm}");
    }

    private async Task BrowseCategoriesAsync()
    {
        var categories = await _steamService.GetFeaturedCategoriesAsync();

        ConsoleDisplay.ShowHeader("BROWSE STEAM CATEGORIES");

        if (categories.Count == 0)
        {
            ConsoleDisplay.WriteWarning("Steam did not return any browse categories.");
            ConsoleDisplay.Pause();
            return;
        }

        for (var index = 0; index < categories.Count; index++)
        {
            Console.WriteLine($"{index + 1}. {categories[index].Name}");
        }

        Console.WriteLine("0. Return");
        Console.WriteLine();

        var choice = InputReader.ReadInt(
            "Choose a category: ",
            1,
            categories.Count,
            allowZeroToCancel: true);

        if (choice == 0)
        {
            return;
        }

        var selected = categories[choice - 1];
        await SelectGameFromResultsAsync(selected.Games, selected.Name);
    }

    private async Task ExploreGenreAsync()
    {
        var genres = new[]
        {
            "Action",
            "Adventure",
            "Casual",
            "Indie",
            "RPG",
            "Racing",
            "Simulation",
            "Sports",
            "Strategy",
            "Horror"
        };

        ConsoleDisplay.ShowHeader("EXPLORE A GENRE");

        for (var index = 0; index < genres.Length; index++)
        {
            Console.WriteLine($"{index + 1}. {genres[index]}");
        }

        Console.WriteLine("0. Return");
        Console.WriteLine();

        var choice = InputReader.ReadInt(
            "Choose a genre: ",
            1,
            genres.Length,
            allowZeroToCancel: true);

        if (choice == 0)
        {
            return;
        }

        var genre = genres[choice - 1];
        var results = await _steamService.SearchGamesAsync(genre);
        await SelectGameFromResultsAsync(results, $"{genre.ToUpperInvariant()} GAMES");
    }

    private async Task InspectByAppIdAsync()
    {
        ConsoleDisplay.ShowHeader("VIEW BY STEAM APP ID");
        Console.WriteLine(
            "A Steam App ID is the number in a game's Steam store address.");
        Console.WriteLine("Example: Portal 2 uses App ID 620.");
        Console.WriteLine();

        var appId = InputReader.ReadPositiveIntOrZero(
            "Enter a Steam App ID, or 0 to return: ");

        if (appId != 0)
        {
            await InspectGameAsync(appId);
        }
    }

    private async Task CompareGamesAsync()
    {
        ConsoleDisplay.ShowHeader("COMPARE TWO GAMES");
        Console.WriteLine("Search for each game and select it from a numbered list.");

        var left = await SearchAndChooseGameAsync("First game");
        if (left is null) return;

        var right = await SearchAndChooseGameAsync("Second game");
        if (right is null) return;

        if (left.AppId == right.AppId)
        {
            ConsoleDisplay.WriteWarning("Choose two different games.");
            ConsoleDisplay.Pause();
            return;
        }

        var leftDetailsTask = _steamService.GetGameDetailsAsync(left.AppId);
        var rightDetailsTask = _steamService.GetGameDetailsAsync(right.AppId);
        var leftPlayersTask = _steamService.GetCurrentPlayersAsync(left.AppId);
        var rightPlayersTask = _steamService.GetCurrentPlayersAsync(right.AppId);

        await Task.WhenAll(leftDetailsTask, rightDetailsTask, leftPlayersTask, rightPlayersTask);

        var leftDetails = await leftDetailsTask;
        var rightDetails = await rightDetailsTask;

        if (leftDetails is null || rightDetails is null)
        {
            ConsoleDisplay.WriteWarning(
                "Steam did not return details for one of those games.");
            ConsoleDisplay.Pause();
            return;
        }

        await _recentRepository.AddAsync(leftDetails);
        await _recentRepository.AddAsync(rightDetails);

        ConsoleDisplay.ShowComparison(new GameComparison
        {
            Left = leftDetails,
            Right = rightDetails,
            LeftCurrentPlayers = await leftPlayersTask,
            RightCurrentPlayers = await rightPlayersTask
        });

        ConsoleDisplay.Pause();
    }

    private async Task ManageFavoritesAsync()
    {
        var inMenu = true;

        while (inMenu)
        {
            var favorites = await _favoritesRepository.GetAllAsync();
            ConsoleDisplay.ShowHeader("FAVORITE GAMES");

            if (favorites.Count == 0)
            {
                Console.WriteLine("You have not saved any favorite games yet.");
            }
            else
            {
                for (var index = 0; index < favorites.Count; index++)
                {
                    Console.WriteLine(
                        $"{index + 1}. {favorites[index].Name} [{favorites[index].AppId}]");
                }
            }

            Console.WriteLine();
            Console.WriteLine("1. Inspect a favorite");
            Console.WriteLine("2. Remove a favorite");
            Console.WriteLine("0. Return");
            Console.WriteLine();

            var choice = InputReader.ReadInt("Choose an option: ", 0, 2);

            if (choice == 0)
            {
                inMenu = false;
                continue;
            }

            if (favorites.Count == 0)
            {
                ConsoleDisplay.WriteWarning("There are no favorites to use.");
                ConsoleDisplay.Pause();
                continue;
            }

            var selectedNumber = InputReader.ReadInt(
                "Enter the favorite number, or 0 to cancel: ",
                1,
                favorites.Count,
                allowZeroToCancel: true);

            if (selectedNumber == 0)
            {
                continue;
            }

            var selected = favorites[selectedNumber - 1];

            if (choice == 1)
            {
                await InspectGameAsync(selected.AppId);
            }
            else if (InputReader.ReadYesNo(
                         $"Remove {selected.Name} from favorites?"))
            {
                await _favoritesRepository.RemoveAsync(selected.AppId);
                ConsoleDisplay.WriteSuccess($"{selected.Name} was removed.");
                ConsoleDisplay.Pause();
            }
        }
    }

    private async Task ViewRecentGamesAsync()
    {
        var recent = await _recentRepository.GetAllAsync();

        ConsoleDisplay.ShowHeader("RECENTLY INSPECTED GAMES");

        if (recent.Count == 0)
        {
            Console.WriteLine("No games have been inspected yet.");
            ConsoleDisplay.Pause();
            return;
        }

        for (var index = 0; index < recent.Count; index++)
        {
            var game = recent[index];
            Console.WriteLine(
                $"{index + 1}. {game.Name} [{game.AppId}] - {game.ViewedAt.LocalDateTime:g}");
        }

        Console.WriteLine();
        Console.WriteLine("Enter a number to inspect that game.");
        Console.WriteLine("Enter C to clear the list.");
        Console.WriteLine("Enter 0 to return.");
        Console.Write("Choice: ");

        var input = Console.ReadLine()?.Trim();

        if (string.Equals(input, "c", StringComparison.OrdinalIgnoreCase))
        {
            if (InputReader.ReadYesNo("Clear recently inspected games?"))
            {
                await _recentRepository.ClearAsync();
                ConsoleDisplay.WriteSuccess("Recent games were cleared.");
                ConsoleDisplay.Pause();
            }

            return;
        }

        if (input == "0")
        {
            return;
        }

        if (int.TryParse(input, out var choice) &&
            choice >= 1 &&
            choice <= recent.Count)
        {
            await InspectGameAsync(recent[choice - 1].AppId);
            return;
        }

        ConsoleDisplay.WriteWarning("That was not a valid choice.");
        ConsoleDisplay.Pause();
    }

    private static void ShowAboutData()
    {
        ConsoleDisplay.ShowHeader("ABOUT THIS APP'S DATA");

        Console.WriteLine("This app reads publicly available Steam information.");
        Console.WriteLine();
        Console.WriteLine(
            "Searches, prices, release dates, descriptions, platforms, featured " +
            "categories, and store details come from Steam store endpoints.");
        Console.WriteLine();
        Console.WriteLine(
            "Current-player counts and recent game news come from public Steam " +
            "Web API methods when that information is available.");
        Console.WriteLine();
        Console.WriteLine(
            "No Steam login, username, password, or API key is required. " +
            "Favorites and recent games are saved as local JSON files.");
        Console.WriteLine();
        Console.WriteLine(
            "Prices use the United States store region and may differ elsewhere.");

        ConsoleDisplay.Pause();
    }

    private async Task SelectGameFromResultsAsync(
        IReadOnlyList<GameSummary> games,
        string title)
    {
        if (games.Count == 0)
        {
            ConsoleDisplay.ShowHeader(title);
            ConsoleDisplay.WriteWarning("No matching games were found.");
            ConsoleDisplay.Pause();
            return;
        }

        var shown = games.Take(20).ToList();
        ConsoleDisplay.ShowGameList(shown, title);

        var choice = InputReader.ReadInt(
            "Game number: ",
            1,
            shown.Count,
            allowZeroToCancel: true);

        if (choice != 0)
        {
            await InspectGameAsync(shown[choice - 1].AppId);
        }
    }

    private async Task<GameSummary?> SearchAndChooseGameAsync(string label)
    {
        Console.WriteLine();
        var searchTerm = InputReader.ReadRequiredString(
            $"{label} search term, or 0 to cancel: ");

        if (searchTerm == "0")
        {
            return null;
        }

        var results = await _steamService.SearchGamesAsync(searchTerm);

        if (results.Count == 0)
        {
            ConsoleDisplay.WriteWarning("No matching games were found.");
            ConsoleDisplay.Pause();
            return null;
        }

        var shown = results.Take(10).ToList();
        ConsoleDisplay.ShowGameList(shown, $"{label.ToUpperInvariant()} RESULTS", 10);

        var choice = InputReader.ReadInt(
            "Game number: ",
            1,
            shown.Count,
            allowZeroToCancel: true);

        return choice == 0 ? null : shown[choice - 1];
    }

    private async Task InspectGameAsync(int appId)
    {
        var detailsTask = _steamService.GetGameDetailsAsync(appId);
        var playersTask = _steamService.GetCurrentPlayersAsync(appId);

        await Task.WhenAll(detailsTask, playersTask);

        var game = await detailsTask;

        if (game is null)
        {
            ConsoleDisplay.WriteWarning(
                "Steam did not return details for that App ID.");
            ConsoleDisplay.Pause();
            return;
        }

        await _recentRepository.AddAsync(game);
        var inGameMenu = true;

        while (inGameMenu)
        {
            var isFavorite = await _favoritesRepository.ContainsAsync(game.AppId);

            ConsoleDisplay.ShowGameDetails(
                game,
                await playersTask,
                isFavorite);

            Console.WriteLine();
            Console.WriteLine("1. View recent news");
            Console.WriteLine(isFavorite
                ? "2. Remove from favorites"
                : "2. Add to favorites");
            Console.WriteLine("3. View PC requirements");
            Console.WriteLine("4. View screenshot links");
            Console.WriteLine("0. Return");
            Console.WriteLine();

            var choice = InputReader.ReadInt("Choose an option: ", 0, 4);

            switch (choice)
            {
                case 1:
                    var news = await _steamService.GetGameNewsAsync(game.AppId);
                    ConsoleDisplay.ShowNews(game.Name, news);
                    ConsoleDisplay.Pause();
                    break;
                case 2:
                    if (isFavorite)
                    {
                        await _favoritesRepository.RemoveAsync(game.AppId);
                        ConsoleDisplay.WriteSuccess(
                            $"{game.Name} was removed from favorites.");
                    }
                    else
                    {
                        await _favoritesRepository.AddAsync(game);
                        ConsoleDisplay.WriteSuccess(
                            $"{game.Name} was added to favorites.");
                    }

                    ConsoleDisplay.Pause();
                    break;
                case 3:
                    ShowPcRequirements(game);
                    break;
                case 4:
                    ShowScreenshotLinks(game);
                    break;
                case 0:
                    inGameMenu = false;
                    break;
            }
        }
    }

    private static void ShowPcRequirements(GameDetails game)
    {
        ConsoleDisplay.ShowHeader($"PC REQUIREMENTS: {game.Name}");

        if (game.PcRequirements is null)
        {
            ConsoleDisplay.WriteWarning(
                "Steam did not list PC requirements for this game.");
            ConsoleDisplay.Pause();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("MINIMUM");
        Console.ResetColor();
        Console.WriteLine(
            string.IsNullOrWhiteSpace(game.PcRequirements.Minimum)
                ? "Not listed."
                : ConsoleDisplay.WrapText(game.PcRequirements.Minimum, 72));

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("RECOMMENDED");
        Console.ResetColor();
        Console.WriteLine(
            string.IsNullOrWhiteSpace(game.PcRequirements.Recommended)
                ? "Not listed."
                : ConsoleDisplay.WrapText(game.PcRequirements.Recommended, 72));

        ConsoleDisplay.Pause();
    }

    private static void ShowScreenshotLinks(GameDetails game)
    {
        ConsoleDisplay.ShowHeader($"SCREENSHOTS: {game.Name}");

        if (game.Screenshots.Count == 0)
        {
            ConsoleDisplay.WriteWarning(
                "Steam did not provide screenshot links for this game.");
            ConsoleDisplay.Pause();
            return;
        }

        foreach (var screenshot in game.Screenshots.Take(10))
        {
            Console.WriteLine(screenshot.FullSizeUrl);
            Console.WriteLine();
        }

        ConsoleDisplay.Pause();
    }
}
