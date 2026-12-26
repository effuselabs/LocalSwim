using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace LocalSwim.Agent;

/// <summary>Runs the model as a separate program that only this PC can reach, with a new random key each time.</summary>
internal sealed class ModelServer : IDisposable
{
    private readonly Process _process;
    private readonly StreamWriter? _log;

    private ModelServer(Process process, Uri address, string key, StreamWriter? log)
        => (_process, Address, Key, _log) = (process, address, key, log);

    public Uri Address { get; }
    public string Key { get; }

    public static async Task<ModelServer> StartAsync(string program, string model, string? logPath, CancellationToken stop)
    {
        var port = FreePort();
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var info = new ProcessStartInfo(program)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        foreach (var argument in new[]
        {
            "--model", model, "--host", "127.0.0.1", "--port", $"{port}", "--ctx-size", "8192", "--parallel", "1",
            "--n-gpu-layers", "99", "--offline", "--no-webui",
        }) info.ArgumentList.Add(argument);
        info.Environment["LLAMA_API_KEY"] = key; // Not on the command line, where other programs could read it.

        var log = logPath is null ? null : new StreamWriter(logPath) { AutoFlush = true };
        var process = Process.Start(info) ?? throw new InvalidOperationException("The model server did not start.");
        void Write(object _, DataReceivedEventArgs e)
        {
            if (log is null || e.Data is null) return;
            lock (log) { try { log.WriteLine(e.Data); } catch (ObjectDisposedException) { } }
        }
        process.OutputDataReceived += Write;
        process.ErrorDataReceived += Write;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var server = new ModelServer(process, new Uri($"http://127.0.0.1:{port}/"), key, log);
        try
        {
            await server.WaitUntilReadyAsync(stop);
            return server;
        }
        catch
        {
            server.Dispose();
            throw;
        }
    }

    private async Task WaitUntilReadyAsync(CancellationToken stop)
    {
        using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(5) };
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromMinutes(3))
        {
            if (_process.HasExited) throw new InvalidOperationException($"The model server closed with code {_process.ExitCode}.");
            try
            {
                using var response = await http.GetAsync(new Uri(Address, "health"), stop);
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) when (!stop.IsCancellationRequested) { }
            await Task.Delay(200, stop);
        }
        throw new TimeoutException("The model server took more than 3 minutes to load.");
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public void Dispose()
    {
        try
        {
            if (!_process.HasExited) _process.Kill(entireProcessTree: true);
            _process.WaitForExit(5000);
        }
        catch (InvalidOperationException) { }
        _process.Dispose();
        if (_log is not null) lock (_log) _log.Dispose();
    }
}
