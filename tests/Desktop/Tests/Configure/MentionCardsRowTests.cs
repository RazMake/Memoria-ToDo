using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.Configure.Tests;

[Unit]
public class MentionCardsRowTests
{
    private const string Help = "Shows a contact's card while the pointer rests on a mention. When off, click a mention to see its card.";
    private const string ErrorKey = "SystemFillColorCriticalBrush";
    private readonly FakeSharedTaskSettings _settings = new();
    private readonly InMemoryLogSink _log = new();
    private readonly SolidColorBrush _errorBrush = new(Colors.Red);

    private MentionCardsRow Row(ISharedTaskSettings? settings = null)
    {
        var row = new MentionCardsRow(settings ?? _settings, _log.CreateLogger());
        row.Resources[ErrorKey] = _errorBrush;
        return row;
    }

    private static CheckBox Box(MentionCardsRow row) => OpenWindows.Descendants(row).OfType<CheckBox>().Single();

    private static IReadOnlyList<string> Texts(MentionCardsRow row) =>
        [.. OpenWindows.Descendants(row).OfType<TextBlock>()
            .Where(block => block.Visibility == Visibility.Visible)
            .Select(OpenWindows.TextOf).Where(text => text.Length > 0)];

    private static TextBlock Block(MentionCardsRow row, string text) =>
        OpenWindows.Descendants(row).OfType<TextBlock>()
            .Single(block => block.Visibility == Visibility.Visible && OpenWindows.TextOf(block) == text);

    [WpfFact]
    public void Shows_the_check_box_named_Show_at_mention_tooltip_on_hover_with_its_help_line_under_it()
    {
        var row = Row();
        Assert.Equal("Show @ mention tooltip on hover", Box(row).Content);
        Assert.Equal([Help], Texts(row));
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_check_box_shows_whether_cards_open_on_hover(bool on)
    {
        _settings.SetMentionCardsOnHover(on);
        var row = Row();
        Assert.Equal(on, Box(row).IsChecked);
    }

    [WpfFact]
    public void Switching_the_check_box_saves_each_value_at_once()
    {
        var row = Row();
        Box(row).IsChecked = false;
        Assert.False(_settings.MentionCardsOnHover);
        Box(row).IsChecked = true;
        Assert.True(_settings.MentionCardsOnHover);
    }

    [WpfFact]
    public void A_failed_save_puts_the_check_box_back_shows_why_in_the_error_color_and_logs_it()
    {
        var failure = new IOException("The setting file is read-only.");
        _settings.SetFailure = failure;
        var row = Row();
        Box(row).IsChecked = false;
        Assert.True(Box(row).IsChecked);
        Assert.Same(_errorBrush, Block(row, "The setting file is read-only.").Foreground);
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    [WpfFact]
    public void A_later_successful_save_hides_the_failure()
    {
        _settings.SetFailure = new IOException("The setting file is read-only.");
        var row = Row();
        Box(row).IsChecked = false;
        _settings.SetFailure = null;
        Box(row).IsChecked = false;
        Assert.DoesNotContain("The setting file is read-only.", Texts(row));
        Assert.False(Box(row).IsChecked);
    }

    [WpfFact]
    public void With_no_repository_folder_the_check_box_goes_back_and_says_to_choose_one()
    {
        var settings = TestTaskStore.Create(new FakeFileSystem(), new FakeImageEncoder(), new FakeTimeProvider(), @"C:\Mention tests\device").Settings;
        var row = Row(settings);
        Box(row).IsChecked = false;
        Assert.True(Box(row).IsChecked);
        Assert.Contains("There is no repository folder yet. Open Configure and choose one.", Texts(row));
    }

    [WpfFact]
    public void When_the_change_notice_fails_the_value_stays_saved_and_the_row_says_the_app_could_not_finish_updating()
    {
        var store = new ConfigureServices().Store;
        store.Settings.Changed += (_, _) => throw new IOException("Changed failed.");
        var row = Row(store.Settings);
        Box(row).IsChecked = false;
        Assert.False(store.Settings.MentionCardsOnHover);
        Assert.False(Box(row).IsChecked);
        Assert.Same(_errorBrush, Block(row, "Saved, but the app couldn't finish updating: Changed failed.").Foreground);
        Assert.Single(_log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [WpfFact]
    public void An_unreadable_setting_keeps_the_last_value_shows_why_and_a_later_read_recovers()
    {
        _settings.SetMentionCardsOnHover(false);
        var row = Row();
        var failure = new InvalidDataException("settings.json is damaged.");
        _settings.ReadFailure = failure;
        row.Refresh();
        Assert.False(Box(row).IsChecked);
        Assert.Contains(Texts(row), text => text.Contains("settings.json is damaged."));
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
        _settings.ReadFailure = null;
        row.Refresh();
        Assert.False(Box(row).IsChecked);
        Assert.Equal([Help], Texts(row));
    }

    [WpfFact]
    public void Refresh_follows_the_setting_without_saving_it_back()
    {
        var row = Row();
        var saved = new List<bool>();
        _settings.Changed += (_, _) => saved.Add(_settings.MentionCardsOnHover);
        _settings.SetMentionCardsOnHover(false);
        row.Refresh();
        Assert.False(Box(row).IsChecked);
        Assert.Equal([false], saved);
    }

    [WpfFact]
    public void Working_switches_log_no_problem()
    {
        var row = Row();
        Box(row).IsChecked = false;
        _log.Events.AssertNoProblems();
    }
}
