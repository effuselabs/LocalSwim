using LocalSwim.Core;

namespace LocalSwim.App;

/// <summary>Starts the controller. Each system does it in its own way.</summary>
public interface IControllerHost
{
    /// <summary>Null when it can start. Otherwise what is missing and what the person can do about it.</summary>
    string? Missing();

    /// <summary>Starts a new controller for one request.</summary>
    ControllerClient Start();
}
