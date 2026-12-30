using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using LocalSwim.Core;
using Microsoft.Win32;

namespace LocalSwim.Windows;

/// <summary>
/// Reads and operates one window through UI Automation. It only ever touches the window it opened
/// and that window's own dialogs, never whatever else happens to be on screen.
/// </summary>
public sealed class WindowsDesktop : IDesktop, IDisposable
{
    private const int MaxItems = 40;
    private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(30);

    private readonly UIA3Automation _automation = new();
    private readonly Dictionary<string, AutomationElement> _elements = [];
    private readonly string _browserProfile;
    private nint _window;
    private string _app = "";
    private string _folder = "";
    private Screen _last = Screen.Empty;

    /// <param name="browserProfile">An empty folder. Edge runs from it, so none of the user's sign-ins are present.</param>
    public WindowsDesktop(string browserProfile) => _browserProfile = browserProfile;

    public Platform Platform => Platform.Windows;
    public bool FileExists(string path) => File.Exists(path);

    public string? ReadFile(string path)
    {
        try { return Clean(File.ReadAllText(path)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public Screen Observe(CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (_window == 0) return _last = Screen.Empty;
        if (!Native.IsWindow(_window)) return _last = new(_app, "(window closed)", []);
        return _last = Read();
    }

    // ---- Reading ----

    private Screen Read()
    {
        _elements.Clear();
        var top = TopWindow();
        var root = _automation.FromHandle(top);
        var title = Native.Title(top);
        if (top != _window) return ReadDialog(root, title);

        return _app switch
        {
            "notepad" => new(_app, title, Items(Editor(root)), IsNote: true),
            "explorer" => new(_app, title, Files(root)),
            "browser" => ReadPage(root, title),
            _ => new(_app, title, []),
        };
    }

    private Screen ReadDialog(AutomationElement dialog, string title)
    {
        // The standard Save As box also holds a folder tree, a search box and toolbars. None of those are needed.
        var fileName = dialog.FindFirstDescendant(c => c.ByAutomationId("1001").And(c.ByControlType(ControlType.Edit)));
        if (fileName is not null)
        {
            var save = dialog.FindFirstChild(c => c.ByAutomationId("1").And(c.ByControlType(ControlType.Button)));
            var cancel = dialog.FindFirstChild(c => c.ByAutomationId("2").And(c.ByControlType(ControlType.Button)));
            return new(_app, title, Items(fileName, save, cancel), IsDialog: true);
        }

        var buttons = dialog.FindAllDescendants(c => c.ByControlType(ControlType.Button));
        var text = string.Join(' ', dialog.FindAllDescendants(c => c.ByControlType(ControlType.Text))
            .Select(NameOf).Where(n => n.Length > 0).Distinct());
        return new(_app, title, Items(buttons), IsDialog: true, Text: text);
    }

    private Screen ReadPage(AutomationElement root, string title)
    {
        var page = root.FindFirstDescendant(c => c.ByControlType(ControlType.Document));
        if (page is null) return new(_app, title, []);
        var controls = page.FindAllDescendants(c => c.ByControlType(ControlType.Edit)
            .Or(c.ByControlType(ControlType.ComboBox)).Or(c.ByControlType(ControlType.CheckBox))
            .Or(c.ByControlType(ControlType.RadioButton)).Or(c.ByControlType(ControlType.Button))
            .Or(c.ByControlType(ControlType.Hyperlink)));
        return new(_app, title, Items(controls));
    }

    /// <summary>Uses real file names, because Explorer hides extensions by default.</summary>
    private List<UiItem> Files(AutomationElement root)
    {
        var onDisk = Directory.Exists(_folder) ? Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)!).ToList() : [];
        var list = root.FindFirstDescendant(c => c.ByClassName("UIItemsView"));
        var items = new List<UiItem>();
        foreach (var row in list?.FindAllChildren(c => c.ByControlType(ControlType.ListItem)) ?? [])
        {
            var shown = NameOf(row);
            var matches = onDisk.Contains(shown) ? [shown]
                : onDisk.Where(f => Path.GetFileNameWithoutExtension(f) == shown).ToList();
            if (matches.Count == 1 && items.Count < MaxItems) items.Add(Remember(row, "File", matches[0]));
        }
        return items;
    }

    private static AutomationElement? Editor(AutomationElement root) =>
        root.FindFirstDescendant(c => c.ByControlType(ControlType.Document))
        ?? root.FindFirstDescendant(c => c.ByControlType(ControlType.Edit));

    private List<UiItem> Items(params AutomationElement?[] elements)
    {
        var items = new List<UiItem>();
        foreach (var element in elements)
        {
            if (items.Count == MaxItems) break;
            if (element is null || !element.Properties.IsEnabled.ValueOrDefault) continue;
            var kind = element.Properties.ControlType.ValueOrDefault.ToString();
            items.Add(Remember(element, kind, NameOf(element)));
        }
        return items;
    }

    private UiItem Remember(AutomationElement element, string kind, string name)
    {
        var id = $"e{_elements.Count + 1}";
        _elements[id] = element;
        var secret = element.Properties.IsPassword.ValueOrDefault;
        var value = secret ? "" : kind switch
        {
            "Edit" or "Document" or "ComboBox" => ValueOf(element),
            "Hyperlink" => ValuePatternOf(element),
            "RadioButton" or "CheckBox" => IsChosen(element) switch { true => "chosen", false => "not chosen", null => "" },
            _ => "",
        };
        if (kind == "Hyperlink")
        {
            static string Probe(Func<(bool Has, string Value)> read)
            {
                try { var (has, v) = read(); return $"{has}:\"{v}\""; }
                catch (Exception e) { return $"error:{e.GetType().Name}"; }
            }
            var valPat = Probe(() => element.Patterns.Value.TryGetPattern(out var p) ? (true, Clean(p.Value.ValueOrDefault)) : (false, ""));
            var txtPat = Probe(() => element.Patterns.Text.TryGetPattern(out var p) ? (true, Clean(p.DocumentRange.GetText(-1))) : (false, ""));
            var legPat = Probe(() => element.Patterns.LegacyIAccessible.TryGetPattern(out var p) ? (true, Clean(p.Value.ValueOrDefault)) : (false, ""));
            Console.Error.WriteLine($"[LINK-PROBE] name=\"{name}\" ValuePattern={valPat} TextPattern={txtPat} LegacyIAccessiblePattern={legPat} Stored=\"{value}\"");
        }
        return new(id, kind, name, value, secret);
    }

    private static string NameOf(AutomationElement element) => (element.Properties.Name.ValueOrDefault ?? "").Trim();

    private static string ValuePatternOf(AutomationElement element) =>
        element.Patterns.Value.TryGetPattern(out var value) ? Clean(value.Value.ValueOrDefault) : "";

    private static string ValueOf(AutomationElement element)
    {
        if (element.Patterns.Value.TryGetPattern(out var value)) return Clean(value.Value.ValueOrDefault);
        if (element.Patterns.Text.TryGetPattern(out var text)) return Clean(text.DocumentRange.GetText(-1));
        return "";
    }

    private static bool? IsChosen(AutomationElement element) =>
        element.Patterns.SelectionItem.TryGetPattern(out var item) ? item.IsSelected.ValueOrDefault
        : element.Patterns.Toggle.TryGetPattern(out var toggle) ? toggle.ToggleState.ValueOrDefault == ToggleState.On : null;

    private static string Clean(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd('\n');

    public bool StillThere(UiItem target)
    {
        try
        {
            if (!_elements.TryGetValue(target.Id, out var element)) return false;
            if (!element.Properties.IsEnabled.ValueOrDefault) return false;
            var name = NameOf(element);
            return target.Kind == "File"
                ? name == target.Name || name == Path.GetFileNameWithoutExtension(target.Name)
                : name == target.Name;
        }
        catch (Exception e) when (IsGone(e)) { return false; }
    }

    // ---- Acting ----

    public ActionResult Act(Option option, string text, CancellationToken stop)
    {
        try
        {
            return option.Kind switch
            {
                ActionKind.OpenApp when option.Argument == Platform.NoteApp => OpenNotepad(stop),
                ActionKind.OpenFolder => OpenFolder(option.Argument, stop),
                ActionKind.OpenUrl => OpenPage(option.Argument, stop),
                ActionKind.Type => TypeInto(option.Target!, text, stop),
                ActionKind.Choose => Choose(option.Target!, text, stop),
                ActionKind.Rename => Rename(option.Target!, text, stop),
                ActionKind.Click => Click(option.Target!, stop),
                ActionKind.Save => OpenSaveBox(stop),
                _ => ActionResult.NothingChanged("LocalSwim can't do that yet"),
            };
        }
        catch (Exception e) when (IsGone(e))
        {
            return ActionResult.Unsure($"the control disappeared ({e.GetType().Name})");
        }
    }

    private ActionResult OpenNotepad(CancellationToken stop)
    {
        if (!Open(new("notepad.exe") { UseShellExecute = true }, "notepad", w => ProcessName(w) == "notepad", stop))
            return ActionResult.Unsure("Notepad did not open");

        // Windows 11 brings back old notes. Those belong to the user, so work in a new tab.
        if (!Wait(() => Editor(Root()) is not null, 15, stop)) return ActionResult.Unsure("Notepad has no text area");
        if (ValueOf(Editor(Root())!).Length > 0)
        {
            if (!Focus(_window, stop)) return ActionResult.Unsure("another window is in front");
            SafeInput.Chord(SafeInput.Control, 'N', stop);
            if (!Wait(() => Editor(Root()) is { } e && ValueOf(e).Length == 0, 10, stop))
                return ActionResult.Unsure("could not start an empty note");
        }
        return ActionResult.Success($"an empty note is open ({Describe(Editor(Root()))})");
    }

    private ActionResult OpenFolder(string folder, CancellationToken stop)
    {
        if (!Directory.Exists(folder)) return ActionResult.NothingChanged("that folder does not exist");
        _folder = folder;
        var info = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
        info.ArgumentList.Add(folder);
        if (!Open(info, "explorer", w => Native.ClassName(w) == "CabinetWClass", stop))
            return ActionResult.Unsure("the folder window did not open");
        var expected = Directory.GetFiles(folder).Length;
        return Wait(() => Files(Root()).Count >= Math.Min(expected, 1), 15, stop)
            ? ActionResult.Success("the folder is open")
            : ActionResult.Unsure("the folder opened but its files can't be read");
    }

    private ActionResult OpenPage(string url, CancellationToken stop)
    {
        var edge = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe", "", null) as string;
        if (edge is null || !File.Exists(edge)) return ActionResult.NothingChanged("Microsoft Edge was not found");
        var info = new ProcessStartInfo(edge) { UseShellExecute = false };
        foreach (var argument in new[]
        {
            $"--user-data-dir={_browserProfile}", "--no-first-run", "--no-default-browser-check", "--disable-sync",
            "--force-renderer-accessibility", "--new-window", url,
        }) info.ArgumentList.Add(argument);

        if (!Open(info, "browser", w => ProcessName(w) == "msedge" && Native.Title(w).Length > 0, stop))
            return ActionResult.Unsure("the browser did not open");
        return Wait(() => ReadPage(Root(), "").Items.Count > 0, 30, stop)
            ? ActionResult.Success("the page is open")
            : ActionResult.Unsure("the page opened but its controls can't be read");
    }

    private bool Open(ProcessStartInfo info, string app, Func<nint, bool> matches, CancellationToken stop)
    {
        var before = TopLevelWindows().ToHashSet();
        stop.ThrowIfCancellationRequested();
        using var process = Process.Start(info);
        nint found = 0;
        if (!Wait(() => (found = TopLevelWindows().FirstOrDefault(w => !before.Contains(w) && matches(w))) != 0,
                OpenTimeout.TotalSeconds, stop)) return false;
        _window = found;
        _app = app;
        return true;
    }

    private ActionResult TypeInto(UiItem target, string text, CancellationToken stop)
    {
        var element = _elements[target.Id];
        var window = TopWindow();
        var isNote = _app == "notepad" && window == _window;
        var before = ValueOf(element);
        var expected = isNote ? before + text : text;
        if (before == expected) return ActionResult.Success("already there");

        if (FocusOn(element, window, stop) is { } problem) return ActionResult.NothingChanged(problem);
        if (isNote) SafeInput.Chord(SafeInput.Control, SafeInput.End, stop);
        else SafeInput.Chord(SafeInput.Control, 'A', stop);
        var typed = SafeInput.Type(text, window, stop);
        if (!typed) return ActionResult.Unsure($"another window took the focus while typing ({FrontWindow()})");
        if (Wait(() => ValueOf(element) == expected, 2, stop)) return ActionResult.Success("typed and read back");

        // Autocorrect or dropped keys. Setting the whole value is safe to do after a partial attempt.
        if (element.Patterns.Value.TryGetPattern(out var value) && !value.IsReadOnly.ValueOrDefault)
        {
            stop.ThrowIfCancellationRequested();
            value.SetValue(expected);
            if (Wait(() => ValueOf(element) == expected, 2, stop)) return ActionResult.Success("typed, corrected and read back");
        }
        return ActionResult.Unsure($"the field holds {ValueOf(element).Length} characters instead of {expected.Length}");
    }

    private ActionResult Choose(UiItem target, string text, CancellationToken stop)
    {
        var element = _elements[target.Id];
        if (ValueOf(element) == text) return ActionResult.Success("already chosen");
        var window = TopWindow();
        if (FocusOn(element, window, stop) is { } problem) return ActionResult.NothingChanged(problem);
        // A closed list jumps to the entry that matches what is typed.
        if (!SafeInput.Type(text, window, stop)) return ActionResult.Unsure($"another window took the focus ({FrontWindow()})");
        return Wait(() => ValueOf(element) == text, 3, stop)
            ? ActionResult.Success("chosen and read back")
            : ActionResult.Unsure($"the list shows \"{ValueOf(element)}\"");
    }

    private ActionResult Rename(UiItem target, string newName, CancellationToken stop)
    {
        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return ActionResult.NothingChanged("that is not a valid file name");
        var row = _elements[target.Id];
        if (!Focus(_window, stop)) return ActionResult.NothingChanged("another window is in front");
        row.Patterns.SelectionItem.Pattern.Select();
        row.Focus();
        SafeInput.Press(SafeInput.F2, stop);

        AutomationElement? box = null;
        var shown = NameOf(row);
        if (!Wait(() => (box = FocusedEdit()) is not null && (ValueOf(box) == target.Name || ValueOf(box) == shown), 5, stop))
            return ActionResult.NothingChanged("the name box did not open");

        // With extensions hidden the box shows "report", and typing "new.txt" would create "new.txt.txt".
        var typedName = newName;
        if (ValueOf(box!) != target.Name)
        {
            if (Path.GetExtension(newName) != Path.GetExtension(target.Name))
            {
                SafeEscape.Press(stop);
                return ActionResult.NothingChanged("Windows is hiding file extensions, so the extension can't be changed");
            }
            typedName = Path.GetFileNameWithoutExtension(newName);
        }

        SafeInput.Chord(SafeInput.Control, 'A', stop);
        if (!SafeInput.Type(typedName, _window, stop)) return ActionResult.Unsure($"another window took the focus while typing ({FrontWindow()})");
        if (!Wait(() => ValueOf(box!) == typedName, 2, stop))
        {
            SafeEscape.Press(stop);
            return ActionResult.NothingChanged("the new name was not typed correctly, so it was cancelled");
        }
        SafeInput.Press(SafeInput.Enter, stop);
        return Wait(() => File.Exists(Path.Combine(_folder, newName)) && !File.Exists(Path.Combine(_folder, target.Name)), 5, stop)
            ? ActionResult.Success("renamed and checked on disk")
            : ActionResult.Unsure("the file does not have its new name");
    }

    private ActionResult Click(UiItem target, CancellationToken stop)
    {
        var element = _elements[target.Id];
        if (!Focus(TopWindow(), stop)) return ActionResult.NothingChanged("another window is in front");
        var before = _last.Fingerprint();
        // Invoke can block while a new dialog is open, so don't wait on it.
        var press = Task.Run(() =>
        {
            if (element.Patterns.Invoke.TryGetPattern(out var invoke))
            {
                stop.ThrowIfCancellationRequested();
                invoke.Invoke();
            }
            else if (element.Patterns.Toggle.TryGetPattern(out var toggle))
            {
                stop.ThrowIfCancellationRequested();
                toggle.Toggle();
            }
            else if (element.Patterns.SelectionItem.TryGetPattern(out var item))
            {
                stop.ThrowIfCancellationRequested();
                item.Select();
            }
            else
            {
                var point = element.GetClickablePoint();
                if (IsCovered(element, point)) throw new InvalidOperationException("something is covering it");
                SafeInput.Click(point.X, point.Y, stop);
            }
        }, stop);
        var changed = Wait(() => press.IsFaulted || !Native.IsWindow(_window) || Read().Fingerprint() != before, 5, stop);
        if (press.IsCanceled) stop.ThrowIfCancellationRequested();
        if (press.IsFaulted) return ActionResult.Unsure("the click failed");
        return changed ? ActionResult.Success("clicked, and the window changed") : ActionResult.Unsure("nothing visible changed");
    }

    private ActionResult OpenSaveBox(CancellationToken stop)
    {
        if (!Focus(_window, stop)) return ActionResult.NothingChanged("another window is in front");
        SafeInput.Chord(SafeInput.Control, 'S', stop);
        return Wait(() => TopWindow() != _window && Read().Items.Any(i => i.Kind == "Edit"), 10, stop)
            ? ActionResult.Success("the Save As box is open")
            : ActionResult.Unsure("the Save As box did not open");
    }

    // ---- Windows and focus ----

    private AutomationElement Root() => _automation.FromHandle(_window);

    /// <summary>The window itself, or the newest dialog it owns, following dialogs opened by dialogs.</summary>
    private nint TopWindow()
    {
        const uint owner = 4;
        var all = TopLevelWindows();
        var current = _window;
        for (var depth = 0; depth < 5; depth++)
        {
            var child = all.FirstOrDefault(w => Native.GetWindow(w, owner) == current && Native.ClassName(w) == "#32770");
            if (child == 0) break;
            current = child;
        }
        return current;
    }

    private static List<nint> TopLevelWindows()
    {
        var windows = new List<nint>();
        Native.EnumWindows((w, _) =>
        {
            if (Native.IsWindowVisible(w)) windows.Add(w);
            return true;
        }, 0);
        return windows;
    }

    private static string ProcessName(nint window)
    {
        Native.GetWindowThreadProcessId(window, out var id);
        try
        {
            using var process = Process.GetProcessById((int)id);
            return process.ProcessName.ToLowerInvariant();
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return ""; }
    }

    private static bool Focus(nint window, CancellationToken stop)
    {
        if (Native.GetForegroundWindow() == window) return true;
        if (Native.IsIconic(window)) Native.ShowWindow(window, 9);
        // An open Start menu or search box holds the focus and ignores the request below. Esc closes it.
        if (ProcessName(Native.GetForegroundWindow()) is "searchhost" or "startmenuexperiencehost") SafeEscape.Press(stop);
        // Windows only lets the active program change the active window, so share its input queue for a moment.
        var active = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out _);
        var mine = Native.GetCurrentThreadId();
        var attached = active != 0 && active != mine && Native.AttachThreadInput(mine, active, true);
        try
        {
            // It also has to be the program that last sent input. An empty mouse event counts and does nothing.
            SafeInput.Nudge();
            Native.SetForegroundWindow(window);
        }
        finally { if (attached) Native.AttachThreadInput(mine, active, false); }
        return Wait(() => Native.GetForegroundWindow() == window, 3, stop);
    }

    private static string FrontWindow()
    {
        var front = Native.GetForegroundWindow();
        return $"{ProcessName(front)}, {Native.ClassName(front)}";
    }

    /// <summary>Returns null when the field is ready for typing, or what went wrong.</summary>
    private string? FocusOn(AutomationElement element, nint window, CancellationToken stop)
    {
        if (!Focus(window, stop))
            return $"another window is in front ({FrontWindow()})";
        element.Focus();
        if (Wait(() => HasFocus(element), 2, stop)) return null;

        // Some apps ignore the request, so click the field. First make sure nothing covers it.
        var box = element.BoundingRectangle;
        var point = new System.Drawing.Point(box.Left + box.Width / 2, box.Top + box.Height / 2);
        if (IsCovered(element, point)) return "something is covering the field";
        SafeInput.Click(point.X, point.Y, stop);
        return Wait(() => HasFocus(element), 2, stop) ? null : $"the field did not take the focus ({Describe(_automation.FocusedElement())} has it)";
    }

    /// <summary>Another program's window is on top at this point. That includes LocalSwim's own, which it must never click.</summary>
    private bool IsCovered(AutomationElement element, System.Drawing.Point point) =>
        _automation.FromPoint(point)?.Properties.ProcessId.ValueOrDefault != element.Properties.ProcessId.ValueOrDefault;

    /// <summary>Newer apps report the focus on a control inside the field, not on the field itself.</summary>
    private bool HasFocus(AutomationElement element)
    {
        if (element.Properties.HasKeyboardFocus.ValueOrDefault) return true;
        var walker = _automation.TreeWalkerFactory.GetRawViewWalker();
        var current = _automation.FocusedElement();
        for (var depth = 0; current is not null && depth < 5; depth++, current = walker.GetParent(current))
            if (current.Equals(element)) return true;
        return false;
    }

    private static string Describe(AutomationElement? element) => element is null ? "nothing"
        : $"{element.Properties.ControlType.ValueOrDefault} {element.Properties.ClassName.ValueOrDefault}";

    private AutomationElement? FocusedEdit()
    {
        var focused = _automation.FocusedElement();
        return focused?.Properties.ControlType.ValueOrDefault == ControlType.Edit ? focused : null;
    }

    private static bool Wait(Func<bool> condition, double seconds, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            try { if (condition()) return true; }
            catch (Exception e) when (IsGone(e)) { /* The window is still changing. Look again. */ }
            if (clock.Elapsed.TotalSeconds > seconds) return false;
            stop.WaitHandle.WaitOne(100);
        }
    }

