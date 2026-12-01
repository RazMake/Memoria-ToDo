using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

/// <summary>App Identity offers only the key buttons that work now, and shows the key's text only when asked.</summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class KeyButtons_in_app_identity
{
    private readonly ConfigureTestServices _s = new();

    private ConfigureSetup _setup = null!;

    private KeyButtons Buttons(string? key, bool keyShown = false)
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, PublicKey = key });
        _setup = _s.Setup();
        return new KeyButtons(_setup, keyShown);
    }

    [Fact]
    public void offers_only_generate_key_while_the_phone_has_no_key()
    {
        var buttons = Buttons(key: null);

        Assert.True(buttons.GenerateVisible);
        Assert.False(buttons.ShowHideVisible);
        Assert.False(buttons.ShareVisible);
        Assert.False(buttons.CopyVisible);
        Assert.False(buttons.KeyTextVisible);
    }

    [Fact]
    public async Task offers_show_key_share_and_copy_instead_of_generate_key_once_the_key_exists()
    {
        var buttons = Buttons(key: null);

        await _setup.GenerateKeyAsync();

        Assert.False(buttons.GenerateVisible);
        Assert.True(buttons.ShowHideVisible);
        Assert.True(buttons.ShareVisible);
        Assert.True(buttons.CopyVisible);
    }

    [Fact]
    public void starts_with_the_key_hidden_so_its_text_takes_no_space()
    {
        var buttons = Buttons("ssh-rsa test-key");

        Assert.False(buttons.KeyShown);
        Assert.False(buttons.KeyTextVisible);
        Assert.Equal("Show key", buttons.ShowHideLabel);
    }

    [Fact]
    public void show_key_shows_the_keys_text_and_becomes_hide_key_which_hides_it_again()
    {
        var buttons = Buttons("ssh-rsa test-key");

        buttons.ToggleKeyShown();

        Assert.True(buttons.KeyTextVisible);
        Assert.Equal("ssh-rsa test-key", buttons.KeyText);
        Assert.Equal("Hide key", buttons.ShowHideLabel);

        buttons.ToggleKeyShown();

        Assert.False(buttons.KeyTextVisible);
        Assert.Equal("Show key", buttons.ShowHideLabel);
    }

    [Fact]
    public void a_rotation_keeps_the_key_shown_or_hidden()
    {
        var shown = Buttons("ssh-rsa test-key", keyShown: true);
        Assert.True(shown.KeyTextVisible);
        Assert.Equal("Hide key", shown.ShowHideLabel);

        var hidden = Buttons("ssh-rsa test-key", keyShown: false);
        Assert.False(hidden.KeyTextVisible);
    }
}
