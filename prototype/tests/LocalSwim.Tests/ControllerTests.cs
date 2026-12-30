using System.IO.Pipes;
using LocalSwim.Core;

namespace LocalSwim.Tests;

/// <summary>The window and the controller, talking over real pipes, with a pretend desktop and watchdog.</summary>
public sealed class ControllerTests : IDisposable
{
    private const string Quoted = "Open Notepad, type the note \"Buy milk.\" and save it as \"/work/note.txt\".";
    private readonly AnonymousPipeServerStream _up = new(PipeDirection.In), _down = new(PipeDirection.Out);
    private readonly FakeDesktop _desktop = new();
    private readonly FakeWatchdog _watchdog = new();
    private readonly NoPlaces _places = new();
    private readonly List<Message> _heard = [];
    private readonly Link _window;
    private readonly ControllerClient _client;
    private Found[] _found = [];
    private int _ended;

    public ControllerTests()
    {
        _window = new(new StreamReader(_up), new StreamWriter(_down));
        _client = new(_window, () => _ended++, TimeSpan.FromMilliseconds(500));
    }

    public void Dispose()
    {
        _up.Dispose();
        _down.Dispose();
    }

    private Task<Outcome> StartController(Func<CancellationToken, Task<Tools>>? load = null)
    {
        var link = new Link(new StreamReader(new AnonymousPipeClientStream(PipeDirection.In, _down.ClientSafePipeHandle)),
            new StreamWriter(new AnonymousPipeClientStream(PipeDirection.Out, _up.ClientSafePipeHandle)));
        return Task.Run(() => new Controller(link, _watchdog, load ?? (_ => Task.FromResult(
            new Tools(_desktop, new StandInPicker(), new FixedFinder(_found), _places)))).RunAsync());
    }

    private Task<Finished> Ask(string request, Action<Message>? react = null) =>
        _client.RunAsync(request, m => { _heard.Add(m); react?.Invoke(m); }).WaitAsync(TimeSpan.FromSeconds(20));

    [Fact]
    public async Task A_quoted_request_runs_to_the_end_and_says_each_step()
    {
        var controller = StartController();
        var result = await Ask(Quoted);
        Assert.Equal((Outcome.Done, Outcome.Done), (result.Outcome, await controller));
        Assert.Equal("Buy milk.", _desktop.Files["/work/note.txt"]);
        Assert.Equal(5, _heard.OfType<StepDone>().Count());
        Assert.IsType<Working>(_heard[0]);
        Assert.Equal(0, _ended);
    }

    [Theory]
    [InlineData(true, Outcome.Done)]
    [InlineData(false, Outcome.NeedsUser)]
    public async Task Values_it_worked_out_are_confirmed_first(bool yes, Outcome expected)
    {
        _found = [new("Buy milk", FoundAs.Text), new("shopping", FoundAs.File)];
        _ = StartController();
        var result = await Ask("Open Notepad, type the note Buy milk and save it as shopping", m =>
        {
            if (m is not ConfirmValues confirm) return;
            Assert.Empty(_desktop.Actions);
            Assert.Contains(confirm.Values, v => v.Value == "/docs/shopping.txt");
            Assert.True(_watchdog.Asking);
            _client.Answer(confirm.Question, yes);
        });
        Assert.Equal(expected, result.Outcome);
        Assert.Equal(yes, _desktop.Files.ContainsKey("/docs/shopping.txt"));
        Assert.False(_watchdog.Asking);
    }

    [Fact]
    public async Task An_answer_to_another_question_does_not_count()
    {
        _desktop.Files["/work/note.txt"] = "old";
        _ = StartController();
        var result = await Ask(Quoted, m =>
        {
            if (m is not ApproveAction ask) return;
            _client.Answer(ask.Question - 1, true);
            _client.Answer(ask.Question + 1, true);
            _client.Answer(ask.Question, false);
        });
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal("old", _desktop.Files["/work/note.txt"]);
    }

    [Fact]
    public async Task Nothing_happens_without_a_watchdog()
    {
        _watchdog.Watching = false;
        _ = StartController();
        Assert.Contains("watches for Stop", (await Ask(Quoted)).Message);
        Assert.Empty(_desktop.Actions);
    }

    [Fact]
    public async Task Stop_while_asking_the_watchdog_does_not_act()
    {
        var checks = 0;
        _watchdog.OnCheck = () => { if (++checks == 2) _watchdog.Source.Cancel(); };
        _ = StartController();
        var result = await Ask(Quoted);
        Assert.Equal(Outcome.Stopped, result.Outcome);
        Assert.Empty(_desktop.Actions);
    }

