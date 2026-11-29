using System.Security.Cryptography;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Desktop.App;

/// <summary>An opened device key. Signs with the RSA key it owns and disposes it; the private key never leaves it.</summary>
internal sealed class RsaSigningKey : IDeviceSigningKey
{
    private readonly RSA _rsa;

    public RsaSigningKey(RSA rsa)
    {
        _rsa = rsa;
        PublicKeyBlob = SshRsaPublicKey.Blob(rsa.ExportParameters(includePrivateParameters: false));
    }

    public ReadOnlyMemory<byte> PublicKeyBlob { get; }

    public byte[] Sign(ReadOnlySpan<byte> data, RsaSignatureAlgorithm algorithm)
    {
        var hash = algorithm switch
        {
            RsaSignatureAlgorithm.Sha256 => HashAlgorithmName.SHA256,
            RsaSignatureAlgorithm.Sha512 => HashAlgorithmName.SHA512,
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, "Only SHA-256 and SHA-512 are supported."),
        };
        return _rsa.SignData(data, hash, RSASignaturePadding.Pkcs1);
    }

    public void Dispose() => _rsa.Dispose();
}
