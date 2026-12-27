// Uses the real app window in trials, the way a screen reader does: it reads the window through UI Automation, types the
// request, presses the buttons, and writes the result in the form the checker reads. It moves no mouse and presses no keys.
// It says yes to the values LocalSwim found, so the checker can judge them, and No to every approval.
using System.Diagnostics;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

var values = new Dictionary<string, string>();
for (var i = 1; i < args.Length; i++)
    if (args[i] != "--unattended" && i + 1 < args.Length) values[args[i][2..]] = args[++i];

// LOCALSWIM_APP names another copy to use, such as the installed one.
var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("LOCALSWIM_APP") ?? Path.Combine(AppContext.BaseDirectory, "LocalSwim.exe")) { UseShellExecute = false };
foreach (var name in new[] { "server", "model", "log", "browser-profile", "gpu-layers" })
    if (values.TryGetValue(name, out var value)) { info.ArgumentList.Add("--" + name); info.ArgumentList.Add(value); }

var clock = Stopwatch.StartNew();
using var app = Process.Start(info)!;
using var automation = new UIA3Automation();
var (outcome, message) = ("Failed", "The app window did not answer.");
double acknowledged = -1;
try
{
    var window = Wait(() => { app.Refresh(); if (app.HasExited) throw new InvalidOperationException($"it closed with code {app.ExitCode}"); return app.MainWindowHandle == 0 ? null : automation.FromHandle(app.MainWindowHandle); }, 30, "the window");
    AutomationElement? Find(string id) => window.FindFirstDescendant(c => c.ByAutomationId(id));
    string Text(string id) => Find(id)?.Name ?? "";
    void Press(string id) => Wait(() => Find(id), 5, id).Patterns.Invoke.Pattern.Invoke();

    var unnamed = window.FindAllDescendants(c => c.ByControlType(FlaUI.Core.Definitions.ControlType.Button).Or(c.ByControlType(FlaUI.Core.Definitions.ControlType.Edit)))
        .Where(e => string.IsNullOrWhiteSpace(e.Name)).Select(e => e.AutomationId).ToList();
    if (unnamed.Count > 0) Console.WriteLine($"no name for screen readers: {string.Join(", ", unnamed)}");

    if (Wait(() => Find("Heading"), 10, "the heading").Name == "Before you start") throw new InvalidOperationException(Text("Detail"));
    Wait(() => Find("RequestBox"), 10, "the request box").Patterns.Value.Pattern.SetValue(File.ReadAllText(values["request-file"]).Trim());
    Wait(() => Find("StartButton") is { IsEnabled: true } ready ? ready : null, 5, "Start");
    var pressed = clock.Elapsed;
    Press("StartButton");
    Wait(() => Find("StopButton"), 5, "Stop");
    acknowledged = (clock.Elapsed - pressed).TotalMilliseconds;
    Console.WriteLine($"Stop was showing {acknowledged:0} ms after Start");
    if (values.TryGetValue("press-stop-after", out var after))
    {
        Thread.Sleep(int.Parse(after));
        clock.Restart();
        Press("StopButton");
    }

    var shown = "";
    while (true)
    {
        if (app.HasExited) throw new InvalidOperationException("The app closed.");
        var heading = Text("Heading"); // To show. It can change before the buttons are read, so decisions read it again.
        if (heading != shown) Console.WriteLine($"{clock.Elapsed.TotalSeconds,6:0.0} s  {shown = heading}");
        if (Find("AgainButton") is not null)
        {
            message = Text("Detail").Split("\n\n")[0];
            outcome = Text("Heading") switch { "Done" => "Done", "Stopped" => "Stopped", "I need your help" => "NeedsUser", _ => "Failed" };
            break;
        }
        if (Find("YesButton") is not null)
        {
            foreach (var fact in Wait(() => Find("QuestionPanel") ?? window, 1, "the question").FindAllDescendants(c => c.ByControlType(FlaUI.Core.Definitions.ControlType.Text)))
                Console.WriteLine($"          {fact.Name}");
            Press(Text("Heading") == "Is this what you meant?" ? "YesButton" : "NoButton");
        }
        Thread.Sleep(50);
    }
}
catch (Exception e) when (e is TimeoutException or InvalidOperationException or System.Runtime.InteropServices.COMException or FlaUI.Core.Exceptions.FlaUIException)
{
    message = $"The app window did not answer: {e.Message}";
}
finally
{
    if (!app.HasExited && !(app.CloseMainWindow() && app.WaitForExit(3000))) app.Kill();
}
Console.WriteLine($"{outcome}: {message}");
if (values.TryGetValue("result", out var path))
    File.WriteAllText(path, JsonSerializer.Serialize(new { outcome, message, loadSeconds = 0.0, totalSeconds = clock.Elapsed.TotalSeconds, acknowledgedMs = acknowledged, steps = Array.Empty<object>() }));
return outcome == "Done" ? 0 : 1;

static T Wait<T>(Func<T?> find, int seconds, string what) where T : class
{
    var limit = Stopwatch.StartNew();
    while (limit.Elapsed.TotalSeconds < seconds)
    {
        if (find() is { } found) return found;
        Thread.Sleep(20);
    }
    throw new TimeoutException($"{what} did not appear");
}