    [Fact]
    public async Task A_watchdog_that_goes_silent_part_way_ends_the_run()
    {
        _desktop.Interfere = _ => { _watchdog.Watching = false; return null; };
        _ = StartController();
        Assert.Equal(Outcome.Failed, (await Ask(Quoted)).Outcome);
        Assert.Single(_desktop.Actions);
    }

    [Fact]
    public async Task Stop_from_the_watchdog_ends_a_question()
    {
        _desktop.Files["/work/note.txt"] = "old";
        _ = StartController();
        Assert.Equal(Outcome.Stopped, (await Ask(Quoted, m => { if (m is ApproveAction) _watchdog.Source.Cancel(); })).Outcome);
    }

    [Fact]
    public async Task A_watchdog_that_closes_is_not_called_the_persons_stop()
    {
        _watchdog.Lost = true;
        _desktop.Interfere = _ => { _watchdog.Source.Cancel(); return null; };
        _ = StartController();
        var result = await Ask(Quoted);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.DoesNotContain("by you", result.Message);
    }

    [Fact]
    public async Task The_window_closing_is_a_stop()
    {
        _desktop.Files["/work/note.txt"] = "old";
        var controller = StartController();
        _ = Ask(Quoted, m => { if (m is ApproveAction) _down.Dispose(); });
        Assert.Equal(Outcome.Stopped, await controller.WaitAsync(TimeSpan.FromSeconds(20)));
    }

    [Fact]
    public async Task A_frozen_controller_is_ended_and_the_window_says_what_was_done()
    {
        using var frozen = new ManualResetEventSlim();
        _desktop.Interfere = option => { if (option.Kind == ActionKind.Type) frozen.Wait(); return null; };
        _ = StartController();
        var result = await Ask(Quoted, m => { if (m is Working { Phase: Phase.Acting } w && w.Doing.StartsWith("Type")) _ = _client.StopAsync(); });
        frozen.Set();
        Assert.Equal(Outcome.Stopped, result.Outcome);
        Assert.Contains("Already done: Open Notepad", result.Message);
        Assert.Contains("partly done: Type into", result.Message);
        Assert.True(_ended > 0);
    }

    [Fact]
    public async Task Progress_messages_for_multiline_controls_are_one_line()
    {
        _desktop.ExtraPageItems.Add(new("f1", Kinds.Edit, "Full\nname\u202E", ""));
        var picker = new ScriptedPicker(
            ScriptedPicker.Label("Open the web"),
            options => new(options.Single(o => o.Target?.Id == "f1").Number, "Ada Tran"),
            ScriptedPicker.Label("Everything"));
        _ = StartController(_ => Task.FromResult(new Tools(_desktop, picker, new FixedFinder([]), _places)));
        var result = await Ask("Open http://127.0.0.1:5000/form/a and enter \"Ada Tran\"");
        Assert.Equal(Outcome.Done, result.Outcome);
        var step = Assert.Single(_heard.OfType<StepDone>(), s => s.Action.Contains("Ada Tran"));
        Assert.DoesNotContain('\n', step.Action);
        Assert.DoesNotContain('\r', step.Action);
        Assert.DoesNotContain('\u202E', step.Action);
        var working = Assert.Single(_heard.OfType<Working>(), w => w.Phase == Phase.Acting && w.Doing.Contains("Ada Tran"));
        Assert.DoesNotContain('\n', working.Doing);
        Assert.DoesNotContain('\u202E', working.Doing);
    }

    [Fact]
    public async Task A_model_that_will_not_load_is_explained()
    {
        _ = StartController(_ => throw new InvalidOperationException("The model server closed."));
        var result = await Ask(Quoted);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("model server closed", result.Message);
    }

    [Theory]
    [InlineData("Open \"/work/v0.1\"")]
    [InlineData("Open /work/v0.1")]
    public async Task Folder_with_a_dot_opens_quoted_and_unquoted(string request)
    {
        _places.Known.Add("/work/v0.1");
        _ = StartController();
        var result = await Ask(request, m => { if (m is ConfirmValues c) _client.Answer(c.Question, true); });
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(["OpenFolder /work/v0.1"], _desktop.Actions);
    }

    [Fact]
    public async Task File_without_ending_can_be_saved()
    {
        _found = [new("Buy milk.", FoundAs.Text), new("/work/README", FoundAs.File)];
        _ = StartController();
        var result = await Ask("Open Notepad, type the note \"Buy milk.\" and save it as \"/work/README\".");
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Buy milk.", _desktop.Files["/work/README"]);
    }

