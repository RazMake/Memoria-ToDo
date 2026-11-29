using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The SSH form of a public RSA key.</summary>
public static class SshRsaPublicKey
{
    /// <summary>
    /// The "ssh-rsa" public key blob of RFC 4253, section 6.6: the name, the exponent, then the modulus.
    /// Throws <see cref="ArgumentException"/> when the exponent or the modulus is missing or empty.
    /// </summary>
    public static byte[] Blob(RSAParameters publicKey)
    {
        if (publicKey.Exponent is not { Length: > 0 } exponent)
        {
            throw new ArgumentException("The public key has no exponent.", nameof(publicKey));
        }

        if (publicKey.Modulus is not { Length: > 0 } modulus)
        {
            throw new ArgumentException("The public key has no modulus.", nameof(publicKey));
        }

        using var blob = new MemoryStream();
        WriteField(blob, Encoding.ASCII.GetBytes("ssh-rsa"));
        WriteInteger(blob, exponent);
        WriteInteger(blob, modulus);
        return blob.ToArray();
    }

    // A multiple-precision integer is signed, so a leading zero byte keeps a high bit from reading as a sign.
    private static void WriteInteger(Stream output, byte[] unsignedBigEndian) =>
        WriteField(output, unsignedBigEndian[0] < 0x80 ? unsignedBigEndian : [0, .. unsignedBigEndian]);

    private static void WriteField(Stream output, byte[] value)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, value.Length);
        output.Write(length);
        output.Write(value);
    }
}
