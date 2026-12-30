using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace Darling.Core;

public record JournalEntry(string Id, string Root, MoveStep Move, string Status);
public interface IJournal
{
    IEnumerable<JournalEntry> Entries();
    void Record(JournalEntry entry);
}
public sealed record Review(Plan Plan, string Root, string Owner, DateTimeOffset Expires,
    ImmutableArray<string> Skips, bool Undo)
{
    public string Summary =>
        $"{(Undo ? "Restore" : "Move")} {Plan.Steps.Length} PDF(s) · {Skips.Length} skipped · expires {Expires.ToLocalTime():T}\n{Root}\n" +
        string.Join("\n", Plan.Steps.Cast<MoveStep>().Select(m =>
            $"{Path.GetRelativePath(Root, m.From)}   →   {Path.GetRelativePath(Root, m.To)}")
            .Concat(Skips.Select(s => $"Skip    {s}"))) +
        "\nNo overwrite. Unchanged moves can be reversed after another review.";
}

public sealed class DemoWorkspace
{
    private readonly TimeProvider clock;
    private readonly IJournal journal;
    private readonly string owner;
    private Review? pending;
    private volatile bool revoked;
    public string Root { get; }
    public DateTimeOffset Expires { get; }
    public bool Active => !revoked && clock.GetUtcNow() < Expires;
    private static readonly string[] Courses = ["Math", "Physics", "English"];
    private static readonly string[] Samples = ["Math-01.pdf", "Math-02.pdf", "Physics-01.pdf", "English-01.pdf",
        "Math-Physics.pdf", "Notes.pdf", "English-02.pdf"];

    private DemoWorkspace(string root, string owner, IJournal journal, TimeProvider clock)
    {
        (Root, this.owner, this.journal, this.clock) = (root, owner, journal, clock);
        Expires = clock.GetUtcNow().AddMinutes(15);
    }

