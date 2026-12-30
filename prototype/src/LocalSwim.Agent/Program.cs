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
return args.FirstOrDefault() == "run" && values.ContainsKey("server") && values.ContainsKey("model") ? await RunAsync() : Usage();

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
        server = await ModelServer.StartAsync(values["server"], values["model"], values.GetValueOrDefault("log"),
            values.GetValueOrDefault("server-socket"), values.GetValueOrDefault("gpu-layers", "99"), host.Stop);
        loadSeconds = clock.Elapsed.TotalSeconds;
        using var picker = new LocalModelPicker(server.Address, server.Key, computer: desktop.Platform.Computer, socket: server.Socket);
        var read = await new RequestReader(picker, Host.Places()).ReadAsync(request, host.Stop);
        result = read.Problem is not null ? new(Outcome.NeedsUser, read.Problem, [])
            : read.NeedsConfirming && !Confirm(read) ? new(Outcome.NeedsUser, "You said that is not what you meant, so nothing was done.", [])
            : await new StepLoop(desktop, picker, new ConsoleApprover(unattended, host), Console.WriteLine).RunAsync(new Request(read.Request, read.Values), host.Stop);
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

    // In a trial nobody is there to spot a mistake, so it goes ahead and the checker judges the result.
    bool Confirm(Understanding read)
    {
        Console.WriteLine("LocalSwim will use:");
        foreach (var value in read.Values) Console.WriteLine($"  {value.As}: {value.Value}");
        return unattended || host.Confirm();
    }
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
}
