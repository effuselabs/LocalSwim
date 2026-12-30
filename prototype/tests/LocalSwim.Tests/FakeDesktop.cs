using LocalSwim.Core;

namespace LocalSwim.Tests;

/// <summary>A pretend PC with a notepad, one folder and one form. Files live in memory.</summary>
internal sealed class FakeDesktop : IDesktop
{
    public Dictionary<string, string> Files { get; } = [];
    public Dictionary<string, string> Form { get; } = new() { ["Full name"] = "", ["Email"] = "", ["Meeting day"] = "", ["Comments"] = "" };
    public string? Time { get; private set; }
    public List<string> Actions { get; } = [];
    public List<UiItem> ExtraPageItems { get; } = [];
    public Func<Option, ActionResult?>? Interfere { get; set; }
    public Action<UiItem>? OnStillThere { get; set; }
    public bool TargetsVanish { get; set; }

    private string _app = "", _folder = "", _note = "", _saveName = "";
    private bool _saveBox;

    public Platform Platform { get; init; } = Platform.Windows;
    public bool FileExists(string path) => Files.ContainsKey(path);
    public string? ReadFile(string path) => Files.GetValueOrDefault(path);
    public bool StillThere(UiItem target)
    {
        OnStillThere?.Invoke(target);
        return !TargetsVanish;
    }

    public Screen Observe(CancellationToken stop) => _app switch
    {
        "" => Screen.Empty,
        "notepad" when _saveBox => new(_app, "Save As",
            [new("f", "Edit", "File name:", _saveName), new("s", "Button", "Save"), new("c", "Button", "Cancel")], IsDialog: true),
        "notepad" => new(_app, "Untitled - Notepad", [new("t", "Document", "Text editor", _note)], IsNote: true),
        "explorer" => new(_app, "Folder", [.. Files.Keys.Where(f => f.StartsWith(_folder)).Select(f => new UiItem(f, "File", f[(_folder.Length + 1)..]))]),
        _ => new(_app, "Form", [.. Form.Select(f => new UiItem(f.Key, f.Key == "Meeting day" ? "ComboBox" : "Edit", f.Key, f.Value)), new("r1", "RadioButton", "Morning", Time == "Morning" ? "chosen" : "not chosen"),
            new("r2", "RadioButton", "Evening", Time == "Evening" ? "chosen" : "not chosen"), new("b", "Button", "Submit"), .. ExtraPageItems]),
    };

    public ActionResult Act(Option option, string text, CancellationToken stop)
    {
        Actions.Add($"{option.Kind} {option.Target?.Name ?? option.Argument} {text}".Trim());
        if (Interfere?.Invoke(option) is { } result) return result;
        switch (option.Kind)
        {
            case ActionKind.OpenApp: _app = "notepad"; break;
            case ActionKind.OpenFolder: (_app, _folder) = ("explorer", option.Argument); break;
            case ActionKind.OpenUrl: _app = "browser"; break;
            case ActionKind.Save: _saveBox = true; break;
            case ActionKind.Type when _saveBox: _saveName = text; break;
            case ActionKind.Type when _app == "notepad": _note += text; break;
            case ActionKind.Type or ActionKind.Choose: Form[option.Target!.Name] = text; break;
            case ActionKind.Rename:
                Files.Remove(option.Target!.Id, out var contents);
                Files[$"{_folder}/{text}"] = contents!;
                break;
            case ActionKind.Click when option.Target!.Kind == Kinds.RadioButton: Time = option.Target.Name; break;
            case ActionKind.Click when option.Target!.Name == "Save": Files[_saveName] = _note; _saveBox = false; break;
        }
        return ActionResult.Success("done");
    }
}

internal sealed record Choice(int Number, string Text);

internal sealed class ScriptedPicker(params Func<IReadOnlyList<Option>, Choice>[] picks) : IPicker
{
    /// <summary>What it says about a click that the request doesn't name.</summary>
    public bool AskedFor { get; init; } = true;
    public List<string> CheckedClicks { get; } = [];

    public Task<bool> IsAskedForAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop)
    {
        CheckedClicks.Add(option.Target!.Name);
        return Task.FromResult(AskedFor);
    }

    private int _next;
    private string _text = "";

    public Task<int> PickAsync(string request, Screen screen, IReadOnlyList<Option> options, IReadOnlyList<string> history, IReadOnlyList<string> unused, CancellationToken stop)
    {
        var choice = picks[Math.Min(_next++, picks.Length - 1)](options);
        _text = choice.Text;
        return Task.FromResult(choice.Number);
    }

    public Task<string?> PickValueAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
        Task.FromResult(option.Values!.FirstOrDefault(v => v == _text));

    public static Func<IReadOnlyList<Option>, Choice> Label(string start, string text = "") =>
        options => new(options.First(o => o.Label.StartsWith(start)).Number, text);
}

/// <summary>Opens the page, then answers with words that nobody wrote.</summary>
internal sealed class InventingPicker : IPicker
{
    public Task<int> PickAsync(string request, Screen screen, IReadOnlyList<Option> options, IReadOnlyList<string> history, IReadOnlyList<string> unused, CancellationToken stop) =>
        Task.FromResult((options.FirstOrDefault(o => o.Kind == ActionKind.OpenUrl) ?? options.First(o => o.Kind == ActionKind.Type)).Number);

    public Task<string?> PickValueAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
        Task.FromResult<string?>("my own idea");

    public Task<bool> IsAskedForAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) => Task.FromResult(true);
}

/// <summary>Uses the real prompts and the stand-in's rules, without a server.</summary>
internal sealed class StandInPicker : IPicker
{
    public Task<int> PickAsync(string request, Screen screen, IReadOnlyList<Option> options, IReadOnlyList<string> history, IReadOnlyList<string> unused, CancellationToken stop) =>
        Task.FromResult(StandIn.Pick(LocalModelPicker.BuildPrompt(request, screen, options, history, unused)));

    public Task<string?> PickValueAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
        Task.FromResult(option.Values!.ElementAtOrDefault(StandIn.Pick(LocalModelPicker.BuildValuePrompt(request, option, history)) - 1));

    public Task<bool> IsAskedForAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop) =>
        Task.FromResult(StandIn.Pick(LocalModelPicker.BuildCheckPrompt(request, option, history)) == 1);
}

internal sealed class Approver(bool answer) : IApprover
{
    public List<string> Asked { get; } = [];
    public List<(string Action, string Target, string Consequence)> Details { get; } = [];

    public bool Approve(string action, string target, string consequence)
    {
        Asked.Add(target);
        Details.Add((action, target, consequence));
        return answer;
    }
}
