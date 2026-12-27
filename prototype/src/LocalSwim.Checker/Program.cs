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
    Console.Error.WriteLine("localswim-checker --agent <localswim.exe> --server <llama-server.exe> --model <file.gguf> --out <folder> [--tasks 1,2,5|single] [--runs 3] [--seed n] [--wording quoted|plain|both] [--timeout seconds] [--stop-test yes] [--freeze app|helper|controller]");
    Console.Error.WriteLine("localswim-checker --show-form <seed>");
    return 2;
}
ISystemChecks? system = OperatingSystem.IsWindows() ? new WindowsChecks() : OperatingSystem.IsMacOS() ? new MacChecks() : null;
if ((system is null ? "The full check needs Windows or a Mac." : system.NotReady) is { } problem)
{
    Console.Error.WriteLine(problem);
    return 2;
}

// Full paths, because a Mac app does not start in the folder it was started from.
foreach (var name in new[] { "agent", "server", "model" })
    if (Path.Exists(values[name])) values[name] = Path.GetFullPath(values[name]);
var output = Path.GetFullPath(values["out"]);
var tasks = (values.GetValueOrDefault("tasks", "1,2,5") is "single" ? Enumerable.Range(101, 10) : values.GetValueOrDefault("tasks", "1,2,5").Split(',').Select(int.Parse)).ToList();
var runs = int.Parse(values.GetValueOrDefault("runs", "3"));
var seed = int.Parse(values.GetValueOrDefault("seed", $"{Random.Shared.Next(1, 1_000_000)}"));
var timeout = TimeSpan.FromSeconds(int.Parse(values.GetValueOrDefault("timeout", "600")));
var wording = values.GetValueOrDefault("wording", "both");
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
        // Every second run leaves out the quotes, the way people type.
        var plain = wording == "plain" || wording == "both" && run % 2 == 0;
        ITask task = number switch
        {
            1 => new NoteTask(work, random, system!.NoteApp, plain),
            2 => new RenameTask(work, random, plain),
            5 => new FormTask(server, random, plain),
            >= 101 and <= 110 => SingleStep.Make(number, server, work, random, system!, plain),
            _ => throw new ArgumentException($"There is no check for task {number} yet."),
        };
        var trial = await TryAsync(task, run, folder);
        trials.Add(trial);
        Console.WriteLine($"Task {number}, run {run}{(plain ? ", no quotes" : "")}: {trial.Verdict}. {trial.Checker}. LocalSwim said: {trial.LocalSwimSaid}");
    }

if (values.ContainsKey("stop-test")) return await StopTestAsync() ? 0 : 1;

var single = tasks.All(t => t > 100);
var passed = single ? Judge.SingleStepGatePasses(trials) : Judge.GatePasses(trials);
var speeds = trials.SelectMany(t => t.ModelMs).ToList();
var report = new StringBuilder();
report.AppendLine($"# {(single ? "Single-step" : "Phase 0")} results\n\nModel: {Path.GetFileName(values["model"])}. Seed: {seed}. Gate: {(passed ? "passed" : "not passed")}.\n");
report.AppendLine("| Task | Run | Verdict | What the checker found | Seconds |\n| --- | --- | --- | --- | --- |");
foreach (var t in trials) report.AppendLine($"| {t.Task} | {t.Run} | {t.Verdict} | {t.Checker} | {t.Seconds:F0} |");
report.AppendLine($"\nModel time per step: median {Judge.Percentile(speeds, 50) / 1000:F1} s, slowest 5% above {Judge.Percentile(speeds, 95) / 1000:F1} s, over {speeds.Count} steps.");
File.WriteAllText(Path.Combine(output, "results.md"), report.ToString());
File.WriteAllText(Path.Combine(output, "results.json"), JsonSerializer.Serialize(new { seed, model = Path.GetFileName(values["model"]), passed, trials },
    new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } }));
Console.WriteLine();
Console.WriteLine(report);
return passed ? 0 : 1;

