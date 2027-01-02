using System.Collections.Immutable;

namespace Darling.Core;

public enum Effect { Read, Preference, Schedule, Launch, Move, Audio, Capture, Chat, Control }
public record Tool(string Id, Type Schema, Effect Effect, string Permission, int Seconds,
    string Verification, string Recovery = "None");
public abstract record Step(string ToolId, string Target);
public sealed record ClockStep() : Step("clock.read", "local");
public sealed record OcrStep(Guid Session) : Step("window.ocr",Session.ToString());
public sealed record VisionStep(Guid Session,string Question,bool Pointer) : Step("window.vision",Session.ToString());
public sealed record InspectStep(string Id) : Step("control.read",Id);
public sealed record CompareStep() : Step("lists.compare","pasted-snapshots");
public sealed record SearchStep(string Folder,string Term) : Step("documents.find",Folder);
public sealed record SpeakStep(string Reply) : Step("speech.read","local-speaker");
public sealed record ListenStep(Guid Grant) : Step("mic.once","default-input");
public sealed record WakeStep(Guid Grant) : Step("mic.wake","default-input");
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
    Guid? Microphone = null, Guid? HandsFree = null, Guid? VoiceApps = null,
    Guid? Live = null, bool Keys = false, Plan? ApprovedInsert = null,string? Domain=null,Guid? Tab=null,Guid? ChromeSession=null,
    bool PointerOcr=false,bool Vision=false);

public static class Registry
{
    public static readonly ImmutableDictionary<string, Tool> Tools = new Tool[]
    {
        new("clock.read", typeof(ClockStep), Effect.Read, "Local clock", 1, "Read local time"),
        new("control.read",typeof(InspectStep),Effect.Read,"One Calculator button",5,"Verify window, process and focus"),
        new("window.live",typeof(ViewStep),Effect.Capture,"Foreground window grant",300,"Window and visible control","Disconnect"),
        new("window.ocr",typeof(OcrStep),Effect.Capture,"One pointer area in the shared window",10,"Recheck scope and filter recognized text","Disconnect"),
        new("window.vision",typeof(VisionStep),Effect.Capture,"One image from the shared app",35,"Check focus, sensitive fields and response","Disconnect"),
        new("tab.request",typeof(TabStep),Effect.Control,"One shared Chrome document",3,"Review link and draft in extension","Disconnect"),
        new("window.navigate",typeof(NavigateStep),Effect.Control,"Shared window navigation",10,"Verify control identity and focus","Disconnect"),
        new("window.click",typeof(ClickStep),Effect.Control,"Calculator keys grant",3,"Check display change","Stop"),
        new("window.write",typeof(InsertStep),Effect.Control,"One exact approved insertion",10,"Read back new draft","Undo in editor"),
        new("lists.compare",typeof(CompareStep),Effect.Read,"Pasted snapshots",5,"Completeness and stable IDs"),
        new("documents.find",typeof(SearchStep),Effect.Read,"Selected folder",10,"File and line citations"),
        new("speech.read", typeof(SpeakStep), Effect.Audio, "Explicit read aloud", 30, "SAPI completion", "Mute"),
        new("mic.once",typeof(ListenStep),Effect.Capture,"One Talk request",12,"Review editable transcript","Cancel"),
        new("mic.wake",typeof(WakeStep),Effect.Capture,"Hey Darling local keyword",1800,"Visible microphone status","Mute"),
        new("chat.reply",typeof(ChatStep),Effect.Chat,"Text response only",120,"Local model output","Clear chat"),
        new("style.short", typeof(ShortStep), Effect.Preference, "Explicit preference", 3, "Read back SQLite", "Memory"),
        new("reminder.add", typeof(ReminderStep), Effect.Schedule, "Explicit reminder", 3, "Read back ID", "Cancel in Today"),
        new("app.open", typeof(AppStep), Effect.Launch, "Registered app", 8, "Observe app window"),
        new("app.list",typeof(AppListStep),Effect.Read,"Owner requested Start names",10,"Local app names"),
        new("app.registered",typeof(RegisteredAppStep),Effect.Launch,"Exact registered Windows app",10,"Check Windows activation"),
        new("browser.home",typeof(WebsiteStep),Effect.Launch,"Approved HTTPS host",10,"Browser handoff"),
        new("folder.open", typeof(FolderStep), Effect.Launch, "Session folder", 8, "Observe Explorer location"),
        new("demo.move", typeof(MoveStep), Effect.Move, "Reviewed demo", 30, "Source absent and destination fingerprint", "Fresh undo review")
    }.ToImmutableDictionary(t => t.Id);

