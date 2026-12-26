namespace LocalSwim.Core;

/// <summary>
/// Turns the screen into the numbered list. The model can only pick from this list.
/// Each value the user put in quotes becomes part of a line, such as: Type "Ada" into "Full name".
/// The model then makes one choice, not two that have to match, and it can't mistype anything.
/// </summary>
public static class OptionBuilder
{
    private static readonly HashSet<string> Clickable =
        ["Button", "CheckBox", "RadioButton", "Hyperlink", "ListItem", "MenuItem", "TabItem"];

    /// <param name="unused">Quoted values from the request that have not been used yet.</param>
    /// <param name="finished">Keys of actions already done, which are not offered again.</param>
    public static IReadOnlyList<Option> Build(
        Request request, Screen screen, IReadOnlyCollection<string> unused, IReadOnlySet<string> finished, Func<string, bool> fileExists)
    {
        var options = new List<Option>();

        void Add(ActionKind kind, string label, UiItem? target = null, string argument = "", string? text = "", string hint = "")
        {
            if (finished.Contains(Key(kind, target, argument))) return;
            var option = new Option(options.Count + 1, kind, label, target, argument, text, hint);
            if (text is not null && SafetyRules.Check(option, text, request, screen, fileExists).Ruling == Ruling.Ask)
                option = option with { Hint = "needs the user's approval" };
            options.Add(option);
        }

        if (screen.App.Length == 0)
        {
            Add(ActionKind.OpenApp, "Open Notepad", argument: "notepad");
            foreach (var folder in request.Quoted.Where(Request.LooksLikePath).Where(p => !Path.HasExtension(p)))
                Add(ActionKind.OpenFolder, $"Open the folder {folder}", argument: folder);
            foreach (var url in request.Urls)
                Add(ActionKind.OpenUrl, $"Open the web page {url}", argument: url);
        }

        // Without quotes in the request, the model writes the text and SafetyRules checks it word for word.
        void AddForValues(ActionKind kind, UiItem item, IEnumerable<string> values, Func<string, string> label, string hint = "")
        {
            if (request.Quoted.Count == 0) Add(kind, label("..."), item, text: null, hint: hint);
            else foreach (var value in values.Distinct()) Add(kind, label($"\"{value}\""), item, text: value, hint: hint);
        }

        foreach (var item in screen.Items)
        {
            if (item.IsPassword) continue; // Never offered, so it can't be picked.

            var name = item.Name.Length > 0 ? item.Name : "unnamed";
            if (item.Kind is "Edit" or "Document")
                // A Save As box needs a full path. Anything else would save somewhere unexpected.
                AddForValues(ActionKind.Type, item, unused.Where(v => !screen.IsDialog || Request.LooksLikePath(v)),
                    value => $"Type {value} into \"{name}\"", Now(item));
            else if (item.Kind == "ComboBox")
                AddForValues(ActionKind.Choose, item, unused, value => $"Choose {value} in the list \"{name}\"", Now(item));
            else if (item.Kind == "File")
                AddForValues(ActionKind.Rename, item,
                    unused.Where(v => !Request.LooksLikePath(v) && screen.Items.All(other => other.Name != v)),
                    value => $"Rename the file \"{name}\" to {value}");
            else if (Clickable.Contains(item.Kind))
                Add(ActionKind.Click, $"Click the {item.Kind.ToLowerInvariant()} \"{name}\"", item);
        }

        // An empty note has nothing to save yet.
        if (screen.App == "notepad" && !screen.IsDialog && screen.Items.Any(i => i.Value.Length > 0))
            Add(ActionKind.Save, "Save this note to a file");

        // An open dialog means something is half finished, so "done" is not on the list.
        if (screen.App.Length > 0 && !screen.IsDialog)
            Add(ActionKind.Done, "Everything in the request is finished");
        Add(ActionKind.AskUser, "Ask the user a question");
        Add(ActionKind.NoneOfThese, "None of these fits");
        return options;
    }

    public static string Key(ActionKind kind, UiItem? target, string argument) =>
        $"{kind}|{target?.Kind}|{target?.Name}|{argument}";

    private static string Now(UiItem item) => item.Value.Length == 0 ? "now empty"
        : $"now \"{(item.Value.Length > 40 ? item.Value[..40] + "..." : item.Value)}\"";
}
