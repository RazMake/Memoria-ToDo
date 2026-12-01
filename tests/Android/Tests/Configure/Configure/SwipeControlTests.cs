using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

/// <summary>Behavior shows what the left and the right swipe do, and one switch swaps them.</summary>
[Unit]
public sealed class SwipeControl_swapping_the_sides
{
    private readonly FakeFileSystem _files = new();
    private readonly InMemoryLogSink _log = new();
    private readonly string _path = Path.Combine(Path.GetTempPath(), "android-swipe-control", "swipe");

    private ConfigureSettings Settings() => new(new FakeSharedTaskSettings(),
        new OnOffSettingFile(_files, _path, false, "Swipe setting", _log.CreateLogger()), _log.CreateLogger());

    [Fact]
    public void deletes_on_the_left_and_resolves_on_the_right_by_default_with_the_switch_off()
    {
        var control = new SwipeControl(Settings());

        Assert.Equal(new SwipeSide(SwipeAction.Delete, "Delete", null), control.Left);
        Assert.Equal(new SwipeSide(SwipeAction.Resolve, "Resolve", "Reopens resolved tasks"), control.Right);
        Assert.False(control.SwapSides);
    }

    [Fact]
    public void resolves_on_the_left_and_deletes_on_the_right_when_swiping_left_resolves_with_the_switch_on()
    {
        var settings = Settings();
        settings.SetResolveSwipesLeft(true);
        var control = new SwipeControl(settings);

        Assert.Equal(new SwipeSide(SwipeAction.Resolve, "Resolve", "Reopens resolved tasks"), control.Left);
        Assert.Equal(new SwipeSide(SwipeAction.Delete, "Delete", null), control.Right);
        Assert.True(control.SwapSides);
    }

    [Fact]
    public void flipping_the_switch_swaps_both_sides_and_saves_once_in_the_swipe_setting()
    {
        var settings = Settings();
        var changed = 0;
        settings.Changed += (_, _) => changed++;
        var control = new SwipeControl(settings);

        control.SetSwapSides(true);

        Assert.Equal(SwipeAction.Resolve, control.Left.Action);
        Assert.Equal(SwipeAction.Delete, control.Right.Action);
        Assert.True(control.SwapSides);
        Assert.Equal(1, changed);
        Assert.True(Settings().ResolveSwipesLeft);

        control.SetSwapSides(false);

        Assert.Equal(SwipeAction.Delete, control.Left.Action);
        Assert.False(control.SwapSides);
        Assert.False(Settings().ResolveSwipesLeft);
    }

    [Fact]
    public void a_failed_save_keeps_the_old_sides_and_the_switch()
    {
        var settings = Settings();
        var control = new SwipeControl(settings);
        _files.FailWritesUnder(Path.GetDirectoryName(_path)!, new IOException("Denied"));

        control.SetSwapSides(true);

        Assert.Equal(SwipeAction.Delete, control.Left.Action);
        Assert.Equal(SwipeAction.Resolve, control.Right.Action);
        Assert.False(control.SwapSides);
        Assert.Contains("Denied", settings.Message);
    }

    [Fact]
    public void reads_the_one_sentence_for_talkback_in_both_orders()
    {
        var settings = Settings();
        var control = new SwipeControl(settings);
        Assert.Equal("Swipe left deletes. Swipe right resolves, or reopens a resolved task.", control.Description);

        control.SetSwapSides(true);

        Assert.Equal("Swipe left resolves, or reopens a resolved task. Swipe right deletes.", control.Description);
    }
}
