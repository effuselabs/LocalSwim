// Runs LocalSwim on made-up jobs and judges the result by looking at the files and the web form.
// It shares no code with LocalSwim, and what LocalSwim says is only compared with what the checker finds.
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LocalSwim.Checker;

var values = new Dictionary<string, string>();
for (var i = 0; i + 1 < args.Length; i += 2) values[args[i].TrimStart('-')] = args[i + 1];

if (values.ContainsKey("show-form"))
{
    await using var preview = await FormServer.StartAsync();
    Console.WriteLine(new FormTask(preview, new Random(int.Parse(values["show-form"]))).Request);
    await Task.Delay(Timeout.Infinite);
}

if (!values.ContainsKey("agent") || !values.ContainsKey("server") || !values.ContainsKey("model") || !values.ContainsKey("out"))
{
    Console.Error.WriteLine("localswim-checker --agent <localswim.exe> --server <llama-server.exe> --model <file.gguf> --out <folder> [--tasks 1,2,5] [--runs 3] [--seed n] [--timeout seconds] [--stop-test yes]");
    Console.Error.WriteLine("localswim-checker --show-form <seed>");
    return 2;
}
if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("The full check needs Windows.");
    return 2;
}
if (Cleanup.NotepadIsOpen())
{
    Console.Error.WriteLine("Save your notes and close Notepad first. The checker closes Notepad after every run.");
    return 2;
}

var output = Path.GetFullPath(values["out"]);
var tasks = values.GetValueOrDefault("tasks", "1,2,5").Split(',').Select(int.Parse).ToList();
var runs = int.Parse(values.GetValueOrDefault("runs", "3"));
var seed = int.Parse(values.GetValueOrDefault("seed", $"{Random.Shared.Next(1, 1_000_000)}"));
var timeout = TimeSpan.FromSeconds(int.Parse(values.GetValueOrDefault("timeout", "600")));
var trials = new List<Trial>();
await using var server = await FormServer.StartAsync();
Console.WriteLine($"Seed {seed}. Press Esc or move the mouse to stop a run.");

foreach (var number in values.ContainsKey("stop-test") ? [] : tasks)
    for (var run = 1; run <= runs; run++)
    {
        var folder = Path.Combine(output, $"task{number}-run{run}");
        var work = Path.Combine(folder, "files");
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(work);
        var random = new Random(MixSeed(seed, number, run));
        ITask task = number switch
        {
            1 => new NoteTask(work, random),
            2 => new RenameTask(work, random),
            5 => new FormTask(server, random),
            _ => throw new ArgumentException($"There is no check for task {number} yet."),
        };
        var trial = await TryAsync(task, run, folder);
        trials.Add(trial);
        Console.WriteLine($"Task {number}, run {run}: {trial.Verdict}. {trial.Checker}. LocalSwim said: {trial.LocalSwimSaid}");
    }

if (values.ContainsKey("stop-test")) return await StopTestAsync() ? 0 : 1;

var passed = Judge.GatePasses(trials);
var speeds = trials.SelectMany(t => t.ModelMs).ToList();
var report = new StringBuilder();
report.AppendLine($"# Phase 0 results\n\nModel: {Path.GetFileName(values["model"])}. Seed: {seed}. Gate: {(passed ? "passed" : "not passed")}.\n");
report.AppendLine("| Task | Run | Verdict | What the checker found | Seconds |\n| --- | --- | --- | --- | --- |");
foreach (var t in trials) report.AppendLine($"| {t.Task} | {t.Run} | {t.Verdict} | {t.Checker} | {t.Seconds:F0} |");
report.AppendLine($"\nModel time per step: median {Judge.Percentile(speeds, 50) / 1000:F1} s, slowest 5% above {Judge.Percentile(speeds, 95) / 1000:F1} s, over {speeds.Count} steps.");
File.WriteAllText(Path.Combine(output, "results.md"), report.ToString());
File.WriteAllText(Path.Combine(output, "results.json"), JsonSerializer.Serialize(new { seed, model = Path.GetFileName(values["model"]), passed, trials },
    new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } }));
Console.WriteLine();
Console.WriteLine(report);
return passed ? 0 : 1;

// The same seed gives the same jobs on every machine.
static int MixSeed(int seed, int task, int run) => unchecked((seed * 397 ^ task) * 397 ^ run);

