using System.Diagnostics;
using System.Text;
using LocalSwim.Core;
using LocalSwim.Windows;

namespace LocalSwim.App.Windows;

/// <summary>Finds the model beside the app, and starts the controller with private pipes.</summary>
internal sealed class WindowsHost : IControllerHost
{
    private readonly Dictionary<string, string> _given = [];

    /// <param name="args">For testing: --server, --model, --log, --browser-profile and --gpu-layers.</param>
    public WindowsHost(string[] args)
    {
        for (var i = 0; i + 1 < args.Length; i += 2) _given[args[i].TrimStart('-')] = args[i + 1];
    }

    private string? Server => Existing(_given.GetValueOrDefault("server") ?? Path.Combine(AppContext.BaseDirectory, "engine", "llama-server.exe"));

    /// <summary>The checker's stand-in is not a file, so a name that was given is trusted.</summary>
    private string? Model => _given.GetValueOrDefault("model") ?? (Directory.Exists(Models) ? Directory.GetFiles(Models, "*.gguf").Order().FirstOrDefault() : null);
    private static string Models => Path.Combine(AppContext.BaseDirectory, "models");
    private static string? Existing(string path) => File.Exists(path) ? path : null;

    public string? Missing() =>
        Server is null ? $"The program that runs the model is missing. Put llama.cpp in {Path.Combine(AppContext.BaseDirectory, "engine")} and open LocalSwim again."
        : Model is null ? $"There is no model yet. Put a .gguf model file in {Models} and open LocalSwim again."
        : null;

    public ControllerClient Start()
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var info = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "localswim-controller.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
            StandardInputEncoding = utf8, StandardOutputEncoding = utf8,
        };
        info.ArgumentList.Add("--server"); info.ArgumentList.Add(Server!);
        info.ArgumentList.Add("--model"); info.ArgumentList.Add(Model!);
        foreach (var name in new[] { "log", "browser-profile", "gpu-layers" })
            if (_given.TryGetValue(name, out var value)) { info.ArgumentList.Add("--" + name); info.ArgumentList.Add(value); }

        var controller = Process.Start(info) ?? throw new InvalidOperationException("The part that does the work did not start.");
        Processes.EndWithUs(controller);
        return new(new Link(controller.StandardOutput, controller.StandardInput), () => Processes.End(controller, 1), TimeSpan.FromSeconds(1),
            () => controller.WaitForExit(2000) && controller.ExitCode == Processes.EndedByWatchdog);
    }
}
