using System.Net.Http.Headers;

namespace ed_min_launcher_gui;

/// <summary>The one HTTP client for GitHub's API and downloads (min-ed-launcher releases, update checks; v0.9).</summary>
internal static class GitHubHttp
{
    /// <summary>
    /// No overall timeout (a download can take a while): callers set their own, with a token. GitHub's API wants a
    /// User-Agent; the version goes with it.
    /// </summary>
    public static HttpClient Client { get; } = Create();

    private static HttpClient Create()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("cobra-launcher", AppVersion.Current.TrimStart('v') is { Length: > 0 } v ? v : "dev"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}
