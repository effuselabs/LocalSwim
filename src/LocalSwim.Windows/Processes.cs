using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>Keeps LocalSwim's own programs together, and apart from the apps it opens.</summary>
public static class Processes
{
    /// <summary>The controller's exit code when the watchdog ended it after the person's stop.</summary>
    public const int EndedByWatchdog = 77;

    /// <summary>Ends one program. Apps that it opened, and the work in them, stay open.</summary>
    public static void End(Process process, int code)
    {
        try { if (!TerminateProcess(process.Handle, (uint)code)) process.Kill(); }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { /* Already gone. */ }
    }

    /// <summary>Lets go of any key or button the controller was holding when it was ended.</summary>
    public static void ReleaseKeys() => SafeInput.ReleaseEverything();

    /// <summary>Stops programs we start from inheriting our private pipes, which would keep them open after we are gone.</summary>
    public static void KeepPipesPrivate()
    {
        foreach (var id in new[] { -10, -11, -12 }) SetHandleInformation(GetStdHandle(id), 1, 0);
    }

    /// <summary>From now on, Windows ends this program when we end, however that happens.</summary>
    /// <param name="alone">It may not start any other program.</param>
    public static void EndWithUs(Process process, bool alone = false)
    {
        ref var job = ref Jobs[alone ? 1 : 0];
        if (job == 0)
        {
            const int extendedLimits = 9;
            const uint killOnClose = 0x2000, notWhatItStarts = 0x1000, onlyOne = 0x8; // The apps LocalSwim opens must stay open.
            job = CreateJobObjectW(0, null);
            var limits = new ExtendedLimits { Basic = new() { Flags = killOnClose | (alone ? onlyOne : notWhatItStarts), ActiveProcesses = 1 } };
            if (job == 0 || !SetInformationJobObject(job, extendedLimits, ref limits, Marshal.SizeOf<ExtendedLimits>()))
                throw new InvalidOperationException("Windows could not tie LocalSwim's programs together.");
        }
        if (!AssignProcessToJobObject(job, process.Handle) && !process.HasExited)
            throw new InvalidOperationException("Windows could not tie LocalSwim's programs together.");
    }

    private static readonly nint[] Jobs = new nint[2]; // Never closed by us. Windows closes it when this program ends.

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public nuint MinimumSet, MaximumSet;
        public uint ActiveProcesses;
        public nuint Affinity;
        public uint Priority, Scheduling;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public ulong ReadCount, WriteCount, OtherCount, ReadBytes, WriteBytes, OtherBytes;
        public nuint ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
    }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool TerminateProcess(nint process, uint code);
    [DllImport("kernel32.dll")] private static extern nint GetStdHandle(int id);
    [DllImport("kernel32.dll")] private static extern bool SetHandleInformation(nint handle, uint mask, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint CreateJobObjectW(nint security, string? name);
    [DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(nint job, int kind, ref ExtendedLimits limits, int size);
    [DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(nint job, nint process);
}
