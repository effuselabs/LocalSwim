using System.Text.RegularExpressions;

namespace LocalSwim.Core;

/// <summary>Search words are the only thing LocalSwim sends to a website by itself, so code cleans them, not the model.</summary>
/// <param name="FromScreen">True when a word came from the screen and not from the person, so they must be asked.</param>
public sealed partial record SearchWords(string Text, bool FromScreen)
{
    private const int MaxWords = 12;

    public static SearchWords Clean(string written, string request, Screen screen, Platform platform)
    {
        var text = written;
        foreach (var value in new Request(request).Quoted) text = text.Replace(value, " ", StringComparison.OrdinalIgnoreCase);
        text = PrivatePattern().Replace(text, " ");
        var words = WordPattern().Matches(text).Select(m => m.Value).Take(MaxWords).ToList();

        var known = Words($"{request} {screen.App} {platform.Computer} {platform.NoteApp} {string.Join(' ', platform.Apps)}");
        var seen = Words(string.Join(' ', screen.Items.Select(i => $"{i.Name} {i.Value}").Prepend($"{screen.Title} {screen.Text}")));
        return new(string.Join(' ', words), Words(string.Join(' ', words)).Any(w => seen.Contains(w) && !known.Contains(w)));
    }

    private static HashSet<string> Words(string text) =>
        [.. WordPattern().Matches(text).Select(m => m.Value.ToLowerInvariant()).Where(w => w.Length > 2)];

    /// <summary>Web and email addresses, folder paths, file names, and numbers of five digits or more, also when spaced or dashed.</summary>
    [GeneratedRegex(@"https?://\S+|\S+@\S+|[A-Za-z]:\\\S*|(?<!\w)~?/\S+|[\w-]+\.[A-Za-z][A-Za-z0-9]{1,4}\b|\+?\d(?:[ ().-]?\d){4,}")]
    private static partial Regex PrivatePattern();

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:['’.-][\p{L}\p{N}]+)*")]
    private static partial Regex WordPattern();
}
