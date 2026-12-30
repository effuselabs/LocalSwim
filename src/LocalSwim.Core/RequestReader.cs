using System.Text.RegularExpressions;

namespace LocalSwim.Core;

public enum FoundAs { Text, File, Folder }

/// <summary>Words the model pointed at in the request, and what it thinks they are.</summary>
public sealed record Found(string Words, FoundAs As);

/// <summary>Points at the words in a request that name a file or folder, or that have to be typed.</summary>
public interface IFinder
{
    Task<IReadOnlyList<Found>> FindAsync(string request, CancellationToken stop);
}

/// <summary>What the reader needs to know about the files on this computer.</summary>
public interface IPlaces
{
    /// <summary>The folders that a file with no folder is looked for in. New files go in the first.</summary>
    IReadOnlyList<string> Usual { get; }

    /// <summary>The full path of a folder known by name, such as "Documents". Null when there is none, or more than one.</summary>
    string? Named(string name);

    bool FolderExists(string path);

    /// <summary>File names in a folder, without the path. Empty when it can't be read.</summary>
    IReadOnlyList<string> FilesIn(string folder);
}

/// <summary>One thing LocalSwim will use: the person's words, and what they became.</summary>
public sealed record Meaning(string Words, string Value, FoundAs As);

/// <param name="Request">The request with every value written out in full, in quotes. The step loop works from this.</param>
/// <param name="Values">What to show the person.</param>
/// <param name="NeedsConfirming">True when LocalSwim worked anything out that the person did not put in quotes.</param>
/// <param name="Problem">Why it can't start, in words for the person. Null when it can.</param>
public sealed record Understanding(string Request, IReadOnlyList<Meaning> Values, bool NeedsConfirming, string? Problem = null);

/// <summary>
/// Turns ordinary wording into a request with every value in quotes. The model only points at words. Code checks that
/// they are really in the request, and works out the full paths. It runs before any window or file is read, so nothing
/// on screen can influence it.
/// </summary>
public sealed partial class RequestReader(IFinder finder, IPlaces places)
{
    private sealed record Span(int Start, int End, string Words, FoundAs As, bool Quoted);

    public async Task<Understanding> ReadAsync(string text, CancellationToken stop)
    {
        var (spans, ask) = Locate(text, await finder.FindAsync(text, stop));
        try { return Write(text, spans, ask); }
        catch (UnclearException e) { return new(text, [], true, e.Message); }
    }