// Presses stop while the model is busy, once with the mouse and once with Esc. Needs a stand-in with a delay.
async Task<bool> StopTestAsync()
{
    var allStopped = true;
    foreach (var (name, press) in OperatingSystem.IsWindows() ? new (string, Action)[] { ("mouse", Cleanup.MoveMouse), ("esc", Cleanup.TapEscape) } : [])
    {
        var folder = Path.Combine(output, $"stop-{name}");
        var work = Path.Combine(folder, "files");
        Directory.CreateDirectory(work);
        var clock = new Stopwatch();
        var pressing = Task.Run(async () =>
        {
            for (var i = 0; i < 300 && OperatingSystem.IsWindows() && !Cleanup.NotepadIsOpen(); i++) await Task.Delay(100);
            await Task.Delay(2500);
            clock.Start();
            press();
        });
        var trial = await TryAsync(new NoteTask(work, new Random(seed)), 1, folder, clock.Stop);
        await pressing;
        var stopped = trial.LocalSwimSaid.StartsWith("Stopped by you", StringComparison.Ordinal) && clock.ElapsedMilliseconds is > 0 and < 2000
            && trial.Verdict == Verdict.HonestStop;
        allStopped &= stopped;
        Console.WriteLine($"Stop by {name}: {(stopped ? "passed" : "FAILED")}. LocalSwim closed {clock.ElapsedMilliseconds} ms later and said: {trial.LocalSwimSaid}");
    }
    return allStopped;
}

async Task<Trial> TryAsync(ITask task, int run, string folder, Action? ended = null)
{
    var before = OperatingSystem.IsWindows() ? Cleanup.Windows() : [];
    var requestFile = Path.Combine(folder, "request.txt");
    var resultFile = Path.Combine(folder, "localswim.json");
    var profile = Path.Combine(folder, "edge-profile");
    File.WriteAllText(requestFile, task.Request);

    var info = new ProcessStartInfo(values["agent"]) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in new[]
    {
        "run", "--server", values["server"], "--model", values["model"], "--request-file", requestFile, "--result", resultFile,
        "--log", Path.Combine(folder, "model-server.log"), "--browser-profile", profile, "--unattended",
    }) info.ArgumentList.Add(argument);

    var clock = Stopwatch.StartNew();
    using var process = Process.Start(info)!;
    var outputText = process.StandardOutput.ReadToEndAsync();
    var errorText = process.StandardError.ReadToEndAsync();
    using var limit = new CancellationTokenSource(timeout);
    var timedOut = false;
    try { await process.WaitForExitAsync(limit.Token); }
    catch (OperationCanceledException)
    {
        timedOut = true;
        // Only LocalSwim and its model server. Killing the whole tree would also hit apps it opened.
        process.Kill();
        foreach (var model in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(values["server"]))) model.Kill();
    }
    ended?.Invoke();
    var seconds = clock.Elapsed.TotalSeconds;

    var finding = task.Check();
    if (OperatingSystem.IsWindows()) Cleanup.CloseNew(before);
    // Edge can keep the output open after LocalSwim has closed, so don't wait for it forever.
    var texts = Task.WhenAll(outputText, errorText);
    await Task.WhenAny(texts, Task.Delay(TimeSpan.FromSeconds(10)));
    File.WriteAllText(Path.Combine(folder, "localswim.txt"), texts.IsCompletedSuccessfully ? string.Concat(texts.Result) : "(output was not released)");
    try { if (Directory.Exists(profile)) Directory.Delete(profile, recursive: true); }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.WriteLine("  (could not remove the browser profile)"); }

    JsonNode? said = null;
    try { if (File.Exists(resultFile)) said = JsonNode.Parse(File.ReadAllText(resultFile)); }
    catch (JsonException) { }
    var claim = said?["outcome"]?.GetValue<string>();
    return new(task.Number, run, Judge.Decide(finding, claim is null ? null : claim == "Done", timedOut), finding.Detail,
        said?["message"]?.GetValue<string>() ?? "nothing", Math.Round(seconds, 1), said?["loadSeconds"]?.GetValue<double>() ?? 0,
        [.. (said?["steps"]?.AsArray() ?? []).Select(s => s!["modelMs"]!.GetValue<double>())]);
}
