using System.Buffers;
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
        Span<char> buffer = stackalloc char[2];
        var span = text.AsSpan();
        while (!span.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(span, out var rune, out var consumed);
            span = span[Math.Max(consumed, 1)..];
            if (status != OperationStatus.Done) continue;

            if (Rune.IsWhiteSpace(rune))
            {
                pendingSpace = true;
                continue;
            }
            if (Rune.IsControl(rune)
                || Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format
                || rune.Value is >= 0xE0000 and <= 0xE007F)
                continue;

            var needSpace = pendingSpace && builder.Length > 0;
            var needed = (needSpace ? 1 : 0) + rune.Utf16SequenceLength;
            if (needed > limit - builder.Length)
                return builder.ToString().TrimEnd() + "...";

            if (needSpace) builder.Append(' ');
            pendingSpace = false;
            builder.Append(buffer[..rune.EncodeToUtf16(buffer)]);
        }

        return builder.ToString();
    }

    public static string OneLine(string? text) => Clean(text, int.MaxValue);

    public static string Name(string? name) => Clean(name) is { Length: > 0 } clean ? clean : "unnamed";
}