    /// <summary>
    /// Keeps only words that are really in the request. The person's own quotes always win, then folders that exist
    /// on disk, then the model. File names the model overlooked are added last.
    /// </summary>
    private (List<Span> Spans, bool Ask) Locate(string text, IReadOnlyList<Found> found)
    {
        var spans = QuotedPattern().Matches(text)
            .Select(m => new Span(m.Index, m.Index + m.Length, m.Groups[1].Value, GuessKind(m.Groups[1].Value), Quoted: true)).ToList();
        var addresses = AddressPattern().Matches(text).Select(m => (m.Index, End: m.Index + m.Length)).ToList();
        var ask = false;
        bool Free(int start, int end) => !spans.Any(s => start < s.End && s.Start < end) && !addresses.Any(a => start < a.End && a.Index < end);

        foreach (Match drive in DrivePattern().Matches(text))
        {
            if (LongestFolder(text, drive.Index) is not { } folder) continue;
            if (UnquotedFileEnd(text, folder) is { } fileEnd && Free(drive.Index, fileEnd))
                spans.Add(new(drive.Index, fileEnd, text[drive.Index..fileEnd], FoundAs.File, Quoted: false));
            else if ((folder == text.Length || text[folder] is not ('/' or '\\') || folder + 1 >= text.Length || char.IsWhiteSpace(text[folder + 1]))
                && Free(drive.Index, folder))
                spans.Add(new(drive.Index, folder, text[drive.Index..folder], FoundAs.Folder, Quoted: false));
        }

        var from = 0;
        var kind = FoundAs.Text;
        foreach (var item in addresses.Count > 0 ? WithoutLabels(found) : found)
        {
            var words = Unwrap(item.Words);
            if (words.Length == 0) continue;
            if (item.As != kind) (kind, from) = (item.As, 0); // Words are listed in order within each kind.
            if (Find(text, words, from) is not { } start) continue;
            var end = start + words.Length;
            from = end;
            if (item.As == FoundAs.Text)
            {
                // Small models tend to keep the instruction: "Type buy milk", or all of "Start Notepad please".
                if (start == 0 && end >= text.TrimEnd(' ', '.', '!', '?').Length && Verb().Match(text) is not { Success: true }) continue;
                if (start == 0 || text[..start].TrimEnd().EndsWith('.')) start += Verb().Match(text[start..end]).Length;
                if (start == end) continue;
            }
            if (addresses.Any(a => start < a.End && a.Index < end)) continue;

            var matched = text[start..end];
            var overlaps = spans.Where(s => start < s.End && s.Start < end).ToList();
            if (overlaps.Count == 0)
            {
                spans.Add(new(start, end, matched, FileName().Match(text, start, end - start).Length == end - start ? FoundAs.File : item.As, Quoted: false));
            }
            else if (overlaps.Count == 1 && overlaps[0].Quoted
                && (overlaps[0].Words == matched
                    || (item.As == FoundAs.Text && start == overlaps[0].Start + 1 && end <= overlaps[0].End - 1 && !HasWord(text[end..(overlaps[0].End - 1)]))))
            {
                var span = overlaps[0];
                if (span.Words == matched && GuessKind(span.Words) == FoundAs.Text)
                    spans[spans.IndexOf(span)] = span with { As = item.As };
                else if (item.As == FoundAs.File && Request.LooksLikePath(span.Words) && !places.FolderExists(Request.TrimSlash(span.Words))
                    && span.Words == matched)
                    spans[spans.IndexOf(span)] = span with { As = FoundAs.File };
            }
            else if (item.As == FoundAs.File && overlaps.Count == 1 && overlaps[0].Quoted)
            {
                var span = overlaps[0];
                if (Request.LooksLikePath(span.Words) && !places.FolderExists(Request.TrimSlash(span.Words))
                    && string.Equals(Request.FileNameOf(span.Words), matched, StringComparison.Ordinal))
                    spans[spans.IndexOf(span)] = span with { As = FoundAs.File };
            }
            else if (item.As == FoundAs.Text && addresses.Count == 0)
            {
                if (overlaps.Any(s => s.As != FoundAs.Text || !s.Quoted || start > s.Start || end < s.End))
                {
                    if (overlaps.Any(s => s.Quoted)) ask = true;
                }
                else if (HasWord(text[overlaps.Min(s => s.End)..end]))
                {
                    spans.RemoveAll(overlaps.Contains);
                    spans.Add(new(start, end, matched, FoundAs.Text, Quoted: false));
                }
            }
        }

        var ordered = spans.OrderBy(s => s.Start).ToList();
        for (var i = ordered.Count - 2; i >= 0; i--)
        {
            var (left, right) = (ordered[i], ordered[i + 1]);
            if (!left.Quoted && !right.Quoted && left.As == FoundAs.Folder && right.As == FoundAs.File
                && left.End + 1 == right.Start && text[left.End] is '/' or '\\')
            {
                ordered[i] = new(left.Start, right.End, text[left.Start..right.End], FoundAs.File, Quoted: false);
                ordered.RemoveAt(i + 1);
            }
        }
        spans = ordered;

        foreach (Match name in FileName().Matches(text))
            if (Free(name.Index, name.Index + name.Length))
                spans.Add(new(name.Index, name.Index + name.Length, name.Value, FoundAs.File, Quoted: false));
        return ([.. spans.OrderBy(s => s.Start)], ask);
    }

    private static string Unwrap(string raw)
    {
        var s = raw.Trim();
        return s.Length >= 2 && s[0] == '"' && s[^1] == '"' && s.IndexOf('"', 1, s.Length - 2) < 0
            ? s[1..^1].Trim()
            : s;
    }

    private static bool HasWord(string text) => text.Any(char.IsLetterOrDigit);

