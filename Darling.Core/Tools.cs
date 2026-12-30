using System.Collections.Immutable;

namespace Darling.Core;

public enum Effect { Read, Preference, Schedule, Launch, Move, Audio, Capture, Chat }
public record Tool(string Id, Type Schema, Effect Effect, string Permission, int Seconds,
    string Verification, string Recovery = "None");
public abstract record Step(string ToolId, string Target);
public sealed record ClockStep() : Step("clock.read", "local");
public sealed record InspectStep(string Id) : Step("control.read",Id);
public sealed record CompareStep() : Step("lists.compare","pasted-snapshots");
public sealed record SearchStep(string Folder,string Term) : Step("documents.find",Folder);
public sealed record SpeakStep(string Reply) : Step("speech.read","local-speaker");
public sealed record ListenStep(Guid Grant) : Step("mic.once","default-input");
public sealed record ChatStep() : Step("chat.reply","local-chat");
public sealed record ShortStep() : Step("style.short", "settings");
public sealed record ReminderStep(int Minutes, string Body) : Step("reminder.add", "reminders");
public sealed record AppStep(string AppId) : Step("app.open", AppId);
public sealed record FolderStep(string Path) : Step("folder.open", Path);
public sealed record Fingerprint(long Length, long Modified, long Created, string Hash);
public sealed record MoveStep(string From, string To, Fingerprint Stamp, string? UndoId = null)
    : Step("demo.move", From);
public record Plan(Guid Id, Source Origin, int Version, ImmutableArray<Step> Steps)
{
    public static Plan Create(Source source, params Step[] steps) => new(Guid.NewGuid(), source, 1, [.. steps]);
}
public record Study(bool Calculator, bool Notepad);
public record Access(bool Emergency, bool Private, string? StudyFolder = null,
    Study? Routine = null, string? Demo = null,string? Search = null,string? Window = null,
    Guid? Microphone = null);

public static class Registry
{
    public static readonly ImmutableDictionary<string, Tool> Tools = new Tool[]
    {
        new("clock.read", typeof(ClockStep), Effect.Read, "Local clock", 1, "Read local time"),
        new("control.read",typeof(InspectStep),Effect.Read,"One Calculator button",5,"Verify window, process and focus"),
        new("lists.compare",typeof(CompareStep),Effect.Read,"Pasted snapshots",5,"Completeness and stable IDs"),
        new("documents.find",typeof(SearchStep),Effect.Read,"Selected folder",10,"File and line citations"),
        new("speech.read", typeof(SpeakStep), Effect.Audio, "Explicit read aloud", 30, "SAPI completion", "Mute"),
        new("mic.once",typeof(ListenStep),Effect.Capture,"One Talk request",12,"Review editable transcript","Cancel"),
        new("chat.reply",typeof(ChatStep),Effect.Chat,"Text response only",120,"Local model output","Clear chat"),
        new("style.short", typeof(ShortStep), Effect.Preference, "Explicit preference", 3, "Read back SQLite", "Memory"),
        new("reminder.add", typeof(ReminderStep), Effect.Schedule, "Explicit reminder", 3, "Read back ID", "Cancel in Today"),
        new("app.open", typeof(AppStep), Effect.Launch, "Registered app", 8, "Observe app window"),
        new("folder.open", typeof(FolderStep), Effect.Launch, "Session folder", 8, "Observe Explorer location"),
        new("demo.move", typeof(MoveStep), Effect.Move, "Reviewed demo", 30, "Source absent and destination fingerprint", "Fresh undo review")
    }.ToImmutableDictionary(t => t.Id);

    public static Tool Require(Plan plan, Access access)
    {
        if (plan.Id == Guid.Empty || plan.Version != 1 || plan.Steps.IsDefaultOrEmpty ||
            plan.Steps.Length > 8 || plan.Origin is not (Source.Typed or Source.Routine))
            throw new InvalidDataException("Invalid task or source.");
        bool routine = plan.Origin == Source.Routine;
        if (routine && (plan.Steps.Length > 3 || plan.Steps.Distinct().Count() != plan.Steps.Length))
            throw new InvalidDataException("Invalid routine.");
        foreach (var step in plan.Steps)
        {
            if (step is null || !Tools.TryGetValue(step.ToolId, out var tool) || step.GetType() != tool.Schema ||
                (tool.Effect != Effect.Read && !access.Emergency) ||
                (plan.Steps.Length > 1 && !routine && step is not MoveStep))
                throw new InvalidDataException("Operation unavailable.");
            bool valid = step switch
            {
                ClockStep => !routine,
                InspectStep i => !routine && !access.Private && access.Emergency && !string.IsNullOrWhiteSpace(i.Id) &&
                    i.Id==i.Target && access.Window==i.Id,
                CompareStep => !routine,
                SearchStep q => !routine && !access.Private && access.Emergency && access.Search==q.Folder &&
                    q.Folder==q.Target && !string.IsNullOrWhiteSpace(q.Term) && q.Term.Length<=80,
                SpeakStep s => !routine && s.Reply is { Length: > 0 and <= 2048 },
                ListenStep l => !routine && !access.Private && l.Grant!=Guid.Empty && access.Microphone==l.Grant,
                ChatStep => !routine,
                ShortStep => !routine && !access.Private,
                ReminderStep r => !routine && !access.Private && r.Minutes is > 0 and <= 10080 &&
                    !string.IsNullOrWhiteSpace(r.Body) && r.Body.Length <= 240 && !r.Body.Any(char.IsControl),
                AppStep a => a.Target == a.AppId && (routine ? a.AppId switch
                {
                    "calculator" => access.Routine?.Calculator == true,
                    "notepad" => access.Routine?.Notepad == true,
                    _ => false
                } : a.AppId == "calculator"),
                FolderStep f => routine && f.Path == f.Target && access.StudyFolder == f.Path &&
                    Path.IsPathFullyQualified(f.Path) && Path.GetFullPath(f.Path) == f.Path,
                MoveStep m => !routine && !access.Private && access.Demo is not null &&
                    m.Target == m.From && DemoWorkspace.IsPair(access.Demo, m) &&
                    (m.UndoId == null) == (((MoveStep)plan.Steps[0]).UndoId == null),
                _ => false
            };
            if (!valid) throw new InvalidDataException("Outside the approved scope.");
        }
        return Tools[plan.Steps[0].ToolId];
    }
}
