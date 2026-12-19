using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ed_min_launcher_gui;

/// <summary>What an upload to EDRefCard gave (v0.12): the card's link, or why there is none; notes for the console.</summary>
internal sealed record EdRefCardResult(string? Url, string? Error, IReadOnlyList<string> Notes)
{
    public static EdRefCardResult Failed(string error) => new(null, error, []);
}

/// <summary>
/// Uploads a <c>.binds</c> file to EDRefCard's JSON API (v0.12, decision "Upload to EDRefCard through its API"):
/// <c>POST https://edrefcard.info/api/v1/generate</c>, multipart, no login. It answers with the card's link. Every
/// card is reachable by its link; <c>public=off</c> keeps it out of the public catalogue. Building the request and
/// reading the answer are pure; the HTTP goes through the handler given (tests pass a fake, never the network).
/// </summary>
internal sealed class EdRefCard
{
    public static readonly Uri Endpoint = new("https://edrefcard.info/api/v1/generate");

    /// <summary>Only links to the site itself are opened in the browser.</summary>
    public const string SitePrefix = "https://edrefcard.info/";

    /// <summary>The API's limit on the file (512000 bytes).</summary>
    public const int MaxBytes = 512_000;

    /// <summary>The site's limit on a description.</summary>
    public const int MaxDescription = 190;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private static readonly Lazy<EdRefCard> Shared = new(() => new EdRefCard(new HttpClientHandler(), disposeHandler: true));

    private readonly HttpClient client;

    public EdRefCard(HttpMessageHandler handler, bool disposeHandler = false)
    {
        this.client = new HttpClient(handler, disposeHandler) { Timeout = Timeout };
        this.client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("cobra-launcher", AppVersion.Current.TrimStart('v') is { Length: > 0 } v ? v : "dev"));
        this.client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <summary>The client for the real site, made once.</summary>
    public static EdRefCard Real => Shared.Value;

    /// <summary>Reads <paramref name="path"/> and uploads it. Never throws, except for <paramref name="token"/>'s cancel.</summary>
    public async Task<EdRefCardResult> UploadAsync(string path, string description, bool listed, CancellationToken token)
    {
        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(path, token);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return EdRefCardResult.Failed("Couldn't read " + Path.GetFileName(path) + ": " + ex.Message);
        }

        if (bytes.Length > MaxBytes)
        {
            return EdRefCardResult.Failed(Path.GetFileName(path) + " is too big for EDRefCard (500 KB at most).");
        }

        try
        {
            using HttpContent content = Content(Path.GetFileName(path), bytes, description, listed);
            using HttpResponseMessage response = await this.client.PostAsync(Endpoint, content, token);
            // As UTF-8 whatever the charset says: ReadAsStringAsync throws on a charset it doesn't know.
            string body = System.Text.Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(token));
            return Read(response.StatusCode, body);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return EdRefCardResult.Failed("EDRefCard didn't answer within " + (int)Timeout.TotalSeconds + " seconds. Try again later.");
        }
        catch (HttpRequestException ex)
        {
            return EdRefCardResult.Failed("Couldn't reach EDRefCard: " + ex.Message);
        }
    }

    /// <summary>
    /// The request body: <c>bindings</c> (the file, its name ending in <c>.binds</c>), <c>description</c> (trimmed, cut
    /// to <see cref="MaxDescription"/>, left out when empty: the site then uses the preset's name), and <c>public</c>
    /// set to <c>off</c> unless <paramref name="listed"/>.
    /// </summary>
    public static MultipartFormDataContent Content(string fileName, byte[] bytes, string description, bool listed)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        string name = fileName.EndsWith(".binds", StringComparison.OrdinalIgnoreCase) ? fileName : fileName + ".binds";
        content.Add(file, "bindings", name);

        string text = description.Trim();
        if (text.Length > MaxDescription)
        {
            text = text[..MaxDescription];
        }

        if (text.Length > 0)
        {
            content.Add(new StringContent(text), "description");
        }

        content.Add(new StringContent(listed ? "on" : "off"), "public");
        return content;
    }

    /// <summary>Reads the API's answer: the card's link on success, else a message for the user.</summary>
    public static EdRefCardResult Read(HttpStatusCode status, string body)
    {
        JsonElement? json = null;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(body);
            json = doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            // Not JSON: an error page from a proxy, say. Handled by the status below.
        }

        string? error = json is { ValueKind: JsonValueKind.Object } e && e.TryGetProperty("error", out JsonElement err) && err.ValueKind == JsonValueKind.String
            ? err.GetString()
            : null;

        switch (status)
        {
            case HttpStatusCode.OK:
                break;
            case HttpStatusCode.RequestEntityTooLarge:
                return EdRefCardResult.Failed("The file is too big for EDRefCard (500 KB at most).");
            case HttpStatusCode.TooManyRequests:
                return EdRefCardResult.Failed("EDRefCard takes 30 uploads an hour from one place. Try again later.");
            default:
                return EdRefCardResult.Failed("EDRefCard couldn't make a card (" + (int)status + "): " + (error ?? "no reason given") + ".");
        }

        if (json is not { ValueKind: JsonValueKind.Object } root)
        {
            return EdRefCardResult.Failed("EDRefCard's answer couldn't be read.");
        }

        string? url = root.TryGetProperty("url", out JsonElement u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
        if (error != null || url == null || !url.StartsWith(SitePrefix, StringComparison.OrdinalIgnoreCase) || !Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            return EdRefCardResult.Failed("EDRefCard didn't send a link to the card" + (error != null ? ": " + error : "."));
        }

        var notes = new List<string>();
        if (root.TryGetProperty("unsupported_devices", out JsonElement devices) && devices.ValueKind == JsonValueKind.Array)
        {
            List<string> names = [.. devices.EnumerateArray().Select(d => d.ValueKind == JsonValueKind.String ? d.GetString() : d.ToString()).OfType<string>().Where(n => n.Length > 0)];
            if (names.Count > 0)
            {
                notes.Add("EDRefCard doesn't know these devices, so their bindings aren't on the card: " + string.Join(", ", names) + ".");
            }
        }

        return new EdRefCardResult(url, null, notes);
    }
}
