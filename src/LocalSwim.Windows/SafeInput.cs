using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>
/// Sends keys and clicks in small steps. Every key goes down and up in the same call,
/// so stopping at any moment can't leave a key or button held.
/// </summary>
internal static class SafeInput
{
    public const ushort Enter = 0x0D, Escape = 0x1B, End = 0x23, F2 = 0x71, Control = 0x11;

    /// <summary>Marks every key and click LocalSwim sends, so the watchdog can tell them from the person's.</summary>
    public const nint Tag = 0x4C53574D;

    private const uint KeyUp = 0x2, Unicode = 0x4, LeftDown = 0x2, LeftUp = 0x4, Move = 0x1, Absolute = 0x8000, WholeDesktop = 0x4000;
    private static readonly Lock Gate = new();
    private static Native.Point _expected;

    /// <summary>Where LocalSwim last left the pointer. Anywhere else means the person moved it.</summary>
    public static Native.Point ExpectedPointer { get { lock (Gate) return _expected; } }

    public static void RememberPointer()
    {
        lock (Gate) Native.GetCursorPos(out _expected);
    }

    /// <summary>Types one character at a time and gives up as soon as another window takes the focus.</summary>
    public static bool Type(string text, nint window, CancellationToken stop)
    {
        foreach (var character in text)
        {
            stop.ThrowIfCancellationRequested();
            if (Native.GetForegroundWindow() != window) return false;
            Send(Key(0, character, Unicode), Key(0, character, Unicode | KeyUp));
            Thread.Sleep(10);
        }
        return true;
    }

    public static void Press(ushort key, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        Send(Key(key, '\0', 0), Key(key, '\0', KeyUp));
    }

    public static void Chord(ushort modifier, ushort key, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        Send(Key(modifier, '\0', 0), Key(key, '\0', 0), Key(key, '\0', KeyUp), Key(modifier, '\0', KeyUp));
    }

    public static void Click(int x, int y, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        lock (Gate)
        {
            MoveTo(x, y);
            Native.GetCursorPos(out _expected);
        }
        stop.ThrowIfCancellationRequested();
        Send(Mouse(LeftDown), Mouse(LeftUp));
    }

    /// <summary>Moves the pointer as tagged input and waits for it to arrive.</summary>
    private static void MoveTo(int x, int y)
    {
        const int left = 76, top = 77, width = 78, height = 79;
        static int Scale(int value, int start, int size) => (int)Math.Round((value - start) * 65535.0 / Math.Max(1, size - 1));
        Send(Mouse(Move | Absolute | WholeDesktop, Scale(x, Native.GetSystemMetrics(left), Native.GetSystemMetrics(width)),
            Scale(y, Native.GetSystemMetrics(top), Native.GetSystemMetrics(height))));
        for (var i = 0; i < 20; i++)
        {
            Native.GetCursorPos(out var now);
            if (Math.Abs(now.X - x) <= 2 && Math.Abs(now.Y - y) <= 2) return;
            Thread.Sleep(5);
        }
        throw new InvalidOperationException("The pointer could not be moved to the control.");
    }

    /// <summary>Lets go of anything LocalSwim could have been holding when it was ended.</summary>
    public static void ReleaseEverything()
    {
        const int leftButton = 0x01;
        TryRelease(Control, Key(Control, '\0', KeyUp));
        TryRelease(leftButton, Mouse(LeftUp));
    }

    private static void TryRelease(int key, Native.Input up)
    {
        try
        {
            if ((Native.GetAsyncKeyState(key) & 0x8000) != 0)
                _ = Native.SendInput(1, [up], Marshal.SizeOf<Native.Input>());
        }
        catch { /* Releasing is a safety net and must never stop the caller. */ }
    }

    public static void Nudge() => Send(Mouse(0));

    private static Native.Input Key(ushort vk, char character, uint flags) => new()
    {
        Type = 1,
        Data = new() { Key = new() { Vk = vk, Scan = character, Flags = flags, Extra = Tag } },
    };

    private static Native.Input Mouse(uint flags, int x = 0, int y = 0) =>
        new() { Type = 0, Data = new() { Mouse = new() { X = x, Y = y, Flags = flags, Extra = Tag } } };

    private static void Send(params Native.Input[] inputs)
    {
        if (Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.Input>()) != inputs.Length)
            throw new InvalidOperationException("Windows refused the input. The window may be running as administrator.");
    }
}
