using System.Text.RegularExpressions;

namespace LocalSwim.Core;

/// <summary>The typed request, plus the exact values found in it.</summary>
public sealed partial class Request
{
    public Request(string text)
    {
        Text = text;
        Quoted = [.. QuotedPattern().Matches(text).Select(m => m.Groups[1].Value)];
        Urls = [.. UrlPattern().Matches(text).Select(m => m.Value.TrimEnd('.', ',', ')'))];
    }

    public string Text { get; }
    public IReadOnlyList<string> Quoted { get; }
    public IReadOnlyList<string> Urls { get; }

    /// <summary>LocalSwim only types words the user wrote. This is what stops a page from choosing the text.</summary>
    public bool Contains(string value) => value.Length > 0 && Text.Contains(value, StringComparison.Ordinal);

    /// <summary>Whether the person named this button or choice and that value has not been used yet.</summary>
    public bool Names(UiItem item, IReadOnlyCollection<string> unused) =>
        Quoted.Contains(item.Name, StringComparer.OrdinalIgnoreCase)
        && unused.Contains(item.Name, StringComparer.OrdinalIgnoreCase);

    public static bool LooksLikePath(string value) => PathPattern().IsMatch(value);

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex QuotedPattern();

    [GeneratedRegex(@"https?://[^\s""]+")]
    private static partial Regex UrlPattern();

    [GeneratedRegex(@"^([A-Za-z]:\\|/)")]
    private static partial Regex PathPattern();
}
