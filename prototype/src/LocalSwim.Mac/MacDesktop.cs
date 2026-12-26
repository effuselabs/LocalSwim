using System.Text.Encodings.Web;
using System.Text.Json;
using LocalSwim.Core;
using Microsoft.Win32.SafeHandles;

namespace LocalSwim.Mac;

/// <summary>
/// Passes each step to the Swift helper, which reads and operates windows. They talk over two pipes that the
/// launcher created, so no other program can give the helper orders.
/// </summary>
public sealed class MacDesktop : IDesktop, IDisposable
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly StreamReader _replies;
    private readonly StreamWriter _requests;
    private readonly string _browserProfile;
    private readonly TimeSpan _patience;
    private CancellationToken _stop;
    private int _id;

    /// <param name="patience">How long the helper may take over one step before it counts as hung.</param>
    public MacDesktop(Stream replies, Stream requests, string browserProfile, TimeSpan? patience = null)
    {
        _replies = new StreamReader(replies);
        _requests = new StreamWriter(requests) { AutoFlush = true, NewLine = "\n" };
        _browserProfile = browserProfile;
        _patience = patience ?? TimeSpan.FromMinutes(2);
    }

    /// <summary>The launcher always hands over the pipes as 3 and 4.</summary>
    public static MacDesktop FromLauncher(string browserProfile) => new(
        new FileStream(new SafeFileHandle(3, ownsHandle: true), FileAccess.Read, 1),
        new FileStream(new SafeFileHandle(4, ownsHandle: true), FileAccess.Write, 1), browserProfile);

    public Platform Platform => Platform.Mac;

    /// <summary>Fails with a clear message when macOS has not given permission.</summary>
    public void CheckPermission(CancellationToken stop) => Ask(new { Op = "hello" }, stop);

    public Screen Observe(CancellationToken stop)
    {
        _stop = stop;
        return Ask(new { Op = "observe" }, stop).Screen ?? throw new HelperException("The helper sent no screen.");
    }

    public bool StillThere(UiItem target) => Ask(new { Op = "there", Target = target }, _stop).Ok;

    public ActionResult Act(Option option, string text, CancellationToken stop)
    {
        var reply = Ask(new { Op = "act", Kind = option.Kind.ToString(), option.Argument, option.Target, Text = text, Profile = _browserProfile }, stop);
        stop.ThrowIfCancellationRequested();
        return new(reply.Ok, reply.MayHaveHappened, reply.Detail);
    }

    public bool FileExists(string path) => File.Exists(path);

    public string? ReadFile(string path)
    {
        try { return File.ReadAllText(path).ReplaceLineEndings("\n").TrimEnd('\n'); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Waits for the reply, but not for longer than the person's patience: a stop ends the wait even if the helper hangs.</summary>
    private Reply Ask(object request, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        var id = ++_id;
        var body = JsonSerializer.SerializeToNode(request, Json)!.AsObject();
        body["id"] = id;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(_patience);
        try
        {
            _requests.WriteLine(body.ToJsonString(Json));
            while (true)
            {
                // Reading a pipe can't be cancelled on a Mac, so the wait is what gets cancelled.
                var line = Task.Run(_replies.ReadLine).WaitAsync(limit.Token).GetAwaiter().GetResult()
                    ?? throw new HelperException("The part that operates other apps has closed.");
                var reply = JsonSerializer.Deserialize<Reply>(line, Json)!;
                if (reply.Id != id) continue;
                return reply.Error is null ? reply : throw new HelperException(reply.Error);
            }
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            throw new HelperException("The part that operates other apps stopped answering.");
        }
        catch (IOException) { throw new HelperException("The part that operates other apps has closed."); }
    }

    public void Dispose()
    {
        // The reader may still be waiting on a hung helper, so it is left for the program's end.
        try { _requests.Dispose(); } catch (IOException) { }
    }

    private sealed record Reply(int Id, string? Error, bool Ok, bool MayHaveHappened, string Detail, Screen? Screen);
}

/// <summary>The helper can't work at all. The message is shown to the person as it is.</summary>
public sealed class HelperException(string message) : Exception(message);
