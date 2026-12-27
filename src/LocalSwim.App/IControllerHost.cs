using LocalSwim.Core;

namespace LocalSwim.App;

/// <summary>Something LocalSwim needs before it can work.</summary>
/// <param name="Text">What is missing and what the person can do about it.</param>
/// <param name="Button">What the button that fixes it says, if there is one.</param>
/// <param name="Fix">What that button does. It can report how far it is, and returns why it did not work, or null.</param>
public sealed record Missing(string Text, string? Button = null, Func<IProgress<string>, Task<string?>>? Fix = null);

/// <summary>Starts the controller. Each system does it in its own way.</summary>
public interface IControllerHost
{
    /// <summary>Null when it can start. Otherwise what is missing and what the person can do about it.</summary>
    Missing? Missing();

    /// <summary>Starts a new controller for one request.</summary>
    ControllerClient Start();
}
