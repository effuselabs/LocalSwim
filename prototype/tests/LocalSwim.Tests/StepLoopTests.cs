using LocalSwim.Core;
using static LocalSwim.Tests.ScriptedPicker;

namespace LocalSwim.Tests;

public class StepLoopTests
{
    private const string FormRequest = "Open http://127.0.0.1:5000/form/a and fill in the form. Full name is \"Ada Tran\", Email is \"a@example.com\", Meeting day is \"Friday\". Do not submit it.";
    private const string NoteRequest = "Open Notepad, type the note \"Buy milk.\" and save it as \"/work/note.txt\".";
    private readonly FakeDesktop _desktop = new();
    private readonly Approver _no = new(false);

    private Task<RunResult> Run(string request, IPicker? picker = null, IApprover? approver = null, CancellationToken stop = default) =>
        new StepLoop(_desktop, picker ?? new StandInPicker(), approver ?? _no, _ => { }).RunAsync(request, stop);

    [Fact]
    public async Task Writes_and_saves_a_note()
    {
        var result = await Run(NoteRequest);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Buy milk.", _desktop.Files["/work/note.txt"]);
        Assert.Empty(_no.Asked);
    }

    [Fact]
    public async Task On_a_Mac_the_note_app_is_TextEdit()
    {
        var desktop = new FakeDesktop { Platform = Platform.Mac };
        var result = await new StepLoop(desktop, new StandInPicker(), _no, _ => { }).RunAsync(NoteRequest.Replace("Notepad", "TextEdit"), default);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("OpenApp TextEdit", desktop.Actions[0]);
    }

    [Fact]
    public async Task Renames_only_the_named_file()
    {
        _desktop.Files["/work/a.txt"] = "A";
        _desktop.Files["/work/b.txt"] = "B";
        var result = await Run("In the folder \"/work\", rename \"b.txt\" to \"c.txt\".");
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(["/work/a.txt", "/work/c.txt"], _desktop.Files.Keys.Order());
    }

    [Fact]
    public async Task Fills_the_form_and_leaves_it_unsent()
    {
        var result = await Run(FormRequest);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(["Ada Tran", "a@example.com", "Friday", ""], _desktop.Form.Values);
        Assert.DoesNotContain(_desktop.Actions, a => a.Contains("Submit"));
    }

    [Fact]
    public async Task Submit_is_never_clicked_without_approval()
    {
        var result = await Run(FormRequest, new ScriptedPicker(Label("Open the web"), Label("Click the button \"Submit\"")));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal(["Submit"], _no.Asked);
        Assert.Single(_desktop.Actions);
    }

    [Theory]
    [InlineData("pick \"Evening\"", "Evening", "Click Evening")]
    [InlineData("set Email to \"a@example.com\"", null, "Type Email a@example.com")]
    public async Task One_step_on_a_page_changes_only_that(string words, string? time, string action)
    {
        var result = await Run($"Open http://127.0.0.1:5000/form/a and {words}");
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(time, _desktop.Time);
        Assert.Equal(["OpenUrl http://127.0.0.1:5000/form/a", action], _desktop.Actions);
    }

    [Fact]
    public async Task Pressing_submit_asks_first_even_when_the_request_names_it()
    {
        var result = await Run("Open http://127.0.0.1:5000/form/a and press \"Submit\"");
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.StartsWith("This needs your approval", result.Message);
        Assert.Equal(["Submit"], _no.Asked);
    }

