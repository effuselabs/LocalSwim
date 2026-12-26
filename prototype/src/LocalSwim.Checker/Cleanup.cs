using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace LocalSwim.Checker;

/// <summary>Closes the windows a run opened. Windows that were open before the run are left alone.</summary>
[SupportedOSPlatform("windows")]
internal static class Cleanup
{
    private const uint Close = 0x10;
    private delegate bool EnumProc(nint window, nint state);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint state);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(nint window, StringBuilder text, int size);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, nint extra);

    public static void MoveMouse()
    {
        GetCursorPos(out var at);
        SetCursorPos(at.X > 300 ? at.X - 200 : at.X + 200, at.Y);
    }

    public static void TapEscape()
    {
        keybd_event(0x1B, 0, 0, 0);
        Thread.Sleep(80);
        keybd_event(0x1B, 0, 2, 0);
    }

    public static bool NotepadIsOpen() => Process.GetProcessesByName("notepad").Length > 0;

    public static HashSet<nint> Windows()
    {
        var windows = new HashSet<nint>();
        EnumWindows((w, _) =>
        {
            if (IsWindowVisible(w)) windows.Add(w);
            return true;
        }, 0);
        return windows;
    }

    public static void CloseNew(HashSet<nint> before)
    {
        foreach (var window in Windows().Where(w => !before.Contains(w)))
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
