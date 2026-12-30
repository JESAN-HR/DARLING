namespace Darling.Core;

public sealed record Settings(
    string Name = "Darling", string Phrase = "Hey, Darling",
    string CommandKey = "Space", string StopKey = "F11",
    int? OrbX = null, int? OrbY = null, bool ShortReplies = false,
    bool ReducedMotion = true, string Language = "Auto",
    bool QuietHours = false, int QuietStart = 22, int QuietEnd = 7, bool Welcomed = false, int GlassOpacity = 70)
{
    public static readonly IReadOnlyList<string> Keys =
        Array.AsReadOnly(["Space", "F6", "F7", "F8", "F9", "F10", "F11"]);

    public Settings Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 32 || Name.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(Phrase) || Phrase.Length > 64 || Phrase.Any(char.IsControl) ||
            !Keys.Contains(CommandKey) || !Keys.Contains(StopKey) ||
            GlassOpacity is <32 or >100 || QuietStart is < 0 or > 23 || QuietEnd is < 0 or > 23 || QuietStart == QuietEnd ||
            Language is not ("Auto" or "English" or "বাংলা" or "Banglish") ||
            OrbX.HasValue != OrbY.HasValue || OrbX is > 100000 or < -100000 || OrbY is > 100000 or < -100000)
            throw new InvalidDataException("Invalid local settings.");
        return this;
    }
}

public sealed record DataPaths(string Root)
{
    public static DataPaths ForUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Darling"));
    public string Database => Path.Combine(Root, "darling.db");
    public string Demos => Path.Combine(Root, "Demos");
    public string Models => Path.Combine(Root, "Models");
}
