using LibGit2Sharp;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The author and committer of every commit Sync makes: the device's name, now.</summary>
internal static class DeviceSignature
{
    public static Signature Of(string deviceName, TimeProvider time) =>
        new(deviceName, "device@memoria.invalid", time.GetUtcNow());
}
