namespace LocalSwim.Core;

/// <summary>Finds help on the web. Each platform's layer does this through the browser.</summary>
public interface ISearcher
{
    /// <summary>The useful text of the results, or null when nothing could be read.</summary>
    Task<string?> SearchAsync(string words, CancellationToken stop);
}

/// <summary>
/// Works on a request like a patient helper: try, check, note what failed, look it up, and try another way.
/// After a few failed ways it stops and says plainly what it tried.
/// </summary>
public sealed class ProblemLoop(IDesktop desktop, IPicker picker, IApprover person, Action<string> log, ISearcher? searcher = null)
{
    public const int MaxWays = 3;
    private const int MaxAdvice = 3000;

    public async Task<RunResult> RunAsync(string requestText, CancellationToken stop)
    {
        var hasValues = new Request(requestText).Quoted.Count > 0;
        var steps = new List<StepRecord>();
        var failed = new List<string>();
        var banned = new HashSet<string>();
        var searches = new List<string>();
        var advice = "";
        bool? maySearch = null;

        RunResult End(RunResult last, Outcome outcome, string message) => last with { Outcome = outcome, Message = message, Steps = steps };

        while (true)
        {
            List<string> notes = [.. failed.Select(f => $"already tried, did not work: {f}")];
            if (advice.Length > 0) notes.Add($"from a web page, may be wrong: {advice}");
            var result = await new StepLoop(desktop, picker, person, log).RunAsync(requestText, stop, notes, banned);
            var before = steps.Count;
            steps.AddRange(result.Steps.Select(s => s with { Number = before + s.Number }));
            var worked = result.Steps.Where(s => s.Result.StartsWith("ok", StringComparison.Ordinal)).Select(s => s.Action).ToList();

            if (result.Outcome == Outcome.Done)
            {
                // Values in quotes are checked by code. For anything else, only the person can say whether it is fixed.
                if (hasValues) return End(result, Outcome.Done, result.Message);
                var isFixed = person.IsFixed(requestText);
                if (isFixed == true) return End(result, Outcome.Done, "Finished, and you said it worked.");
                if (isFixed is null) return End(result, Outcome.NeedsUser, $"LocalSwim did this but can't tell whether it worked: {Join(worked)}.");
            }
            // A step that may have half happened, a No from the person, a stop or a broken model all end the work.
            // So does a request with values that was partly done, because starting over could type or save something twice.
            else if (!result.Stuck || (hasValues && worked.Count > 0)) return End(result, result.Outcome, result.Message);

            failed.Add(worked.Count > 0 ? Join(worked) + (result.Outcome == Outcome.Done ? "" : $", then: {result.Message}") : result.Message);
            if (result.LastKey.Length > 0) banned.Add(result.LastKey);
            log($"Way {failed.Count} of {MaxWays} did not work.");
            if (failed.Count == MaxWays) return End(result, Outcome.Failed, Report(failed, searches));

            try
            {
                if (searcher is null || maySearch == false) continue;
                var screen = desktop.Observe(stop);
                var words = SearchWords.Clean(await picker.WriteSearchAsync(requestText, screen, failed, stop), requestText, screen, desktop.Platform);
                if (words.Text.Length == 0 || searches.Contains(words.Text)) continue;
                if (maySearch is null || words.FromScreen)
                {
                    var why = words.FromScreen ? "Some of these words come from your screen" : "This also allows its other searches for this job";
                    var yes = person.Approve($"Search the web for \"{words.Text}\"", "DuckDuckGo", why);
                    maySearch ??= yes;
                    if (!yes) continue;
                }
                log($"Searching the web for \"{words.Text}\".");
                searches.Add(words.Text);
                var found = await searcher.SearchAsync(words.Text, stop) ?? "";
                advice = found.Length > MaxAdvice ? found[..MaxAdvice] : found;
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return End(result, Outcome.Stopped, "Stopped by you.");
            }
            catch (PickerException e) { return End(result, Outcome.Failed, e.Message); }
        }
    }

    private static string Join(List<string> actions) => actions.Count == 0 ? "nothing" : string.Join("; ", actions);

    private static string Report(List<string> failed, List<string> searches) =>
        $"LocalSwim tried {failed.Count} ways and none of them worked.\n"
        + string.Join('\n', failed.Select((f, i) => $"{i + 1}. {f}"))
        + (searches.Count == 0 ? "" : $"\nIt searched the web for: {string.Join(", ", searches.Select(s => $"\"{s}\""))}.");
}
