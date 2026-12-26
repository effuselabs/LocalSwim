namespace LocalSwim.Windows;

/// <summary>
/// Watches for Esc or a mouse movement on its own thread, so it works while the model is busy.
/// If the run has not ended shortly after a stop, it ends the program.
/// The real app will do this from a separate process.
/// </summary>
public sealed class StopWatcher : IDisposable
{
    private const int VkEscape = 0x1B, MovedPixels = 15;
    private readonly CancellationTokenSource _stop = new();
    private readonly ManualResetEventSlim _finished = new();
    private readonly Action _forceQuit;
    private volatile bool _paused;

    public StopWatcher(Action forceQuit)
    {
        _forceQuit = forceQuit;
        SafeInput.RememberPointer();
        _ = EscapePressed(); // Forget an Esc from before the run.
        new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "stop" }.Start();
    }

    public CancellationToken Token => _stop.Token;

    /// <summary>Moving the mouse to answer a question is not a stop.</summary>
    public T WhilePaused<T>(Func<T> ask)
    {
        _paused = true;
        try { return ask(); }
        finally
        {
            SafeInput.RememberPointer();
            _paused = false;
        }
    }

    private void Watch()
    {
        while (!_finished.Wait(40))
        {
            if (_paused || !(EscapePressed() || PointerMoved())) continue;
            _ = _stop.CancelAsync();
            if (!_finished.Wait(TimeSpan.FromSeconds(3))) _forceQuit();
            return;
        }
    }

    /// <summary>True if Esc is down now, or was tapped since the last look.</summary>
    private static bool EscapePressed() =>
        !SafeEscape.Ours && (Native.GetAsyncKeyState(VkEscape) & 0x8001) != 0;

    private static bool PointerMoved()
    {
        if (!Native.GetCursorPos(out var now)) return false;
        var expected = SafeInput.ExpectedPointer;
        return Math.Abs(now.X - expected.X) > MovedPixels || Math.Abs(now.Y - expected.Y) > MovedPixels;
    }

    public void Dispose() => _finished.Set();
}

/// <summary>LocalSwim presses Esc itself in one place, to leave a rename box. That must not stop the run.</summary>
internal static class SafeEscape
{
    private static volatile bool _ours;
    public static bool Ours => _ours;

    public static void Press(CancellationToken stop)
    {
        _ours = true;
        try
        {
            SafeInput.Press(SafeInput.Escape, stop);
            Thread.Sleep(100);
        }
        finally
        {
            _ = Native.GetAsyncKeyState(SafeInput.Escape); // So the watcher does not see our own tap.
            _ours = false;
        }
    }
}
