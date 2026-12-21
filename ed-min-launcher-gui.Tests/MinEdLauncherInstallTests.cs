using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;

namespace ed_min_launcher_gui.Tests;

/// <summary>
/// <see cref="MinEdLauncherInstaller"/>'s download, check and extract, with a made-up GitHub answer and a temp "game folder".
/// The "exe" is a few bytes of text and is never started.
/// </summary>
public sealed class MinEdLauncherInstallTests : IDisposable
{
    private const string Url = MinEdLauncherInstaller.AllowedDownloadPrefix + "v0.14.0/min-ed-launcher_v0.14.0_win-x64.zip";

    private readonly TempFolder temp = new();
    private readonly List<string> requests = [];

    public void Dispose() => this.temp.Dispose();

    private string Installed => this.temp.File(MinEdLauncherInstaller.ExeName);

    private static byte[] Zip(string entryName, string content)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry(entryName).Open());
            writer.Write(content);
        }

        return stream.ToArray();
    }

    private async Task<string> Install(byte[] download, byte[]? sha256, long? size = null, HttpStatusCode status = HttpStatusCode.OK, bool knownLength = true, string url = Url)
    {
        using var client = new HttpClient(new Handler(request =>
        {
            this.requests.Add(request.RequestUri!.ToString());
            return new HttpResponseMessage(status)
            {
                Content = knownLength ? new ByteArrayContent(download) : new StreamContent(new NoLengthStream(download)),
            };
        }));
        var release = new MinEdRelease(new Version(0, 14, 0), "v0.14.0", url, sha256, size);
        return await MinEdLauncherInstaller.InstallAsync(client, release, this.temp.Path, new Silent(), TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]   // GitHub gave no checksum: installed, with a line saying it wasn't checked
    public async Task GoodDownload_ReplacesTheExe(bool withHash)
    {
        File.WriteAllText(Installed, "old");
        byte[] zip = Zip("min-ed-launcher_v0.14.0_win-x64/" + MinEdLauncherInstaller.ExeName, "new");

        string path = await Install(zip, withHash ? SHA256.HashData(zip) : null, zip.Length);

        Assert.Equal(Installed, path);
        Assert.Equal("new", File.ReadAllText(Installed));
        Assert.Equal([MinEdLauncherInstaller.ExeName], this.temp.FileNames());   // no .new file left
        Assert.Equal([Url], this.requests);
    }

    [Fact]
    public async Task WrongHash_InstallsNothing()
    {
        File.WriteAllText(Installed, "old");
        byte[] zip = Zip(MinEdLauncherInstaller.ExeName, "tampered");

        InvalidDataException e = await Assert.ThrowsAsync<InvalidDataException>(() => Install(zip, new byte[32]));

        Assert.Contains("checksum", e.Message);
        Assert.Equal("old", File.ReadAllText(Installed));
    }

    [Theory]
    [InlineData(true)]    // refused by its Content-Length
    [InlineData(false)]   // no length given: stopped while downloading
    public async Task TooBigDownload_IsStopped(bool knownLength)
    {
        var big = new byte[MinEdLauncherInstaller.DownloadSlack + 2];

        InvalidDataException e = await Assert.ThrowsAsync<InvalidDataException>(() => Install(big, null, size: 1, knownLength: knownLength));

        Assert.Contains("bigger than expected", e.Message);
        Assert.Empty(this.temp.FileNames());
    }

    [Fact]
    public async Task ZipWithoutTheExe_InstallsNothing()
    {
        byte[] zip = Zip("readme.txt", "x");

        InvalidDataException e = await Assert.ThrowsAsync<InvalidDataException>(() => Install(zip, SHA256.HashData(zip)));

        Assert.Contains("was not found", e.Message);
        Assert.Empty(this.temp.FileNames());
    }

    [Fact]
    public async Task ErrorAnswer_Throws() =>
        await Assert.ThrowsAsync<HttpRequestException>(() => Install([], null, status: HttpStatusCode.NotFound));

    [Fact]
    public async Task ForeignUrl_IsNeverRequested()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => Install([], null, url: "https://example.com/a.zip"));
        Assert.Empty(this.requests);
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer(request));
    }

    private sealed class Silent : IProgress<string>
    {
        public void Report(string value)
        {
        }
    }

    /// <summary>A stream that can't seek, so the answer has no Content-Length.</summary>
    private sealed class NoLengthStream(byte[] data) : MemoryStream(data)
    {
        public override bool CanSeek => false;
    }
}
