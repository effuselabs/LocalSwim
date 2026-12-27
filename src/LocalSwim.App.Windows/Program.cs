using Avalonia;
using LocalSwim.App;
using LocalSwim.App.Windows;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var host = new WindowsHost(args);
        return AppBuilder.Configure(() => new App(host)).UseWin32().UseSkia().UseHarfBuzz().StartWithClassicDesktopLifetime([]);
    }
}
