using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace LocalSwim.App;

public sealed class App(IControllerHost? host) : Application
{
    /// <summary>For design tools and tests, which open the window themselves.</summary>
    public App() : this(null) { }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (host is not null && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(host);
        base.OnFrameworkInitializationCompleted();
    }
}
