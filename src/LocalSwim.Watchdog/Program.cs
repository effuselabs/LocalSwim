// Watches for the person's stop, separately from the program that does the work. The controller starts it and talks to it
// over a private pipe. After a stop, the controller has one second to say it has stopped. If it doesn't, this ends it.
using System.Diagnostics;
using LocalSwim.Windows;

if (args.Length != 1 || !int.TryParse(args[0], out var id)) return 2;
using var controller = Process.GetProcessById(id);
var gate = new Lock();
var stoppedByController = new ManualResetEventSlim();
var ended = new ManualResetEventSlim();
var stopping = 0;

void Say(string line)
{
    lock (gate)
    {
        try { Console.Out.WriteLine(line); }
        catch (IOException) { /* The controller has gone, which is what a stop is for. */ }
    }
}

void Stop()
{
    if (Interlocked.Exchange(ref stopping, 1) == 1) return;
    new Thread(() =>
    {
        new Thread(() => Say("stop")) { IsBackground = true }.Start(); // A frozen controller could block this.
        if (!stoppedByController.Wait(TimeSpan.FromSeconds(1)))
        {
            Processes.End(controller, Processes.EndedByWatchdog);
            Processes.ReleaseKeys();
        }
        ended.Set();
    }) { Priority = ThreadPriority.Highest }.Start();
}

using var watcher = new InputWatcher(Stop, number => ThreadPool.QueueUserWorkItem(_ => Say($"alive {number}")));
Say("ready");
while (Console.In.ReadLine() is { } line)
{
    if (line.StartsWith("alive? ", StringComparison.Ordinal) && int.TryParse(line[7..], out var number)) watcher.AskIfAlive(number);
    else if (line is "asking" or "working") watcher.Asking(line == "asking");
    else if (line == "stopped") stoppedByController.Set();
}
if (stopping == 1) ended.Wait(TimeSpan.FromSeconds(3)); // The controller has gone, but its keys may not be released yet.
return 0;
