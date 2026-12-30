namespace Darling.Core;

public static class Briefing
{
    public static bool Quiet(Settings settings, int hour)
    {
        if (!settings.QuietHours) return false;
        return settings.QuietStart < settings.QuietEnd
            ? hour >= settings.QuietStart && hour < settings.QuietEnd
            : hour >= settings.QuietStart || hour < settings.QuietEnd;
    }

    public static string Summary(DateTimeOffset now, IEnumerable<DateTimeOffset> pending, int delivered,
        Settings settings, bool focus)
    {
        var today = pending.Where(d=>d.ToLocalTime().Date==now.Date).OrderBy(d=>d).ToList();
        string next = today.Count==0 ? "" : $"  ·  Next {today[0].ToLocalTime():t}";
        string mode = focus ? "  ·  Focus" : Quiet(settings, now.Hour) ? "  ·  Quiet hours" : "";
        return $"{today.Count} scheduled today  ·  {delivered} to dismiss{next}{mode}";
    }
}
