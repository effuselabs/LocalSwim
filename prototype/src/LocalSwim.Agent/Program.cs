using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalSwim.Agent;
using LocalSwim.Core;
using LocalSwim.Windows;

var json = new JsonSerializerOptions
{
    WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() },
};
var values = new Dictionary<string, string>();
for (var i = 1; i < args.Length; i++)
{
    if (!args[i].StartsWith("--", StringComparison.Ordinal)) return Usage();
    var hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
    values[args[i][2..]] = hasValue ? args[++i] : "";
}

switch (args.FirstOrDefault())
{
    case "survey":
        using (var desktop = new WindowsDesktop(""))
        {
            var rows = desktop.Survey();
            foreach (var row in rows) Console.WriteLine($"{row.App,-28} {row.Named,4} of {row.Controls,4} controls have a name");
            if (values.TryGetValue("out", out var path)) File.WriteAllText(path, JsonSerializer.Serialize(rows, json));
        }
        return 0;

    case "run" when values.ContainsKey("server") && values.ContainsKey("model"):
        return await RunAsync();

    default:
        return Usage();
}

int Usage()
{
    Console.Error.WriteLine("""
        localswim run --server <llama-server.exe> --model <file.gguf> [--request-file <file>] [--result <file>] [--log <file>] [--browser-profile <folder>] [--unattended]
        localswim survey [--out <file>]
        """);
    return 2;
}

async Task<int> RunAsync()
{
    var unattended = values.ContainsKey("unattended");
    string request;
    if (values.TryGetValue("request-file", out var requestFile)) request = File.ReadAllText(requestFile).Trim();
    else
    {
        Console.Write("What should LocalSwim do? ");
        request = Console.ReadLine() ?? "";
    }
    if (request.Length == 0) return Usage();

    var profile = values.GetValueOrDefault("browser-profile") ?? Path.Combine(Path.GetTempPath(), "localswim-edge-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(profile);
    ModelServer? server = null;
    // Used only if the run is still going 3 seconds after a stop.
    using var watcher = new StopWatcher(() =>
    {
        server?.Dispose();
        Environment.Exit(4);
    });

    Console.WriteLine("Press Esc or move the mouse to stop.");
    var clock = Stopwatch.StartNew();
    var loadSeconds = 0.0;
    RunResult result;
    try
    {
        server = await ModelServer.StartAsync(values["server"], values["model"], values.GetValueOrDefault("log"), watcher.Token);
        loadSeconds = clock.Elapsed.TotalSeconds;
        using var desktop = new WindowsDesktop(profile);
        using var picker = new LocalModelPicker(server.Address, server.Key);
        result = await new StepLoop(desktop, picker, new ConsoleApprover(unattended, watcher), Console.WriteLine)
            .RunAsync(request, watcher.Token);
    }
    catch (OperationCanceledException) { result = new(Outcome.Stopped, "Stopped by you. Nothing was changed.", []); }
    catch (Exception e) { result = new(Outcome.Failed, $"LocalSwim hit a problem: {e.Message}", []); }
    finally { server?.Dispose(); }

    Console.WriteLine($"{result.Outcome}: {result.Message}");
    if (values.TryGetValue("result", out var resultPath))
        File.WriteAllText(resultPath, JsonSerializer.Serialize(new
        {
            result.Outcome, result.Message, LoadSeconds = Math.Round(loadSeconds, 1),
            TotalSeconds = Math.Round(clock.Elapsed.TotalSeconds, 1), result.Steps,
        }, json));
    return result.Outcome == Outcome.Done ? 0 : 1;
}

/// <summary>Asks in the console. The default is No, and LocalSwim sends no input while it waits.</summary>
internal sealed class ConsoleApprover(bool unattended, StopWatcher watcher) : IApprover
{
    public bool Approve(string action, string target, string consequence)
    {
        Console.WriteLine($"\nLocalSwim wants to: {action}\nOn: {target}\nWhy it asks: {consequence}");
        if (unattended)
        {
            Console.WriteLine("Nobody is here to approve it, so the answer is No.");
            return false;
        }
        return watcher.WhilePaused(() =>
        {
            while (Console.KeyAvailable) Console.ReadKey(intercept: true); // Ignore anything typed before the question.
            Console.Write("Allow it? Type yes, or press Enter for No: ");
            return string.Equals(Console.ReadLine()?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
        });
    }
}
