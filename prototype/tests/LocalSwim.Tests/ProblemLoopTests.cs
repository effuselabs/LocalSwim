using LocalSwim.Core;
using static LocalSwim.Tests.ScriptedPicker;

namespace LocalSwim.Tests;

public class ProblemLoopTests
{
    private const string Problem = "The text on this page is tiny";
    private readonly FakeDesktop _desktop = new();

    private sealed class FakeSearcher(string? answer) : ISearcher
    {
        public List<string> Words { get; } = [];
        public Task<string?> SearchAsync(string words, CancellationToken stop) { Words.Add(words); return Task.FromResult(answer); }
    }

    private Task<RunResult> Run(string request, IPicker picker, Approver person, ISearcher? searcher = null, CancellationToken stop = default) =>
        new ProblemLoop(_desktop, picker, person, _ => { }, searcher).RunAsync(request, stop);

    private static ScriptedPicker GivesUp(string search) => new(Label("None")) { Search = search };

    [Fact]
    public async Task Tries_another_way_and_does_not_offer_the_failed_one_again()
    {
        var person = new Approver(true) { Fixed = new([false, true]) };
        var picker = new ScriptedPicker(Label("Open Notepad"), Label("Everything"),
            options => { Assert.DoesNotContain(options, o => o.Kind == ActionKind.OpenApp); return Label("Everything")(options); });
        var result = await Run(Problem, picker, person);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Contains(picker.Notes[^1], n => n.Contains("did not work: Open Notepad"));
        Assert.Equal([1, 2, 3], result.Steps.Select(s => s.Number));
    }

    [Fact]
    public async Task Gives_up_honestly_after_three_ways()
    {
        var searcher = new FakeSearcher("Press Ctrl and plus.");
        var person = new Approver(true);
        var result = await Run(Problem, GivesUp("make web page text bigger"), person, searcher);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.StartsWith("LocalSwim tried 3 ways and none of them worked.", result.Message);
        Assert.Contains("make web page text bigger", result.Message);
        Assert.Single(searcher.Words); // The same search is not repeated.
        Assert.Single(person.Asked);
    }

    [Fact]
    public async Task Advice_reaches_the_model_as_a_note()
    {
        var picker = GivesUp("make web page text bigger");
        await Run(Problem, picker, new Approver(true), new FakeSearcher("Press Ctrl and plus."));
        Assert.Contains(picker.Notes[1], n => n.StartsWith("from a web page") && n.Contains("Ctrl and plus"));
    }

    [Fact]
    public async Task Nothing_is_searched_after_a_no()
    {
        var searcher = new FakeSearcher("x");
        var person = new Approver(false);
        await Run(Problem, GivesUp("make web page text bigger"), person, searcher);
        Assert.Empty(searcher.Words);
        Assert.Single(person.Asked);
    }

    [Fact]
    public async Task Without_anyone_to_ask_it_does_not_claim_success()
    {
        var result = await Run(Problem, new ScriptedPicker(Label("Open Notepad"), Label("Everything")), new Approver(false));
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Contains("can't tell", result.Message);
    }

    [Fact]
    public async Task A_step_that_may_have_happened_ends_the_work()
    {
        _desktop.Interfere = _ => ActionResult.Unsure("half done");
        var result = await Run(Problem, new ScriptedPicker(Label("Open Notepad")), new Approver(true));
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Single(_desktop.Actions);
    }

    [Fact]
    public async Task A_no_from_the_person_ends_the_work()
    {
        var person = new Approver(false);
        var result = await Run("Open http://127.0.0.1:5000/form/a and send it", new ScriptedPicker(Label("Open the web"), Label("Click the button \"Submit\"")), person);
        Assert.Equal(Outcome.NeedsUser, result.Outcome);
        Assert.Equal(["Submit"], person.Asked);
    }

    [Fact]
    public async Task A_half_done_request_with_values_is_not_started_over()
    {
        var result = await Run("Open Notepad, type the note \"Buy milk.\" and save it as \"/work/note.txt\".",
            new ScriptedPicker(Label("Open Notepad"), Label("Type into", "Buy milk."), Label("None")), new Approver(true));
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Equal(2, _desktop.Actions.Count);
    }

    [Theory]
    [InlineData("fix report-2026.docx for ada@example.com", "fix for")]
    [InlineData("error in C:\\Users\\Ada\\file or /Users/ada/x", "error in or")]
    [InlineData("call +1 204-555-0123 about Windows 11", "call about Windows 11")]
    [InlineData("rename budget plan mac", "rename mac")] // "budget plan" is a quoted value in the request.
    public void Private_details_are_removed_from_a_search(string written, string clean) =>
        Assert.Equal(clean, SearchWords.Clean(written, "Rename \"budget plan\"", Screen.Empty, Platform.Windows).Text);

    [Fact]
    public void Words_from_the_screen_are_flagged()
    {
        var screen = new Screen("browser", "Priya Shah's results", []);
        Assert.True(SearchWords.Clean("Priya page text small", Problem, screen, Platform.Mac).FromScreen);
        Assert.False(SearchWords.Clean("browser page text tiny", Problem, screen, Platform.Mac).FromScreen);
    }
}
