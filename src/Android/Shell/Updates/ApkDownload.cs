using System.Net.Http.Headers;
using System.Security.Cryptography;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Downloads an update's APK into a folder that holds nothing else, and checks it against what GitHub reports.</summary>
internal sealed class ApkDownload(HttpClient github, IFileSystem files)
{
    private const string DigestPrefix = "sha256:";

    /// <summary>
    /// The full path of the downloaded APK. It deletes every older file in <paramref name="folder"/> first, and writes the file
    /// only once its size, and its SHA-256 when GitHub gives one, are right. Throws <see cref="HttpRequestException"/> when the
    /// download fails and <see cref="InvalidDataException"/> when the file isn't the one GitHub describes, leaving no file.
    /// </summary>
    public async Task<string> DownloadAsync(UpdateOffer offer, string folder)
    {
        foreach (var older in files.ListFiles(folder)) files.DeleteFile(older);

        using var request = new HttpRequestMessage(HttpMethod.Get, offer.Url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
        using var response = await github.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var apk = await response.Content.ReadAsByteArrayAsync();

        if (apk.Length != offer.Size)
            throw new InvalidDataException($"The download is {apk.Length} bytes, but GitHub says {offer.Size}.");
        if (offer.Digest is { } digest)
        {
            if (!digest.StartsWith(DigestPrefix, StringComparison.Ordinal))
                throw new InvalidDataException($"GitHub gave a digest the app can't check: {digest}.");
            if (!string.Equals(digest[DigestPrefix.Length..], Convert.ToHexStringLower(SHA256.HashData(apk)), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The download's SHA-256 isn't the one GitHub gives.");
        }

        var path = Path.Combine(folder, Path.GetFileName(offer.FileName));
        files.WriteFile(path, apk);
        return path;
    }
}
