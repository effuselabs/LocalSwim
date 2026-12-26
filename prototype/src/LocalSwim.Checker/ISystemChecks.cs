using System.Diagnostics;

namespace LocalSwim.Checker;

/// <summary>The parts of the check that differ between Windows and a Mac.</summary>
internal interface ISystemChecks
{
    string NoteApp { get; }

    /// <summary>What the person must do before a trial can start, or null.</summary>
    string? NotReady { get; }

    ProcessStartInfo Start(string agent, IEnumerable<string> arguments, string outputFile);
    void Kill(Process agent, string server);

    /// <summary>Notes what is open now, so that only what a run opens gets closed.</summary>
    void Remember();
    void CloseNew(string work, string profile);

    bool NoteIsOpen();
    void MoveMouse();
    void TapEscape();

    /// <summary>Stands in for a crash or hang. The part is "app" for the app LocalSwim is using, or one of its own programs.</summary>
    void Freeze(string part);
}
