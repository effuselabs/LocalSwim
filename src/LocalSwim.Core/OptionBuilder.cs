namespace LocalSwim.Core;

/// <summary>
/// Turns the screen into the numbered list. The model can only pick from this list.
/// An action that needs text carries the values it could take, which are asked about separately.
/// </summary>
public static class OptionBuilder
{
    private static readonly HashSet<string> Clickable =
        [Kinds.Button, Kinds.CheckBox, Kinds.RadioButton, Kinds.Hyperlink, Kinds.ListItem, Kinds.MenuItem, Kinds.TabItem];

    /// <param name="unused">Quoted values from the request that have not been used yet.</param>
    /// <param name="finished">Keys of actions already done, which are not offered again.</param>
    public static IReadOnlyList<Option> Build(
        Request request, Screen screen, IReadOnlyCollection<string> unused, IReadOnlySet<string> finished, Func<string, bool> fileExists, Platform platform)
    {
        var options = new List<Option>();

        void Add(ActionKind kind, string label, UiItem? target = null, string argument = "", IReadOnlyList<string>? values = null, string hint = "")
        {
            if (finished.Contains(Key(kind, target, argument))) return;
            var option = new Option(options.Count + 1, kind, label, target, argument, values, hint);
            if (values is null && SafetyRules.Check(option, "", request, screen, fileExists, unused).Ruling == Ruling.Ask)
                option = option with { Hint = "needs the user's approval" };
            options.Add(option);
        }

        if (screen.App.Length == 0)
        {
            Add(ActionKind.OpenApp, $"Open {platform.NoteApp}", argument: platform.NoteApp);
            foreach (var folder in request.Quoted.Where(Request.LooksLikePath).Where(p => !Path.HasExtension(p)))
                Add(ActionKind.OpenFolder, $"Open the folder {folder}", argument: folder);
            foreach (var url in request.Urls)
                Add(ActionKind.OpenUrl, $"Open the web page {url}", argument: url);
        }

        // Only values from the request can go in a field. Once every value is used, fields are no longer offered.
        void AddWithValues(ActionKind kind, string label, UiItem item, IEnumerable<string> usable, string hint = "")
        {
            var values = usable.Distinct().ToList();
            if (values.Count > 0) Add(kind, label, item, values: values, hint: hint);
        }

        // The Save button waits until the file name from the request is in its box.
        var nameIsWaiting = screen.IsDialog && unused.Any(Request.LooksLikePath) && screen.Items.Any(i => i.Kind == Kinds.Edit);

        foreach (var item in screen.Items)
        {
            if (item.IsPassword) continue; // Never offered, so it can't be picked.
            if (nameIsWaiting && item is { Kind: Kinds.Button, Name: "Save" }) continue;

            var name = ScreenText.Name(item.Name);
            if (item.Kind is Kinds.Edit or Kinds.Document)
                // A Save As box needs a full path. Anything else would save somewhere unexpected.
                // A path is where a note goes, not what it says.
                AddWithValues(ActionKind.Type, $"Type into \"{name}\"", item, unused.Where(v => screen.IsDialog ? Request.LooksLikePath(v) : !screen.IsNote || !Request.LooksLikePath(v)), Now(item));
            else if (item.Kind == Kinds.ComboBox)
                AddWithValues(ActionKind.Choose, $"Choose from the list \"{name}\"", item, unused, Now(item));
            else if (item.Kind == Kinds.File)
                AddWithValues(ActionKind.Rename, $"Rename the file \"{name}\"", item,
                    unused.Where(v => !Request.LooksLikePath(v) && screen.Items.All(other => other.Name != v)));
            else if (Clickable.Contains(item.Kind))
            {
                var hintValue = item.Kind != Kinds.Hyperlink ? ScreenText.Clean(item.Value) : "";
                Add(ActionKind.Click, $"Click the {item.Kind.ToLowerInvariant()} \"{name}\"", item, hint: hintValue.Length > 0 ? $"now {hintValue}" : "");
            }
        }

        // An empty note has nothing to save yet.
        if (screen.IsNote && screen.Items.Any(i => i.Value.Length > 0))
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

    private static string Now(UiItem item)
    {
        var value = ScreenText.Clean(item.Value, 40);
        return value.Length == 0 ? "now empty" : $"now \"{value}\"";
    }
}
