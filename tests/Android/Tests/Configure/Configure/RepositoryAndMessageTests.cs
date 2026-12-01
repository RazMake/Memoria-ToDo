using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

/// <summary>Sync settings names the repository, or says there is none, with the button that opens the setup page.</summary>
[Unit]
public sealed class RepositorySummary_in_sync_settings
{
    [Fact]
    public void shows_the_address_with_a_change_button_once_there_is_one()
    {
        Assert.Equal("git@example.com:tasks.git", RepositorySummary.Line("git@example.com:tasks.git"));
        Assert.Equal("Change", RepositorySummary.ButtonLabel("git@example.com:tasks.git"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void says_no_repository_setup_yet_with_a_set_up_button_when_there_is_no_address(string? address)
    {
        Assert.Equal("No repository setup yet", RepositorySummary.Line(address));
        Assert.Equal("Set up", RepositorySummary.ButtonLabel(address));
    }
}

/// <summary>Every message shows in one line above the sections, so none hides in a closed section.</summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureMessageLine_above_the_sections
{
    private readonly ConfigureTestServices _s = new();

    private (ConfigureMessageLine Line, ConfigureSettings Settings, ConfigureSetup Setup) Create()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        _s.Screen();
        var parts = ConfigureServices.Current.Get();
        parts.Setup.Start(action => action());
        return (new ConfigureMessageLine(parts.Settings, parts.Setup), parts.Settings, parts.Setup);
    }

    [Fact]
    public void is_empty_and_hidden_when_there_is_no_message()
    {
        var (line, _, _) = Create();

        Assert.Equal("", line.Text);
        Assert.False(line.Visible);
    }

    [Fact]
    public void shows_the_deletion_delays_message()
    {
        var (line, settings, _) = Create();

        settings.Delay.Commit("soon");

        Assert.Contains("soon", line.Text);
        Assert.True(line.Visible);
    }

    [Fact]
    public async Task shows_a_setup_steps_message_whichever_section_started_it()
    {
        var (line, _, setup) = Create();

        await setup.SetUpAsync("not an address");

        Assert.NotEqual("", line.Text);
        Assert.Equal(setup.Message, line.Text);
        Assert.True(line.Visible);
    }

    [Fact]
    public async Task joins_every_message_one_per_line_and_drops_one_that_is_cleared()
    {
        var (line, settings, setup) = Create();
        _s.Files.FailWritesUnder(Path.GetDirectoryName(_s.SwipeFile)!, new IOException("Denied"));
        settings.Delay.Commit("soon");
        settings.SetResolveSwipesLeft(true);
        await setup.SetUpAsync("not an address");

        var lines = line.Text.Split('\n');
        Assert.Equal(3, lines.Length);
        Assert.Contains("soon", lines[0]);
        Assert.Contains("Denied", lines[1]);
        Assert.Equal(setup.Message, lines[2]);

        settings.Delay.Commit("14");

        Assert.Equal(2, line.Text.Split('\n').Length);
        Assert.DoesNotContain("soon", line.Text);
    }
}