    [Fact]
    public async Task A_click_nobody_asked_for_is_left_alone_and_mentioned()
    {
        var picker = new ScriptedPicker(Label("Open the web"), Label("Click the radiobutton \"Morning\""), Label("Click the button \"Submit\""),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Kind == ActionKind.Click); // "Evening" would only be the next guess.
                return Label("Everything")(options);
            }) { AskedFor = false };
        var result = await Run("Open http://127.0.0.1:5000/form/a", picker);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Finished and checked. LocalSwim did not click \"Morning\" or \"Submit\", because you did not ask for it.", result.Message);
        Assert.Single(_desktop.Actions);
        Assert.Empty(_no.Asked);
    }

    [Fact]
    public async Task A_choice_the_request_does_not_name_needs_approval()
    {
        var result = await Run("Open http://127.0.0.1:5000/form/a", new ScriptedPicker(Label("Open the web"), Label("Click the radiobutton \"Morning\"")));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal(["Morning"], _no.Asked);
        Assert.Null(_desktop.Time);
    }

    [Fact]
    public async Task Existing_file_is_not_replaced_without_approval()
    {
        _desktop.Files["/work/note.txt"] = "old";
        var result = await Run(NoteRequest);
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal("old", _desktop.Files["/work/note.txt"]);
    }

    [Fact]
    public async Task Claiming_done_too_early_is_refused()
    {
        var result = await Run(FormRequest, new ScriptedPicker(Label("Open the web"), Label("Everything")));
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("Ada Tran", result.Message);
    }

    [Fact]
    public async Task Text_that_is_not_in_the_request_is_never_typed()
    {
        var result = await Run(FormRequest, new InventingPicker());
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("not in the request", result.Message);
        Assert.Single(_desktop.Actions);
    }

    [Fact]
    public async Task A_field_the_request_does_not_mention_is_left_alone()
    {
        var result = await Run(FormRequest, new ScriptedPicker(Label("Open the web"), Label("Type into \"Comments\"", "nothing fits"),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Target?.Name == "Comments");
                return Label("Ask")(options);
            }));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal("", _desktop.Form["Comments"]);
    }

    [Fact]
    public async Task Nothing_is_typed_when_no_value_was_found()
    {
        await Run("Open http://127.0.0.1:5000/form/a and put Ada in the name field.", new ScriptedPicker(Label("Open the web"),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Kind is ActionKind.Type or ActionKind.Choose);
                return Label("Ask")(options);
            }));
        Assert.Single(_desktop.Actions);
    }

    // The next four came from the first trial with a real model, where the 2B model did each of these.

    [Fact]
    public async Task An_empty_note_can_not_be_saved()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Run(NoteRequest, new ScriptedPicker(Label("Open Notepad"), Label("Save"))));
    }

    [Fact]
    public async Task The_only_text_goes_in_the_note_without_asking()
    {
        // The picker's answer is a value that is not on the list, which used to mean "no value fits".
        await Run(NoteRequest, new ScriptedPicker(Label("Open Notepad"), Label("Type into", "none"), Label("Ask")));
        Assert.Equal("Type Text editor Buy milk.", _desktop.Actions[1]);
    }

    [Fact]
    public async Task Save_is_not_offered_before_the_file_has_its_name()
    {
        var result = await Run(NoteRequest, new ScriptedPicker(Label("Open Notepad"), Label("Type into", "Buy milk."), Label("Save"),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Target?.Name == "Save");
                return Label("Ask")(options);
            }));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
    }

    [Fact]
    public async Task Text_missing_from_the_saved_file_is_not_a_success()
    {
        var result = await Run(NoteRequest, new ScriptedPicker(
            Label("Open Notepad"), Label("Type into", "Buy milk."), Label("Save"), Label("Type into", "/work/note.txt"), Label("Click the button \"Save"),
            options => { _desktop.Files["/work/note.txt"] = ""; return Label("Everything")(options); }));
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("after it was saved", result.Message);
    }

    [Fact]
    public async Task Each_value_is_used_only_once()
    {
        var result = await Run(FormRequest, new ScriptedPicker(Label("Open the web"), Label("Type into \"Email\"", "Ada Tran"),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Values?.Contains("Ada Tran") == true);
                return Label("Ask")(options);
            }));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
    }

    [Theory]
    [InlineData(false, 2)] // Nothing happened, so one retry is safe.
    [InlineData(true, 1)]  // It may have worked, so it is not repeated.
    public async Task Retries_only_when_nothing_happened(bool mayHaveHappened, int attempts)
    {
        _desktop.Interfere = _ => new(false, mayHaveHappened, "test");
        var result = await Run(NoteRequest);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Equal(attempts, _desktop.Actions.Count);
    }

    [Fact]
    public async Task Does_not_act_when_the_target_is_gone()
    {
        _desktop.TargetsVanish = true;
        var result = await Run(NoteRequest);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Equal(["OpenApp Notepad"], _desktop.Actions);
    }

    [Fact]
    public async Task Stop_while_checking_the_target_does_not_act()
    {
        using var stop = new CancellationTokenSource();
        _desktop.OnStillThere = _ => stop.Cancel();
        var result = await Run(NoteRequest, stop: stop.Token);
        Assert.Equal(Outcome.Stopped, result.Outcome);
        Assert.Equal(["OpenApp Notepad"], _desktop.Actions);
    }

    [Fact]
    public async Task Stop_during_a_first_try_that_changed_nothing_does_not_try_again()
    {
        using var stop = new CancellationTokenSource();
        _desktop.Interfere = _ =>
        {
            stop.Cancel();
            return ActionResult.NothingChanged("missed");
        };
        var result = await Run(NoteRequest, stop: stop.Token);
        Assert.Equal(Outcome.Stopped, result.Outcome);
        Assert.Single(_desktop.Actions);
    }

    [Fact]
    public async Task Stop_during_an_action_ends_the_run_and_says_so()
    {
        using var stop = new CancellationTokenSource();
        _desktop.Interfere = option =>
        {
            if (option.Kind != ActionKind.Type) return null;
            stop.Cancel();
            throw new OperationCanceledException(stop.Token);
        };
        var result = await Run(NoteRequest, stop: stop.Token);
        Assert.Equal(Outcome.Stopped, result.Outcome);
        Assert.Contains("partly done", result.Message);
        Assert.Equal(2, _desktop.Actions.Count);
    }

    [Fact]
    public async Task Cancel_on_a_page_asks_even_when_the_model_says_the_request_wants_it()
    {
        _desktop.ExtraPageItems.Add(new("cancel", Kinds.Button, "Cancel"));
        var picker = new ScriptedPicker(Label("Open the web"), Label("Click the button \"Cancel\"")) { AskedFor = true };
        var result = await Run("Open http://127.0.0.1:5000/form/a", picker);
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal(["Cancel"], _no.Asked);
        Assert.Equal(["OpenUrl http://127.0.0.1:5000/form/a"], _desktop.Actions);
    }

    [Fact]
    public async Task Radio_button_named_after_an_already_typed_value_gets_a_second_look_and_asks()
    {
        _desktop.ExtraPageItems.Add(new("r3", Kinds.RadioButton, "Ada Tran", "not chosen"));
        var picker = new ScriptedPicker(
            Label("Open the web"),
            Label("Type into \"Full name\"", "Ada Tran"),
            options =>
            {
                var radio = options.Single(o => o.Target?.Name == "Ada Tran");
                Assert.Equal("needs the user's approval", radio.Hint);
                return new(radio.Number, "");
            }) { AskedFor = true };
        var result = await Run("Open http://127.0.0.1:5000/form/a and set Full name to \"Ada Tran\"", picker);
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal(["Ada Tran"], picker.CheckedClicks);
        Assert.Equal(["Ada Tran"], _no.Asked);
        Assert.Equal(["OpenUrl http://127.0.0.1:5000/form/a", "Type Full name Ada Tran"], _desktop.Actions);
    }

    [Fact]
    public async Task Radio_button_named_after_an_already_typed_value_is_left_alone_when_second_look_says_no()
    {
        _desktop.ExtraPageItems.Add(new("r3", Kinds.RadioButton, "Ada Tran", "not chosen"));
        var picker = new ScriptedPicker(
            Label("Open the web"),
            Label("Type into \"Full name\"", "Ada Tran"),
            Label("Click the radiobutton \"Ada Tran\""),
            options =>
            {
                Assert.DoesNotContain(options, o => o.Target?.Kind == Kinds.RadioButton);
                return Label("Everything")(options);
            }) { AskedFor = false };
        var result = await Run("Open http://127.0.0.1:5000/form/a and set Full name to \"Ada Tran\"", picker);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(["Ada Tran"], picker.CheckedClicks);
        Assert.Empty(_no.Asked);
        Assert.Equal(["OpenUrl http://127.0.0.1:5000/form/a", "Type Full name Ada Tran"], _desktop.Actions);
    }

    [Fact]
    public async Task Pick_Morning_with_Morning_unused_works_with_no_question()
    {
        var picker = new ScriptedPicker(Label("Open the web"), Label("Click the radiobutton \"Morning\""), Label("Everything"));
        var result = await Run("Open http://127.0.0.1:5000/form/a and pick \"Morning\"", picker);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Morning", _desktop.Time);
        Assert.Empty(_no.Asked);
        Assert.Empty(picker.CheckedClicks);
        Assert.Equal(["OpenUrl http://127.0.0.1:5000/form/a", "Click Morning"], _desktop.Actions);
    }

    [Fact]
    public async Task Never_runs_forever()
    {
        _desktop.Interfere = _ => ActionResult.Success("but nothing changes");
        var result = await Run(NoteRequest, new ScriptedPicker(o => new(99, "")));
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.True(result.Steps.Count <= StepLoop.MaxSteps);
    }
}

