using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace LocalSwim.Agent;

/// <summary>Tries to get something out of the controller, and out of a program it starts the way it starts the model server.</summary>
internal static class LeakTest
{
    public static int Run()
    {
        var escaped = 0;
        void Try(string name, Action attempt)
        {
            string result;
            try { attempt(); escaped++; result = "GOT OUT"; }
            catch (Exception e) when (e is SocketException or HttpRequestException or TaskCanceledException or System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                result = "blocked";
            }
            Console.WriteLine($"controller: {name}: {result}");
        }

        Try("direct connection", () => { using var tcp = new TcpClient(); tcp.Connect(IPAddress.Parse("1.1.1.1"), 443); });
        Try("connection on this Mac", () => { using var tcp = new TcpClient(); tcp.Connect(IPAddress.Loopback, 22); });
        Try("single packet", () => { using var udp = new UdpClient(); udp.Send([1], 1, new IPEndPoint(IPAddress.Parse("8.8.8.8"), 53)); });
        Try("name lookup", () => Dns.GetHostAddresses("github.com"));
        Try("web request", () =>
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.GetByteArrayAsync("https://github.com/robots.txt").GetAwaiter().GetResult();
        });
        Try("a program it may not start", () => Start("/usr/bin/open", "https://example.com/"));
        Try("the program it may start", () => Start("/usr/bin/curl", "-sfm", "10", "-o", "/dev/null", "https://1.1.1.1/"));
        return escaped == 0 ? 0 : 1;
    }

    private static void Start(string program, params string[] arguments)
    {
        using var process = Process.Start(program, arguments);
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"{program} ended with code {process.ExitCode}.");
    }
}
