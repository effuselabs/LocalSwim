using System.Runtime.InteropServices;
using System.Text.Json;
using LocalSwim.Core;
using LocalSwim.Mac;

namespace LocalSwim.Agent;

/// <summary>What the program needs from a Mac. The launcher watches for Esc and the mouse, and ends this program if it does not close in time.</summary>
internal sealed class Host : IDisposable
{
    public const string StopHint = "Press Esc or move the mouse to stop.";
    private readonly CancellationTokenSource _stop = new();
    private readonly PosixSignalRegistration _signal;

    public Host(Action forceQuit)
    {
        _ = forceQuit;
        _signal = PosixSignalRegistration.Create(PosixSignal.SIGINT, signal =>
        {
            signal.Cancel = true;
            _ = _stop.CancelAsync();
        });
    }

    public CancellationToken Stop => _stop.Token;

    public IDesktop OpenDesktop(string browserProfile)
    {
        var desktop = MacDesktop.FromLauncher(browserProfile);
        desktop.CheckPermission(Stop);
        return desktop;
    }

    /// <summary>There is no window to ask in yet, so the answer is No.</summary>
    public bool Confirm() => false;
    public static IPlaces Places() => Core.Places.OfThisUser();

    public void Dispose() => _signal.Dispose();

    public static int? RunExtra(string? command, IReadOnlyDictionary<string, string> values, JsonSerializerOptions json) =>
        command == "leak-test" ? LeakTest.Run() : null;
}
