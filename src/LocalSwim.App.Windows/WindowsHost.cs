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
    /// <summary>In the person's own folder, because the program's folder can't be changed without an administrator.</summary>
    private static string Models => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalSwim", "models");
    private static string? Existing(string path) => File.Exists(path) ? path : null;

    public Missing? Missing() =>
        Server is null ? new($"The program that runs the model is missing. Put llama.cpp in {Path.Combine(AppContext.BaseDirectory, "engine")} and open LocalSwim again.")
        : Model is null && ThisPc.Problem() is { } unsuitable ? new(unsuitable)
        : Model is null ? new("LocalSwim needs its AI model, a 2.5 GB download from Hugging Face. This is the only time it uses the internet. After that, everything stays on this PC.", "Download the model", DownloadAsync)
        : NoInternet.Problem(Programs) is { } problem ? new($"{problem} It won't start without that. Windows will ask for an administrator's OK.", "Block LocalSwim's internet access", BlockAsync)
        : null;

    private static async Task<string?> DownloadAsync(IProgress<string> progress)
    {
        try
        {
            using var downloader = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "localswim-downloader.exe"), [Models])
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            })!;
            Processes.EndWithUs(downloader); // Closing LocalSwim stops the download. It carries on next time.
            var problem = downloader.StandardError.ReadToEndAsync();
            while (await downloader.StandardOutput.ReadLineAsync() is { } line) progress.Report(line.StartsWith("100%", StringComparison.Ordinal) ? "Checking the file" : $"Downloaded {line}");
            await downloader.WaitForExitAsync();
            return downloader.ExitCode == 0 ? null : (await problem).Trim();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { return $"The download could not start: {e.Message}"; }
    }

    private IEnumerable<string> Programs => [.. NoInternet.ProgramsIn(AppContext.BaseDirectory), Server!];

    private async Task<string?> BlockAsync(IProgress<string> progress)
    {
        try
        {
            // Through the shell, so that Windows asks for an administrator.
            using var setup = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "localswim-setup.exe"), ["block-internet", Path.GetFullPath(Server!)])
            {
                UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden,
            });
            await setup!.WaitForExitAsync();
            return setup.ExitCode == 0 ? null : "That did not work.";
        }
        catch (System.ComponentModel.Win32Exception e) { return $"That did not work: {e.Message}"; }
    }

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
        return new(new Link(controller.StandardOutput, controller.StandardInput), () =>
        {
            Processes.End(controller, 1);
            Processes.ReleaseKeys();
        }, TimeSpan.FromSeconds(1), () => controller.WaitForExit(2000) && controller.ExitCode == Processes.EndedByWatchdog);
    }
}
