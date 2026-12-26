using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalSwim.Agent;
using LocalSwim.Core;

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

if (Host.RunExtra(args.FirstOrDefault(), values, json) is { } code) return code;
return args.FirstOrDefault() == "run" ? await RunAsync() : Usage();

int Usage()
{
    Console.Error.WriteLine("""
        localswim run --server <llama-server.exe> --model <file.gguf> [--request <text> | --request-file <file>] [--result <file>] [--log <file>] [--browser-profile <folder>] [--unattended]
        localswim survey [--out <file>]
        Simple requests, such as --request "open Calculator", need no server or model.
        """);
    return 2;
}

async Task<int> RunAsync()
{
    var unattended = values.ContainsKey("unattended");
    string request;
    if (values.TryGetValue("request", out var typed)) request = typed.Trim();
    else if (values.TryGetValue("request-file", out var requestFile)) request = File.ReadAllText(requestFile).Trim();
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
    using var host = new Host(() =>
    {
        server?.Dispose();
        Environment.Exit(4);
    });

    Console.WriteLine(Host.StopHint);
    var clock = Stopwatch.StartNew();
    var loadSeconds = 0.0;
    RunResult result;
    try
    {
        // First, so a missing permission is reported before the model takes time to load.
        var desktop = host.OpenDesktop(profile);
        using var closing = desktop as IDisposable;
        if (QuickCommand.Parse(request, desktop.Platform) is { } quick) result = quick.Run(desktop, Console.WriteLine, host.Stop);
        else if (!values.ContainsKey("server") || !values.ContainsKey("model"))
            result = new(Outcome.Failed, "This request needs the model. Add --server and --model.", []);
        else
        {
            server = await ModelServer.StartAsync(values["server"], values["model"], values.GetValueOrDefault("log"),
                values.GetValueOrDefault("server-socket"), values.GetValueOrDefault("gpu-layers", "99"), host.Stop);
            loadSeconds = clock.Elapsed.TotalSeconds;
            using var picker = new LocalModelPicker(server.Address, server.Key, computer: desktop.Platform.Computer, socket: server.Socket);
            result = await new ProblemLoop(desktop, picker, new ConsoleApprover(unattended, host), Console.WriteLine)
                .RunAsync(request, host.Stop);
        }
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

/// <summary>Says what LocalSwim wants to do and why it asks, then waits for a clear yes.</summary>
internal sealed class ConsoleApprover(bool unattended, Host host) : IApprover
{
    public bool Approve(string action, string target, string consequence)
    {
        Console.WriteLine($"\nLocalSwim wants to: {action}\nOn: {target}\nWhy it asks: {consequence}");
        if (!unattended) return host.Confirm();
        Console.WriteLine("Nobody is here to approve it, so the answer is No.");
        return false;
    }

    public bool? IsFixed(string request)
    {
        if (unattended || !Host.CanAsk) return null;
        Console.WriteLine($"\nYou asked for: {request}\nPlease check. Did that work?");
        return host.Confirm();
    }
}