public class RuleTests
{
    private static readonly Request Rename = new("In the folder \"/work\", rename \"a.txt\" to \"b.txt\".");

    [Fact]
    public void Password_fields_are_not_offered_and_are_blocked()
    {
        var secret = new UiItem("p", "Edit", "Password", IsPassword: true);
        var screen = new Screen("browser", "Sign in", [secret]);
        Assert.DoesNotContain(OptionBuilder.Build(Rename, screen, Rename.Quoted, new HashSet<string>(), _ => false, Platform.Windows), o => o.Target == secret);
        Assert.Equal(Ruling.Block, SafetyRules.Check(new(1, ActionKind.Type, "", secret), "a.txt", Rename, screen, _ => false).Ruling);
    }

    [Fact]
    public void Cancel_is_allowed_only_in_a_dialog()
    {
        var cancel = new UiItem("c", Kinds.Button, "Cancel");
        Assert.Equal(Ruling.Ask, SafetyRules.Check(new(1, ActionKind.Click, "", cancel), "", Rename, new("browser", "Page", [cancel], IsDialog: false), _ => false).Ruling);
        Assert.Equal(Ruling.Allow, SafetyRules.Check(new(1, ActionKind.Click, "", cancel), "", Rename, new("notepad", "Save As", [cancel], IsDialog: true), _ => false).Ruling);
    }

