using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>
/// Hears every key and mouse movement, and reports Esc or a real movement that LocalSwim did not make itself. That includes
/// assistive tools such as On-Screen Keyboard. It looks at nothing else, and keeps and sends nothing.
/// </summary>
public sealed class InputWatcher : IDisposable
{
    private const int KeyboardHook = 13, MouseHook = 14, KeyDown = 0x100, SystemKeyDown = 0x104, MouseMove = 0x200, VkEscape = 0x1B;
    private const uint Quit = 0x12, Ping = 0x8000, Timer = 0x113, LookEveryMs = 40;
    private const int MovedPixels = 15;

    /// <summary>After the person clicks Go or Yes, their hand is still on the mouse.</summary>
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(1);

    private readonly Action _stop;
    private readonly Action<int> _alive;
    private readonly HookProc _key, _mouse; // Kept here so they are not cleaned up while Windows still calls them.
    private readonly ManualResetEventSlim _ready = new();
    private uint _thread;
    private bool _hooked;
    private volatile bool _asking;
    private long _settledAt = Environment.TickCount64 + (long)Settle.TotalMilliseconds;
    private Native.Point _anchor; // Where the pointer should be.
    private bool _wasAway;

    /// <param name="stop">Called on the hook's own thread, so it must be quick.</param>
    /// <param name="alive">Called with the number given to <see cref="AskIfAlive"/>, from the thread that hears the input.</param>
    public InputWatcher(Action stop, Action<int> alive)
    {
        (_stop, _alive, _key, _mouse) = (stop, alive, OnKey, OnMouse);
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "input" }.Start();
        _ready.Wait();
        if (!_hooked) throw new InvalidOperationException("Windows did not let LocalSwim watch for Stop.");
    }

    public void AskIfAlive(int number) => PostThreadMessageW(_thread, Ping, number, 0);

    /// <summary>While a question is open, the person needs the mouse and keyboard to answer it.</summary>
    public void Asking(bool asking)
    {
        if (!asking) Interlocked.Exchange(ref _settledAt, Environment.TickCount64 + (long)Settle.TotalMilliseconds);
        _asking = asking;
    }

    private void Run()
    {
        _thread = Native.GetCurrentThreadId();
        Native.GetCursorPos(out _anchor);
        PeekMessageW(out _, 0, 0, 0, 0); // Gives this thread a message queue.
        var module = GetModuleHandleW(null);
        var key = SetWindowsHookExW(KeyboardHook, _key, module, 0);
        var mouse = SetWindowsHookExW(MouseHook, _mouse, module, 0);
        _hooked = key != 0 && mouse != 0;
        _ready.Set();
        SetTimer(0, 0, LookEveryMs, 0);
        while (_hooked && GetMessageW(out var message, 0, 0, 0) > 0)
        {
            if (message.Id == Ping) _alive((int)message.W);
            else if (message.Id == Timer) Look();
        }
        if (key != 0) UnhookWindowsHookEx(key);
        if (mouse != 0) UnhookWindowsHookEx(mouse);
    }

    private nint OnKey(int code, nint kind, nint data)
    {
        if (code >= 0 && kind is KeyDown or SystemKeyDown && !_asking)
        {
            var key = Marshal.PtrToStructure<KeyEvent>(data);
            if (key.Vk == VkEscape && key.Extra != SafeInput.Tag) _stop();
        }
        return CallNextHookEx(0, code, kind, data);
    }

    private nint OnMouse(int code, nint kind, nint data)
    {
        if (code >= 0 && kind == MouseMove)
        {
            var mouse = Marshal.PtrToStructure<MouseEvent>(data);
            if (mouse.Extra == SafeInput.Tag || !Watching) _anchor = mouse.At;
            else if (IsAway(mouse.At)) _stop();
        }
        return CallNextHookEx(0, code, kind, data);
    }

    /// <summary>
    /// Some tools place the pointer without a mouse movement, and Windows doesn't report that. So this also looks where the
    /// pointer is. It must be away twice in a row, because our own movement is reported just before the pointer arrives.
    /// </summary>
    private void Look()
    {
        if (!Native.GetCursorPos(out var now)) return;
        if (!Watching) _anchor = now;
        var away = IsAway(now);
        if (away && _wasAway) _stop();
        _wasAway = away;
    }

    private bool Watching => !_asking && Environment.TickCount64 >= Interlocked.Read(ref _settledAt);
    private bool IsAway(Native.Point at) => Math.Abs(at.X - _anchor.X) > MovedPixels || Math.Abs(at.Y - _anchor.Y) > MovedPixels;

    public void Dispose() => PostThreadMessageW(_thread, Quit, 0, 0);

    private delegate nint HookProc(int code, nint kind, nint data);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyEvent { public uint Vk, Scan, Flags, Time; public nint Extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseEvent { public Native.Point At; public uint Data, Flags, Time; public nint Extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message { public nint Window; public uint Id; public nint W, L; public uint Time; public Native.Point At; public uint Private; }

    [DllImport("user32.dll", SetLastError = true)] private static extern nint SetWindowsHookExW(int kind, HookProc call, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint kind, nint data);
    [DllImport("user32.dll")] private static extern nuint SetTimer(nint window, nuint id, uint milliseconds, nint call);
    [DllImport("user32.dll")] private static extern int GetMessageW(out Message message, nint window, uint first, uint last);
    [DllImport("user32.dll")] private static extern bool PeekMessageW(out Message message, nint window, uint first, uint last, uint remove);
    [DllImport("user32.dll")] private static extern bool PostThreadMessageW(uint thread, uint message, nint w, nint l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandleW(string? name);
}