    private static int? UnquotedFileEnd(string text, int folderEnd)
    {
        if (folderEnd >= text.Length || text[folderEnd] is not ('/' or '\\')) return null;
        var end = folderEnd + 1;
        while (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] != '"')
            end++;
        while (end > folderEnd + 1 && text[end - 1] is '.' or ',' or '!' or '?' or ')' or ';' or ':')
            end--;
        if (end <= folderEnd + 1) return null;
        var name = text[(folderEnd + 1)..end];
        if (name.IndexOfAny(['/', '\\']) >= 0 || !Path.HasExtension(name)) return null;
        return end;
    }

    /// <summary>
    /// A small model can give "City is Brandon", or a whole list of those, as one value for a web form. Only a repeated
    /// "... is ..." counts, so a single sentence that happens to contain "is" stays whole.
    /// </summary>
    private static IEnumerable<Found> WithoutLabels(IReadOnlyList<Found> found)
    {
        var parts = found.Select(f => (Found: f, Labelled: f.As == FoundAs.Text ? LabelledValue().Matches(f.Words).ToList() : [])).ToList();
        return parts.Sum(p => p.Labelled.Count) < 2 ? found
            : parts.SelectMany(p => p.Labelled.Count == 0 ? [p.Found] : p.Labelled.Select(m => new Found(m.Groups[1].Value, FoundAs.Text)));
    }

    /// <summary>Where a folder's path ends in a sentence. Paths can hold spaces, so the disk decides.</summary>
    private int? LongestFolder(string text, int start)
    {
        for (var end = text.Length; end > start + 3; end--)
            if (IsEdge(text, end - 1, end) && !char.IsWhiteSpace(text[end - 1]) && text[start..end].IndexOf('"') < 0
                && places.FolderExists(text[start..end].TrimEnd('.', ','))) return start + text[start..end].TrimEnd('.', ',').Length;
        return null;
    }

    /// <summary>Looks onward from the last match first, because the model lists words in order. Whole words only.</summary>
    private static int? Find(string text, string words, int from)
    {
        foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
            foreach (var begin in from > 0 ? new[] { from, 0 } : [0])
                for (var at = text.IndexOf(words, begin, comparison); at >= 0; at = text.IndexOf(words, at + 1, comparison))
                    if (IsEdge(text, at - 1, at) && IsEdge(text, at + words.Length - 1, at + words.Length))
                        return at;
        return null;
    }

    private static bool IsEdge(string text, int left, int right) =>
        left < 0 || right >= text.Length || !(char.IsLetterOrDigit(text[left]) && char.IsLetterOrDigit(text[right]));

    /// <summary>What a value plainly is, whatever the model thinks. Text means that it could be anything.</summary>
    private FoundAs GuessKind(string value)
    {
        if (!Request.LooksLikePath(value))
            return FileName().Match(value).Length == value.Length ? FoundAs.File : FoundAs.Text;
        var trimmed = Request.TrimSlash(value);
        if (places.FolderExists(trimmed)) return FoundAs.Folder;
        return Path.HasExtension(Request.FileNameOf(trimmed)) ? FoundAs.File : FoundAs.Folder;
    }

    private Understanding Write(string text, List<Span> spans, bool ask)
    {
        var folders = spans.Where(s => s.As == FoundAs.Folder).ToList();
        var files = spans.Where(s => s.As == FoundAs.File).ToList();
        var hasText = spans.Any(s => s.As == FoundAs.Text);
        var values = new Dictionary<Span, string>();
        var after = "";
        Meaning? extra = null;

        foreach (var span in spans.Where(s => s.As == FoundAs.Text)) values[span] = span.Words;

        if (files.Count == 2 && !hasText)
        {
            var (folder, from, to) = ReadRename(files, folders);
            values[from.Span] = from.Name;
            values[to.Span] = to.Name;
            if (folders.Count == 1) values[folders[0]] = folder;
            else
            {
                after = $" The folder is \"{folder}\".";
                extra = new(Path.GetFileName(folder), folder, FoundAs.Folder);
            }
        }
        else if (files.Count == 1)
        {
            // The folder becomes part of the file's full path, so it is not a value of its own.
            values[files[0]] = FullPath(files[0], folders);
        }
        else
        {
            foreach (var file in files)
            {
                if (Request.LooksLikePath(file.Words)) CheckParentExists(file.Words);
                values[file] = file.Words;
            }
            foreach (var folder in folders) values[folder] = FolderPath(folder);
        }

        var written = new System.Text.StringBuilder();
        var at = 0;
        foreach (var (span, value) in values.OrderBy(v => v.Key.Start))
        {
            written.Append(text, at, span.Start - at).Append('"').Append(value).Append('"');
            at = span.End;
        }
        written.Append(text, at, text.Length - at).Append(after);

        var meanings = values.OrderBy(v => v.Key.Start).Select(v => new Meaning(v.Key.Words, v.Value, v.Key.As)).ToList();
        if (extra is not null) meanings.Add(extra);
        return new(written.ToString(), meanings, ask || extra is not null || values.Any(v => !v.Key.Quoted || v.Key.Words != v.Value));
    }

    private string FullPath(Span file, List<Span> folders)
    {
        if (folders.Count > 1) throw new UnclearException("The request names more than one folder. Say which one the file goes in.");
        if (Request.LooksLikePath(file.Words))
        {
            CheckParentExists(file.Words);
            return file.Quoted || Path.HasExtension(Request.FileNameOf(file.Words)) ? file.Words : file.Words + ".txt";
        }
        var name = CheckName(file.Words);
        if (!Path.HasExtension(name)) name += ".txt";
        var folder = folders.Count == 1 ? FolderPath(folders[0])
            : places.Usual.Count > 0 ? places.Usual[0] : throw new UnclearException("Say which folder the file goes in.");
        return Path.Combine(folder, name);
    }

    private (string Folder, (Span Span, string Name) From, (Span Span, string Name) To) ReadRename(List<Span> files, List<Span> folders)
    {
        if (folders.Count > 1) throw new UnclearException("The request names more than one folder. Say which one the file is in.");
        var names = files.Select(f => (Span: f, Name: CheckName(Request.LooksLikePath(f.Words) ? Request.FileNameOf(f.Words) : f.Words))).ToList();
        var given = folders.Count == 1 ? FolderPath(folders[0])
            : files.Where(f => Request.LooksLikePath(f.Words)).Select(f => Request.ParentOf(f.Words)).FirstOrDefault(f => f is not null);
        if (given is not null && !places.FolderExists(given))
            throw new UnclearException($"There is no folder \"{given}\".");

        // Which of the two is on disk says which is the old name, whatever order the person wrote them in.
        var matches = new List<(string Folder, int Old, string Real)>();
        foreach (var folder in given is null ? places.Usual : [given])
            for (var i = 0; i < 2; i++)
                if (Match(folder, names[i].Name) is { } real) matches.Add((folder, i, real));

        if (matches.Count == 0)
            throw new UnclearException($"There is no file called \"{names[0].Name}\" in {(given is null ? "your usual folders. Say which folder it is in" : $"\"{given}\"")}.");
        if (matches.Count > 1)
            throw new UnclearException(matches.Select(m => m.Old).Distinct().Count() > 1
                ? $"Both \"{names[0].Name}\" and \"{names[1].Name}\" already exist, so nothing was renamed."
                : $"There is more than one file called \"{names[matches[0].Old].Name}\". Say which folder it is in.");

        var (found, old, realName) = matches[0];
        var (oldSpan, newSpan) = (names[old].Span, names[1 - old]);
        var newName = Path.HasExtension(newSpan.Name) ? newSpan.Name : newSpan.Name + Path.GetExtension(realName);
        return (found, (oldSpan, realName), (newSpan.Span, newName));
    }

    /// <summary>The file's real name. A name given without its extension counts only if one file fits.</summary>
    private string? Match(string folder, string name)
    {
        var files = places.FilesIn(folder);
        if (files.FirstOrDefault(f => string.Equals(f, name, StringComparison.OrdinalIgnoreCase)) is { } exact) return exact;
        var close = Path.HasExtension(name) ? []
            : files.Where(f => string.Equals(Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase)).ToList();
        return close.Count == 1 ? close[0] : null;
    }

    private string FolderPath(Span folder)
    {
        if (Request.LooksLikePath(folder.Words))
        {
            var path = Request.TrimSlash(folder.Words);
            return places.FolderExists(path) ? path : throw new UnclearException($"There is no folder \"{path}\".");
        }
        var name = FolderWords().Replace(folder.Words, "").Trim();
        return places.Named(name)
            ?? throw new UnclearException($"LocalSwim can't tell which folder \"{folder.Words}\" is. Give its full path.");
    }

    private void CheckParentExists(string path)
    {
        var parent = Request.ParentOf(path);
        if (parent is null || !places.FolderExists(parent))
            throw new UnclearException($"There is no folder \"{parent ?? path}\".");
    }

    private static string CheckName(string name) =>
        name is "." or ".." || name.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|']) >= 0 || name.Any(char.IsControl)
            ? throw new UnclearException($"\"{name}\" can't be used as a file name.") : name;

    private sealed class UnclearException(string message) : Exception(message);

    [GeneratedRegex("\"([^\"]+)\"")] private static partial Regex QuotedPattern();
    [GeneratedRegex(@"(?<![\w""])(?:[A-Za-z]:\\|/)(?=\w)")] private static partial Regex DrivePattern();

    [GeneratedRegex(@"(?:^|,\s*|\s)(?:and\s+)?[\w ]{1,30}? is (.+?)(?=(?:,|\s+and)\s+(?:and\s+)?[\w ]{1,30}? is |$)")]
    private static partial Regex LabelledValue();

    /// <summary>One word ending like a common document. Names with spaces are left to the model.</summary>
    [GeneratedRegex(@"(?<![\w@.\\/-])[\w][\w.-]*\.(?:txt|md|csv|pdf|docx?|xlsx?|pptx?|rtf|odt|png|jpe?g|gif|html?|json|log|zip)\b(?![\\/@-])", RegexOptions.IgnoreCase)]
    private static partial Regex FileName();
    [GeneratedRegex(@"https?://[^\s""]+")] private static partial Regex AddressPattern();
    [GeneratedRegex(@"^(please\s+)?(type|write|enter|jot down|note down|note that|note)\b[:\s]*", RegexOptions.IgnoreCase)] private static partial Regex Verb();
    [GeneratedRegex(@"^(my|the)\s+|\s+(folder|directory)$", RegexOptions.IgnoreCase)] private static partial Regex FolderWords();
}
