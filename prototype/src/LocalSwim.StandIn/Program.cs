// A stand-in for the real model, used in automated checks. It follows fixed rules, so it proves that the
// software around the model works. It says nothing about how well a real model picks.
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var port = args[Array.IndexOf(args, "--port") + 1];
var key = Environment.GetEnvironmentVariable("LLAMA_API_KEY");

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
var app = builder.Build();
app.Urls.Add($"http://127.0.0.1:{port}");
app.MapGet("/health", () => "ok");
app.MapPost("/v1/chat/completions", async (HttpRequest http) =>
{
    if (http.Headers.Authorization != $"Bearer {key}") return Results.Unauthorized();
    var body = (await JsonNode.ParseAsync(http.Body))!;
    var (number, value) = StandIn.Pick(body["messages"]![1]!["content"]!.GetValue<string>());
    var content = new JsonObject { ["number"] = number, ["value"] = value }.ToJsonString();
    return Results.Json(new { choices = new[] { new { message = new { role = "assistant", content } } } });
});
app.Run();

public static partial class StandIn
{
    public static (int Number, int Value) Pick(string prompt)
    {
        var lines = prompt.Split('\n', StringSplitOptions.TrimEntries);
        var request = lines[0];
        var done = string.Join('\n', lines.SkipWhile(l => l != "done_so_far:").TakeWhile(l => l != "options:" && l != "values:"));
        var values = lines.Select(l => ValueLine().Match(l)).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        var options = lines.SkipWhile(l => l != "options:").Select(l => OptionLine().Match(l)).Where(m => m.Success)
            .Select(m => (Number: int.Parse(m.Groups[1].Value), Label: m.Groups[2].Value)).ToList();

        int Find(string start) => options.FirstOrDefault(o => o.Label.StartsWith(start, StringComparison.OrdinalIgnoreCase)).Number;
        int Value(Func<string, bool> match) => values.FindIndex(v => match(v)) + 1;
        bool IsPath(string v) => v.Contains('\\') || v.StartsWith('/');

        foreach (var start in new[] { "Open the web page", "Open the folder", "Open Notepad" })
            if (Find(start) is > 0 and var open) return (open, 0);

        foreach (var (number, label) in options)
        {
            var file = RenameLine().Match(label);
            if (file.Success && values.Contains(file.Groups[1].Value))
                return (number, Value(v => !IsPath(v) && v != file.Groups[1].Value));
            var field = FieldLine().Match(label);
            var wanted = field.Success ? Regex.Match(request, Regex.Escape(field.Groups[1].Value) + " is \"([^\"]+)\"") : Match.Empty;
            if (wanted.Success) return (number, Value(v => v == wanted.Groups[1].Value));
        }

        if (Find("Click the button \"Save\"") is > 0 and var save)
        {
            var path = Value(IsPath);
            return done.Contains(values[path - 1]) ? (save, 0) : (Find("Type into"), path);
        }
        if (Find("Save this note") is > 0 and var saveNote)
        {
            var note = Value(v => !IsPath(v));
            return done.Contains(values[note - 1]) ? (saveNote, 0) : (Find("Type into"), note);
        }
        return (Find("Everything in the request is finished") is > 0 and var finished ? finished : Find("None of these"), 0);
    }

    [GeneratedRegex(@"^value \d+: (.*)$")] private static partial Regex ValueLine();
    [GeneratedRegex(@"^(\d+)\. (.*)$")] private static partial Regex OptionLine();
    [GeneratedRegex("^Rename the file \"(.+)\"$")] private static partial Regex RenameLine();
    [GeneratedRegex("^(?:Type into|Choose a value in the list) \"(.+?)\" \\(now")] private static partial Regex FieldLine();
}
