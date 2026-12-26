namespace LocalSwim.Core;

/// <summary>
/// The app window's side. It keeps its own list of what was done, so it can still say so if the controller freezes or
/// crashes, and it ends a controller that does not stop in time.
/// </summary>
/// <param name="end">Ends the controller, whatever state it is in.</param>
/// <param name="patience">How long the controller gets to stop by itself.</param>
/// <param name="stoppedByWatchdog">Asked once the controller has gone: did the watchdog end it because the person stopped it?</param>
public sealed class ControllerClient(Link controller, Action end, TimeSpan patience, Func<bool>? stoppedByWatchdog = null)
{
    private readonly List<string> _done = [];
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<Message?> _given = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? _doing;
    private int _stopping;

    /// <summary>Runs one request. The window hears about everything else through <paramref name="heard"/>.</summary>
    public async Task<Finished> RunAsync(string request, Action<Message> heard)
    {
        controller.Send(new Start(request));
        // Once it has been ended, don't wait for the pipe: an app it opened can still be holding the other end.
        while (await await Task.WhenAny(controller.ReceiveAsync(), _given.Task) is { } message)
        {
            if (message is Finished finished)
            {
                _finished.TrySetResult();
                return finished;
            }
            lock (_done)
            {
                if (message is Working { Phase: Phase.Acting } acting) _doing = acting.Doing;
                if (message is StepDone step)
                {
                    _doing = null;
                    if (step.Changed) _done.Add(step.Action);
                }
            }
            heard(message);
        }
        _finished.TrySetResult();
        end();
        return Lost();
    }

    public void Answer(int question, bool yes) => controller.Send(new Answer(question, yes));

    /// <summary>Asks the controller to stop, and ends it if it does not.</summary>
    public async Task StopAsync()
    {
        if (Interlocked.Exchange(ref _stopping, 1) == 1) return;
        // A frozen controller can also leave the pipe full, so don't wait on the message itself.
        _ = Task.Run(() => controller.Send(new StopNow()));
        if (await Task.WhenAny(_finished.Task, Task.Delay(patience)) != _finished.Task)
        {
            end();
            _given.TrySetResult(null);
        }
    }

    private Finished Lost()
    {
        lock (_done)
        {
            var stopped = _stopping == 1 || stoppedByWatchdog?.Invoke() == true;
            var message = stopped ? "Stopped by you." : "LocalSwim closed unexpectedly, so it stopped.";
            if (_doing is not null) message += $" This may be partly done: {_doing}.";
            message += _done.Count == 0 ? " No step was finished." : $" Already done: {string.Join("; ", _done)}.";
            return new(stopped ? Outcome.Stopped : Outcome.Failed, message);
        }
    }
}
