using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace LocalSwim.Downloader;

/// <summary>One file with a fixed address and checksum. A download that stopped part way carries on where it was.</summary>
public sealed record ModelFile(string Name, Uri Address, string Sha256)
{
    /// <summary>Qwen3-VL 4B by the Qwen team, Apache-2.0. The one the prototype was tested with.</summary>
    public static readonly ModelFile Standard = new("Qwen3VL-4B-Q4_K_M.gguf",
        new("https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF/resolve/main/Qwen3VL-4B-Q4_K_M.gguf"),
        "66358cb18bb6b3b1b6675aa412c7a88ef01d228f481184d13668e5201c730a0a");

    private const long KeepFree = 1L << 30;

    /// <summary>Saves the file in the folder under its real name only once its checksum matches.</summary>
    /// <param name="freeSpace">How many bytes the folder's drive has left.</param>
    public async Task SaveAsync(string folder, HttpClient http, Action<long, long> progress, Func<long> freeSpace, CancellationToken stop)
    {
        Directory.CreateDirectory(folder);
        var (path, part) = (Path.Combine(folder, Name), Path.Combine(folder, Name + ".part"));
        await using (var file = new FileStream(part, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            await FetchAsync(file, http, progress, freeSpace, stop);
            file.Position = 0;
            var actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, stop));
            if (actual != Sha256)
            {
                file.SetLength(0); // Starting again is the only way to put it right.
                throw new InvalidDataException("The download is damaged or is not the file we expected, so it was thrown away. Try again.");
            }
        }
        File.Move(part, path, overwrite: true);
    }

    private async Task FetchAsync(FileStream file, HttpClient http, Action<long, long> progress, Func<long> freeSpace, CancellationToken stop)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, Address);
        if (file.Length > 0) request.Headers.Range = new RangeHeaderValue(file.Length, null);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable) return; // It was already complete. The checksum decides.
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.PartialContent) file.SetLength(0);
        file.Position = file.Length;

        var missing = response.Content.Headers.ContentLength ?? 0;
        var total = file.Length + missing;
        if (freeSpace() < missing + KeepFree)
            throw new IOException($"There is not enough room. It needs {(missing + KeepFree) / 1e9:0.0} GB free on this drive.");
        await using var body = await response.Content.ReadAsStreamAsync(stop);
        var buffer = new byte[1 << 20];
        while (await body.ReadAsync(buffer, stop) is > 0 and var count)
        {
            await file.WriteAsync(buffer.AsMemory(0, count), stop);
            progress(file.Length, total);
        }
    }
}
