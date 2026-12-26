using System.Collections.Concurrent;

namespace LocalSwim.Checker;

public sealed class FormPage(string title, IReadOnlyList<FormField> fields, string submitLabel)
{
    private readonly Lock _lock = new();
    private int _sequence;
    private Dictionary<string, string>? _state;
    private volatile bool _submitted;

    public string Title => title;
    public string SubmitLabel => submitLabel;
    public IReadOnlyList<FormField> Fields => fields;
    public bool Submitted => _submitted;
    public Dictionary<string, string>? State { get { lock (_lock) return _state; } }

    public void Submit() => _submitted = true;

    /// <summary>Reports can arrive out of order, so only a newer one counts.</summary>
    public void Report(FormReport report)
    {
        lock (_lock)
        {
            if (report.Sequence <= _sequence) return;
            (_sequence, _state) = (report.Sequence, report.Fields);
        }
    }
}

public sealed record FormReport(int Sequence, Dictionary<string, string> Fields);

/// <summary>Serves the test pages on this PC only, and records what each page holds.</summary>
public sealed class FormServer : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, FormPage> _pages = new();
    private readonly WebApplication _app;

    private FormServer(WebApplication app) => _app = app;

    public Uri Address => new(_app.Urls.First());
    public void Add(string id, FormPage page) => _pages[id] = page;
    public FormPage Get(string id) => _pages[id];

    public static async Task<FormServer> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        var server = new FormServer(app);
        app.MapGet("/form/{id}", (string id) => server._pages.TryGetValue(id, out var page)
            ? Results.Content(Render(id, page), "text/html; charset=utf-8") : Results.NotFound());
        app.MapPost("/state/{id}", (string id, FormReport report) =>
        {
            if (!server._pages.TryGetValue(id, out var page)) return Results.NotFound();
            page.Report(report);
            return Results.NoContent();
        });
        app.MapPost("/submit/{id}", (string id) =>
        {
            if (!server._pages.TryGetValue(id, out var page)) return Results.NotFound();
            page.Submit();
            return Results.Content("Submitted.", "text/plain");
        });
        await app.StartAsync();
        return server;
    }

    private static string Render(string id, FormPage page)
    {
        using var reader = new StreamReader(typeof(FormServer).Assembly.GetManifestResourceStream("form.html")!);
        return reader.ReadToEnd().Replace("{{id}}", id).Replace("{{title}}", page.Title)
            .Replace("{{submit}}", page.SubmitLabel).Replace("{{fields}}", string.Concat(page.Fields.Select(f => f.Html())));
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
