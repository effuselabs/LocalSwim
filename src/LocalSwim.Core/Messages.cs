using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalSwim.Core;

/// <summary>
/// What the app window and the controller say to each other, one line of JSON each. They talk over the controller's own
/// input and output, which only the program that started it holds, so no other program can join in.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Start), "start")]
[JsonDerivedType(typeof(Answer), "answer")]
[JsonDerivedType(typeof(StopNow), "stop")]
[JsonDerivedType(typeof(Working), "working")]
[JsonDerivedType(typeof(StepDone), "step")]
[JsonDerivedType(typeof(ConfirmValues), "confirm")]
[JsonDerivedType(typeof(ApproveAction), "approve")]
[JsonDerivedType(typeof(Finished), "finished")]
public abstract record Message;

// From the window.
public sealed record Start(string Request) : Message;
public sealed record Answer(int Question, bool Yes) : Message;
public sealed record StopNow : Message;

// From the controller.
public enum Phase { Loading, Reading, Thinking, Acting }

/// <param name="Doing">What it is doing or about to do, in words for the person.</param>
public sealed record Working(Phase Phase, string Doing) : Message;
public sealed record StepDone(string Action, bool Changed) : Message;
public sealed record ConfirmValues(int Question, IReadOnlyList<Meaning> Values) : Message;
public sealed record ApproveAction(int Question, string Action, string Target, string Consequence) : Message;
public sealed record Finished(Outcome Outcome, string Message) : Message;

/// <summary>Sends and receives messages as lines. Sending is safe from any thread.</summary>
public sealed class Link(TextReader input, TextWriter output)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly Lock _gate = new();

    /// <summary>False when the other side has gone.</summary>
    public bool Send(Message message)
    {
        var line = JsonSerializer.Serialize(message, Json);
        lock (_gate)
        {
            try
            {
                output.Write(line + "\n");
                output.Flush();
                return true;
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { return false; }
        }
    }

    /// <summary>Null when the other side has gone, or said something that is not a message.</summary>
    public async Task<Message?> ReceiveAsync(CancellationToken stop = default)
    {
        try { return await input.ReadLineAsync(stop) is { } line ? JsonSerializer.Deserialize<Message>(line, Json) : null; }
        catch (Exception e) when (e is IOException or ObjectDisposedException or JsonException or NotSupportedException) { return null; }
    }
}
