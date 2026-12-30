using System.Text.RegularExpressions;

namespace Darling.Core;

public sealed record Correction(string Heard, string Replacement)
{
    public Correction Validate()
    {
        if (string.IsNullOrWhiteSpace(Heard) || Heard.Length > 80 || Heard.Any(char.IsControl) ||
            Router.Parse(Heard).Intent != Intent.Unknown ||
            !Router.Aliases.Any(a=>a.English == Replacement || a.Bengali == Replacement || a.Banglish == Replacement))
            throw new InvalidDataException("Choose an unknown phrase and a built-in command.");
        return this;
    }

    // A suggestion can populate an editable field. It never dispatches a tool.
    public static string? Suggest(IEnumerable<Correction> corrections, string text) =>
        corrections.FirstOrDefault(c => Router.Normalize(c.Heard)==Router.Normalize(text))?.Validate().Replacement;
}

public static partial class LanguageHelp
{
    [GeneratedRegex(@"\b(CS1002|CS0103|CS0246|CS1061|CS0029|CS8602)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Code();
    public static string Explain(string selected)
    {
        if (string.IsNullOrWhiteSpace(selected) || selected.Length > 4096)
            return "Select a short, non-sensitive compiler message or a command.";
        string code = Code().Match(selected).Value.ToUpperInvariant();
        if (code.Length > 0)
            return code + " · " + (code switch
            {
                "CS1002" => "C# expected a semicolon. Check the end of this statement and the preceding line.",
                "CS0103" => "That name is unavailable here. Check spelling, scope and where it was declared.",
                "CS0246" => "C# cannot resolve a type or namespace. Check the using directive and project references.",
                "CS1061" => "The type lacks that member. Check the type, member name and extension method imports.",
                "CS0029" => "The value cannot be assigned to the target type implicitly. Compare the two types first.",
                _ => "The value could be null. Check it before accessing members."
            });
        var alias = Router.Aliases.FirstOrDefault(a => new[] {a.English,a.Bengali,a.Banglish}
            .Any(s=>Router.Normalize(s)==Router.Normalize(selected)));
        return alias.Intent == Intent.Unknown
            ? "No built-in explanation. General chat needs a verified local language model."
            : $"Command equivalent · {alias.English} / {alias.Bengali} / {alias.Banglish}. No action taken.";
    }
}
