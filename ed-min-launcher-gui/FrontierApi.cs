using System.Text.Json;

namespace ed_min_launcher_gui;

/// <summary>Frontier's public game server status.</summary>
internal static class FrontierApi
{
    public const string Unknown = "UNKNOWN";

    private const string ServerStatusUrl = "https://ed-server-status.orerve.net/";

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(5) };

    /// <summary>
    /// "status" or "status - message", e.g. "Good - OK". Any failure (offline, timeout, HTTP error,
    /// unexpected JSON) gives <see cref="Unknown"/>; this never throws.
    /// </summary>
    public static async Task<string> GetServerStatusAsync()
    {
        try
        {
            string json = await Client.GetStringAsync(ServerStatusUrl).ConfigureAwait(false);

            using JsonDocument doc = JsonDocument.Parse(json);
            string status = ReadText(doc.RootElement, "status");
            string message = ReadText(doc.RootElement, "message");

            if (status.Length == 0)
            {
                return Unknown;
            }

            return message.Length == 0 ? status : status + " - " + message;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            return Unknown;
        }
    }

    /// <summary>A string or number property as text (the API's types aren't documented), else "".</summary>
    private static string ReadText(JsonElement obj, string name)
    {
        if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(name, out JsonElement value))
        {
            return "";
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()?.Trim() ?? "",
            JsonValueKind.Number => value.GetRawText(),
            _ => "",
        };
    }
}