    private static bool IsGone(Exception e) => e is System.Runtime.InteropServices.COMException or TimeoutException
        or InvalidOperationException or UnauthorizedAccessException or FlaUI.Core.Exceptions.FlaUIException;

    // ---- App survey ----

    /// <summary>Counts how many controls each open app exposes. It records counts only, never titles or text.</summary>
    public IReadOnlyList<SurveyRow> Survey()
    {
        var rows = new List<SurveyRow>();
        foreach (var window in TopLevelWindows().Where(w => Native.Title(w).Length > 0))
        {
            var app = ProcessName(window);
            try
            {
                var controls = _automation.FromHandle(window).FindAllDescendants(c => c.ByControlType(ControlType.Button)
                    .Or(c.ByControlType(ControlType.Edit)).Or(c.ByControlType(ControlType.Document))
                    .Or(c.ByControlType(ControlType.MenuItem)).Or(c.ByControlType(ControlType.ListItem))
                    .Or(c.ByControlType(ControlType.TabItem)).Or(c.ByControlType(ControlType.CheckBox))
                    .Or(c.ByControlType(ControlType.ComboBox)).Or(c.ByControlType(ControlType.Hyperlink)));
                rows.Add(new(app, controls.Length, controls.Count(c => NameOf(c).Length > 0)));
            }
            catch (Exception e) when (IsGone(e)) { rows.Add(new(app, 0, 0)); }
        }
        return rows;
    }

    public void Dispose() => _automation.Dispose();
}

public sealed record SurveyRow(string App, int Controls, int Named);
