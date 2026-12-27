// The only part of LocalSwim that may use the internet. It runs only when the person presses Download, fetches one file from
// a fixed address, and sends nothing about the person or the computer.
using LocalSwim.Downloader;

if (args.Length != 1)
{
    Console.Error.WriteLine("localswim-downloader <folder for the model>");
    return 2;
}
using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
var shown = -1L;
try
{
    var folder = Path.GetFullPath(args[0]);
    await ModelFile.Standard.SaveAsync(folder, http, (done, total) =>
    {
        var percent = total > 0 ? done * 100 / total : 0;
        if (percent == shown) return;
        shown = percent;
        Console.WriteLine($"{percent}% of {total / 1e9:0.0} GB");
    }, () => new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace, CancellationToken.None);
    return 0;
}
catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(e is HttpRequestException ? "The download stopped. Check the internet connection and press Download again. It carries on where it was." : e.Message);
    return 1;
}
