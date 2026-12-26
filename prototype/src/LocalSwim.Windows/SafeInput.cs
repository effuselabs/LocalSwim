using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>
/// Sends keys and clicks in small steps. Every key goes down and up in the same call,
/// so stopping at any moment can't leave a key or button held.
/// </summary>
internal static class SafeInput
{
    public const ushort Enter = 0x0D, Escape = 0x1B, End = 0x23, F2 = 0x71, Control = 0x11;

    private const uint KeyUp = 0x2, Unicode = 0x4, LeftDown = 0x2, LeftUp = 0x4;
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
            Native.SetCursorPos(x, y);
            Native.GetCursorPos(out _expected);
        }
        Send(Mouse(LeftDown), Mouse(LeftUp));
    }

    public static void Nudge() => Send(Mouse(0));

    private static Native.Input Key(ushort vk, char character, uint flags) => new()
    {
        Type = 1,
        Data = new() { Key = new() { Vk = vk, Scan = character, Flags = flags } },
    };

    private static Native.Input Mouse(uint flags) => new() { Type = 0, Data = new() { Mouse = new() { Flags = flags } } };

    private static void Send(params Native.Input[] inputs)
    {
        if (Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.Input>()) != inputs.Length)
            throw new InvalidOperationException("Windows refused the input. The window may be running as administrator.");
    }
}