    public static void CheckLocal(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFullPath(path) != path ||
            path.StartsWith(@"\\", StringComparison.Ordinal) ||
            (OperatingSystem.IsWindows() && new DriveInfo(Path.GetPathRoot(path)!).DriveType != DriveType.Fixed))
            throw new InvalidDataException("Local canonical path required.");
        for (string? item = path; item != null; item = Path.GetDirectoryName(item))
            if ((File.GetAttributes(item) & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                throw new InvalidDataException("Linked or offline path.");
    }

    // The UI can grant only two fixed disposable slots, never Downloads or a caller's arbitrary path.
    public static DemoWorkspace Grant(DataPaths paths, int slot, string owner, IJournal journal, TimeProvider clock)
    {
        if (slot is not (1 or 2) || string.IsNullOrWhiteSpace(owner)) throw new InvalidDataException();
        CheckLocal(paths.Root);
        Directory.CreateDirectory(paths.Demos);
        CheckLocal(paths.Demos);
        string root = Path.Combine(paths.Demos, $"Sample-{slot}");
        string marker = Path.Combine(root, ".darling-demo");
        if (!Directory.Exists(root))
        {
            Directory.CreateDirectory(root);
            CheckLocal(root);
            foreach (string course in Courses)
                Directory.CreateDirectory(Path.Combine(root, course));
            foreach (string file in Samples)
                WriteSample(Path.Combine(root, file));
            WriteSample(Path.Combine(root, "English", "English-02.pdf"));
            using var created = File.Open(marker, FileMode.CreateNew);
        }
        CheckLocal(root);
        CheckLocal(marker);
        foreach (string course in Courses) CheckLocal(Path.Combine(root, course));
        return new(root, owner, journal, clock);
    }

    private static void WriteSample(string path)
    {
        CheckLocal(Path.GetDirectoryName(path)!);
        string[] objects = ["<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] /Resources << >> >>"];
        var pdf = new StringBuilder("%PDF-1.4\n% " + Path.GetFileName(path) + "\n");
        var offsets = new List<int>();
        foreach (string obj in objects)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{offsets.Count} 0 obj\n{obj}\nendobj\n");
        }
        int start = pdf.Length;
        pdf.Append("xref\n0 4\n0000000000 65535 f \n");
        foreach (int offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size 4 /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n");
        using var file = File.Open(path, FileMode.CreateNew);
        file.Write(Encoding.ASCII.GetBytes(pdf.ToString()));
    }

    private static string? Destination(string root, string name)
    {
        if (!Samples.Contains(name)) return null;
        var hits = Courses.Where(c => name.Split('-', '.').Contains(c)).ToArray();
        return hits.Length == 1 ? Path.Combine(root, hits[0], name) : null;
    }

    public static bool IsPair(string root, MoveStep step)
    {
        string from = step.UndoId == null ? step.From : step.To;
        string to = step.UndoId == null ? step.To : step.From;
        var name = Path.GetFileName(from);
        return from == Path.Combine(root, name) && Destination(root, name) is { } dest && dest == to;
    }

    private static Fingerprint Stamp(string path)
    {
        CheckLocal(path);
        var info = new FileInfo(path);
        if (info.Length > 1024 * 1024) throw new InvalidDataException();
        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new(info.Length, info.LastWriteTimeUtc.Ticks, info.CreationTimeUtc.Ticks,
            Convert.ToHexString(SHA256.HashData(stream)));
    }

    private static bool Occupied(string path) => File.Exists(path) || Directory.Exists(path) ||
        new FileInfo(path).LinkTarget != null;

    private bool Valid(MoveStep move)
    {
        if (!Active || !IsPair(Root, move)) return false;
        CheckLocal(Path.GetDirectoryName(move.To)!);
        CheckLocal(Path.Combine(Root, ".darling-demo"));
        return !Occupied(move.To) && Stamp(move.From) == move.Stamp;
    }

    public Review Preview(bool undo)
    {
        Deny();
        if (!Active) throw new InvalidDataException();
        CheckLocal(Root);
        var skips = new List<string>();
        var moves = new List<MoveStep>();
        var entries = journal.Entries().Where(e => e.Root == Root).ToList();
        if (undo)
        {
            foreach (var e in entries.Where(e => e.Status == "verified"))
            {
                var inverse = new MoveStep(e.Move.To, e.Move.From, e.Move.Stamp, e.Id);
                if (File.Exists(inverse.From) && Valid(inverse)) moves.Add(inverse);
                else skips.Add($"{Path.GetFileName(inverse.From)} · changed, missing or occupied");
            }
        }
        else
        {
            foreach (string file in Samples)
            {
                string from = Path.Combine(Root, file);
                if (!File.Exists(from)) continue;
                if (entries.Any(e => e.Move.From == from && e.Status != "undone"))
                { skips.Add($"{file} · unresolved history"); continue; }
                string? to = Destination(Root, file);
                if (to == null) { skips.Add($"{file} · no unique course"); continue; }
                CheckLocal(Path.GetDirectoryName(to)!);
                if (Occupied(to)) { skips.Add($"{file} · destination occupied"); continue; }
                moves.Add(new(from, to, Stamp(from)));
            }
        }
        var expiry = clock.GetUtcNow().AddMinutes(2);
        var review = new Review(Plan.Create(Source.Typed, moves.ToArray()), Root, owner,
            expiry < Expires ? expiry : Expires, [.. skips], undo);
        if (moves.Count > 0) Interlocked.Exchange(ref pending, review);
        return review;
    }

    public void Deny() => Interlocked.Exchange(ref pending, null);
    public void Revoke() { revoked = true; Deny(); }

    // Only a local Review control holds the exact immutable instance. Never deserialize consent.
    public async Task<Report> Approve(Review review, string user, WorkQueue.Ticket ticket,
        Func<Access> access, Action<int>? progress = null)
    {
        if (!ReferenceEquals(Interlocked.CompareExchange(ref pending, null, review), review) || user != owner ||
            !Active || review.Expires <= clock.GetUtcNow() || review.Root != Root)
            return new(Outcome.Cancelled, "Missing or expired review.");
        Registry.Require(review.Plan, access());
        var steps = review.Plan.Steps.Cast<MoveStep>().ToArray();
        int done = 0;
        bool inFlight = false;
        try
        {
            if (!steps.All(Valid)) return new(Outcome.Failed, "Preview changed. Nothing moved.");
            foreach (var step in steps)
            {
                ticket.Check();
                if (!Valid(step) || clock.GetUtcNow() >= review.Expires) throw new InvalidDataException();
                var entry = step.UndoId == null
                    ? new JournalEntry(Guid.NewGuid().ToString("N"), Root, step, "intent")
                    : journal.Entries().Single(e => e.Id == step.UndoId && e.Status == "verified") with { Status = "undoing" };
                Registry.Require(review.Plan, access());
                ticket.Dispatch(() => { journal.Record(entry); return true; });
                inFlight = true;
                if (!Valid(step) || clock.GetUtcNow() >= review.Expires) throw new InvalidDataException();
                Registry.Require(review.Plan, access());
                ticket.Dispatch(() => { File.Move(step.From, step.To, false); return true; });
                if (Occupied(step.From) || Stamp(step.To) != step.Stamp) throw new IOException();
                journal.Record(entry with { Status = review.Undo ? "undone" : "verified" });
                done++;
                inFlight = false;
                progress?.Invoke(done);
                if (done < steps.Length) await Task.Delay(450, ticket.Token).ConfigureAwait(false);
            }
            return new(Outcome.Verified, $"{done} verified · {review.Skips.Length} skipped.");
        }
        catch (Exception ex)
        {
            var state = inFlight ? Outcome.Uncertain : done > 0 ? Outcome.Partial :
                ex is OperationCanceledException ? Outcome.Cancelled : Outcome.Failed;
            return new(state, $"{done} verified · {steps.Length - done} unverified · {review.Skips.Length} skipped. Inspect the demo before continuing.");
        }
    }
}
