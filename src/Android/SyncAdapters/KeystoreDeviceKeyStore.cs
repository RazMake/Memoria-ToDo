using System.Security.Cryptography;
using Android.Runtime;
using Android.Security.Keystore;
using Java.Security;
using Java.Security.Interfaces;
using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Android.SyncAdapters;

/// <summary>
/// The device key as one RSA 3072-bit key in the Android Keystore, for signing only, with SHA-256 and SHA-512 and PKCS#1
/// v1.5 padding. No unlock is needed to use it, and StrongBox isn't asked for. Wherever the Keystore keeps it, in the
/// trusted execution environment, StrongBox or software, it's accepted and the place is logged.
/// See docs/architecture/android/configure.md. A key that can't be opened is reported, never replaced.
/// </summary>
internal sealed class KeystoreDeviceKeyStore(ILogger logger) : IDeviceKeyStore
{
    private const string Alias = "memoria-device-key";
    private const string Provider = "AndroidKeyStore";
    private const int KeyBits = 3072;

    public bool HasKey => Load().ContainsAlias(Alias);

    public IDeviceSigningKey Generate()
    {
        if (HasKey)
        {
            throw new InvalidOperationException("This device already has a key.");
        }

        logger.Debug("Making an RSA {Bits}-bit key in the {Provider}, signing only", KeyBits, Provider);
        var spec = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Sign)
            .SetKeySize(KeyBits)
            .SetDigests(KeyProperties.DigestSha256, KeyProperties.DigestSha512)
            .SetSignaturePaddings(KeyProperties.SignaturePaddingRsaPkcs1)
            .Build();
        var generator = KeyPairGenerator.GetInstance(KeyProperties.KeyAlgorithmRsa, Provider)!;
        generator.Initialize(spec);
        var pair = generator.GenerateKeyPair()!;
        logger.Information("The device key was made in the Android Keystore, kept in {Where}", WhereKept(pair.Private!));
        return new KeystoreSigningKey(pair.Private!, PublicKeyBlob(pair.Public!));
    }

    // Any level is accepted, as configure.md says: the private key never leaves the Keystore, also when it keeps it in software.
    private static string WhereKept(IPrivateKey key)
    {
        var factory = KeyFactory.GetInstance(key.Algorithm!, Provider)!;
        var info = (KeyInfo)factory.GetKeySpec(key, Java.Lang.Class.FromType(typeof(KeyInfo)))!;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            return (KeyStoreSecurityLevel)info.SecurityLevel switch
            {
                KeyStoreSecurityLevel.Strongbox => "StrongBox",
                KeyStoreSecurityLevel.TrustedEnvironment => "the trusted execution environment",
                KeyStoreSecurityLevel.Software => "software",
                var other => $"a security level Android calls {other}",
            };
        }

        return info.IsInsideSecureHardware ? "secure hardware" : "software";
    }

    public IDeviceSigningKey Open()
    {
        var store = Load();
        if (!store.ContainsAlias(Alias))
        {
            throw new InvalidOperationException("This device has no key yet.");
        }

        var privateKey = store.GetKey(Alias, null)!.JavaCast<IPrivateKey>()!;
        return new KeystoreSigningKey(privateKey, PublicKeyBlob(store.GetCertificate(Alias)!.PublicKey!));
    }

    public void Delete()
    {
        var store = Load();
        if (!store.ContainsAlias(Alias))
        {
            logger.Debug("No device key to delete in the {Provider}", Provider);
            return;
        }

        store.DeleteEntry(Alias);
        logger.Information("The device key was deleted from the Android Keystore");
    }

    private static KeyStore Load()
    {
        var store = KeyStore.GetInstance(Provider)!;
        store.Load(null as KeyStore.ILoadStoreParameter);
        return store;
    }

    private static byte[] PublicKeyBlob(IPublicKey key)
    {
        var rsa = key.JavaCast<IRSAPublicKey>()!;
        return SshRsaPublicKey.Blob(new RSAParameters { Modulus = rsa.Modulus!.ToByteArray(), Exponent = rsa.PublicExponent!.ToByteArray() });
    }
}
