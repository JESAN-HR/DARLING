namespace Darling.Core;

public interface IState : IJournal
{
    Study Study { get; }
    Settings Preferences { get; }
    void ShortReplies();
    void AddReminder(DateTimeOffset due, string body);
}

public sealed class Assistant(IState state, TimeProvider clock, string user,
    Func<bool> emergency, Func<Step, WorkQueue.Ticket, Task<Report>> launch)
{
    public WorkQueue Queue { get; } = new();
    public volatile bool Private;
    public volatile DemoWorkspace? Demo;
    public volatile string? StudyFolder;
    public DateTimeOffset FolderExpiry { get; private set; }
    public event Action<Review>? Prepared;
    public event Action<int>? Progress;

    public void GrantStudyFolder(string path)
    {
        DemoWorkspace.CheckLocal(path);
        if (!Directory.Exists(path)) throw new InvalidDataException();
        FolderExpiry = clock.GetUtcNow().AddMinutes(15);
        StudyFolder = path;
    }

    public void Revoke()
    {
        Demo?.Revoke();
        Demo = null;
        StudyFolder = null;
        Cancel();
    }

    public bool Cancel(bool stop = false)
    {
        bool running = Queue.Cancel(stop);
        Demo?.Deny();
        return running;
    }

    private Access Scope() => new(emergency(), Private,
        clock.GetUtcNow() < FolderExpiry ? StudyFolder : null, state.Study,
        Demo?.Active == true ? Demo?.Root : null);

    private Plan? PlanFor(Command command)
    {
        if (command.Intent == Intent.Study)
        {
            var scope = Scope();
            List<Step> actions = [];
            if (scope.Routine!.Calculator) actions.Add(new AppStep("calculator"));
            if (scope.Routine.Notepad) actions.Add(new AppStep("notepad"));
            if (scope.StudyFolder != null) actions.Add(new FolderStep(scope.StudyFolder));
            return actions.Count == 0 ? null : Plan.Create(Source.Routine, actions.ToArray());
        }
        Step? step = command.Intent switch
        {
            Intent.Time => new ClockStep(),
            Intent.Calculator => new AppStep("calculator"),
            Intent.Notepad => new AppStep("notepad"),
            Intent.Short => new ShortStep(),
            Intent.Reminder when command.Text.Length > 0 => new ReminderStep(command.Minutes, command.Text),
            _ => null
        };
        return step == null ? null : Plan.Create(Source.Typed, step);
    }

    public Task<Report> Submit(string input, Source origin = Source.Typed)
    {
        var command = Router.Parse(input, origin);
        if (command.Intent == Intent.Stop)
        {
            bool running = Cancel(true);
            return Task.FromResult(new Report(Outcome.Paused, running ? "Stopped. A step may be in flight." : "Stopped. Rearm to resume."));
        }
        if (Queue.Stopped) return Task.FromResult(new Report(Outcome.Paused, "Stopped. Rearm first."));
        string Say(string en, string bn, string mixed) => command.Say(state.Preferences, en, bn, mixed);
        if (command.Intent is Intent.Organize or Intent.Undo)
        {
            var demo = Demo;
            if (demo?.Active != true || Private || !emergency())
                return Task.FromResult(new Report(Outcome.Skipped, Say("Grant a demo in Access. Check private mode and Stop.",
                    "Access থেকে ডেমো চালু করুন।", "Access theke demo chalu korun.")));
            return Queue.Submit(Guid.NewGuid(), "demo.move", t =>
            {
                t.Check();
                var review = demo.Preview(command.Intent == Intent.Undo);
                t.Check();
                if (!review.Plan.Steps.IsEmpty)
                {
                    Registry.Require(review.Plan, Scope());
                    Prepared?.Invoke(review);
                }
                return Task.FromResult(new Report(review.Plan.Steps.IsEmpty ? Outcome.Skipped : Outcome.AwaitingApproval,
                    review.Plan.Steps.IsEmpty ? review.Summary : "Review the exact moves in Tasks."));
            });
        }
        var plan = PlanFor(command);
        if (plan == null)
        {
            string message = command.Intent switch
            {
                Intent.Reminder => Say("What should I remind you about? Add text after the colon.",
                    "কী মনে করিয়ে দেব? কোলনের পরে লিখুন।", "Ki mone koriye debo? Colon er por likhun."),
                Intent.Study => Say("Choose study apps or a folder in Routines.", "Routines থেকে অ্যাপ বেছে নিন।", "Routines e app select korun."),
                _ => Say("Which command did you mean? See Today for examples.", "কোন কাজটি করব? Today দেখুন।", "Kon kajti korbo? Today dekhun.")
            };
            return Task.FromResult(new Report(Outcome.Skipped, message));
        }
        return Queue.Submit(plan.Id, plan.Steps[0].ToolId, async t =>
        {
            var done = new List<string>();
            foreach (var step in plan.Steps)
            {
                try
                {
                    t.Check();
                    Registry.Require(plan, Scope());
                    switch (step)
                    {
                        case ClockStep:
                            var time = clock.GetLocalNow().ToString("t");
                            return new(Outcome.Verified, state.Preferences.ShortReplies ? time : Say($"It's {time}.", $"এখন {time}।", $"Ekhon {time}."));
                        case ShortStep:
                            t.Dispatch(() => { state.ShortReplies(); return true; });
                            return new(Outcome.Verified, Say("Short replies saved.", "ছোট উত্তর দেব।", "Short kore bolbo."));
                        case ReminderStep r:
                            var due = clock.GetUtcNow().AddMinutes(r.Minutes);
                            t.Dispatch(() => { state.AddReminder(due, r.Body); return true; });
                            return new(Outcome.Verified, Say("Reminder set", "মনে করিয়ে দেব", "Mone koriye debo") + $" · {due.ToLocalTime():g}");
                        default:
                            var result = await launch(step, t).ConfigureAwait(false);
                            if (result.State != Outcome.Verified) return new(result.State, string.Join(" ", done.Append(result.Message)));
                            done.Add(result.Message);
                            break;
                    }
                }
                catch (Exception) when (done.Count > 0)
                { return new(Outcome.Partial, string.Join(" ", done) + " Remaining steps unverified."); }
            }
            return new(Outcome.Verified, string.Join(" ", done));
        });
    }

    public Task<Report> Approve(Review review)
    {
        var demo = Demo;
        if (demo == null) return Task.FromResult(new Report(Outcome.Cancelled, "Access revoked."));
        return Queue.Submit(review.Plan.Id, "demo.move", ticket =>
            demo.Approve(review, user, ticket, Scope, n => Progress?.Invoke(n)));
    }
}
