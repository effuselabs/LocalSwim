namespace LocalSwim.Core;

/// <summary>The user's own folders. Each system says where they are, because people and OneDrive move them.</summary>
/// <param name="known">Names people use, such as "Documents", and where each one is. The first is where new files go.</param>
public sealed class Places(IReadOnlyList<KeyValuePair<string, string>> known) : IPlaces
{
    /// <param name="downloads">Where downloads go, when the system can say. .NET has no name for it.</param>
    public static Places OfThisUser(string? downloads = null)
    {
        static string At(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);
        var home = At(Environment.SpecialFolder.UserProfile);
        return new([.. new KeyValuePair<string, string>[]
        {
            new("Documents", At(Environment.SpecialFolder.MyDocuments)),
            new("Desktop", At(Environment.SpecialFolder.DesktopDirectory)),
            new("Downloads", downloads ?? Path.Combine(home, "Downloads")),
            new("Pictures", At(Environment.SpecialFolder.MyPictures)),
            new("Music", At(Environment.SpecialFolder.MyMusic)),
            new("Videos", At(Environment.SpecialFolder.MyVideos)),
        }.Where(p => p.Value.Length > 0)]);
    }

    public IReadOnlyList<string> Usual { get; } = [.. known.Take(3).Select(p => p.Value)];

    public string? Named(string name)
    {
        foreach (var (key, path) in known)
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) return FolderExists(path) ? path : null;
        if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(['\\', '/', ':']) >= 0) return null;
        var inside = Usual.Select(folder => Path.Combine(folder, name)).Where(FolderExists).Distinct().ToList();
        return inside.Count == 1 ? inside[0] : null;
    }

    public bool FolderExists(string path) => Directory.Exists(path);

    public IReadOnlyList<string> FilesIn(string folder)
    {
        try { return [.. Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)!)]; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }
}
