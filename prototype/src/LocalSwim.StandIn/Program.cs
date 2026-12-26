// A stand-in for the real model, used in automated checks. It follows fixed rules, so it proves that the
// software around the model works. It says nothing about how well a real model picks.
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var port = args[Array.IndexOf(args, "--port") + 1];
var host = args[Array.IndexOf(args, "--host") + 1];
var key = Environment.GetEnvironmentVariable("LLAMA_API_KEY");

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
var app = builder.Build();
app.Urls.Add(host.EndsWith(".sock", StringComparison.Ordinal) ? $"http://unix:{host}" : $"http://127.0.0.1:{port}");
app.MapGet("/health", () => "ok");
app.MapPost("/v1/chat/completions", async (HttpRequest http) =>
{
    if (http.Headers.Authorization != $"Bearer {key}") return Results.Unauthorized();
    var body = (await JsonNode.ParseAsync(http.Body))!;
    // Lets the stop test press stop while the model is still thinking.
    if (int.TryParse(Environment.GetEnvironmentVariable("STANDIN_DELAY_MS"), out var delay)) await Task.Delay(delay);
    var number = StandIn.Pick(body["messages"]![1]!["content"]!.GetValue<string>());
    var content = new JsonObject { ["number"] = number }.ToJsonString();
    return Results.Json(new { choices = new[] { new { message = new { role = "assistant", content } } } });
});
app.Run();

public static partial class StandIn
{
    public static int Pick(string prompt)
    {
        var lines = prompt.Split('\n', StringSplitOptions.TrimEntries);
        var request = lines[0];
        var options = lines.SkipWhile(l => l != "options:").Select(l => OptionLine().Match(l)).Where(m => m.Success)
            .Select(m => (Number: int.Parse(m.Groups[1].Value), Label: m.Groups[2].Value)).ToList();

        int Find(string start) => options.FirstOrDefault(o => o.Label.StartsWith(start, StringComparison.Ordinal)).Number;

        foreach (var start in new[] { "Open the web page", "Open the folder", "Open Notepad", "Open TextEdit" })
            if (Find(start) is > 0 and var open) return open;

        // The second question: which value goes here?
        if (lines.FirstOrDefault(l => l.StartsWith("next step: ", StringComparison.Ordinal)) is { } step)
        {
            var place = QuotedPart().Match(step).Value;
            var match = options.FirstOrDefault(o => request.Contains($"{place.Trim('"')} is {o.Label}")
                || request.Contains($"rename {place} to {o.Label}")
                || request.Contains($"type the note {o.Label}") && place.StartsWith("\"Text", StringComparison.Ordinal)
                || request.Contains($"save it as {o.Label}") && place is "\"File name:\"" or "\"Save As:\"");
            return match.Number > 0 ? match.Number : options[^1].Number;
        }

        foreach (var (number, label) in options)
        {
            if (label.StartsWith("Rename", StringComparison.Ordinal) && request.Contains($"rename {QuotedPart().Match(label).Value} to")) return number;
            if (label.StartsWith("Type into", StringComparison.Ordinal) || label.StartsWith("Choose from", StringComparison.Ordinal)) return number;
        }
        foreach (var start in new[] { "Click the button \"Save\"", "Save this note", "Everything in the request is finished" })
            if (Find(start) is > 0 and var next) return next;
        return Find("None of these");
    }

    [GeneratedRegex(@"^(\d+)\. (.*)$")] private static partial Regex OptionLine();
    [GeneratedRegex("\"[^\"]+\"")] private static partial Regex QuotedPart();
}
