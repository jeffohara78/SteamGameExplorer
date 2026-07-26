using System.Globalization;
using SteamGameExplorer.Models;

namespace SteamGameExplorer.Utilities;

public static class ConsoleDisplay
{
    private static readonly CultureInfo UsCulture =
        CultureInfo.GetCultureInfo("en-US");

    public static void ShowHeader(string title)
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(new string('=', 72));
        Console.WriteLine($"  {title}");
        Console.WriteLine(new string('=', 72));
        Console.ResetColor();
        Console.WriteLine();
    }

    public static void ShowMainMenu()
    {
        ShowHeader("STEAM GAME EXPLORER");

        Console.WriteLine("Discover games without needing a Steam username or account.");
        Console.WriteLine();
        Console.WriteLine("1. Search for a game");
        Console.WriteLine("2. Browse Steam categories");
        Console.WriteLine("3. Explore a genre");
        Console.WriteLine("4. View a game by Steam App ID");
        Console.WriteLine("5. Compare two games");
        Console.WriteLine("6. Manage favorite games");
        Console.WriteLine("7. View recently inspected games");
        Console.WriteLine("8. About the data used by this app");
        Console.WriteLine("0. Exit");
        Console.WriteLine();
    }

    public static void ShowGameList(
        IReadOnlyList<GameSummary> games,
        string title,
        int maximum = 20)
    {
        ShowHeader(title);

        if (games.Count == 0)
        {
            WriteWarning("No games were found.");
            return;
        }

        var shown = games.Take(maximum).ToList();

        for (var index = 0; index < shown.Count; index++)
        {
            var game = shown[index];
            var price = FormatPrice(game);
            var discount = game.DiscountPercent is > 0
                ? $"  (-{game.DiscountPercent}%)"
                : string.Empty;

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"{index + 1,2}. ");
            Console.ResetColor();
            Console.WriteLine($"{game.Name} [{game.AppId}]");

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(
                $"    Price: {price}{discount}" +
                $"{(string.IsNullOrWhiteSpace(game.Platforms) ? string.Empty : $" | {game.Platforms}")}");
            Console.ResetColor();
        }

        Console.WriteLine();
        Console.WriteLine("Enter a result number to inspect it, or 0 to return.");
    }

    public static void ShowGameDetails(
        GameDetails game,
        int? currentPlayers,
        bool isFavorite)
    {
        ShowHeader(game.Name.ToUpperInvariant());

        WriteLabelValue("Steam App ID", game.AppId.ToString());
        WriteLabelValue("Type", Capitalize(game.Type));
        WriteLabelValue("Price", game.PriceText ?? "Not listed");

        if (game.DiscountPercent is > 0)
        {
            WriteLabelValue("Discount", $"{game.DiscountPercent}%");
        }

        WriteLabelValue(
            "Release",
            game.ComingSoon
                ? $"Coming soon{FormatOptionalValue(game.ReleaseDate)}"
                : game.ReleaseDate ?? "Not listed");

        WriteLabelValue("Platforms", game.Platforms.ToString());
        WriteLabelValue("Developers", JoinOrFallback(game.Developers));
        WriteLabelValue("Publishers", JoinOrFallback(game.Publishers));
        WriteLabelValue("Genres", JoinOrFallback(game.Genres));
        WriteLabelValue(
            "Current players",
            currentPlayers.HasValue
                ? currentPlayers.Value.ToString("N0", UsCulture)
                : "Unavailable");
        WriteLabelValue(
            "Metacritic",
            game.MetacriticScore?.ToString() ?? "Not listed");
        WriteLabelValue("Favorite", isFavorite ? "Yes" : "No");

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("DESCRIPTION");
        Console.ResetColor();
        Console.WriteLine(
            WrapText(
                string.IsNullOrWhiteSpace(game.ShortDescription)
                    ? "No description was provided."
                    : game.ShortDescription,
                72));

        if (game.Categories.Count > 0)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("FEATURES");
            Console.ResetColor();
            Console.WriteLine(WrapText(string.Join(", ", game.Categories), 72));
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"Store page: https://store.steampowered.com/app/{game.AppId}/");
        Console.ResetColor();
    }

    public static void ShowComparison(GameComparison comparison)
    {
        ShowHeader("GAME COMPARISON");

        var left = comparison.Left;
        var right = comparison.Right;

        WriteComparisonRow("Game", left.Name, right.Name);
        WriteComparisonRow("App ID", left.AppId.ToString(), right.AppId.ToString());
        WriteComparisonRow("Price", left.PriceText ?? "Not listed", right.PriceText ?? "Not listed");
        WriteComparisonRow("Release", left.ReleaseDate ?? "Not listed", right.ReleaseDate ?? "Not listed");
        WriteComparisonRow("Platforms", left.Platforms.ToString(), right.Platforms.ToString());
        WriteComparisonRow("Genres", JoinOrFallback(left.Genres), JoinOrFallback(right.Genres));
        WriteComparisonRow("Metacritic", left.MetacriticScore?.ToString() ?? "Not listed", right.MetacriticScore?.ToString() ?? "Not listed");
        WriteComparisonRow("Current players", comparison.LeftCurrentPlayers?.ToString("N0", UsCulture) ?? "Unavailable", comparison.RightCurrentPlayers?.ToString("N0", UsCulture) ?? "Unavailable");
        WriteComparisonRow("Developers", JoinOrFallback(left.Developers), JoinOrFallback(right.Developers));
    }

    public static void ShowNews(string gameName, IReadOnlyList<GameNewsItem> newsItems)
    {
        ShowHeader($"RECENT NEWS: {gameName}");

        if (newsItems.Count == 0)
        {
            WriteWarning("No recent news was available for this game.");
            return;
        }

        for (var index = 0; index < newsItems.Count; index++)
        {
            var item = newsItems[index];

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"{index + 1}. {item.Title}");
            Console.ResetColor();

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"   {item.PublishedAt.ToLocalTime():MMM d, yyyy} | {item.Author}");
            Console.ResetColor();

            if (!string.IsNullOrWhiteSpace(item.Contents))
            {
                Console.WriteLine($"   {WrapText(item.Contents, 68, "   ")}");
            }

            if (!string.IsNullOrWhiteSpace(item.Url))
            {
                Console.WriteLine($"   {item.Url}");
            }

            Console.WriteLine();
        }
    }

    public static void WriteSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void WriteWarning(string message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void WriteError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void Pause()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write("Press Enter to continue...");
        Console.ResetColor();
        Console.ReadLine();
    }

    public static string FormatPrice(GameSummary game)
    {
        if (!string.IsNullOrWhiteSpace(game.PriceText))
        {
            return game.PriceText;
        }

        if (game.FinalPriceCents.HasValue)
        {
            return game.FinalPriceCents.Value == 0
                ? "Free"
                : (game.FinalPriceCents.Value / 100m).ToString("C2", UsCulture);
        }

        return "Not listed";
    }

    public static string WrapText(string text, int width, string continuationIndent = "")
    {
        if (string.IsNullOrWhiteSpace(text) || width < 10)
        {
            return text;
        }

        var words = text.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var lines = new List<string>();
        var current = string.Empty;

        foreach (var word in words)
        {
            var proposed = string.IsNullOrEmpty(current) ? word : $"{current} {word}";

            if (proposed.Length <= width)
            {
                current = proposed;
                continue;
            }

            if (!string.IsNullOrEmpty(current))
            {
                lines.Add(current);
            }

            current = word;
        }

        if (!string.IsNullOrEmpty(current))
        {
            lines.Add(current);
        }

        return string.Join(Environment.NewLine + continuationIndent, lines);
    }

    private static void WriteLabelValue(string label, string value)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"{label,-17}: ");
        Console.ResetColor();
        Console.WriteLine(value);
    }

    private static void WriteComparisonRow(string label, string left, string right)
    {
        const int labelWidth = 17;
        const int valueWidth = 25;

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"{label,-labelWidth}");
        Console.ResetColor();

        Console.Write($" {Truncate(left, valueWidth),-valueWidth}");
        Console.WriteLine($" {Truncate(right, valueWidth),-valueWidth}");
    }

    private static string JoinOrFallback(IReadOnlyList<string> values)
    {
        return values.Count == 0 ? "Not listed" : string.Join(", ", values);
    }

    private static string Capitalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Not listed";
        }

        return char.ToUpperInvariant(value[0]) + value[1..];
    }

    private static string FormatOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $" ({value})";
    }

    private static string Truncate(string value, int maximumLength)
    {
        return value.Length <= maximumLength
            ? value
            : value[..(maximumLength - 3)] + "...";
    }
}
