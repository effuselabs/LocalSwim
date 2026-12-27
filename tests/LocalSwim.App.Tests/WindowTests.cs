using System.IO.Pipes;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LocalSwim.App;
using LocalSwim.Core;

namespace LocalSwim.App.Tests;

/// <summary>Opens the real window without a screen, and plays the controller's part.</summary>
public sealed class WindowTests : IDisposable
{
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
    private readonly FakeHost _host = new();

    public static class TestApp
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseSkia().UseHeadless(new() { UseHeadlessDrawing = false });
    }

    [Fact]
    public Task Shows_each_step_and_then_the_result() => OnScreen(async window =>
    {
        await StartRequest(window, "Rename \"C:\\a\\list.txt\" to \"C:\\a\\groceries.txt\"");
        Assert.True(Shown(window, "StopButton"));
        Assert.Equal("Rename \"C:\\a\\list.txt\" to \"C:\\a\\groceries.txt\"", (await _host.Hears<Start>()).Request);
        _host.Controller.Send(new Working(Phase.Acting, "Rename list.txt to groceries.txt"));
        await Until(() => Text(window, "Heading").StartsWith("Rename"));
        _host.Controller.Send(new StepDone("Rename list.txt to groceries.txt", true));
        _host.Controller.Send(new Working(Phase.Thinking, "Choosing the next step"));
        await Until(() => Text(window, "Heading") == "Choosing the next step" && Shown(window, "DonePanel"));
        Save(window, "working");
        _host.Controller.Send(new Finished(Outcome.Done, "Finished and checked."));
        await Until(() => Text(window, "Heading") == "Done");
        Assert.False(Shown(window, "StopButton"));
        Save(window, "done");
    });

    [Fact]
    public Task Enter_never_means_yes() => OnScreen(async window =>
    {
        await StartRequest(window, "Save it");
        await _host.Hears<Start>();
        _host.Controller.Send(new ApproveAction(7, "Replace the file budget.txt", "Notepad", "The old contents are lost."));
        await Until(() => Text(window, "Heading") == "Is this OK?");
        Save(window, "approve");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(new Answer(7, false), await _host.Hears<Answer>());
        Assert.True(Shown(window, "StopButton"));
    });

    [Theory]
    [InlineData(PhysicalKey.Y, true)]
    [InlineData(PhysicalKey.N, false)]
    public Task Values_are_confirmed_by_keyboard(PhysicalKey key, bool yes) => OnScreen(async window =>
    {
        await StartRequest(window, "Type buy milk into Notepad and save it as shopping in my Documents");
        await _host.Hears<Start>();
        _host.Controller.Send(new ConfirmValues(1, [new("buy milk", "buy milk", FoundAs.Text), new("shopping", @"C:\Users\sam\Documents\shopping.txt", FoundAs.File)]));
        await Until(() => Text(window, "Heading") == "Is this what you meant?");
        Save(window, "confirm");
        window.KeyPressQwerty(PhysicalKey.AltLeft, RawInputModifiers.Alt);
        window.KeyPressQwerty(key, RawInputModifiers.Alt);
        Assert.Equal(new Answer(1, yes), await _host.Hears<Answer>());
    });

    [Fact]
    public Task Escape_stops_and_later_news_does_not_hide_it() => OnScreen(async window =>
    {
        await StartRequest(window, "Do it");
        await _host.Hears<Start>();
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        await _host.Hears<StopNow>();
        _host.Controller.Send(new Working(Phase.Acting, "Something else"));
        await Task.Delay(100);
        Assert.Equal("Stopping", Text(window, "Heading"));
        _host.Controller.Send(new Finished(Outcome.Stopped, "Stopped by you. No step was finished."));
        await Until(() => Text(window, "Heading") == "Stopped");
        Save(window, "stopped");
        Assert.Equal("Do it", window.FindControl<TextBox>("RequestBox")!.Text);
    });

    [Fact]
    public Task A_frozen_controller_is_ended_and_closing_waits_for_it() => OnScreen(async window =>
    {
        await StartRequest(window, "Do it");
        await _host.Hears<Start>();
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Close();
        Assert.False(closed);
        await Until(() => closed);
        Assert.True(_host.Ended);
    });

    [Fact]
    public Task Says_what_it_waits_for_after_five_seconds() => OnScreen(async window =>
    {
        await StartRequest(window, "Do it");
        await _host.Hears<Start>();
        _host.Controller.Send(new Working(Phase.Loading, "Loading the model"));
        await Task.Delay(3000);
        Assert.False(Shown(window, "Waiting"));
        await Until(() => Shown(window, "Waiting"));
        Assert.Contains("loading the model", Text(window, "Waiting"));
        Save(window, "waiting");
    });

    [Fact]
    public Task Says_what_is_missing_and_does_not_start() => OnScreen(window =>
    {
        Save(window, "missing");
        Assert.Contains("model", Text(window, "Detail"));
        Assert.False(Shown(window, "StartButton") || Shown(window, "RequestBox") || Shown(window, "FixButton"));
        return Task.CompletedTask;
    }, new("There is no model yet."));

    [Fact]
    public Task A_fix_that_fails_says_so_and_one_that_works_lets_you_start()
    {
        var tries = 0;
        return OnScreen(async window =>
        {
            Save(window, "fix");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await Until(() => Text(window, "Waiting") == "That did not work.");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await Until(() => Shown(window, "RequestBox"));
        }, new("Internet access is not blocked yet.", "Block it", progress =>
        {
            if (++tries == 2) _host.IsMissing = null;
            return Task.FromResult(tries == 2 ? null : "That did not work.");
        }));
    }

    [Fact]
    public Task Everything_that_can_be_used_has_a_name_for_screen_readers() => OnScreen(async window =>
    {
        Save(window, "ask");
        AssertNamed(window);
        await StartRequest(window, "Save it");
        await _host.Hears<Start>();
        AssertNamed(window);
        _host.Controller.Send(new ApproveAction(7, "Replace budget.txt", "Notepad", "The old contents are lost."));
        await Until(() => Text(window, "Heading") == "Is this OK?");
        AssertNamed(window);
    });

    // ---- Helpers ----

    private static void AssertNamed(Window window)
    {
        foreach (var control in window.GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox && c.IsEffectivelyVisible && c.TemplatedParent is null))
            Assert.False(string.IsNullOrWhiteSpace(ControlAutomationPeer.CreatePeerForElement(control).GetName()), $"{control.Name} has no name");
    }

    private Task OnScreen(Func<MainWindow, Task> test, Missing? missing = null) => Session.Dispatch(async () =>
    {
        _host.IsMissing = missing;
        var window = new MainWindow(_host);
        window.Show();
        await test(window);
        window.Close();
        return true;
    }, CancellationToken.None);

    private static async Task StartRequest(MainWindow window, string request)
    {
        window.KeyTextInput(request);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Task.Yield();
    }

    private static string Text(Window window, string name) => window.FindControl<TextBlock>(name)!.Text ?? "";
    private static bool Shown(Window window, string name) => window.FindControl<Control>(name)!.IsEffectivelyVisible;

    private static async Task Until(Func<bool> ready)
    {
        for (var i = 0; i < 400 && !ready(); i++) await Task.Delay(25);
        Assert.True(ready(), "It did not happen within 10 seconds.");
    }

    /// <summary>Set LOCALSWIM_PICTURES to a folder to look at each state.</summary>
    private static void Save(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("LOCALSWIM_PICTURES") is not { } folder) return;
        window.SetRenderScaling(2);
        Dispatcher.UIThread.RunJobs();
        window.CaptureRenderedFrame()?.Save(Path.Combine(folder, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    public void Dispose() => _host.Dispose();

    private sealed class FakeHost : IControllerHost, IDisposable
    {
        private readonly AnonymousPipeServerStream _down = new(PipeDirection.Out), _up = new(PipeDirection.In);
        private readonly Link _window;

        public FakeHost()
        {
            _window = new(new StreamReader(_up), new StreamWriter(_down));
            Controller = new(new StreamReader(new AnonymousPipeClientStream(PipeDirection.In, _down.ClientSafePipeHandle)),
                new StreamWriter(new AnonymousPipeClientStream(PipeDirection.Out, _up.ClientSafePipeHandle)));
        }

        public Link Controller { get; }
        public bool Ended { get; private set; }
        public Missing? IsMissing { get; set; }
        public Missing? Missing() => IsMissing;
        public ControllerClient Start() => new(_window, () => Ended = true, TimeSpan.FromMilliseconds(300));

        public async Task<T> Hears<T>() where T : Message =>
            Assert.IsType<T>(await Task.Run(() => Controller.ReceiveAsync()).WaitAsync(TimeSpan.FromSeconds(10)));

        public void Dispose() { _down.Dispose(); _up.Dispose(); }
    }
}
