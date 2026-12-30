using System.Text;

namespace Darling.Core;

public sealed class DocumentSearch
{
    public string Folder { get; }
    public DateTimeOffset Expires { get; }
    private readonly TimeProvider clock;
    private volatile bool revoked;
    public bool Active => !revoked && clock.GetUtcNow() < Expires;
    public DocumentSearch(string folder,TimeProvider clock)
    {
        DemoWorkspace.CheckLocal(folder);
        if (!Directory.Exists(folder) || Path.GetPathRoot(folder) == folder)
            throw new InvalidDataException("Choose a single local folder.");
        Folder = folder;
        this.clock = clock;
        Expires = clock.GetUtcNow().AddMinutes(10);
    }
    public void Revoke() => revoked = true;

    private void Check(WorkQueue.Ticket ticket)
    {
        ticket.Check();
        if (!Active) throw new OperationCanceledException();
        DemoWorkspace.CheckLocal(Folder);
    }

    public Report Find(string term, WorkQueue.Ticket ticket)
    {
        Check(ticket);
        if (string.IsNullOrWhiteSpace(term) || term.Length > 80 || term.Any(char.IsControl))
            throw new InvalidDataException();
        int count=0, skipped=0, scanned=0;
        var matches = new List<string>();
        var encoding = new UTF8Encoding(false,true);
        foreach (string path in Directory.EnumerateFiles(Folder))
        {
            Check(ticket);
            if (++count>100 || matches.Count>=20) break;
            if (Path.GetExtension(path).ToLowerInvariant() is not (".txt" or ".md")) continue;
            try
            {
                DemoWorkspace.CheckLocal(path);
                if ((File.GetAttributes(path) & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                { skipped++; continue; }
                using var input = File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                if (input.Length > 131072) { skipped++; continue; }
                var data = new byte[input.Length];
                input.ReadExactly(data);
                string body = encoding.GetString(data);
                if (body.Contains('\0')) { skipped++; continue; }
                scanned++;
                int number=0;
                foreach (string line in body.Split('\n'))
                {
                    number++;
                    int index = line.IndexOf(term,StringComparison.OrdinalIgnoreCase);
                    if (index<0) continue;
                    int start = Math.Max(0,index-45);
                    string excerpt = line.Substring(start,Math.Min(line.Length-start,150)).Trim();
                    matches.Add($"{Path.GetFileName(path)} · line {number}\n{excerpt}");
                    if (matches.Count==20) break;
                }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or DecoderFallbackException)
            { skipped++; }
        }
        Check(ticket);
        bool limited = count>100 || matches.Count>=20;
        return new(limited || skipped>0 ? Outcome.Partial : Outcome.Verified,
            $"Local excerpts · {scanned} files searched · {skipped} skipped · {matches.Count} matches" +
            (limited ? " · limit reached" : "") + "\n\n" + string.Join("\n\n",matches));
    }
}