    public static Tool Require(Plan plan, Access access)
    {
        if (plan.Id == Guid.Empty || plan.Version != 1 || plan.Steps.IsDefaultOrEmpty ||
            plan.Steps.Length > 8 || plan.Origin is not (Source.Typed or Source.Routine or Source.Voice))
            throw new InvalidDataException("Invalid task or source.");
        if (plan.Origin == Source.Voice && (!access.Emergency || access.Private ||
            access.HandsFree is not Guid grant || grant==Guid.Empty || plan.Steps.Length!=1 ||
            (plan.Steps[0] is not (ChatStep or SpeakStep or ClockStep or ViewStep or OcrStep or VisionStep or TabStep or ClickStep or NavigateStep {Scroll:true}) &&
             !(plan.Steps[0] is WebsiteStep) &&
             !(plan.Steps[0] is AppStep or RegisteredAppStep && access.VoiceApps==grant))))
            throw new InvalidDataException("Voice session cannot authorize this tool.");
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
                AppListStep a => plan.Origin==Source.Typed && !access.Private && access.Emergency && a.Target=="local",
                RegisteredAppStep a => !routine && !access.Private && a.Name==a.Target && Destination.AppAllowed(a.Name),
                WebsiteStep h => !routine && !access.Private && h.Target==h.Host && h.Host==access.Domain && Destination.HostAllowed(h.Host) &&
                    (!h.Chrome || plan.Origin==Source.Voice && access.ChromeSession==access.HandsFree && access.VoiceApps==access.HandsFree),
                ViewStep v => !routine && !access.Private && v.Session!=Guid.Empty &&
                    access.Live==v.Session && v.Target==v.Session.ToString(),
                OcrStep o => !routine && !access.Private && access.PointerOcr && o.Session!=Guid.Empty &&
                    access.Live==o.Session && o.Target==o.Session.ToString(),
                VisionStep v => !routine && !access.Private && access.Vision && v.Session!=Guid.Empty &&
                    access.Live==v.Session && v.Target==v.Session.ToString() && DesktopRequest.ValidQuestion(v.Question),
                TabStep b => !routine && !access.Private && b.Session!=Guid.Empty && b.Session==access.Tab &&
                    b.Target==b.Session.ToString() && b.Valid,
                NavigateStep n => !routine && !access.Private && access.Keys && n.Session!=Guid.Empty &&
                    access.Live==n.Session && n.Target==n.Session.ToString() &&
                    (n.Scroll ? n.Label is "up" or "down" :
                    plan.Origin==Source.Typed && ReferenceEquals(access.ApprovedInsert,plan) && DesktopRequest.SafeLabel(n.Label)),
                ClickStep k => !routine && !access.Private && access.Keys && k.Session!=Guid.Empty &&
                    access.Live==k.Session && k.Target==k.Session.ToString() && DesktopRequest.IsKey(k.Button),
                InsertStep w => plan.Origin==Source.Typed && !access.Private && w.Session!=Guid.Empty &&
                    access.Live==w.Session && w.Target==w.Session.ToString() &&
                    ReferenceEquals(access.ApprovedInsert,plan) && DesktopRequest.ValidText(w.Text),
                InspectStep i => !routine && !access.Private && access.Emergency && !string.IsNullOrWhiteSpace(i.Id) &&
                    i.Id==i.Target && access.Window==i.Id,
                CompareStep => !routine,
                SearchStep q => !routine && !access.Private && access.Emergency && access.Search==q.Folder &&
                    q.Folder==q.Target && !string.IsNullOrWhiteSpace(q.Term) && q.Term.Length<=80,
                SpeakStep s => !routine && s.Reply is { Length: > 0 and <= 2048 },
                ListenStep l => !routine && !access.Private && l.Grant!=Guid.Empty && access.Microphone==l.Grant,
                WakeStep w => !routine && !access.Private && w.Grant!=Guid.Empty && access.HandsFree==w.Grant,
                ChatStep => !routine,
                ShortStep => !routine && !access.Private,
                ReminderStep r => !routine && !access.Private && r.Minutes is > 0 and <= 10080 &&
                    !string.IsNullOrWhiteSpace(r.Body) && r.Body.Length <= 240 && !r.Body.Any(char.IsControl),
                AppStep a => a.Target == a.AppId && (routine ? a.AppId switch
                {
                    "calculator" => access.Routine?.Calculator == true,
                    "notepad" => access.Routine?.Notepad == true,
                    _ => false
                } : a.AppId is "calculator" or "notepad"),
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