    [Fact]
    public async Task File_without_ending_that_never_appears_is_not_done()
    {
        _found = [new("Buy milk.", FoundAs.Text), new("/work/README", FoundAs.File)];
        var picker = new ScriptedPicker(
            ScriptedPicker.Label("Open Notepad"),
            ScriptedPicker.Label("Type into", "Buy milk."),
            ScriptedPicker.Label("Save"),
            ScriptedPicker.Label("Type into", "/work/README"),
            ScriptedPicker.Label("Click the button \"Save\""),
            options =>
            {
                _desktop.Files.Remove("/work/README");
                return ScriptedPicker.Label("Everything")(options);
            });
        _ = StartController(_ => Task.FromResult(new Tools(_desktop, picker, new FixedFinder(_found), _places)));
        var result = await Ask("Open Notepad, type the note \"Buy milk.\" and save it as \"/work/README\".");
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("/work/README", result.Message);
    }

    [Fact]
    public async Task Quoted_path_in_missing_parent_opens_nothing()
    {
        _ = StartController();
        var result = await Ask("Open Notepad, type the note \"Buy milk.\" and save it as \"/nope/note.txt\".");
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Contains("There is no folder \"/nope\"", result.Message);
        Assert.Empty(_desktop.Actions);
    }

    [Fact]
    public async Task Rename_in_folder_with_a_dot_works_end_to_end()
    {
        _places.Known.Add("/work/v0.1");
        _places.Files["/work/v0.1"] = ["a.txt"];
        _desktop.Files["/work/v0.1/a.txt"] = "A";
        _ = StartController();
        var result = await Ask("In the folder \"/work/v0.1\", rename \"a.txt\" to \"b.txt\".");
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(["/work/v0.1/b.txt"], _desktop.Files.Keys);
    }

    [Fact]
    public async Task Request_with_quotes_inside_note_asks_and_saves_whole_sentence()
    {
        const string whole = "Remember to say \"thank you\" to Mom";
        _found = [new(whole, FoundAs.Text), new("/work/note.txt", FoundAs.File)];
        var confirmed = false;
        _ = StartController();
        var result = await Ask($"Open Notepad, write {whole} and save it as \"/work/note.txt\".", m =>
        {
            if (m is not ConfirmValues c) return;
            confirmed = true;
            Assert.Contains(c.Values, v => v.As == FoundAs.Text && v.Value == whole);
            _client.Answer(c.Question, true);
        });
        Assert.True(confirmed);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(whole, _desktop.Files["/work/note.txt"]);
    }

    [Fact]
    public async Task Quoted_note_request_with_words_before_quote_does_not_ask()
    {
        _found = [new("the note \"Buy milk.\"", FoundAs.Text), new("/work/n.txt", FoundAs.File)];
        var confirmed = false;
        _ = StartController();
        var result = await Ask("Open Notepad, type the note \"Buy milk.\" and save it as \"/work/n.txt\".", m =>
        {
            if (m is ConfirmValues c) { confirmed = true; _client.Answer(c.Question, false); }
        });
        Assert.False(confirmed);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Buy milk.", _desktop.Files["/work/n.txt"]);
    }

    [Fact]
    public async Task Unquoted_full_path_to_new_file_asks_and_saves()
    {
        _found = [new("Buy milk.", FoundAs.Text), new("/work/n.txt", FoundAs.File)];
        var confirmed = false;
        _ = StartController();
        var result = await Ask("Open Notepad, type the note \"Buy milk.\" and save it as /work/n.txt", m =>
        {
            if (m is not ConfirmValues c) return;
            confirmed = true;
            Assert.Contains(c.Values, v => v.As == FoundAs.File && v.Value == "/work/n.txt");
            _client.Answer(c.Question, true);
        });
        Assert.True(confirmed);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal("Buy milk.", _desktop.Files["/work/n.txt"]);
    }

    private sealed class FakeWatchdog : IWatchdog, IDisposable
    {
        public CancellationTokenSource Source { get; } = new();
        public volatile bool Watching = true, Asking;
        public Action? OnCheck { get; set; }
        public bool Lost { get; set; }
        public CancellationToken Stop => Source.Token;
        public bool IsWatching() { OnCheck?.Invoke(); return Watching; }
        public IDisposable WhileAsking() { Asking = true; return this; }
        public void Dispose() => Asking = false;
    }

    private sealed class FixedFinder(Found[] found) : IFinder
    {
        public Task<IReadOnlyList<Found>> FindAsync(string request, CancellationToken stop) => Task.FromResult<IReadOnlyList<Found>>(found);
    }

    private sealed class NoPlaces : IPlaces
    {
        public List<string> Known { get; } = ["/docs", "/work"];
        public Dictionary<string, string[]> Files { get; } = [];
        public IReadOnlyList<string> Usual => ["/docs"];
        public string? Named(string name) => null;
        public bool FolderExists(string path) => Known.Contains(path.Replace('\\', '/'));
        public IReadOnlyList<string> FilesIn(string folder) => Files.GetValueOrDefault(folder.Replace('\\', '/'), []);
    }
}
