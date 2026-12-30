namespace LocalSwim.Core;

/// <summary>What one request needs, once the model is loaded.</summary>
public sealed record Tools(IDesktop Desktop, IPicker Picker, IFinder Finder, IPlaces Places);

/// <summary>
/// The controller's side of the conversation with the app window. It handles one request and ends. Every way of losing
/// contact counts as a stop or a No: the window closing, the watchdog closing, or a message that makes no sense.
/// </summary>
/// <param name="load">Starts the model and connects to the desktop.</param>
public sealed class Controller(Link window, IWatchdog watchdog, Func<CancellationToken, Task<Tools>> load) : IApprover
{
    private readonly CancellationTokenSource _windowStop = new();
    private readonly Lock _gate = new();
    private TaskCompletionSource<bool>? _waiting;
    private int _question;
    private CancellationToken _stop;

    public async Task<Outcome> RunAsync()
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(_windowStop.Token, watchdog.Stop);
        _stop = linked.Token;
        if (await window.ReceiveAsync(_stop) is not Start start) return Outcome.Failed;
        _ = Task.Run(ListenAsync);

        RunResult result;
        try { result = await RunAsync(start.Request); }
        catch (OperationCanceledException) { result = new(Outcome.Stopped, "Stopped by you. Nothing was changed.", []); }
        catch (PickerException e) { result = new(Outcome.Failed, e.Message + " Nothing was changed.", []); }
        catch (Exception e) { result = new(Outcome.Failed, $"LocalSwim hit a problem: {e.Message}", []); }
        if (result.Outcome == Outcome.Stopped && watchdog.Lost)
            result = result with { Outcome = Outcome.Failed, Message = result.Message.Replace("Stopped by you", "Stopped, because the part that watches for Stop closed") };
        window.Send(new Finished(result.Outcome, result.Message));
        return result.Outcome;
    }

    private async Task<RunResult> RunAsync(string request)
    {
        if (!watchdog.IsWatching()) return new(Outcome.Failed, "The part that watches for Stop is not running, so nothing was done.", []);
        window.Send(new Working(Phase.Loading, "Loading the model"));
        var tools = await load(_stop);
        window.Send(new Working(Phase.Reading, "Reading your request"));
        var read = await new RequestReader(tools.Finder, tools.Places).ReadAsync(request, _stop);
        if (read.Problem is not null) return new(Outcome.NeedsUser, read.Problem, []);
        if (read.NeedsConfirming && !Ask(question => new ConfirmValues(question, read.Values)))
            return new(Outcome.NeedsUser, "You said that is not what you meant, so nothing was done.", []);
        return await new StepLoop(new WatchedDesktop(tools.Desktop, watchdog, window), new ToldPicker(tools.Picker, window), this, _ => { })
            .RunAsync(new Request(read.Request, read.Values), _stop);
    }

    public bool Approve(string action, string target, string consequence) =>
        Ask(question => new ApproveAction(question, action, target, consequence));

    /// <summary>Waits for the answer to this question. An answer to an earlier one is ignored, so a late click can't approve something new.</summary>
    private bool Ask(Func<int, Message> message)
    {
        using var asking = watchdog.WhileAsking();
        TaskCompletionSource<bool> waiting;
        int question;
        lock (_gate)
        {
            waiting = _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
            question = ++_question;
        }
        if (!window.Send(message(question))) return false;
        try { return waiting.Task.WaitAsync(_stop).GetAwaiter().GetResult(); }
        finally { lock (_gate) _waiting = null; }
    }

    private async Task ListenAsync()
    {
        while (await window.ReceiveAsync() is { } message)
        {
            if (message is StopNow) break;
            if (message is Answer answer)
                lock (_gate) if (answer.Question == _question) _waiting?.TrySetResult(answer.Yes);
        }
        await _windowStop.CancelAsync();
    }

    /// <summary>Tells the window what is happening, and refuses to act when nobody is watching for Stop.</summary>
    private sealed class WatchedDesktop(IDesktop inner, IWatchdog watchdog, Link window) : IDesktop
    {
        public Platform Platform => inner.Platform;
        public Screen Observe(CancellationToken stop) => inner.Observe(stop);
        public bool StillThere(UiItem target) => inner.StillThere(target);
        public bool FileExists(string path) => inner.FileExists(path);
        public string? ReadFile(string path) => inner.ReadFile(path);

        public ActionResult Act(Option option, string text, CancellationToken stop)
        {
            var action = text.Length > 0 ? $"{option.Label}: \"{text}\"" : option.Label;
            var watching = watchdog.IsWatching();
            stop.ThrowIfCancellationRequested();
            if (!watching)
                return ActionResult.NothingChanged("the part that watches for Stop is not answering");
            window.Send(new Working(Phase.Acting, action));
            var result = inner.Act(option, text, stop);
            window.Send(new StepDone(action, result.Ok));
            return result;
        }
    }

    private sealed class ToldPicker(IPicker inner, Link window) : IPicker
    {
        public Task<int> PickAsync(string request, Screen screen, IReadOnlyList<Option> options, IReadOnlyList<string> history, IReadOnlyList<string> unused, CancellationToken stop)
        {
            window.Send(new Working(Phase.Thinking, "Choosing the next step"));
            return inner.PickAsync(request, screen, options, history, unused, stop);
        }

        public Task<string?> PickValueAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
            inner.PickValueAsync(request, option, history, stop);

        public Task<bool> IsAskedForAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
            inner.IsAskedForAsync(request, option, history, stop);
    }
}
