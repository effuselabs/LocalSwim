using LocalSwim.Core;

namespace LocalSwim.Tests;

public class QuickCommandTests
{
    private static QuickCommand? Parse(string request) => QuickCommand.Parse(request, Platform.Windows);

    [Theory]
    [InlineData("Open Calculator", "Calculator")]
    [InlineData("  open the calculator app. ", "Calculator")]
    [InlineData("launch file explorer", "File Explorer")]
    public void Opens_a_listed_app(string request, string app) =>
        Assert.Equal((ActionKind.OpenApp, app), (Parse(request)!.Kind, Parse(request)!.Argument));

    [Theory]
    [InlineData("go to example.com", "https://example.com")]
    [InlineData("Visit https://example.com/A?b=1.", "https://example.com/A?b=1")]
    [InlineData("search YouTube for salt and pepper", "https://www.youtube.com/results?search_query=salt%20and%20pepper")]
    [InlineData("search the web for \"a&b=c #1\"", "https://duckduckgo.com/?q=a%26b%3Dc%20%231")]
    public void Opens_the_address_the_person_typed(string request, string address) =>
        Assert.Equal((ActionKind.OpenUrl, address), (Parse(request)!.Kind, Parse(request)!.Argument));

    [Theory]
    [InlineData("Open Calculator and work out 12 times 13")]
    [InlineData("Open Terminal")]
    [InlineData("open notes.md")]
    [InlineData("go to example.com and scroll down")]
    [InlineData("search for my tax return")] // Could mean files, so it must not reach a search engine.
    [InlineData("search the web for \"\"")]
    [InlineData("go to file:///etc/passwd")]
    [InlineData("go to javascript:alert(1)")]
    [InlineData("")]
    public void Anything_else_goes_to_the_model(string request) => Assert.Null(Parse(request));

    [Fact]
    public void Each_system_has_its_own_apps()
    {
        Assert.NotNull(QuickCommand.Parse("open Finder", Platform.Mac));
        Assert.Null(QuickCommand.Parse("open Finder", Platform.Windows));
    }

    [Fact]
    public void A_failure_is_reported_and_not_repeated()
    {
        var desktop = new FakeDesktop { Interfere = _ => ActionResult.NothingChanged("it is not installed") };
        var result = Parse("open calculator")!.Run(desktop, _ => { }, default);
        Assert.Equal(Outcome.Failed, result.Outcome);
        Assert.Contains("not installed", result.Message);
        Assert.Single(desktop.Actions);
    }

    [Fact]
    public void Success_takes_one_step_without_the_model()
    {
        var result = Parse("open calculator")!.Run(new FakeDesktop(), _ => { }, default);
        Assert.Equal(Outcome.Done, result.Outcome);
        Assert.Equal(0, Assert.Single(result.Steps).ModelMs);
    }

    [Fact]
    public void A_stop_before_it_starts_changes_nothing()
    {
        var desktop = new FakeDesktop();
        Assert.Equal(Outcome.Stopped, Parse("open calculator")!.Run(desktop, _ => { }, new CancellationToken(true)).Outcome);
        Assert.Empty(desktop.Actions);
    }
}
