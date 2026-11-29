using System.Security.Cryptography;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

[Unit]
public class RsaSigningKeyTests
{
    [Fact]
    public void The_public_key_blob_is_the_ssh_rsa_blob_of_the_keys_public_parameters()
    {
        using var rsa = RSA.Create(1024);
        var expected = SshRsaPublicKey.Blob(rsa.ExportParameters(includePrivateParameters: false));
        using var key = new RsaSigningKey(rsa);

        Assert.Equal(expected, key.PublicKeyBlob.ToArray());
    }

    [Fact]
    public void Signing_with_an_unsupported_algorithm_is_rejected()
    {
        using var key = new RsaSigningKey(RSA.Create(1024));

        Assert.Throws<ArgumentOutOfRangeException>(() => key.Sign([1, 2, 3], (RsaSignatureAlgorithm)99));
    }
}
