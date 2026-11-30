using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>The release the app can update to: its version, and the one APK file it holds as GitHub describes it.</summary>
internal sealed record UpdateOffer(ReleaseVersion Version, string FileName, string Url, long Size, string? Digest)
{
    /// <summary>The version as users read it, such as "1.4.0".</summary>
    public string Label => $"{Version.Major}.{Version.Minor}.{Version.Patch}";
}
