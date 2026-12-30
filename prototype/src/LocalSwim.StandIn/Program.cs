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
    var prompt = body["messages"]![1]!["content"]!.GetValue<string>();
    var finding = body["response_format"]!["json_schema"]!["schema"]!["properties"]!["files"] is not null;
    var answer = finding ? StandIn.Find(prompt) : new JsonObject { ["number"] = StandIn.Pick(prompt) };
    var content = answer.ToJsonString();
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

        if (lines.Contains("Does the request ask for this step?")) return Find("Yes");

        // The second question: which value goes here?
        if (lines.FirstOrDefault(l => l.StartsWith("next step: ", StringComparison.Ordinal)) is { } step)
        {
            var place = QuotedPart().Match(step).Value;
            var match = options.FirstOrDefault(o => request.Contains($"{place.Trim('"')} is {o.Label}")
                || request.Contains($"set {place.Trim('"')} to {o.Label}")
                || request.Contains($"rename {place} to {o.Label}")
                || request.Contains($"type the note {o.Label}") && place.StartsWith("\"Text", StringComparison.Ordinal)
                || request.Contains($"save it as {o.Label}") && place is "\"File name:\"" or "\"Save As:\"");
            return match.Number > 0 ? match.Number : options[^1].Number;
        }

        foreach (var (number, label) in options)
        {
            if (label.StartsWith("Click the", StringComparison.Ordinal) && !label.EndsWith("(now chosen)", StringComparison.Ordinal)
                && new[] { "pick", "press" }.Any(verb => request.Contains($"{verb} {QuotedPart().Match(label).Value}"))) return number;
            if (label.StartsWith("Rename", StringComparison.Ordinal) && request.Contains($"rename {QuotedPart().Match(label).Value} to")) return number;
            if (label.StartsWith("Type into", StringComparison.Ordinal) || label.StartsWith("Choose from", StringComparison.Ordinal)) return number;
        }
        foreach (var start in new[] { "Click the button \"Save\"", "Save this note", "Everything in the request is finished" })
            if (Find(start) is > 0 and var next) return next;
        return Find("None of these");
    }

    /// <summary>Finds the values in the checker's own wording, without quotes. It understands nothing else.</summary>
    public static JsonObject Find(string prompt)
    {
        var line = prompt.Replace("\n", "");
        var matches = PlainWording().Matches(line);
        IEnumerable<string> All(string kind) => matches.SelectMany(m => m.Groups[kind].Captures).Select(c => c.Value);
        var files = All("file").ToList();
        if (files.Count == 0 && Regex.Match(line, """save it as "(?<file>[^"]+\\README)"\.""") is { Success: true } readme)
            files.Add(readme.Groups["file"].Value);
        JsonArray Words(IEnumerable<string> items) => new([.. items.Select(w => JsonValue.Create(w))]);
        return new() { ["folder"] = All("folder").FirstOrDefault() ?? "", ["files"] = Words(files), ["text"] = Words(All("text")) };
    }

    [GeneratedRegex("""type the note (?<text>[^"]+?) and save it as (?<file>[^"]+) in (?<folder>[^"]+)$|rename (?<file>[^" ]+) to (?<file>[^" ]+) in (?<folder>[^"]+)$|set [A-Z][a-z ]+ to (?<text>[^"]+)$|(?:pick|press) (?<text>[^"]+)$|(?:[.,] )[A-Z][a-z ]+ is (?<text>[^"]+?)(?=, [A-Z]|\. Do not)""")]
    private static partial Regex PlainWording();
    [GeneratedRegex(@"^(\d+)\. (.*)$")] private static partial Regex OptionLine();
    [GeneratedRegex("\"[^\"]+\"")] private static partial Regex QuotedPart();
}
