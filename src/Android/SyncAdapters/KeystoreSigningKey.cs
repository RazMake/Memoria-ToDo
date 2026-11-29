using Java.Security;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.SyncAdapters;

/// <summary>An opened device key. The Keystore makes each signature; this handle never holds the private key's bytes.</summary>
internal sealed class KeystoreSigningKey(IPrivateKey privateKey, byte[] publicKeyBlob) : IDeviceSigningKey
{
    private bool _disposed;

    public ReadOnlyMemory<byte> PublicKeyBlob { get; } = publicKeyBlob;

    public byte[] Sign(ReadOnlySpan<byte> data, RsaSignatureAlgorithm algorithm)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var javaName = algorithm switch
        {
            RsaSignatureAlgorithm.Sha256 => "SHA256withRSA",
            RsaSignatureAlgorithm.Sha512 => "SHA512withRSA",
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, "Only SHA-256 and SHA-512 are supported."),
        };
        var signer = Signature.GetInstance(javaName)!;
        signer.InitSign(privateKey);
        signer.Update(data.ToArray());
        return signer.Sign()!;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            privateKey.Dispose();
        }
    }
}
