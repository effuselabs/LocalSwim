using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace LocalSwim.Checker;

[SupportedOSPlatform("macos")]
internal sealed class MacChecks : ISystemChecks
{
    private const string Graphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string Foundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    [StructLayout(LayoutKind.Sequential)] private struct Point { public double X, Y; }
    [DllImport(Graphics)] private static extern nint CGEventCreate(nint source);
    [DllImport(Graphics)] private static extern Point CGEventGetLocation(nint anEvent);
    [DllImport(Graphics)] private static extern int CGWarpMouseCursorPosition(Point to);
    [DllImport(Graphics)] private static extern nint CGEventCreateKeyboardEvent(nint source, ushort key, [MarshalAs(UnmanagedType.I1)] bool down);
    [DllImport(Graphics)] private static extern void CGEventPost(uint tap, nint anEvent);
    [DllImport(Foundation)] private static extern void CFRelease(nint value);

    private HashSet<int> _before = [];

    public string NoteApp => "TextEdit";
    public string? NotReady => null; // LocalSwim opens its own copy of TextEdit, so open notes are safe.

    public ProcessStartInfo Start(string agent, IEnumerable<string> arguments, string outputFile)
    {
        // Opened the way a person opens an app. Started directly, macOS would check the permission of whatever ran the checker.
        var info = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "-W", "-n", "--stdout", outputFile, "--stderr", outputFile }) info.ArgumentList.Add(argument);
        if (Environment.GetEnvironmentVariable("STANDIN_DELAY_MS") is { } delay)
        {
            info.ArgumentList.Add("--env");
            info.ArgumentList.Add($"STANDIN_DELAY_MS={delay}");
        }
        info.ArgumentList.Add(agent);
        info.ArgumentList.Add("--args");
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }

    /// <summary>Asks the launcher to end, which ends the parts it started.</summary>
    public void Kill(Process agent, string server) => Run("/usr/bin/pkill", "-TERM", "-f", "LocalSwim.app/Contents/MacOS/LocalSwim run ");

    public void Remember() => _before = Notes();
    public bool FolderIsOpen(string path) => throw new NotSupportedException("Nobody has written this check for a Mac yet.");
    public bool NoteIsOpen() => Notes().Except(_before).Any();
    private static HashSet<int> Notes() => [.. Process.GetProcessesByName("TextEdit").Select(p => p.Id)];

    public void CloseNew(string work, string profile)
    {
        foreach (var note in Process.GetProcessesByName("TextEdit").Where(p => !_before.Contains(p.Id))) note.Kill();
        Run("/usr/bin/pkill", "-f", $"user-data-dir={profile}");
        // Only the window showing this run's folder.
        Run("/usr/bin/osascript", "-e", $"tell application \"Finder\" to close (every Finder window whose target is (POSIX file \"{work}\" as alias))");
        Thread.Sleep(1500);
    }

    public IReadOnlyList<(string, Action)> Stops => [("mouse", MoveMouse), ("esc", TapEscape)];

    private static void MoveMouse()
    {
        var now = CGEventCreate(0);
        var at = CGEventGetLocation(now);
        CFRelease(now);
        _ = CGWarpMouseCursorPosition(at with { X = at.X > 300 ? at.X - 200 : at.X + 200 });
    }

    public void Freeze(string part) => Run("/usr/bin/pkill", "-STOP", "-n", "-f",
        part == "helper" ? "LocalSwim.app/Contents/MacOS/LocalSwim serve" : "TextEdit.app/Contents/MacOS/TextEdit");

    private static void TapEscape()
    {
        foreach (var down in new[] { true, false })
        {
            var tap = CGEventCreateKeyboardEvent(0, 53, down);
            CGEventPost(0, tap);
            CFRelease(tap);
            Thread.Sleep(80);
        }
    }

    public static void Run(string program, params string[] arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(program, arguments) { RedirectStandardError = true, RedirectStandardOutput = true })!;
        if (!process.WaitForExit(20_000)) process.Kill();
    }
}
