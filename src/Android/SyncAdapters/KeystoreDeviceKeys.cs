using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Android.SyncAdapters;

/// <summary>The phone's device key store, on the Android Keystore. The private key never leaves the Keystore.</summary>
public static class KeystoreDeviceKeys
{
    /// <summary>
    /// The device key store for the phone's one key, held under one fixed alias in the Keystore.
    /// Call its methods on Sync's worker only. Throws <see cref="ArgumentNullException"/> when <paramref name="logger"/> is null.
    /// </summary>
    public static IDeviceKeyStore Create(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        return new KeystoreDeviceKeyStore(logger);
    }
}
