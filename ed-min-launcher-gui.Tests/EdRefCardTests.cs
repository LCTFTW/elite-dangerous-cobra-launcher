using System.Net;
using System.Text;

namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="EdRefCard"/> with a fake HTTP handler: the request it builds and the answers it reads. Never the network.</summary>
public sealed class EdRefCardTests : IDisposable
{
    private const string Card = """{"status":"ok","id":"abcdef","url":"https://edrefcard.info/binds/abcdef","images_created":2,"unsupported_devices":[],"warnings":[]}""";

    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    private static async Task<Dictionary<string, (string? FileName, string Text)>> parts(HttpContent content)
    {
        var result = new Dictionary<string, (string?, string)>();
        foreach (HttpContent part in (MultipartFormDataContent)content)
        {
            string name = part.Headers.ContentDisposition!.Name!.Trim('"');
            result[name] = (part.Headers.ContentDisposition.FileName?.Trim('"'), await part.ReadAsStringAsync());
        }

        return result;
    }

    [Fact]
    public async Task Content_Unlisted_ByDefault_WithTheFileAndDescription()
    {
        using MultipartFormDataContent content = EdRefCard.Content("Custom.4.2.binds", Encoding.UTF8.GetBytes("<Root />"), "  HOTAS  ", listed: false);
        Dictionary<string, (string? FileName, string Text)> fields = await parts(content);

        Assert.Equal(("Custom.4.2.binds", "<Root />"), fields["bindings"]);
        Assert.Equal("HOTAS", fields["description"].Text);
        Assert.Equal("off", fields["public"].Text);
    }

    [Fact]
    public async Task Content_Listed_EmptyDescriptionLeftOut_NameGetsBinds()
    {
        using MultipartFormDataContent content = EdRefCard.Content("Custom", [1], " ", listed: true);
        Dictionary<string, (string? FileName, string Text)> fields = await parts(content);

        Assert.Equal("Custom.binds", fields["bindings"].FileName);
        Assert.False(fields.ContainsKey("description"));
        Assert.Equal("on", fields["public"].Text);
    }

    [Fact]
    public async Task Content_LongDescription_Cut()
    {
        using MultipartFormDataContent content = EdRefCard.Content("a.binds", [1], new string('x', 300), listed: false);
        Assert.Equal(EdRefCard.MaxDescription, (await parts(content))["description"].Text.Length);
    }

    [Fact]
    public void Read_Card_TheLink()
    {
        EdRefCardResult result = EdRefCard.Read(HttpStatusCode.OK, Card);
        Assert.Equal("https://edrefcard.info/binds/abcdef", result.Url);
        Assert.Null(result.Error);
        Assert.Empty(result.Notes);
    }

    [Fact]
    public void Read_UnsupportedDevices_ANote()
    {
        EdRefCardResult result = EdRefCard.Read(HttpStatusCode.OK, Card.Replace("\"unsupported_devices\":[]", "\"unsupported_devices\":[\"28DE11FF\",\"\"]"));
        Assert.NotNull(result.Url);
        Assert.Equal(["EDRefCard doesn't know these devices, so their bindings aren't on the card: 28DE11FF."], result.Notes);
    }

    [Theory]
    [InlineData("""{"url":"https://evil.example/binds/abcdef"}""")]
    [InlineData("""{"url":"http://edrefcard.info/binds/abcdef"}""")]
    [InlineData("""{"status":"ok"}""")]
    [InlineData("""{"url":42}""")]
    [InlineData("[]")]
    [InlineData("<html>")]
    public void Read_NoLinkToTheSite_Fails(string body)
    {
        EdRefCardResult result = EdRefCard.Read(HttpStatusCode.OK, body);
        Assert.Null(result.Url);
        Assert.NotNull(result.Error);
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, """{"error":"x"}""", "The file is too big for EDRefCard (500 KB at most).")]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":"x"}""", "EDRefCard takes 30 uploads an hour from one place. Try again later.")]
    [InlineData(HttpStatusCode.BadRequest, """{"error":"Not a bindings file"}""", "EDRefCard couldn't make a card (400): Not a bindings file.")]
    [InlineData(HttpStatusCode.BadGateway, "<html>Bad gateway</html>", "EDRefCard couldn't make a card (502): no reason given.")]
    public void Read_Errors(HttpStatusCode status, string body, string error) =>
        Assert.Equal(EdRefCardResult.Failed(error).Error, EdRefCard.Read(status, body).Error);

    [Fact]
    public async Task Upload_PostsTheFile_ReturnsTheCard()
    {
        this.temp.Write("Custom.4.2.binds", "<Root PresetName=\"Custom\" />");
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Card) });
        var card = new EdRefCard(handler);

        EdRefCardResult result = await card.UploadAsync(this.temp.File("Custom.4.2.binds"), "HOTAS", listed: false, CancellationToken.None);

        Assert.Equal("https://edrefcard.info/binds/abcdef", result.Url);
        HttpRequestMessage request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(EdRefCard.Endpoint, request.RequestUri);
        Assert.Equal("off", (await parts(handler.Contents.Single()))["public"].Text);
    }

    [Fact]
    public async Task Upload_TooBig_NothingSent()
    {
        File.WriteAllBytes(this.temp.File("Big.binds"), new byte[EdRefCard.MaxBytes + 1]);
        var handler = new FakeHandler(_ => throw new InvalidOperationException("must not be called"));

        EdRefCardResult result = await new EdRefCard(handler).UploadAsync(this.temp.File("Big.binds"), "", false, CancellationToken.None);

        Assert.Null(result.Url);
        Assert.Contains("too big", result.Error);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Upload_MissingFile_Fails()
    {
        EdRefCardResult result = await new EdRefCard(new FakeHandler(_ => throw new InvalidOperationException())).UploadAsync(this.temp.File("None.binds"), "", false, CancellationToken.None);
        Assert.StartsWith("Couldn't read None.binds", result.Error);
    }

    [Fact]
    public async Task Upload_NoConnection_Fails()
    {
        this.temp.Write("a.binds", "<Root />");
        var handler = new FakeHandler(_ => throw new HttpRequestException("No such host is known."));

        EdRefCardResult result = await new EdRefCard(handler).UploadAsync(this.temp.File("a.binds"), "", false, CancellationToken.None);

        Assert.Equal("Couldn't reach EDRefCard: No such host is known.", result.Error);
    }

    [Fact]
    public async Task Upload_UnknownCharset_StillRead()
    {
        this.temp.Write("a.binds", "<Root />");
        var handler = new FakeHandler(_ =>
        {
            var content = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(Card));
            content.Headers.TryAddWithoutValidation("Content-Type", "application/json; charset=nonsense");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        });

        EdRefCardResult result = await new EdRefCard(handler).UploadAsync(this.temp.File("a.binds"), "", false, CancellationToken.None);

        Assert.Equal("https://edrefcard.info/binds/abcdef", result.Url);
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public List<HttpContent> Contents { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.Requests.Add(request);
            if (request.Content != null)
            {
                // A copy: the caller disposes its content once the call returns.
                var copy = new MultipartFormDataContent();
                foreach (HttpContent part in (MultipartFormDataContent)request.Content)
                {
                    var bytes = new ByteArrayContent(await part.ReadAsByteArrayAsync(cancellationToken));
                    bytes.Headers.ContentDisposition = part.Headers.ContentDisposition;
                    copy.Add(bytes);
                }

                this.Contents.Add(copy);
            }

            return answer(request);
        }
    }
}
