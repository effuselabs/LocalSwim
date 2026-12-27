// Does the work: reads the window, applies the safety rules, acts, and checks the result. The app window starts it and talks
// to it over its input and output, which no other program holds. It handles one request and ends.
using System.Diagnostics;
using System.Text;
using LocalSwim.Controller;
using LocalSwim.Core;
using LocalSwim.Windows;

var values = new Dictionary<string, string>();
for (var i = 0; i + 1 < args.Length; i += 2) values[args[i].TrimStart('-')] = args[i + 1];
if (!values.ContainsKey("server") || !values.ContainsKey("model") || !Console.IsInputRedirected || !Console.IsOutputRedirected)
{
    Console.Error.WriteLine("The LocalSwim app starts this program. It does nothing by itself.");
    return 2;
}

var plain = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
var window = new Link(new StreamReader(Console.OpenStandardInput(), plain), new StreamWriter(Console.OpenStandardOutput(), plain));
Console.SetOut(TextWriter.Null); // Only messages go to the window.
Processes.KeepPipesPrivate();

var folder = AppContext.BaseDirectory;
var profile = values.GetValueOrDefault("browser-profile") ?? Path.Combine(Path.GetTempPath(), "localswim-edge-" + Guid.NewGuid().ToString("N"));
ModelServer? server = null;
LocalModelPicker? picker = null;
WindowsDesktop? desktop = null;
try
{
    using var watchdog = new Watchdog(Path.Combine(folder, "localswim-watchdog.exe"));
    var outcome = await new Controller(window, watchdog, async stop =>
    {
        // Checked here too, so nothing can use the controller without it.
        if (NoInternet.Problem([Environment.ProcessPath!, Path.Combine(folder, "localswim-watchdog.exe"), values["server"]]) is { } problem)
            throw new InvalidOperationException(problem);
        Directory.CreateDirectory(profile);
        desktop = new WindowsDesktop(profile);
        server = await ModelServer.StartAsync(values["server"], values["model"], values.GetValueOrDefault("log"), null, values.GetValueOrDefault("gpu-layers", "99"), stop);
        picker = new LocalModelPicker(server.Address, server.Key, computer: desktop.Platform.Computer);
        return new(desktop, picker, picker, Places.OfThisUser(KnownFolders.Downloads()));
    }).RunAsync();
    watchdog.Finished();
    return outcome == Outcome.Done ? 0 : 1;
}
catch (Exception e) when (e is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
{
    window.Send(new Finished(Outcome.Failed, $"LocalSwim could not start: {e.Message}"));
    return 1;
}
finally
{
    picker?.Dispose();
    server?.Dispose();
    desktop?.Dispose();
}
