using System.Text.RegularExpressions;

namespace LocalSwim.Core;

public enum Ruling { Allow, Ask, Block }

public sealed record Decision(Ruling Ruling, string Reason);

/// <summary>
/// Fixed rules, checked after the model picks and before anything happens.
/// The model's words are never an input here, only the action, the target and the user's typed request.
/// </summary>
public static partial class SafetyRules
{
    public static Decision Check(Option option, string text, Request request, Screen screen, Func<string, bool> fileExists,
        IReadOnlyCollection<string>? unused = null)
    {
        if (option.Target?.IsPassword == true)
            return new(Ruling.Block, "LocalSwim never types in password fields");

        if (option.Kind is ActionKind.Type or ActionKind.Choose or ActionKind.Rename && !request.Contains(text))
            return new(Ruling.Block, "That text is not in the request, so LocalSwim will not type it");

        switch (option.Kind)
        {
            case ActionKind.Done or ActionKind.AskUser or ActionKind.NoneOfThese or ActionKind.Save:
                return new(Ruling.Allow, "Changes nothing by itself");
            case ActionKind.OpenApp:
                return new(Ruling.Allow, "On the fixed list of apps");
            case ActionKind.OpenFolder:
                return request.Quoted.Contains(option.Argument)
                    ? new(Ruling.Allow, "You named this folder")
                    : new(Ruling.Ask, "You did not name this folder");
            case ActionKind.OpenUrl:
                return request.Urls.Contains(option.Argument)
                    ? new(Ruling.Allow, "You gave this address")
                    : new(Ruling.Ask, "You did not give this address");
            case ActionKind.Type or ActionKind.Choose:
                return new(Ruling.Allow, "Your own words, in a normal field");
            case ActionKind.Rename:
                return request.Quoted.Contains(option.Target!.Name) && request.Quoted.Contains(text)
                    ? new(Ruling.Allow, "You named this file and its new name")
                    : new(Ruling.Ask, "You did not name this exact rename");
            case ActionKind.Click:
                return CheckClick(option.Target!, request, unused ?? request.Quoted, screen, fileExists);
            default:
                return new(Ruling.Ask, "Unknown action");
        }
    }

    private static Decision CheckClick(UiItem target, Request request, IReadOnlyCollection<string> unused, Screen screen, Func<string, bool> fileExists)
    {
        var warning = Overwrite().IsMatch(screen.Title + " " + screen.Text)
            ? "This could replace or delete something"
            : Risky().IsMatch(target.Name)
                ? $"\"{ScreenText.Name(target.Name)}\" can't be undone easily"
                : null;
        if (target.Kind == Kinds.Hyperlink)
        {
            var address = DescribeLink(target.Value);
            return new(Ruling.Ask, warning is null ? address : $"{warning}. {address}");
        }
        if (warning is not null)
            return new(Ruling.Ask, warning);
        if (screen.IsDialog && target.Name == "Cancel")
            return new(Ruling.Allow, "Cancel is safe");
        if (screen.IsDialog && target.Name == "Save")
        {
            var path = screen.Items.FirstOrDefault(i => i.Kind == Kinds.Edit && Request.LooksLikePath(i.Value))?.Value;
            if (path is null || !request.Quoted.Contains(path))
                return new(Ruling.Ask, "The file name is not the one you asked for");
            return fileExists(path)
                ? new(Ruling.Ask, "That file already exists and would be replaced")
                : new(Ruling.Allow, "A new file at the place you named");
        }
        if (target.Kind == Kinds.RadioButton && request.Names(target, unused))
            return new(Ruling.Allow, "You named this choice");
        return target.Kind == Kinds.TabItem
            ? new(Ruling.Allow, "Changes only this view")
            : new(Ruling.Ask, $"LocalSwim does not know what \"{ScreenText.Name(target.Name)}\" does");
    }

    private static string DescribeLink(string rawValue)
    {
        var raw = ScreenText.OneLine(rawValue);
        if (raw.Length == 0)
            return "LocalSwim could not read the address this link opens";
        var address = ScreenText.Clean(rawValue);
        if (Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            var host = ScreenText.OneLine(uri.IdnHost);
            if (host.Length > 0)
                return $"The page says this opens {host}: {address}";
        }
        return $"The page says this opens {address}";
    }

    [GeneratedRegex(@"\b(replace|overwrite|already exists|delete|permanently)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Overwrite();

    [GeneratedRegex(@"\b(send|submit|delete|remove|overwrite|replace|buy|pay|order|install|run|post|publish)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Risky();
}
