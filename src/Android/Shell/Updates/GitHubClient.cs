using System.Net.Http.Headers;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Makes the client that reads this repository's GitHub Releases. GitHub rejects API requests with no User-Agent.</summary>
internal static class GitHubClient
{
    /// <summary>A client that names the app and <paramref name="installedVersion"/> and asks for GitHub's JSON. The caller keeps it for the life of the app.</summary>
    public static HttpClient Create(string installedVersion)
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Memoria-ToDo", installedVersion));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}
