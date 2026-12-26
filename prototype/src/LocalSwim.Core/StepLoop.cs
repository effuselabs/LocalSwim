using System.Diagnostics;

namespace LocalSwim.Core;

public enum Outcome { Done, Stopped, NeedsUser, Failed }

public sealed record StepRecord(int Number, string Action, string Result, double ModelMs, double ActMs, int Options);

public sealed record RunResult(Outcome Outcome, string Message, IReadOnlyList<StepRecord> Steps)
{
    /// <summary>True when nothing is left half done, so another way may be tried.</summary>
    public bool Stuck { get; init; }

    /// <summary>The last action that was tried. Empty when there was none.</summary>
    public string LastKey { get; init; } = "";
}

/// <summary>Read the window, pick, check the rules, check the target, act, check the result. Repeat.</summary>
public sealed class StepLoop(IDesktop desktop, IPicker picker, IApprover approver, Action<string> log)
{
    public const int MaxSteps = 15;
    private const int MaxBadPicks = 3;

    public async Task<RunResult> RunAsync(string requestText, CancellationToken stop, IReadOnlyList<string>? notes = null, IReadOnlySet<string>? banned = null)
    {
        var request = new Request(requestText);
        var steps = new List<StepRecord>();
        var history = new List<string>();
        var finished = new HashSet<string>(banned ?? new HashSet<string>());
        var lastKey = "";
        var unused = request.Quoted.ToList();
        var note = "";
        var badPicks = 0;

        RunResult End(Outcome outcome, string message, bool stuck = false)
        {
            var changed = steps.Where(s => s.Result.StartsWith("ok", StringComparison.Ordinal)).Select(s => s.Action).ToList();
            if (outcome != Outcome.Done)
                message += changed.Count == 0 ? " No step was finished." : $" Already done: {string.Join("; ", changed)}.";
            return new(outcome, message, steps) { Stuck = stuck, LastKey = lastKey };
        }

        try
        {
            for (var number = 1; number <= MaxSteps; number++)
            {
                stop.ThrowIfCancellationRequested();
                var screen = desktop.Observe(stop);
                var options = OptionBuilder.Build(request, screen, unused, finished, desktop.FileExists, desktop.Platform);

                var clock = Stopwatch.StartNew();
                var choice = await picker.PickAsync(request.Text, screen, options, history, unused, notes ?? [], stop);
                stop.ThrowIfCancellationRequested();

                var option = options.FirstOrDefault(o => o.Number == choice.Number);
                var text = choice.Text;
                var noValueFits = false;
                if (option?.Values is { Count: > 0 })
                {
                    text = await picker.PickValueAsync(request.Text, option, history, stop) ?? "";
                    noValueFits = text.Length == 0;
                    stop.ThrowIfCancellationRequested();
                }
                var modelMs = clock.Elapsed.TotalMilliseconds;
                var label = option is null ? $"#{choice.Number}" : text.Length > 0 && option.Values is not null ? $"{option.Label}: \"{text}\"" : option.Label;
                void Record(string result, double actMs = 0)
                {
                    steps.Add(new(number, label, result, modelMs, actMs, options.Count));
                    log($"{number}. {label}: {result} (model {modelMs:F0} ms)");
                }

                // A bad pick changes nothing, so the model gets told why and picks again, a few times.
                bool BadPick(string why)
                {
                    Record("not done: " + why);
                    history.Add($"Refused: {why}");
                    return ++badPicks >= MaxBadPicks;
                }

                if (option is null)
                {
                    if (BadPick("that number is not on the list"))
                        return End(Outcome.Failed, "The model kept giving answers that are not on the list.", stuck: true);
                    continue;
                }

                if (noValueFits)
                {
                    // Not a mistake: a form can have fields the request says nothing about.
                    Record("left alone");
                    finished.Add(OptionBuilder.Key(option.Kind, option.Target, option.Argument));
                    history.Add($"{option.Label}: left alone, no value fits");
                    continue;
                }

                if (option.Kind == ActionKind.NoneOfThese)
                {
                    Record("stopped");
                    return End(Outcome.Failed, "Nothing on screen fits the request.", stuck: true);
                }
                if (option.Kind == ActionKind.AskUser)
                {
                    Record("stopped");
                    return End(Outcome.NeedsUser, "LocalSwim is not sure what to do next.", stuck: true);
                }
                if (option.Kind == ActionKind.Done)
                {
                    var missing = Missing(request, unused, note);
                    if (missing is null)
                    {
                        Record("ok, checked");
                        return End(Outcome.Done, "Finished and checked.");
                    }
                    if (BadPick(missing))
                        return End(Outcome.Failed, $"The model said it was finished, but {missing}.", stuck: true);
                    continue;
                }

                var decision = SafetyRules.Check(option, text, request, screen, desktop.FileExists);
                if (decision.Ruling == Ruling.Block)
                {
                    if (BadPick(decision.Reason))
                        return End(Outcome.Failed, $"The model kept picking blocked actions. {decision.Reason}.", stuck: true);
                    continue;
                }
                if (decision.Ruling == Ruling.Ask)
                {
                    if (!approver.Approve(label, option.Target?.Name ?? option.Argument, decision.Reason))
                    {
                        Record("not approved");
                        return End(Outcome.NeedsUser, $"This needs your approval: {label}. {decision.Reason}.");
                    }
                }

                stop.ThrowIfCancellationRequested();
                if (option.Target is not null && !desktop.StillThere(option.Target))
                {
                    if (BadPick("the screen changed before the action"))
                        return End(Outcome.Failed, "The window kept changing.", stuck: true);
                    continue;
                }

                lastKey = OptionBuilder.Key(option.Kind, option.Target, option.Argument);
                clock.Restart();
                ActionResult result;
                try
                {
                    result = desktop.Act(option, text, stop);
                    if (!result.Ok && !result.MayHaveHappened)
                    {
                        log($"   nothing changed ({result.Detail}), trying once more");
                        result = desktop.Act(option, text, stop);
                    }
                }
                catch (OperationCanceledException)
                {
                    Record("stopped part way", clock.Elapsed.TotalMilliseconds);
                    return End(Outcome.Stopped, $"Stopped by you during {label}, which may be partly done.");
                }
                Record((result.Ok ? "ok: " : "failed: ") + result.Detail, clock.Elapsed.TotalMilliseconds);

                if (!result.Ok)
                    return End(Outcome.Failed, $"This did not work: {label}. Reason: {result.Detail}." +
                        (result.MayHaveHappened ? " It may have partly happened, so it was not repeated." : ""), stuck: !result.MayHaveHappened);

                badPicks = 0;
                finished.Add(OptionBuilder.Key(option.Kind, option.Target, option.Argument));
                if (text.Length > 0) unused.Remove(text);
                if (option.Argument.Length > 0) unused.Remove(option.Argument);
                if (option.Kind == ActionKind.Rename)
                {
                    unused.Remove(option.Target!.Name);
                    // Both names are in the request, so without this the model could rename it straight back.
                    finished.Add(OptionBuilder.Key(option.Kind, option.Target with { Name = text }, option.Argument));
                }
                if (option.Kind == ActionKind.Type && screen.IsNote)
                {
                    note += text;
                    finished.Remove(OptionBuilder.Key(ActionKind.Save, null, "")); // The note changed, so it can be saved again.
                }
                history.Add(label);
            }
            return End(Outcome.Failed, $"Not finished after {MaxSteps} steps.", stuck: true);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return End(Outcome.Stopped, "Stopped by you.");
        }
        catch (PickerException e)
        {
            return End(Outcome.Failed, e.Message);
        }
    }

    /// <summary>
    /// "Done" is only accepted when every quoted value was used, every named file is on disk,
    /// and the last thing typed in a note is really in its file.
    /// </summary>
    private string? Missing(Request request, List<string> unused, string note)
    {
        if (unused.Count > 0) return $"\"{unused[0]}\" has not been used yet";
        var files = request.Quoted.Where(q => Request.LooksLikePath(q) && Path.HasExtension(q)).ToList();
        if (files.FirstOrDefault(f => !desktop.FileExists(f)) is { } missing) return $"the file \"{missing}\" is not there yet";
        return note.Length > 0 && files.Count > 0 && !files.Any(f => desktop.ReadFile(f)?.Contains(note) == true)
            ? "the note was changed after it was saved" : null;
    }
}

public sealed class PickerException(string message) : Exception(message);
