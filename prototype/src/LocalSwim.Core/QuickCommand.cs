using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LocalSwim.Core;

/// <summary>
/// A request simple enough to carry out without a model: open a listed app, go to an address, or search the web or YouTube.
/// The whole request has to match. Anything else, such as "open Calculator and add 2 and 2", goes to the step loop.
/// </summary>
public sealed partial record QuickCommand(ActionKind Kind, string Argument, string Label)
{
    public const string WebSearch = "https://duckduckgo.com/?q=", YouTubeSearch = "https://www.youtube.com/results?search_query=";

    /// <summary>Null when the request needs the model.</summary>
    public static QuickCommand? Parse(string request, Platform platform)
    {
        var text = request.Trim().TrimEnd('.').TrimEnd();

        if (YouTubePattern().Match(text) is { Success: true } video) return Search("YouTube", YouTubeSearch, video);
        if (WebPattern().Match(text) is { Success: true } web) return Search("the web", WebSearch, web);

        // Only "go to" and "visit" lead to a site. "Open notes.md" means a file, and .md is also a web ending.
        if (SitePattern().Match(text) is { Success: true } site)
        {
            var typed = site.Groups["site"].Value;
            var address = typed.Contains("://", StringComparison.Ordinal) ? typed : "https://" + typed;
            return new(ActionKind.OpenUrl, address, $"Open the web page {address}");
        }

        if (OpenPattern().Match(text) is { Success: true } open
            && platform.Apps.FirstOrDefault(a => a.Equals(open.Groups["app"].Value, StringComparison.OrdinalIgnoreCase)) is { } app)
            return new(ActionKind.OpenApp, app, $"Open {app}");
        return null;
    }

    private static QuickCommand? Search(string place, string address, Match match)
    {
        var words = match.Groups["words"].Value.Trim().Trim('"').Trim();
        return words.Length == 0 ? null
            : new(ActionKind.OpenUrl, address + Uri.EscapeDataString(words), $"Search {place} for \"{words}\"");
    }

    /// <summary>Acts once. A single step that didn't work is reported, never repeated.</summary>
    public RunResult Run(IDesktop desktop, Action<string> log, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        RunResult End(Outcome outcome, string message, string result)
        {
            log($"1. {Label}: {result} (no model)");
            return new(outcome, message, [new(1, Label, result, 0, clock.Elapsed.TotalMilliseconds, 0)]);
        }

        try
        {
            stop.ThrowIfCancellationRequested();
            var result = desktop.Act(new Option(1, Kind, Label, Argument: Argument), "", stop);
            return result.Ok
                ? End(Outcome.Done, "Finished and checked.", "ok: " + result.Detail)
                : End(Outcome.Failed, $"This did not work: {Label}. Reason: {result.Detail}.", "failed: " + result.Detail);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return End(Outcome.Stopped, $"Stopped by you during {Label}, which may be partly done.", "stopped part way");
        }
    }

    [GeneratedRegex(@"^search\s+youtube\s+for\s+(?<words>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex YouTubePattern();

    [GeneratedRegex(@"^search\s+the\s+web\s+for\s+(?<words>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex WebPattern();

    [GeneratedRegex(@"^(?:go\s+to|visit)\s+(?<site>(?:https?://)?(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\.)+[a-z]{2,}(?:/\S*)?)$", RegexOptions.IgnoreCase)]
    private static partial Regex SitePattern();

    [GeneratedRegex(@"^(?:open|start|launch)\s+(?:the\s+)?(?<app>.+?)(?:\s+app)?$", RegexOptions.IgnoreCase)]
    private static partial Regex OpenPattern();
}
