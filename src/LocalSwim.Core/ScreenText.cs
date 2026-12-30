using System.Globalization;
using System.Text;

namespace LocalSwim.Core;

/// <summary>
/// Keeps text read from the screen on one line and within a short limit before it enters prompts or UI messages.
/// User request values never pass through here.
/// </summary>
public static class ScreenText
{
    public const int DefaultLimit = 100;
    public const int DialogTextLimit = 500;

    public static string Clean(string? text, int limit = DefaultLimit)
    {
        if (string.IsNullOrEmpty(text)) return "";

        var builder = new StringBuilder(Math.Min(text.Length, limit));
        var pendingSpace = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = true;
                continue;
            }
            if (char.IsControl(ch) || CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.Format)
                continue;

            if (pendingSpace && builder.Length > 0) builder.Append(' ');
            pendingSpace = false;
            builder.Append(ch);
        }

        var result = builder.ToString();
        if (result.Length <= limit) return result;
        var cut = limit;
        if (cut > 0 && char.IsHighSurrogate(result[cut - 1])) cut--;
        return result[..cut].TrimEnd() + "...";
    }

    public static string OneLine(string? text) => Clean(text, int.MaxValue);

    public static string Name(string? name) => Clean(name) is { Length: > 0 } clean ? clean : "unnamed";
}
