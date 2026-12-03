using System.IO;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

[Unit]
public class SharedHoverCardModeTests
{
    private readonly FakeSharedTaskSettings _settings = new();
    private readonly InMemoryLogSink _log = new();

    private SharedHoverCardMode Mode() => new(_settings, _log.CreateLogger());

    [Fact]
    public void Opens_cards_on_hover_when_the_setting_is_on_and_on_a_click_when_it_is_off_from_the_start()
    {
        Assert.True(Mode().OpensOnHover);
        _settings.SetMentionCardsOnHover(false);
        Assert.False(Mode().OpensOnHover);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Follows_every_settings_notice_including_a_sync_reload(bool onHover)
    {
        _settings.SetMentionCardsOnHover(!onHover);
        var mode = Mode();
        _settings.SetMentionCardsOnHover(onHover);
        Assert.Equal(onHover, mode.OpensOnHover);
    }

    [Fact]
    public void Starts_on_hover_and_warns_when_the_setting_cannot_be_read_at_the_start()
    {
        var failure = new InvalidDataException("settings.json is damaged.");
        _settings.ReadFailure = failure;
        var mode = Mode();
        Assert.True(mode.OpensOnHover);
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Warning && entry.HasException(failure));
    }

    [Fact]
    public void Keeps_the_last_value_and_warns_without_throwing_when_a_notice_finds_the_setting_unreadable_then_recovers()
    {
        _settings.SetMentionCardsOnHover(false);
        var mode = Mode();
        var failure = new InvalidDataException("settings.json is damaged.");
        _settings.ReadFailure = failure;
        _settings.RaiseChanged();
        Assert.False(mode.OpensOnHover);
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Warning && entry.HasException(failure));
        _settings.ReadFailure = null;
        _settings.SetMentionCardsOnHover(true);
        Assert.True(mode.OpensOnHover);
    }
}
