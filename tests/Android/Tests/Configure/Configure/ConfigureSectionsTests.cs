using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

/// <summary>Configure opens on the section with the phone's next step, and a rotation keeps the section the user had open.</summary>
[Unit]
public sealed class ConfigureSections_opening
{
    private const string Key = "ssh-rsa test-key";

    private static int Open(int? saved, FakeSyncSetupState state, ISyncStatus? status = null) =>
        ConfigureSections.Open(saved, state, status ?? new FakeSyncStatus(), new InMemoryLogSink().CreateLogger()).Open;

    private static FakeSyncStatus Failing(SyncState state) =>
        new() { State = state, Failure = SyncFailure.Connection, Details = "Pass failed" };

    [Fact]
    public void lists_behavior_app_identity_and_sync_settings_in_that_order()
    {
        Assert.Equal(0, ConfigureSections.Behavior);
        Assert.Equal(1, ConfigureSections.AppIdentity);
        Assert.Equal(2, ConfigureSections.SyncSettings);
        Assert.Equal(3, ConfigureSections.Count);
    }

    [Fact]
    public void opens_app_identity_while_the_phone_has_no_key()
    {
        Assert.Equal(ConfigureSections.AppIdentity, Open(null, new FakeSyncSetupState { PublicKey = null, IsConfigured = false }));
    }

    [Fact]
    public void opens_app_identity_without_a_key_even_when_the_last_sync_failed()
    {
        Assert.Equal(ConfigureSections.AppIdentity, Open(null, new FakeSyncSetupState { PublicKey = null, IsConfigured = false }, Failing(SyncState.Error)));
    }

    [Fact]
    public void opens_sync_settings_when_the_phone_has_a_key_but_is_not_configured()
    {
        Assert.Equal(ConfigureSections.SyncSettings, Open(null, new FakeSyncSetupState { PublicKey = Key, IsConfigured = false }));
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public void opens_sync_settings_when_the_phone_is_configured_and_sync_fails_or_is_offline(SyncState state)
    {
        Assert.Equal(ConfigureSections.SyncSettings, Open(null, new FakeSyncSetupState { PublicKey = Key, IsConfigured = true }, Failing(state)));
    }

    [Fact]
    public void opens_behavior_when_the_phone_is_configured_and_sync_is_fine()
    {
        Assert.Equal(ConfigureSections.Behavior, Open(null, new FakeSyncSetupState { PublicKey = Key, IsConfigured = true }));
    }

    [Fact]
    public void a_rotation_restores_the_saved_section_instead_of_applying_the_rule()
    {
        var noKey = new FakeSyncSetupState { PublicKey = null, IsConfigured = false };
        var fine = new FakeSyncSetupState { PublicKey = Key, IsConfigured = true };

        Assert.Equal(ConfigureSections.Behavior, Open(ConfigureSections.Behavior, noKey));
        Assert.Equal(ConfigureSections.SyncSettings, Open(ConfigureSections.SyncSettings, fine));
    }

    [Fact]
    public void the_section_it_opens_is_the_only_one_open_and_another_tap_moves_it()
    {
        var sections = ConfigureSections.Open(null, new FakeSyncSetupState { PublicKey = null, IsConfigured = false }, new FakeSyncStatus(), new InMemoryLogSink().CreateLogger());

        Assert.False(sections.Select(ConfigureSections.AppIdentity));
        Assert.True(sections.Select(ConfigureSections.SyncSettings));
        Assert.Equal(ConfigureSections.SyncSettings, sections.Open);
    }
}
