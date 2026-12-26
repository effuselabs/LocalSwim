using System.Text.Json;
using LocalSwim.Core;
using LocalSwim.Windows;

namespace LocalSwim.Agent;

/// <summary>What the program needs from Windows.</summary>
internal sealed class Host(Action forceQuit) : IDisposable
{
    public const string StopHint = "Press Esc or move the mouse to stop.";
    private readonly StopWatcher _watcher = new(forceQuit);

    public CancellationToken Stop => _watcher.Token;
    public static IPlaces Places() => Core.Places.OfThisUser(KnownFolders.Downloads());
    public IDesktop OpenDesktop(string browserProfile) => new WindowsDesktop(browserProfile);

    /// <summary>Asks in the console. The default is No, and LocalSwim sends no input while it waits.</summary>
    public bool Confirm() => _watcher.WhilePaused(() =>
    {
        while (Console.KeyAvailable) Console.ReadKey(intercept: true); // Ignore anything typed before the question.
        Console.Write("Allow it? Type yes, or press Enter for No: ");
        return string.Equals(Console.ReadLine()?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
    });

    public void Dispose() => _watcher.Dispose();

    public static int? RunExtra(string? command, IReadOnlyDictionary<string, string> values, JsonSerializerOptions json)
    {
        if (command != "survey") return null;
        using var desktop = new WindowsDesktop("");
        var rows = desktop.Survey();
        foreach (var row in rows) Console.WriteLine($"{row.App,-28} {row.Named,4} of {row.Controls,4} controls have a name");
        if (values.TryGetValue("out", out var path)) File.WriteAllText(path, JsonSerializer.Serialize(rows, json));
        return 0;
    }
}
