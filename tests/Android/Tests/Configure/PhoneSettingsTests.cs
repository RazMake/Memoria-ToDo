using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

[Unit]
public sealed class PhoneSettingsTests
{
    private readonly FakeFileSystem files = new();
    private readonly InMemoryLogSink log = new();
    private readonly string path = Path.Combine(Path.GetTempPath(), "android-phone-settings", "swipe");

    private ConfigureSettings Create() => new(new FakeSharedTaskSettings(),
        new OnOffSettingFile(files, path, false, "Swipe setting", log.CreateLogger()), log.CreateLogger());

    [Fact]
    public void swipe_right_resolves_by_default_and_a_changed_switch_is_saved_and_reported_once()
    {
        var settings = Create();
        var changed = 0;
        settings.Changed += (_, _) => changed++;
        Assert.False(settings.ResolveSwipesLeft);
        settings.SetResolveSwipesLeft(true);
        Assert.True(settings.ResolveSwipesLeft);
        Assert.Equal(1, changed);
        settings.SetResolveSwipesLeft(true);
        Assert.Equal(1, changed);
        Assert.True(Create().ResolveSwipesLeft);
    }

    [Fact]
    public void failed_writes_keep_the_old_direction_and_show_the_error()
    {
        var settings = Create();
        files.FailWritesUnder(Path.GetDirectoryName(path)!, new IOException("Denied"));
        settings.SetResolveSwipesLeft(true);
        Assert.False(settings.ResolveSwipesLeft);
        Assert.Contains("Denied", settings.Message);
        Assert.Contains(log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void an_unreadable_setting_uses_the_default_and_reports_why_without_overwriting_it()
    {
        files.WriteFile(path, "invalid"u8);
        var settings = Create();
        Assert.False(settings.ResolveSwipesLeft);
        Assert.NotEmpty(settings.Message);
        Assert.Equal("invalid", System.Text.Encoding.UTF8.GetString(files.ReadFile(path)));
        Assert.Contains(log.Events, entry => entry.Level == LogEventLevel.Warning);
    }
}
