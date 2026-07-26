namespace SteamGameExplorer.Models;

public sealed class PlatformSupport
{
    public bool Windows { get; init; }
    public bool Mac { get; init; }
    public bool Linux { get; init; }

    public override string ToString()
    {
        var values = new List<string>();
        if (Windows) values.Add("Windows");
        if (Mac) values.Add("macOS");
        if (Linux) values.Add("Linux");
        return values.Count == 0 ? "Not listed" : string.Join(", ", values);
    }
}
