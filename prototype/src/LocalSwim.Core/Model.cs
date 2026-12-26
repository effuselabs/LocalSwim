namespace LocalSwim.Core;

/// <summary>LocalSwim's own names for controls. Each platform's layer translates its system's names into these.</summary>
public static class Kinds
{
    public const string Edit = "Edit", Document = "Document", ComboBox = "ComboBox", File = "File", Button = "Button",
        CheckBox = "CheckBox", RadioButton = "RadioButton", Hyperlink = "Hyperlink", ListItem = "ListItem", MenuItem = "MenuItem", TabItem = "TabItem";
}

/// <summary>What the shared code needs to know about the system it runs on.</summary>
/// <param name="Computer">How the model is told about it, for example "a Windows PC".</param>
/// <param name="NoteApp">The app that notes are written in.</param>
public sealed record Platform(string Computer, string NoteApp)
{
    /// <summary>Apps that "open ..." can start without the model. Each platform's layer knows how to open them.</summary>
    public IReadOnlyList<string> Apps { get; init; } = [];

    public static readonly Platform Windows = new("a Windows PC", "Notepad") { Apps = ["Notepad", "Calculator", "File Explorer", "Settings", "Paint"] };
    public static readonly Platform Mac = new("a Mac", "TextEdit")
    {
        Apps = ["TextEdit", "Calculator", "Finder", "System Settings", "Mail", "Calendar", "Notes", "Safari"],
    };
}

/// <summary>One control on screen. Id is only meaningful to the desktop that produced it.</summary>
/// <param name="Kind">One of <see cref="Kinds"/>.</param>
public sealed record UiItem(string Id, string Kind, string Name, string Value = "", bool IsPassword = false);

/// <summary>What LocalSwim can see in the window it is working on.</summary>
/// <param name="App">Process name, for example "notepad". Empty when no window is open yet.</param>
/// <param name="IsDialog">True while a dialog is waiting, such as Save As. In a save box, the platform's layer
/// must give the name field's value as the full path the file will get, or the safety rules will ask.</param>
/// <param name="Text">Message text inside a dialog, used by the safety rules.</param>
/// <param name="IsNote">True when this is the note LocalSwim is writing.</param>
public sealed record Screen(string App, string Title, IReadOnlyList<UiItem> Items, bool IsDialog = false, string Text = "", bool IsNote = false)
{
    public static readonly Screen Empty = new("", "", []);

    public string Fingerprint() => string.Join('\n',
        Items.Select(i => $"{i.Kind}|{i.Name}|{i.Value}").Prepend($"{App}|{Title}|{IsDialog}|{Text}"));
}

public enum ActionKind { OpenApp, OpenFolder, OpenUrl, Click, Type, Choose, Rename, Save, Done, AskUser, NoneOfThese }

/// <summary>One line in the numbered list the model picks from.</summary>
/// <param name="Values">What could go in it, copied from the request by code. Null when the action takes no text.
/// Empty when the request has no quoted values, so the model must write the text.</param>
/// <param name="Hint">Shown to the model only, such as what a field holds now.</param>
public sealed record Option(
    int Number, ActionKind Kind, string Label, UiItem? Target = null, string Argument = "", IReadOnlyList<string>? Values = null, string Hint = "");

/// <param name="Ok">The desktop confirmed the effect.</param>
/// <param name="MayHaveHappened">False only when it is certain nothing changed, so a retry is safe.</param>
public sealed record ActionResult(bool Ok, bool MayHaveHappened, string Detail)
{
    public static ActionResult Success(string detail) => new(true, true, detail);
    public static ActionResult NothingChanged(string detail) => new(false, false, detail);
    public static ActionResult Unsure(string detail) => new(false, true, detail);
}

public interface IDesktop
{
    Platform Platform { get; }
    Screen Observe(CancellationToken stop);
    bool StillThere(UiItem target);
    ActionResult Act(Option option, string text, CancellationToken stop);
    bool FileExists(string path);

    /// <summary>The text saved in a file, or null when it can't be read.</summary>
    string? ReadFile(string path);
}

public sealed record Choice(int Number, string Text);

public interface IPicker
{
    /// <param name="unused">Quoted values from the request that have not been used yet.</param>
    /// <param name="notes">What failed before, and advice found on the web.</param>
    Task<Choice> PickAsync(string request, Screen screen, IReadOnlyList<Option> options, IReadOnlyList<string> history,
        IReadOnlyList<string> unused, IReadOnlyList<string> notes, CancellationToken stop);

    /// <summary>Asks which value belongs in the chosen place. Null means none of them.</summary>
    Task<string?> PickValueAsync(string request, Option option, IReadOnlyList<string> history, CancellationToken stop);

    /// <summary>Writes a short web search for the problem. The words must go through <see cref="SearchWords"/> before they are used.</summary>
    Task<string> WriteSearchAsync(string request, Screen screen, IReadOnlyList<string> failed, CancellationToken stop);
}

public interface IApprover
{
    /// <summary>Asks the person. Must return false unless they clearly said yes.</summary>
    bool Approve(string action, string target, string consequence);

    /// <summary>Asks whether the problem is gone. Null when nobody can answer.</summary>
    bool? IsFixed(string request);
}
