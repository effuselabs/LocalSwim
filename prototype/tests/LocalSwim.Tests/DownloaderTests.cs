using System.Net;
using System.Security.Cryptography;
using LocalSwim.Downloader;

namespace LocalSwim.Tests;

public sealed class DownloaderTests : IDisposable
{
    private static readonly byte[] Contents = RandomNumberGenerator.GetBytes(3_000_000);
    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;
    private readonly ModelFile _file = new("m.gguf", new("https://example.test/m.gguf"), Convert.ToHexStringLower(SHA256.HashData(Contents)));

    private Task Save(Site site, long free = long.MaxValue) => _file.SaveAsync(_folder, new HttpClient(site), (_, _) => { }, () => free, default);
    private string Full => Path.Combine(_folder, "m.gguf");
    private string Part => Full + ".part";

    [Fact]
    public async Task Carries_on_where_a_broken_download_stopped()
    {
        File.WriteAllBytes(Part, Contents[..1_000_000]);
        var site = new Site(Contents);
        await Save(site);
        Assert.Equal(1_000_000, site.AskedFrom);
        Assert.Equal(Contents, File.ReadAllBytes(Full));
        Assert.False(File.Exists(Part));
    }

    [Fact]
    public async Task Starts_again_when_the_site_ignores_where_it_was()
    {
        File.WriteAllBytes(Part, [1, 2, 3]);
        await Save(new(Contents) { Partial = false });
        Assert.Equal(Contents, File.ReadAllBytes(Full));
    }

    [Fact]
    public async Task A_complete_part_only_needs_checking()
    {
        File.WriteAllBytes(Part, Contents);
        await Save(new(Contents));
        Assert.True(File.Exists(Full));
    }

    [Fact]
    public async Task A_changed_file_is_never_kept()
    {
        var changed = Contents.ToArray();
        changed[^1] ^= 1;
        await Assert.ThrowsAsync<InvalidDataException>(() => Save(new(changed)));
        Assert.False(File.Exists(Full));
        Assert.Equal(0, new FileInfo(Part).Length);
    }

    [Fact]
    public async Task Says_when_there_is_no_room_before_downloading()
    {
        await Assert.ThrowsAsync<IOException>(() => Save(new(Contents), free: 1000));
        Assert.Equal(0, new FileInfo(Part).Length);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private sealed class Site(byte[] contents) : HttpMessageHandler
    {
        public bool Partial { get; init; } = true;
        public long AskedFrom { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            AskedFrom = request.Headers.Range?.Ranges.First().From ?? 0;
            if (!Partial) return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(contents) });
            return Task.FromResult(AskedFrom >= contents.Length ? new(HttpStatusCode.RequestedRangeNotSatisfiable)
                : new HttpResponseMessage(AskedFrom > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new ByteArrayContent(contents[(int)AskedFrom..]) });
        }
    }
}