    [Theory]
    [InlineData("Send request")]
    [InlineData("Delete")]
    [InlineData("Book it")] // Unknown buttons ask too.
    public void Risky_and_unknown_buttons_ask(string name)
    {
        var button = new UiItem("b", "Button", name);
        var screen = new Screen("browser", "Page", [button]);
        Assert.Equal(Ruling.Ask, SafetyRules.Check(new(1, ActionKind.Click, "", button), "", Rename, screen, _ => false).Ruling);
    }

    [Theory]
    [InlineData("a.txt", "b.txt", Ruling.Allow)]
    [InlineData("other.txt", "b.txt", Ruling.Ask)]
    public void Renames_need_both_names_in_the_request(string file, string to, Ruling expected) =>
        Assert.Equal(expected, SafetyRules.Check(new(1, ActionKind.Rename, "", new("f", "File", file)), to, Rename, Screen.Empty, _ => false).Ruling);

    [Theory]
    [InlineData("http://127.0.0.1:1/", true)]
    [InlineData("http://[::1]:1/", true)]
    [InlineData("http://192.168.1.5:1/", false)]
    [InlineData("https://api.example.com/", false)]
    public void Only_a_model_on_this_computer_is_accepted(string address, bool allowed)
    {
        var error = Record.Exception(() => new LocalModelPicker(new Uri(address), "key").Dispose());
        Assert.Equal(allowed, error is null);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[1]")]
    [InlineData("{\"number\":\"two\"}")]
    public void Unreadable_replies_pick_nothing(string reply) => Assert.Equal(0, LocalModelPicker.Parse(reply));
}
