using System.Text;
using System.Text.RegularExpressions;

namespace Darling.Core;

public enum Intent { Unknown, Calculator, Time, Reminder, Short, Study, Organize, Stop, Undo, Inspect, Notepad }
public enum Source { Typed, Routine, Model, Document, Web, Screen, Memory, Voice }
public enum Script { English, Bengali, Banglish }
public sealed record Command(Intent Intent, Script Script = Script.English, int Minutes = 0, string Text = "")
{
    public string Say(Settings settings, string english, string bengali, string banglish) =>
        (settings.Language switch
        {
            "বাংলা" => Script.Bengali, "English" => Script.English,
            "Banglish" => Script.Banglish, _ => Script
        }) switch { Script.Bengali => bengali, Script.Banglish => banglish, _ => english };
}

public static partial class Router
{
    public static readonly IReadOnlyList<(Intent Intent, string English, string Bengali, string Banglish)> Aliases =
        Array.AsReadOnly<(Intent, string, string, string)>([
            (Intent.Calculator, "Open Calculator", "ক্যালকুলেটর খোলো", "Calculator kholo"),
            (Intent.Notepad, "Open Notepad", "নোটপ্যাড খোলো", "Notepad kholo"),
            (Intent.Time, "What time is it?", "এখন কয়টা বাজে?", "Ekhon koyta baje?"),
            (Intent.Reminder, "Remind me in 10 minutes", "১০ মিনিট পরে মনে করিয়ে দিও", "10 minute por mone koriye dio"),
            (Intent.Short, "Use short replies", "ছোট করে উত্তর দাও", "Short kore bolo"),
            (Intent.Study, "Start study mode", "পড়ার মোড চালু করো", "Study mode chalu koro"),
            (Intent.Organize, "Organize PDFs", "পিডিএফগুলো সাজাও", "PDF gula shajao"),
            (Intent.Stop, "Stop", "থামো", "Thamo"),
            (Intent.Inspect, "What is this?", "এটা কী?", "Eta ki?"),
            (Intent.Undo, "Undo moves", "ফাইল ফেরত আনো", "File ferot ano")
        ]);

    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"^(?:remind me in ([0-9]{1,5}) minutes?|([0-9]{1,5}) মিনিট পরে মনে করিয়ে দিও|([0-9]{1,5}) minutes? por mone koriye dio)$")]
    private static partial Regex Reminder();

    public static string Normalize(string input)
    {
        string clean = Spaces().Replace(input.Normalize(NormalizationForm.FormC), " ")
            .Trim().TrimEnd('.', '?', '!', '।', '？', '！').TrimEnd().ToLowerInvariant();
        return new string(clean.Select(c => c is >= '০' and <= '৯' ? (char)(c - '০' + '0') : c).ToArray());
    }

    public static Command Parse(string input, Source source = Source.Typed)
    {
        if (source != Source.Typed || input.Length > 512 || input.Contains('\0'))
            return new(Intent.Unknown);
        var parts = input.Split(':', 2);
        string key = Normalize(parts[0]);
        var match = Reminder().Match(key);
        if (match.Success)
        {
            int n = match.Groups[1].Success ? 1 : match.Groups[2].Success ? 2 : 3;
            int minutes = int.Parse(match.Groups[n].Value);
            string text = parts.Length == 2 ? parts[1].Trim() : "";
            if (minutes is > 0 and <= 10080 && text.Length <= 240 && !text.Any(char.IsControl))
                return new(Intent.Reminder, (Script)(n - 1), minutes, text);
        }
        if (parts.Length == 1)
        {
            foreach (var a in Aliases)
            {
                if (a.Intent == Intent.Reminder) continue;
                if (key == Normalize(a.English)) return new(a.Intent);
                if (key == Normalize(a.Bengali)) return new(a.Intent, Script.Bengali);
                if (key == Normalize(a.Banglish)) return new(a.Intent, Script.Banglish);
            }
        }
        return new(Intent.Unknown, key.Any(c => c is >= 'ঀ' and <= '৿') ? Script.Bengali : Script.English);
    }
}
