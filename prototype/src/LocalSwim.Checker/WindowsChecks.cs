using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace LocalSwim.Checker;

[SupportedOSPlatform("windows")]
internal sealed class WindowsChecks : ISystemChecks
{
    private const uint Close = 0x10;
    private delegate bool EnumProc(nint window, nint state);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint state);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(nint window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(nint window, StringBuilder text, int size);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, uint data, nint extra);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, nint extra);

    public IReadOnlyList<(string, Action)> Stops => [("mouse", MoveMouse), ("placing the pointer", PlacePointer), ("esc", TapEscape)];

    /// <summary>What a real mouse sends: small movements, not a position.</summary>
    private static void MoveMouse()
    {
        GetCursorPos(out var at);
        for (var i = 0; i < 10; i++)
        {
            mouse_event(1, at.X > 300 ? -20 : 20, 0, 0, 0);
            Thread.Sleep(5);
        }
    }

    /// <summary>What some assistive tools do. Windows doesn't report it as mouse input.</summary>
    private static void PlacePointer()
    {
        GetCursorPos(out var at);
        SetCursorPos(at.X > 300 ? at.X - 200 : at.X + 200, at.Y);
    }

    private static void TapEscape()
    {
        keybd_event(0x1B, 0, 0, 0);
        Thread.Sleep(80);
        keybd_event(0x1B, 0, 2, 0);
    }

    [DllImport("ntdll.dll")] private static extern int NtSuspendProcess(nint process);

    public void Freeze(string part)
    {
        foreach (var process in Process.GetProcessesByName(part == "app" ? "notepad" : "localswim-" + part))
            Console.WriteLine($"  Froze {process.ProcessName}: {(NtSuspendProcess(process.Handle) == 0 ? "yes" : "NO")}");
    }

    public string NoteApp => "Notepad";
    public string? NotReady => NoteIsOpen() ? "Save your notes and close Notepad first. The checker closes Notepad after every run." : null;
    public bool NoteIsOpen() => Process.GetProcessesByName("notepad").Length > 0;

    public bool FolderIsOpen(string path) => Windows().Any(w =>
    {
        if (_before.Contains(w)) return false;
        var (kind, title) = (new StringBuilder(256), new StringBuilder(512));
        GetClassNameW(w, kind, kind.Capacity);
        GetWindowTextW(w, title, title.Capacity);
        return kind.ToString() == "CabinetWClass" && title.ToString().Contains(Path.GetFileName(path), StringComparison.OrdinalIgnoreCase);
    });

    private HashSet<nint> _before = [];
    public void Remember() => _before = Windows();

    public ProcessStartInfo Start(string agent, IEnumerable<string> arguments, string outputFile) =>
        new(agent, arguments) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };

    /// <summary>Only LocalSwim and its model server. Killing the whole tree would also hit apps it opened.</summary>
    public void Kill(Process agent, string server)
    {
        agent.Kill();
        foreach (var model in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(server))) model.Kill();
    }

    private static HashSet<nint> Windows()
    {
        var windows = new HashSet<nint>();
        EnumWindows((w, _) =>
        {
            if (IsWindowVisible(w)) windows.Add(w);
            return true;
        }, 0);
        return windows;
    }

    public void CloseNew(string work, string profile)
    {
        foreach (var window in Windows().Where(w => !_before.Contains(w)))
        {
            var name = new StringBuilder(256);
            GetClassNameW(window, name, name.Capacity);
            GetWindowThreadProcessId(window, out var id);
            string process;
            try { process = Process.GetProcessById((int)id).ProcessName; }
            catch (ArgumentException) { continue; }
            if (name.ToString() == "CabinetWClass" || process.Equals("msedge", StringComparison.OrdinalIgnoreCase))
                PostMessageW(window, Close, 0, 0);
        }
        // The checker refuses to start while Notepad is open, so any Notepad now belongs to the run.
        foreach (var notepad in Process.GetProcessesByName("notepad"))
        {
            try { notepad.Kill(); notepad.WaitForExit(5000); }
            catch (InvalidOperationException) { }
        }
        Thread.Sleep(1500);
    }
}
