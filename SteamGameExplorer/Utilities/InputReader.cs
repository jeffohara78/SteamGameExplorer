namespace SteamGameExplorer.Utilities;

public static class InputReader
{
    public static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var value = Console.ReadLine()?.Trim();

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            ConsoleDisplay.WriteWarning("Please enter a value.");
        }
    }

    public static int ReadInt(
        string prompt,
        int minimum,
        int maximum,
        bool allowZeroToCancel = false)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine()?.Trim();

            if (allowZeroToCancel && input == "0")
            {
                return 0;
            }

            if (int.TryParse(input, out var value) &&
                value >= minimum &&
                value <= maximum)
            {
                return value;
            }

            var extra = allowZeroToCancel ? " or 0 to cancel" : string.Empty;
            ConsoleDisplay.WriteWarning(
                $"Enter a number from {minimum} through {maximum}{extra}.");
        }
    }

    public static int ReadPositiveIntOrZero(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine()?.Trim();

            if (int.TryParse(input, out var value) && value >= 0)
            {
                return value;
            }

            ConsoleDisplay.WriteWarning("Enter a positive whole number or 0 to cancel.");
        }
    }

    public static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (Y/N): ");
            var input = Console.ReadLine()?.Trim();

            if (string.Equals(input, "y", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(input, "yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(input, "n", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(input, "no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            ConsoleDisplay.WriteWarning("Enter Y for yes or N for no.");
        }
    }
}
