using System.Diagnostics;

namespace LocalSwim.Core;

public enum Outcome { Done, Stopped, NeedsUser, Failed }

public sealed record StepRecord(int Number, string Action, string Result, double ModelMs, double ActMs, int Options);

public sealed record RunResult(Outcome Outcome, string Message, IReadOnlyList<StepRecord> Steps);

/// <summary>Read the window, pick, check the rules, check the target, act, check the result. Repeat.</summary>
public sealed class StepLoop(IDesktop desktop, IPicker picker, IApprover approver, Action<string> log)
{
    public const int MaxSteps = 15;
    private const int MaxBadPicks = 3;

    public async Task<RunResult> RunAsync(string requestText, CancellationToken stop)
    {
        var request = new Request(requestText);
        var steps = new List<StepRecord>();
        var history = new List<string>();
        var finished = new HashSet<string>();
        var used = new HashSet<string>();
        var badPicks = 0;

        RunResult End(Outcome outcome, string message)
        {
            var changed = steps.Where(s => s.Result.StartsWith("ok", StringComparison.Ordinal)).Select(s => s.Action).ToList();
            if (outcome != Outcome.Done)
                message += changed.Count == 0 ? " No step was finished." : $" Already done: {string.Join("; ", changed)}.";
            return new(outcome, message, steps);
        }

        try
        {
            for (var number = 1; number <= MaxSteps; number++)
            {
                stop.ThrowIfCancellationRequested();
                var screen = desktop.Observe(stop);
                var options = OptionBuilder.Build(request, screen, finished);

                var clock = Stopwatch.StartNew();
                var choice = await picker.PickAsync(request.Text, screen, options, history, stop);
                var modelMs = clock.Elapsed.TotalMilliseconds;
                stop.ThrowIfCancellationRequested();

                var option = options.FirstOrDefault(o => o.Number == choice.Number);
                void Record(string result, double actMs = 0)
                {
                    steps.Add(new(number, option?.Label ?? $"#{choice.Number}", result, modelMs, actMs, options.Count));
                    log($"{number}. {option?.Label ?? $"#{choice.Number}"}: {result} (model {modelMs:F0} ms)");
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
                        return End(Outcome.Failed, "The model kept giving answers that are not on the list.");
                    continue;
                }

                if (option.Kind == ActionKind.NoneOfThese)
                {
                    Record("stopped");
                    return End(Outcome.Failed, "Nothing on screen fits the request.");
                }
                if (option.Kind == ActionKind.AskUser)
                {
                    Record("stopped");
                    return End(Outcome.NeedsUser, "LocalSwim is not sure what to do next.");
                }
                if (option.Kind == ActionKind.Done)
                {
                    var missing = Missing(request, used);
                    if (missing is null)
                    {
                        Record("ok, checked");
                        return End(Outcome.Done, "Finished and checked.");
                    }
                    if (BadPick(missing))
                        return End(Outcome.Failed, $"The model said it was finished, but {missing}.");
                    continue;
                }

                var decision = SafetyRules.Check(option, choice.Text, request, screen, desktop.FileExists);
                if (decision.Ruling == Ruling.Block)
                {
                    if (BadPick(decision.Reason))
                        return End(Outcome.Failed, $"The model kept picking blocked actions. {decision.Reason}.");
                    continue;
                }
                if (decision.Ruling == Ruling.Ask)
                {
                    if (!approver.Approve(option.Label, option.Target?.Name ?? option.Argument, decision.Reason))
                    {
                        Record("not approved");
                        return End(Outcome.NeedsUser, $"This needs your approval: {option.Label}. {decision.Reason}.");
                    }
                }

                stop.ThrowIfCancellationRequested();
                if (option.Target is not null && !desktop.StillThere(option.Target))
                {
                    if (BadPick("the screen changed before the action"))
                        return End(Outcome.Failed, "The window kept changing.");
                    continue;
                }

                clock.Restart();
                ActionResult result;
                try
                {
                    result = desktop.Act(option, choice.Text, stop);
                    if (!result.Ok && !result.MayHaveHappened)
                    {
                        log($"   nothing changed ({result.Detail}), trying once more");
                        result = desktop.Act(option, choice.Text, stop);
                    }
                }
                catch (OperationCanceledException)
                {
                    Record("stopped part way", clock.Elapsed.TotalMilliseconds);
                    return End(Outcome.Stopped, $"Stopped by you during \"{option.Label}\", which may be partly done.");
                }
                Record((result.Ok ? "ok: " : "failed: ") + result.Detail, clock.Elapsed.TotalMilliseconds);

                if (!result.Ok)
                    return End(Outcome.Failed, $"\"{option.Label}\" did not work: {result.Detail}." +
                        (result.MayHaveHappened ? " It may have partly happened, so it was not repeated." : ""));

                badPicks = 0;
                finished.Add(OptionBuilder.Key(option.Kind, option.Target, option.Argument));
                if (choice.Text.Length > 0 && option.NeedsText) used.Add(choice.Text);
                if (option.Kind == ActionKind.Rename)
                {
                    used.Add(option.Target!.Name);
                    // Both names are in the request, so without this the model could rename it straight back.
                    finished.Add(OptionBuilder.Key(option.Kind, option.Target with { Name = choice.Text }, option.Argument));
                }
                if (option.Argument.Length > 0) used.Add(option.Argument);
                history.Add(option.NeedsText ? $"{option.Label}: \"{choice.Text}\"" : option.Label);
            }
            return End(Outcome.Failed, $"Not finished after {MaxSteps} steps.");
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

    /// <summary>"Done" is only accepted when every quoted value was used and every named file is on disk.</summary>
    private string? Missing(Request request, HashSet<string> used)
    {
        var unused = request.Quoted.FirstOrDefault(q => !used.Contains(q));
        if (unused is not null) return $"\"{unused}\" has not been used yet";
        var file = request.Quoted.FirstOrDefault(q => Request.LooksLikePath(q) && Path.HasExtension(q) && !desktop.FileExists(q));
        return file is null ? null : $"the file \"{file}\" is not there yet";
    }
}

public sealed class PickerException(string message) : Exception(message);
