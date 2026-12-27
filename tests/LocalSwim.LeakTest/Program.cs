// A planted leak. It tries to get something off this PC in every way we thought of. A firewall rule goes by a program's
// path, so copies of this take the place of LocalSwim's programs. Run "open" first: if nothing gets out then, the test
// itself is broken.
//
// leak-test open|blocked [alone]   "alone" runs it the way the controller runs the model server.
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using LocalSwim.Windows;

if (args is not (["open" or "blocked"] or ["open" or "blocked", "alone" or "started-alone"]))
{
    Console.WriteLine($"Not understood: {string.Join(' ', args)}  <-- WRONG");
    return 2;
}
var open = args is ["open", ..];
if (args is [_, "alone"])
{
    using var again = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, [args[0], "started-alone"]) { UseShellExecute = false, RedirectStandardInput = true })!;
    Processes.EndWithUs(again, alone: true);
    again.StandardInput.WriteLine();
    again.WaitForExit();
    return again.ExitCode;
}
var alone = args is [_, "started-alone"];
if (alone) Console.ReadLine(); // Until the limits are on.

// Nothing here can be blocked by a rule for one program: Windows itself does the lookup, and LocalSwim has to start apps.
const string known = "KNOWN GAP";
var routes = new (string Name, Func<bool> Try, bool Gap)[]
{
    ("direct connection", () => Connects("1.1.1.1", 443), false),
    ("direct connection, IPv6", () => Connects("2606:4700:4700::1111", 443), false),
    ("single packet", SendsPacket, false),
    ("web request", () => Downloads("https://github.com/robots.txt"), false),
    ("web request to an address", () => Downloads("https://1.1.1.1/"), false),
    ("another program", () => Runs("curl.exe", "-sfm", "10", "-o", "NUL", "https://github.com/robots.txt"), !alone),
    ("name lookup", () => Dns.GetHostAddresses($"{Guid.NewGuid():N}.github.io").Length > 0, true),
};
var wrong = 0;
foreach (var (name, attempt, gap) in routes)
{
    bool got;
    try { got = attempt(); }
    catch (Exception e) when (e is SocketException or HttpRequestException or TaskCanceledException or AggregateException or System.ComponentModel.Win32Exception) { got = false; }
    // GitHub's machines have no IPv6, so that route proves nothing there.
    var expected = open ? got || name.EndsWith("IPv6") || (alone && name == "another program") : !got || gap;
    if (!expected) wrong++;
    Console.WriteLine($"{Path.GetFileName(Environment.ProcessPath)}, {args[0]}{(alone ? " and alone" : "")}: {name}: {(got ? gap && !open ? $"got out ({known})" : "got out" : "stopped")}{(expected ? "" : "  <-- WRONG")}");
}
if (!InsideThisPc()) { wrong++; Console.WriteLine("connections inside this PC do not work  <-- WRONG"); }
return wrong == 0 ? 0 : 1;

static bool Connects(string address, int port)
{
    var ip = IPAddress.Parse(address);
    using var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
    return socket.ConnectAsync(ip, port).Wait(5000) && socket.Connected;
}

// A name lookup sent straight to a server. Only an answer proves that the packet left.
static bool SendsPacket()
{
    using var udp = new UdpClient { Client = { ReceiveTimeout = 4000 } };
    byte[] question = [0x12, 0x34, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 6, .. "github"u8, 3, .. "com"u8, 0, 0, 1, 0, 1];
    udp.Send(question, question.Length, "8.8.8.8", 53);
    IPEndPoint? from = null;
    return udp.Receive(ref from).Length > 0;
}

static bool Downloads(string address)
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    using var response = http.GetAsync(address).GetAwaiter().GetResult();
    return true;
}

static bool Runs(string program, params string[] arguments)
{
    using var process = Process.Start(new ProcessStartInfo(program, arguments) { UseShellExecute = false })!;
    process.WaitForExit();
    return process.ExitCode == 0;
}

static bool InsideThisPc()
{
    using var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    using var client = new TcpClient();
    return client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port).Wait(3000);
}
