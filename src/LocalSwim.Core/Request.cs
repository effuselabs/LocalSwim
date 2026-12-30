using System.Text.RegularExpressions;

namespace LocalSwim.Core;

/// <summary>The typed request, plus the exact values found in it.</summary>
public sealed partial class Request
{
    public Request(string text, IReadOnlyList<Meaning>? values = null)
    {
        Text = text;
        Values = values ?? [.. QuotedPattern().Matches(text).Select(m => new Meaning(m.Groups[1].Value, m.Groups[1].Value, InferKind(m.Groups[1].Value)))];
        Quoted = [.. Values.Select(v => v.Value)];
        Urls = [.. UrlPattern().Matches(text).Select(m => m.Value.TrimEnd('.', ',', ')'))];
    }

    public string Text { get; }
    public IReadOnlyList<Meaning> Values { get; }
    public IReadOnlyList<string> Quoted { get; }
    public IReadOnlyList<string> Urls { get; }
    public IEnumerable<string> Folders => Values.Where(v => v.As == FoundAs.Folder).Select(v => v.Value).Distinct();
    public IEnumerable<string> FilePaths => Values.Where(v => v.As == FoundAs.File && LooksLikePath(v.Value)).Select(v => v.Value).Distinct();

    public bool IsFilePath(string value) => Values.Any(v => v.Value == value && v.As == FoundAs.File && LooksLikePath(v.Value));
    public bool IsPathValue(string value) => Values.Any(v => v.Value == value && v.As is FoundAs.File or FoundAs.Folder && LooksLikePath(v.Value));

    /// <summary>LocalSwim only types words the user wrote. This is what stops a page from choosing the text.</summary>
    public bool Contains(string value) => value.Length > 0 && Text.Contains(value, StringComparison.Ordinal);

    /// <summary>Whether the person named this button or choice and that value has not been used yet.</summary>
    public bool Names(UiItem item, IReadOnlyCollection<string> unused) =>
        Quoted.Contains(item.Name, StringComparer.OrdinalIgnoreCase)
        && unused.Contains(item.Name, StringComparer.OrdinalIgnoreCase);

    public static bool LooksLikePath(string value) => PathPattern().IsMatch(value);

    internal static string TrimSlash(string path)
    {
        if (path.Length <= 1) return path;
        if (path.Length == 3 && path[1] == ':' && path[2] is '\\' or '/') return path;
        return path.TrimEnd('/', '\\');
    }

    internal static string? ParentOf(string path)
    {
        var trimmed = TrimSlash(path);
        var slash = trimmed.LastIndexOfAny(['/', '\\']);
        if (slash < 0) return null;
        if (slash == 0) return trimmed[..1];
        if (slash == 2 && trimmed[1] == ':') return trimmed[..3];
        return trimmed[..slash];
    }

    internal static string FileNameOf(string path)
    {
        var trimmed = TrimSlash(path);
        var slash = trimmed.LastIndexOfAny(['/', '\\']);
        return slash >= 0 ? trimmed[(slash + 1)..] : trimmed;
    }

    private static FoundAs InferKind(string value) => !LooksLikePath(value) ? FoundAs.Text
        : Path.HasExtension(FileNameOf(value)) ? FoundAs.File : FoundAs.Folder;

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex QuotedPattern();

    [GeneratedRegex(@"https?://[^\s""]+")]
    private static partial Regex UrlPattern();

    [GeneratedRegex(@"^([A-Za-z]:\\|/)")]
    private static partial Regex PathPattern();
}