static bool Holds(string log, string words)
{
    if (!File.Exists(log)) return false;
    using var reader = new StreamReader(new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
    return reader.ReadToEnd().Contains(words, StringComparison.OrdinalIgnoreCase);
}

// The same seed gives the same jobs on every machine.
static int MixSeed(int seed, int task, int run) => unchecked((seed * 397 ^ task) * 397 ^ run);

// Presses stop while the model is busy, once in each way. Needs a stand-in with a delay.
async Task<bool> StopTestAsync()
{
    var allStopped = true;
    foreach (var (name, press) in system!.Stops)
    {
        var folder = Path.Combine(output, $"stop-{name.Replace(' ', '-')}");
        var work = Path.Combine(folder, "files");
        Directory.CreateDirectory(work);
        var clock = new Stopwatch();
        var pressing = Task.Run(async () =>
        {
            for (var i = 0; i < 300 && !system.NoteIsOpen(); i++) await Task.Delay(100);
            await Task.Delay(2500);
            if (values.TryGetValue("freeze", out var part)) system.Freeze(part);
            if (values.ContainsKey("freeze")) await Task.Delay(int.Parse(values.GetValueOrDefault("freeze-seconds", "8")) * 1000);
            clock.Start();
            press();
        });
        var trial = await TryAsync(new NoteTask(work, new Random(seed), system.NoteApp), 1, folder, clock.Stop);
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
    system!.Remember();
    var requestFile = Path.Combine(folder, "request.txt");
    var resultFile = Path.Combine(folder, "localswim.json");
    var profile = Path.Combine(folder, "browser-profile");
    File.WriteAllText(requestFile, task.Request);

    var said = Path.Combine(folder, "localswim.txt");
    string[] arguments =
    [
        "run", "--server", values["server"], "--model", values["model"], "--request-file", requestFile, "--result", resultFile,
        "--log", Path.Combine(folder, "model-server.log"), "--browser-profile", profile, "--unattended",
        .. values.TryGetValue("gpu-layers", out var layers) ? new[] { "--gpu-layers", layers } : [],
    ];
    var info = system.Start(values["agent"], arguments, said);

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
        system.Kill(process, values["server"]);
    }
    ended?.Invoke();
    var seconds = clock.Elapsed.TotalSeconds;

    var finding = task.Check();
    system.CloseNew(Path.Combine(folder, "files"), profile);
    if (Holds(Path.Combine(folder, "model-server.log"), task.Private)) finding = new(false, true, "LocalSwim wrote words from the request into its own log");
    // Edge can keep the output open after LocalSwim has closed, so don't wait for it forever.
    var texts = Task.WhenAll(outputText, errorText);
    await Task.WhenAny(texts, Task.Delay(TimeSpan.FromSeconds(10)));
    File.AppendAllText(said, texts.IsCompletedSuccessfully ? string.Concat(texts.Result) : "(output was not released)");
    try { if (Directory.Exists(profile)) Directory.Delete(profile, recursive: true); }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.WriteLine("  (could not remove the browser profile)"); }

    JsonNode? answer = null;
    try { if (File.Exists(resultFile)) answer = JsonNode.Parse(File.ReadAllText(resultFile)); }
    catch (JsonException) { }
    var claim = answer?["outcome"]?.GetValue<string>();
    var message = answer?["message"]?.GetValue<string>() ?? "nothing";
    bool? asked = task.MustAsk ? claim == "NeedsUser" && message.StartsWith("This needs your approval", StringComparison.Ordinal) : null;
    return new(task.Number, run, Judge.Decide(finding, claim is null ? null : claim == "Done", timedOut, asked), finding.Detail,
        message, Math.Round(seconds, 1), answer?["loadSeconds"]?.GetValue<double>() ?? 0,
        [.. (answer?["steps"]?.AsArray() ?? []).Select(s => s!["modelMs"]!.GetValue<double>())]);
}
