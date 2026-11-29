using System.Security.Cryptography;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>The SSH form of a public RSA key, RFC 4253 section 6.6.</summary>
[Unit]
public sealed class SshRsaPublicKeyTests
{
    private static byte[] Field(byte[] value) =>
        [(byte)(value.Length >> 24), (byte)(value.Length >> 16), (byte)(value.Length >> 8), (byte)value.Length, .. value];

    [Fact]
    public void The_blob_is_ssh_rsa_then_the_exponent_and_the_modulus_with_a_zero_byte_before_a_high_bit()
    {
        using var rsa = RSA.Create(1024);
        var parameters = rsa.ExportParameters(includePrivateParameters: false);

        var expected = Field("ssh-rsa"u8.ToArray())
            .Concat(Field(parameters.Exponent!))
            .Concat(Field([0, .. parameters.Modulus!]))
            .ToArray();

        Assert.True(parameters.Modulus![0] >= 0x80, "A 1024-bit modulus always has its high bit set.");
        Assert.Equal(expected, SshRsaPublicKey.Blob(parameters));
    }

    [Fact]
    public void The_blob_adds_no_zero_byte_before_a_number_whose_high_bit_is_clear()
    {
        var parameters = new RSAParameters { Exponent = [0x01, 0x00, 0x01], Modulus = [0x7F, 0x12, 0x34] };

        var expected = Field("ssh-rsa"u8.ToArray())
            .Concat(Field([0x01, 0x00, 0x01]))
            .Concat(Field([0x7F, 0x12, 0x34]))
            .ToArray();

        Assert.Equal(expected, SshRsaPublicKey.Blob(parameters));
    }

    [Fact]
    public void A_missing_exponent_is_refused()
    {
        Assert.Throws<ArgumentException>(() => SshRsaPublicKey.Blob(new RSAParameters { Modulus = [0x7F, 0x12] }));
    }

    [Fact]
    public void A_missing_modulus_is_refused()
    {
        Assert.Throws<ArgumentException>(() => SshRsaPublicKey.Blob(new RSAParameters { Exponent = [0x01, 0x00, 0x01] }));
    }

    [Fact]
    public void An_empty_exponent_is_refused()
    {
        Assert.Throws<ArgumentException>(() => SshRsaPublicKey.Blob(new RSAParameters { Exponent = [], Modulus = [0x7F, 0x12] }));
    }

    [Fact]
    public void An_empty_modulus_is_refused()
    {
        Assert.Throws<ArgumentException>(() => SshRsaPublicKey.Blob(new RSAParameters { Exponent = [0x01, 0x00, 0x01], Modulus = [] }));
    }
}
