namespace LocalSwim.Core;

/// <summary>A separate program that watches for the person's stop, and ends the controller if it does not stop in time.</summary>
public interface IWatchdog
{
    /// <summary>Cancelled when the person stops LocalSwim, and when the watchdog itself is gone.</summary>
    CancellationToken Stop { get; }

    /// <summary>True when the watchdog closed by itself, so a stop that follows was not the person's.</summary>
    bool Lost { get; }

    /// <summary>True only when the watchdog has just answered. Nothing is done on screen without it.</summary>
    bool IsWatching();

    /// <summary>Moving the mouse to answer a question is not a stop.</summary>
    IDisposable WhileAsking();
}
