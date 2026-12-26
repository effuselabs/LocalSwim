// Takes the app window's place in trials: starts the controller, answers its questions, and writes down the result in the
// form the checker reads. It says yes to the values LocalSwim found, so the checker can judge them, and No to every approval.
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using LocalSwim.Core;
using LocalSwim.Windows;

var values = new Dictionary<string, string>();
for (var i = 1; i < args.Length; i++)
    if (args[i] != "--unattended" && i + 1 < args.Length) values[args[i][2..]] = args[++i];

var clock = Stopwatch.StartNew();
var info = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "localswim-controller.exe"))
{
    UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
    StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = new UTF8Encoding(false),
};
foreach (var name in new[] { "server", "model", "log", "browser-profile", "gpu-layers" })
    if (values.TryGetValue(name, out var value)) { info.ArgumentList.Add("--" + name); info.ArgumentList.Add(value); }
using var controller = Process.Start(info)!;
Processes.EndWithUs(controller);

var client = new ControllerClient(new Link(controller.StandardOutput, controller.StandardInput),
    () => Processes.End(controller, 1), TimeSpan.FromSeconds(1),
    () => controller.WaitForExit(2000) && controller.ExitCode == Processes.EndedByWatchdog);
var steps = new List<object>();
double loadSeconds = 0, thinkingSince = -1;
if (values.TryGetValue("press-stop-after", out var after))
    _ = Task.Delay(int.Parse(after)).ContinueWith(_ => client.StopAsync());

var result = await client.RunAsync(File.ReadAllText(values["request-file"]).Trim(), message =>
{
    var now = clock.Elapsed.TotalMilliseconds;
    if (thinkingSince >= 0)
    {
        steps.Add(new { modelMs = now - thinkingSince });
        thinkingSince = -1;
    }
    switch (message)
    {
        case Working { Phase: Phase.Reading }: loadSeconds = Math.Round(now / 1000, 1); break;
        case Working { Phase: Phase.Thinking }: thinkingSince = now; break;
        case StepDone step: Console.WriteLine($"{(step.Changed ? "ok" : "failed")}: {step.Action}"); break;
        case ConfirmValues confirm:
            foreach (var value in confirm.Values) Console.WriteLine($"will use {value.As}: {value.Value}");
            client.Answer(confirm.Question, true);
            break;
        case ApproveAction ask:
            Console.WriteLine($"asks to: {ask.Action}, because: {ask.Consequence}. Answer: No");
            client.Answer(ask.Question, false);
            break;
    }
});
Console.WriteLine($"{result.Outcome}: {result.Message}");
if (values.TryGetValue("result", out var path))
    File.WriteAllText(path, JsonSerializer.Serialize(new { outcome = $"{result.Outcome}", message = result.Message, loadSeconds, totalSeconds = clock.Elapsed.TotalSeconds, steps }));
return result.Outcome == Outcome.Done ? 0 : 1;
