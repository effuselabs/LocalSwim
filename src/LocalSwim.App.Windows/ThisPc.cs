using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LocalSwim.App.Windows;

/// <summary>Whether this PC can run the model at a useful speed. Asked before the big download.</summary>
internal static class ThisPc
{
    // The plan's minimum is 8 GB of graphics memory and 16 GB of memory. PCs report a little less than they are sold with.
    private const double GraphicsGB = 7.5, MemoryGB = 14;

    /// <summary>Null when it is suitable.</summary>
    public static string? Problem()
    {
        var (graphics, memory) = (GraphicsMemory() / 1024.0 / 1024 / 1024, Memory() / 1024.0 / 1024 / 1024);
        var missing = new List<string>();
        if (graphics < GraphicsGB) missing.Add($"a graphics card with 8 GB of its own memory (this PC has {graphics:0.#} GB)");
        if (memory < MemoryGB) missing.Add($"16 GB of memory (this PC has {memory:0.#} GB)");
        return missing.Count == 0 ? null : $"LocalSwim would be too slow on this PC. It needs {string.Join(" and ", missing)}. Nothing was downloaded.";
    }

    /// <summary>The largest card's own memory. Windows' usual answer stops at 4 GB, so this reads what the driver wrote down.</summary>
    private static long GraphicsMemory()
    {
        using var cards = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        long most = 0;
        foreach (var name in cards?.GetSubKeyNames() ?? [])
        {
            if (!int.TryParse(name, out _)) continue;
            try
            {
                using var card = cards!.OpenSubKey(name);
                most = Math.Max(most, card?.GetValue("HardwareInformation.qwMemorySize") switch
                {
                    long bytes => bytes,
                    byte[] { Length: 8 } bytes => BitConverter.ToInt64(bytes),
                    _ => 0,
                });
            }
            catch (System.Security.SecurityException) { }
        }
        return most;
    }

    private static ulong Memory()
    {
        var status = new Status { Length = (uint)Marshal.SizeOf<Status>() };
        return GlobalMemoryStatusEx(ref status) ? status.Total : 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Status { public uint Length, Load; public ulong Total, Free, TotalPage, FreePage, TotalVirtual, FreeVirtual, Extended; }

    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref Status status);
}
