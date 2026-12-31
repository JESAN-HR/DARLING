namespace Darling.Core;

public enum Outcome { Pending, Running, AwaitingApproval, Paused, Cancelled, Partial, Failed, Uncertain, Verified, Skipped }
public record Report(Outcome State, string Message);
public record Notice(Guid TaskId, string ToolId, Outcome State, int Remaining);

public sealed class WorkQueue
{
    private sealed record Item(Guid Id, string Tool, Func<Ticket, Task<Report>> Run, TaskCompletionSource<Report> Result);
    private readonly object sync = new();
    private readonly Queue<Item> waiting = new();
    private CancellationTokenSource? current;
    private bool draining, stopped;
    private int epoch;
    public bool Stopped { get { lock (sync) return stopped; } }
    public bool Busy { get { lock (sync) return current!=null || waiting.Count!=0; } }
    public event Action<Notice>? Changed;

    public sealed class Ticket
    {
        private readonly WorkQueue owner;
        private readonly int epoch;
        public CancellationToken Token { get; }
        internal Ticket(WorkQueue owner, CancellationToken token, int epoch)
            => (this.owner, Token, this.epoch) = (owner, token, epoch);

        public void Check()
        {
            lock (owner.sync)
                if (owner.stopped || epoch != owner.epoch || Token.IsCancellationRequested)
                    throw new OperationCanceledException();
        }

        // Once admitted the single operation may be in flight. Never hold the Stop lock during I/O.
        public T Dispatch<T>(Func<T> action)
        {
            Check();
            Token.ThrowIfCancellationRequested();
            return action();
        }
    }

    public Task<Report> Submit(Guid id, string tool, Func<Ticket, Task<Report>> run)
    {
        var item = new Item(id, tool, run, new(TaskCreationOptions.RunContinuationsAsynchronously));
        lock (sync)
        {
            if (stopped || waiting.Count >= 8)
                return Task.FromResult(new Report(Outcome.Cancelled, stopped ? "Stopped. Rearm first." : "Queue full."));
            waiting.Enqueue(item);
            Changed?.Invoke(new(id, tool, Outcome.Pending, waiting.Count));
            if (!draining) { draining = true; _ = Task.Run(Drain); }
        }
        return item.Result.Task;
    }

    private async Task Drain()
    {
        while (true)
        {
            Item item;
            Ticket ticket;
            lock (sync)
            {
                if (waiting.Count == 0) { draining = false; return; }
                item = waiting.Dequeue();
                current = new();
                ticket = new(this, current.Token, epoch);
                Changed?.Invoke(new(item.Id, item.Tool, Outcome.Running, waiting.Count));
            }
            Report report;
            try
            {
                ticket.Check();
                report = await item.Run(ticket).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { report = new(Outcome.Cancelled, "Cancelled. Completed effects remain."); }
            catch (InvalidDataException) { report = new(Outcome.Failed, "Check scope, private mode and Stop shortcut."); }
            catch (Exception) { report = new(Outcome.Uncertain, "Could not verify. Inspect the result before retrying."); }
            lock (sync)
            {
                current?.Dispose();
                current = null;
                Changed?.Invoke(new(item.Id, item.Tool, report.State, waiting.Count));
                item.Result.TrySetResult(report);
            }
        }
    }

    public bool Cancel(bool stop = false)
    {
        lock (sync)
        {
            stopped |= stop;
            epoch++;
            if (current is not null) _ = current.CancelAsync();
            while (waiting.TryDequeue(out var item))
            {
                item.Result.TrySetResult(new(Outcome.Cancelled, "Cancelled before dispatch."));
                Changed?.Invoke(new(item.Id, item.Tool, Outcome.Cancelled, waiting.Count));
            }
            return current is not null;
        }
    }
    public void Rearm() { lock (sync) stopped = false; }
}
