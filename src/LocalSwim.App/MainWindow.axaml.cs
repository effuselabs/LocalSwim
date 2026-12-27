using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using LocalSwim.Core;

namespace LocalSwim.App;

/// <summary>The app's one window. It takes a request, shows what is happening, asks questions, and always shows Stop.</summary>
public sealed partial class MainWindow : Window
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly IControllerHost _host;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _sinceNews = new();
    private ControllerClient? _controller;
    private Missing? _missing;
    private Working? _now;
    private int _question;
    private bool _stopping, _closing;

    /// <summary>For the design preview only.</summary>
    public MainWindow() : this(new NoHost()) { }

    public MainWindow(IControllerHost host)
    {
        _host = host;
        InitializeComponent();
        StartButton.Click += (_, _) => _ = StartAsync();
        FixButton.Click += (_, _) => _ = FixAsync();
        AgainButton.Click += (_, _) => ShowAsk();
        StopButton.Click += (_, _) => Stop();
        NoButton.Click += (_, _) => Answer(false);
        YesButton.Click += (_, _) => Answer(true);
        RequestBox.TextChanged += (_, _) => StartButton.IsEnabled = CanStart;
        RequestBox.AddHandler(KeyDownEvent, OnRequestKey, RoutingStrategies.Tunnel);
        KeyDown += OnKey;
        _timer.Tick += (_, _) => ShowWaiting();
        Closing += OnClosing;
        Opened += (_, _) => { MoveToCorner(); ShowAsk(); };
    }

    private bool CanStart => _controller is null && !string.IsNullOrWhiteSpace(RequestBox.Text);

    // ---- What the window shows ----

    private void Show(string heading, string detail = "", bool ask = false, bool question = false, bool stop = false, bool again = false)
    {
        Heading.Text = heading;
        SetText(Detail, detail);
        SetText(Waiting, "");
        AskPanel.IsVisible = StartButton.IsVisible = ask;
        QuestionPanel.IsVisible = AnswerButtons.IsVisible = question;
        FixButton.IsVisible = false;
        StopPanel.IsVisible = stop;
        AgainButton.IsVisible = again;
        DonePanel.IsVisible = !ask && DoneList.Children.Count > 0;
    }

    private static void SetText(TextBlock block, string text)
    {
        block.Text = text;
        block.IsVisible = text.Length > 0;
    }

    private void ShowAsk()
    {
        DoneList.Children.Clear();
        _missing = _host.Missing();
        if (_missing is not null)
        {
            Show("Before you start", _missing.Text);
            FixButton.Content = _missing.Button;
            FixButton.IsVisible = FixButton.IsEnabled = _missing.Fix is not null;
            FixButton.Focus();
            return;
        }
        Show("What should I do?", ask: true);
        StartButton.IsEnabled = CanStart;
        RequestBox.Focus();
        RequestBox.SelectAll();
    }

    private async Task FixAsync()
    {
        if (_missing?.Fix is not { } fix) return;
        FixButton.IsEnabled = false;
        var problem = await fix(new Progress<string>(text => SetText(Waiting, text)));
        ShowAsk(); // Looks again, so the same thing can't be missing without being shown.
        if (problem is not null && _missing is not null) SetText(Waiting, problem);
    }

    private void ShowWorking(Working working)
    {
        _now = working;
        _sinceNews.Restart();
        Show(working.Doing, $"You asked: {RequestBox.Text?.Trim()}", stop: true);
        StopHint.Text = "Esc or moving the mouse also stops it";
    }

    /// <summary>After five seconds without news, says what it is waiting for.</summary>
    private void ShowWaiting()
    {
        if (_now is null || _question != 0 || _sinceNews.Elapsed < Patience) return;
        SetText(Waiting, _now.Phase switch
        {
            Phase.Loading => "Still loading the model. The first time after a restart takes longest.",
            Phase.Reading => "Still waiting for the model to read your request.",
            Phase.Thinking => "Still waiting for the model to choose.",
            _ => "Still waiting for the app to respond.",
        });
    }

    private void ShowQuestion(int question, string heading, string yes, params (string Label, string Text)[] facts)
    {
        _question = question;
        QuestionPanel.Children.Clear();
        foreach (var (label, text) in facts)
        {
            var fact = new StackPanel { Spacing = 1 };
            fact.Children.Add(new TextBlock { Text = label });
            fact.Children.Add(new TextBlock { Text = text, Classes = { "fact" } });
            QuestionPanel.Children.Add(fact);
        }
        Show(heading, question: true);
        YesButton.Content = yes;
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        NoButton.Focus(); // A stray Enter must never mean yes.
    }

    private void AddDone(StepDone step)
    {
        DoneList.Children.Add(new TextBlock { Text = step.Changed ? step.Action : $"Did not work: {step.Action}", Foreground = Brushes.White });
        DonePanel.IsVisible = true;
        DoneScroll.ScrollToEnd();
    }

    private void ShowFinished(Finished finished)
    {
        // The list below the water already says what was done.
        var (heading, next) = finished.Outcome switch
        {
            Outcome.Done => ("Done", ""),
            Outcome.Stopped => ("Stopped", "Nothing will continue by itself."),
            Outcome.NeedsUser => ("I need your help", "Change the request, or finish it yourself."),
            _ => ("That did not work", "Look at what was done before you try again."),
        };
        Show(heading, finished.Outcome == Outcome.Done ? finished.Message : $"{finished.Message}\n\n{next}", again: true);
        AgainButton.Content = finished.Outcome == Outcome.Done ? "New request" : "Change the request";
        if (finished.Outcome == Outcome.Done) RequestBox.Text = "";
        AgainButton.Focus();
    }

    // ---- What the person does ----

    private async Task StartAsync()
    {
        if (!CanStart || _host.Missing() is not null) return;
        _stopping = false;
        ShowWorking(new(Phase.Loading, "Getting ready"));
        StopButton.Focus();
        _timer.Start();
        Finished finished;
        try
        {
            _controller = _host.Start();
            finished = await _controller.RunAsync(RequestBox.Text!.Trim(), message => Dispatcher.UIThread.Post(() => Hear(message)));
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            finished = new(Outcome.Failed, $"LocalSwim could not start: {e.Message}");
        }
        // Behind anything it said just before, so a late step can't replace the result.
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            _timer.Stop();
            (_controller, _now, _question) = (null, null, 0);
            ShowFinished(finished);
            if (_closing) Close();
        }, DispatcherPriority.Background);
    }

    private void Hear(Message message)
    {
        if (_controller is null) return;
        switch (message)
        {
            case StepDone step: AddDone(step); break;
            case var _ when _stopping: break; // Keep saying that it is stopping.
            case Working working: ShowWorking(working); break;
            case ConfirmValues confirm:
                ShowQuestion(confirm.Question, "Is this what you meant?", "_Yes, start", [.. confirm.Values.Select(v => (v.As switch
                {
                    FoundAs.File => $"File, from “{v.Words}”",
                    FoundAs.Folder => $"Folder, from “{v.Words}”",
                    _ => "Text to type",
                }, v.Value))]);
                break;
            case ApproveAction approve:
                ShowQuestion(approve.Question, "Is this OK?", "_Yes, do it", ("LocalSwim wants to", approve.Action), ("In", approve.Target), ("What that does", approve.Consequence));
                break;
        }
    }

    private void Answer(bool yes)
    {
        if (_question == 0) return;
        var question = _question;
        _question = 0;
        ShowWorking(new(Phase.Thinking, yes ? "Carrying on" : "Leaving that out"));
        StopButton.Focus();
        _controller?.Answer(question, yes);
    }

    private void Stop()
    {
        if (_controller is null || _stopping) return;
        _stopping = true;
        Heading.Text = "Stopping";
        SetText(Waiting, "");
        _now = null;
        _ = _controller.StopAsync();
    }

    private void OnRequestKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift)) return;
        e.Handled = true;
        _ = StartAsync();
    }

    /// <summary>The watchdog hears Esc everywhere, but only once it has started.</summary>
    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _question == 0) Stop();
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_controller is null) return;
        e.Cancel = true; // It closes once the controller has stopped.
        _closing = true;
        Stop();
    }

    /// <summary>Out of the way of the window it works in.</summary>
    private void MoveToCorner()
    {
        if (Screens.Primary is not { } screen) return;
        var (area, size) = (screen.WorkingArea, PixelSize.FromSize(FrameSize ?? ClientSize, screen.Scaling));
        var margin = (int)(16 * screen.Scaling);
        Position = new(area.Right - size.Width - margin, area.Bottom - size.Height - margin);
    }

    private sealed class NoHost : IControllerHost
    {
        public Missing? Missing() => null;
        public ControllerClient Start() => throw new InvalidOperationException("This is only a preview.");
    }
}
