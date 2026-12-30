using Darling.Core;

namespace Darling.Windows;

public record Reminder(string Id, DateTimeOffset Due, string Body, bool Delivered = false);
public sealed partial class LocalStore : IState
{
    public VoiceProfile Voice => Read("voice",new VoiceProfile()).Validate();
    public Persona Personality => Read("persona",new Persona()).Validate();
    public Pronunciation[] Pronunciations => Read("pronunciation",Array.Empty<Pronunciation>());
    public void SaveVoice(VoiceProfile profile) => Save("voice",profile.Validate());
    public void SavePersona(Persona persona) => Save("persona",persona.Validate());
    public void SavePronunciations(Pronunciation[] values)
    {
        if(values.Length>50 || values.Select(p=>p.Word).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=values.Length)
            throw new System.IO.InvalidDataException();
        Save("pronunciation",values.Select(p=>p.Validate()).ToArray());
    }
    public Correction[] Corrections => Read("corrections",Array.Empty<Correction>());
    public void SaveCorrections(Correction[] list)
    {
        if (list.Length>50) throw new System.IO.InvalidDataException();
        Save("corrections",list.Select(c=>c.Validate()).ToArray());
    }

    public Study Study => Read("study", new Study(false, false));
    public void SaveStudy(Study value) => Save("study", value);
    public void ShortReplies()
    {
        lock (mutex)
        {
            SaveSettings(Preferences with { ShortReplies = true });
            if (!Preferences.ShortReplies) throw new InvalidOperationException();
        }
    }

    public void AddReminder(DateTimeOffset due, string body) => Schedule(due, body);
    public Reminder Schedule(DateTimeOffset due, string body)
    {
        string id = Guid.NewGuid().ToString("N");
        Query("INSERT INTO reminder(id,due,body) VALUES(?,?,?)", id, due.ToUnixTimeSeconds().ToString(), Seal(body));
        return Reminders().Single(r => r.Id == id && r.Body == body);
    }

    private static Reminder Decode(string[] r) => new(r[0], DateTimeOffset.FromUnixTimeSeconds(long.Parse(r[1])),
        Open<string>(r[2]), r[3] == "1");

    public Reminder[] Reminders() => Query("SELECT id,due,body,delivered FROM reminder ORDER BY due")
        .Select(Decode).ToArray();
    public void ForgetReminder(string id) => Query("DELETE FROM reminder WHERE id=?", id);

    // Commit the claim before showing a notification. A crash may suppress the popup,
    // but the delivered entry remains visible in Today until dismissed.
    public List<Reminder> ClaimDue(DateTimeOffset now)
    {
        var results = new List<Reminder>();
        string seconds = now.ToUnixTimeSeconds().ToString();
        lock (mutex)
        {
            if (Query("SELECT 1 FROM reminder WHERE delivered=0 AND due<=? LIMIT 1", seconds).Count == 0) return results;
            Transaction(() =>
            {
                foreach (var row in Query("SELECT id,due,body,delivered FROM reminder WHERE delivered=0 AND due<=? ORDER BY due", seconds))
                {
                    results.Add(Decode(row));
                    Query("UPDATE reminder SET delivered=1 WHERE id=?", row[0]);
                }
            });
        }
        return results;
    }

    public IEnumerable<JournalEntry> Entries() => Query("SELECT entry FROM journal WHERE status!='undone'")
        .Select(r => Open<JournalEntry>(r[0])).ToArray();
    public void Record(JournalEntry entry)
    {
        if (entry.Status == "undone") Query("DELETE FROM journal WHERE id=?", entry.Id);
        else Query("INSERT OR REPLACE INTO journal VALUES(?,?,?)", entry.Id, Seal(entry), entry.Status);
    }

    public void Log(Notice notice, DateTimeOffset time)
    {
        if (!Registry.Tools.ContainsKey(notice.ToolId) || !Enum.IsDefined(notice.State)) return;
        Transaction(() =>
        {
            Query("INSERT INTO events VALUES(?,?,?)", time.ToUnixTimeSeconds().ToString(), notice.ToolId, notice.State.ToString());
            Query("DELETE FROM events WHERE rowid NOT IN (SELECT rowid FROM events ORDER BY rowid DESC LIMIT 60)");
        });
    }

    public string[] History() => Query("SELECT time,tool,state FROM events ORDER BY rowid DESC LIMIT 60")
        .Select(r => $"{DateTimeOffset.FromUnixTimeSeconds(long.Parse(r[0])).ToLocalTime():g}    {r[1]}    {r[2]}").ToArray();

    public void ClearRecords() => Transaction(() =>
    {
        Query("DELETE FROM events");
        Query("DELETE FROM reminder");
        Query("DELETE FROM prefs");
        Query("DELETE FROM journal");
    });
}
