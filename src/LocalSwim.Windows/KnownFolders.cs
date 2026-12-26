using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>Asks Windows where the Downloads folder is, because people move it and .NET has no name for it.</summary>
public static class KnownFolders
{
    private static readonly Guid DownloadsId = new("374DE290-123F-4565-9164-39C4925E467B");

    public static string? Downloads()
    {
        var code = SHGetKnownFolderPath(DownloadsId, 0, 0, out var path);
        try { return code == 0 ? Marshal.PtrToStringUni(path) : null; }
        finally { Marshal.FreeCoTaskMem(path); }
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid folder, uint flags, nint token, out nint path);
}
