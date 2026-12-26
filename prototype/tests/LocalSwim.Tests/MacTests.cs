using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json.Nodes;
using LocalSwim.Core;
using LocalSwim.Mac;
using Microsoft.AspNetCore.Builder;

namespace LocalSwim.Tests;

/// <summary>The Mac parts that don't need a Mac: talking to the helper, and to a model behind a private file.</summary>
public sealed class MacTests : IDisposable
{
    private readonly AnonymousPipeServerStream _requests = new(PipeDirection.In), _replies = new(PipeDirection.Out);
    private readonly MacDesktop _desktop;

    public MacTests() => _desktop = Connect(patience: TimeSpan.FromSeconds(1));

    private MacDesktop Connect(TimeSpan patience) => new(
        new AnonymousPipeClientStream(PipeDirection.In, _replies.ClientSafePipeHandle),
        new AnonymousPipeClientStream(PipeDirection.Out, _requests.ClientSafePipeHandle), "/profile", patience);

    public void Dispose()
    {
        _desktop.Dispose();
        _requests.Dispose();
        _replies.Dispose();
    }

    private Task Helper(Func<JsonNode, string> answer) => Task.Run(() =>
    {
        using var reader = new StreamReader(_requests, leaveOpen: true);
        var request = JsonNode.Parse(reader.ReadLine()!)!;
        _replies.Write(System.Text.Encoding.UTF8.GetBytes(answer(request) + "\n"));
    });

    [Fact]
    public async Task A_step_reaches_the_helper_and_its_answer_comes_back()
    {
        JsonNode? seen = null;
        var helper = Helper(r => { seen = r; return $$"""{"id":{{r["id"]}},"ok":false,"mayHaveHappened":true,"detail":"half done"}"""; });
        var target = new UiItem("e1", Kinds.Edit, "Café", "old");
        var result = _desktop.Act(new(1, ActionKind.Type, "", target), "new", default);
        await helper;
        Assert.Equal(ActionResult.Unsure("half done"), result);
        Assert.Equal(("act", "Type", "new", "e1", "Café"), ((string)seen!["op"]!, (string)seen["kind"]!, (string)seen["text"]!, (string)seen["target"]!["id"]!, (string)seen["target"]!["name"]!));
    }

    [Fact]
    public async Task Missing_permission_is_an_error_and_not_an_empty_screen()
    {
        var helper = Helper(r => $$"""{"id":{{r["id"]}},"ok":false,"mayHaveHappened":false,"detail":"","error":"no permission"}""");
        Assert.Equal("no permission", Assert.Throws<HelperException>(() => _desktop.Observe(default)).Message);
        await helper;
    }

    [Fact]
    public void A_stop_does_not_wait_for_a_hung_helper()
    {
        // Far more patience than the test allows, so only the stop can end the wait, even on a slow computer.
        var desktop = Connect(patience: TimeSpan.FromMinutes(2));
        using var stop = new CancellationTokenSource(100);
        var clock = Stopwatch.StartNew();
        Assert.ThrowsAny<OperationCanceledException>(() => desktop.Observe(stop.Token));
        Assert.InRange(clock.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void A_hung_helper_ends_the_run() =>
        Assert.Contains("stopped answering", Assert.Throws<HelperException>(() => _desktop.Observe(default)).Message);

    [Fact]
    public async Task The_model_can_be_reached_through_a_private_file()
    {
        if (OperatingSystem.IsWindows()) return;
        var socket = Path.Combine(Path.GetTempPath(), $"ls-{Guid.NewGuid():N}"[..12] + ".sock");
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();
        app.Urls.Add($"http://unix:{socket}");
        app.MapPost("/v1/chat/completions", () => """{"choices":[{"message":{"content":"{\"number\":2}"}}]}""");
        await app.StartAsync();
        using var picker = new LocalModelPicker(new("http://127.0.0.1:80/"), "key", socket: socket);
        var choice = await picker.PickAsync("Open TextEdit", Screen.Empty, [], [], [], [], default);
        Assert.Equal(2, choice.Number);
    }
}
