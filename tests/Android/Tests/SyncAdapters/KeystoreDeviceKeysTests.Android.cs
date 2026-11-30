using System.Security.Cryptography;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.SyncAdapters.Tests;

/// <summary>
/// Runs the device key store on the emulator's real Android Keystore, which holds one key under one fixed alias.
/// So every test starts and ends with no key, and the tests never run side by side. Runs only in the Android test app.
/// </summary>
[Integration, Collection(KeystoreCollection.Name)]
public sealed class KeystoreDeviceKeysTests : IDisposable
{
    private static readonly byte[] Data = [1, 2, 3, 4, 5];
    private readonly InMemoryLogSink log = new();

    public KeystoreDeviceKeysTests() => RemoveLeftoverKey();

    public void Dispose() => RemoveLeftoverKey();

    private IDeviceKeyStore Create() => KeystoreDeviceKeys.Create(log.CreateLogger());

    private void RemoveLeftoverKey()
    {
        var keys = Create();
        // Keep cleanup independent of the test that deletes a missing key.
        if (keys.HasKey)
        {
            keys.Delete();
        }
    }

    [Fact]
    public void has_no_key_before_one_is_generated()
    {
        Assert.False(Create().HasKey);
    }

    [Fact]
    public void a_generated_key_is_an_ssh_rsa_3072_key_that_signs_with_sha256_and_sha512_as_its_public_key_verifies()
    {
        var keys = Create();

        using var key = keys.Generate();

        Assert.True(keys.HasKey);
        using var publicKey = DevicePublicKey.Read(key.PublicKeyBlob.ToArray());
        Assert.Equal(3072, publicKey.KeySize);
        Assert.True(publicKey.VerifyData(Data, key.Sign(Data, RsaSignatureAlgorithm.Sha256), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        Assert.True(publicKey.VerifyData(Data, key.Sign(Data, RsaSignatureAlgorithm.Sha512), HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public void a_signature_does_not_verify_for_other_data_or_the_other_hash()
    {
        using var key = Create().Generate();
        using var publicKey = DevicePublicKey.Read(key.PublicKeyBlob.ToArray());
        var signature = key.Sign(Data, RsaSignatureAlgorithm.Sha256);

        Assert.False(publicKey.VerifyData(new byte[] { 9, 9 }, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        Assert.False(publicKey.VerifyData(Data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public void the_key_opens_again_after_a_new_create_with_the_same_public_key_and_still_signs()
    {
        byte[] publicBlob;
        using (var generated = Create().Generate())
        {
            publicBlob = generated.PublicKeyBlob.ToArray();
        }

        var again = Create();
        Assert.True(again.HasKey);
        using var opened = again.Open();

        Assert.Equal(publicBlob, opened.PublicKeyBlob.ToArray());
        using var publicKey = DevicePublicKey.Read(publicBlob);
        Assert.True(publicKey.VerifyData(Data, opened.Sign(Data, RsaSignatureAlgorithm.Sha256), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public void disposing_a_handle_does_not_delete_the_stored_key()
    {
        var keys = Create();
        keys.Generate().Dispose();

        Assert.True(keys.HasKey);
        using var opened = keys.Open();
        Assert.NotEmpty(opened.PublicKeyBlob.ToArray());
    }

    [Fact]
    public void generating_when_a_key_exists_fails_and_keeps_the_existing_key()
    {
        var keys = Create();
        byte[] publicBlob;
        using (var generated = keys.Generate())
        {
            publicBlob = generated.PublicKeyBlob.ToArray();
        }

        Assert.Throws<InvalidOperationException>(() => keys.Generate());

        using var opened = Create().Open();
        Assert.Equal(publicBlob, opened.PublicKeyBlob.ToArray());
    }

    [Fact]
    public void opening_with_no_key_fails_without_making_one()
    {
        var keys = Create();

        Assert.ThrowsAny<Exception>(() => keys.Open());

        Assert.False(keys.HasKey);
    }

    [Fact]
    public void deleting_removes_the_key_and_a_new_key_can_then_be_generated_as_a_different_one()
    {
        var keys = Create();
        byte[] oldBlob;
        using (var generated = keys.Generate())
        {
            oldBlob = generated.PublicKeyBlob.ToArray();
        }

        keys.Delete();

        Assert.False(keys.HasKey);
        Assert.False(Create().HasKey);
        Assert.ThrowsAny<Exception>(() => keys.Open());
        using var replacement = keys.Generate();
        Assert.NotEqual(oldBlob, replacement.PublicKeyBlob.ToArray());
        Assert.True(keys.HasKey);
    }

    [Fact]
    public void deleting_when_there_is_no_key_does_nothing_and_does_not_fail()
    {
        var keys = Create();

        keys.Delete();
        keys.Delete();

        Assert.False(keys.HasKey);
    }

    [Fact]
    public void logs_at_information_when_it_makes_the_key_and_once_when_it_deletes_it()
    {
        var keys = Create();
        var beforeGenerate = log.Events.Count;

        keys.Generate().Dispose();
        var afterGenerate = log.Events.Count;
        keys.Delete();

        Assert.NotEmpty(log.Events.Skip(beforeGenerate).Take(afterGenerate - beforeGenerate).Where(entry => entry.Level == LogEventLevel.Information));
        Assert.Single(log.Events.Skip(afterGenerate), entry => entry.Level == LogEventLevel.Information);
    }

    [Fact]
    public void logs_no_warning_or_error_when_the_keystore_keeps_the_key_in_software_as_an_emulator_does()
    {
        Create().Generate().Dispose();

        log.Events.AssertNoProblems();
    }
}

/// <summary>The Keystore holds one key under one alias, so the classes that use it share this collection.</summary>
internal static class KeystoreCollection
{
    public const string Name = "Android Keystore";
}
