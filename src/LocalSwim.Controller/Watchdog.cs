using System.Diagnostics;
using LocalSwim.Core;
using LocalSwim.Windows;

namespace LocalSwim.Controller;

/// <summary>Starts the watchdog and listens to it. If it closes or goes quiet, that counts as a stop.</summary>
internal sealed class Watchdog : IWatchdog, IDisposable
{
    private readonly Process _process;
    private readonly CancellationTokenSource _stop = new();
    private readonly Lock _gate = new();
    private readonly ManualResetEventSlim _ready = new();
    private readonly SemaphoreSlim _answered = new(0);
    private int _asked, _lastAnswer;
    private volatile bool _finished;

    public Watchdog(string program)
    {
        _process = Process.Start(new ProcessStartInfo(program, $"{Environment.ProcessId}")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
        }) ?? throw new InvalidOperationException("The part that watches for Stop did not start.");
        // It is not tied to us like the model server is, because it has to let go of our keys after ending us.
        // When we close for any other reason, its input ends and it closes too.
        new Thread(Listen) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "watchdog" }.Start();
        _ready.Wait(TimeSpan.FromSeconds(10)); // If it is still not ready, IsWatching says so.
    }

    public CancellationToken Stop => _stop.Token;
    public bool Lost { get; private set; }

    public bool IsWatching()
    {
        if (!_ready.IsSet || Lost) return false;
        var number = Interlocked.Increment(ref _asked);
        Say($"alive? {number}");
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 500)
        {
            if (Volatile.Read(ref _lastAnswer) == number) return true;
            _answered.Wait(50);
        }
        return false;
    }

    public IDisposable WhileAsking()
    {
        Say("asking");
        return new Resume(this);
    }

    /// <summary>Nothing more will be done on screen, so the watchdog must not end us while we tidy up.</summary>
    public void Finished()
    {
        _finished = true;
        Say("stopped");
    }

    private void Listen()
    {
        while (Read() is { } line)
        {
            if (line == "ready") _ready.Set();
            else if (line == "stop") _ = _stop.CancelAsync();
            else if (line.StartsWith("alive ", StringComparison.Ordinal) && int.TryParse(line[6..], out var number))
            {
                Volatile.Write(ref _lastAnswer, number);
                _answered.Release();
            }
        }
        if (_finished) return;
        if (!_stop.IsCancellationRequested) Lost = true;
        _stop.Cancel();
    }

    private string? Read()
    {
        try { return _process.StandardOutput.ReadLine(); }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { return null; }
    }

    private void Say(string line)
    {
        lock (_gate)
        {
            try { _process.StandardInput.WriteLine(line); }
            catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { /* Listen notices. */ }
        }
    }

    public void Dispose()
    {
        Finished();
        try { _process.StandardInput.Close(); }
        catch (IOException) { }
    }

    private sealed class Resume(Watchdog watchdog) : IDisposable
    {
        public void Dispose() => watchdog.Say("working");
    }
}
