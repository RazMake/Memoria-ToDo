using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.Configure.Tests;

/// <summary>
/// The Repository part of the Sync settings section, built in memory with no window, for one-click pairing: the menu's
/// Use existing Memoria repository item, which shows only while the shared list names a repository, the rows of its
/// controls, and what Use passes on. The change's own rules are RepositoryChangePairingTests'.
/// </summary>
[Unit]
public class RepositorySectionPairingTests : IDisposable
{
    private const string Item = "Use existing Memoria repository";
    private const string First = "git@example.com:first.git";
    private const string Second = "git@example.com:second.git";

    private readonly FakeSyncService _sync = new();
    private readonly FakeRepositoryExamples _examples = new() { Added = false };
    private readonly FakeSharedRepositories _shared = new();
    private readonly InMemoryLogSink _log = new();
    private readonly SyncUi _ui;

    public RepositorySectionPairingTests()
    {
        _ui = new SyncUi(_sync, new FakeSetupActions(), post => post(), _log.CreateLogger());
    }

    public void Dispose() => _ui.Dispose();

    private RepositorySection Section() => new(_ui, _examples, _shared, new TextBlock());

    private static Button ConfigureButton(RepositorySection section) =>
        OpenWindows.Descendants(section).OfType<Button>().Single(button => button.Content as string == "Configure");

    // Opens the menu as a click on the Configure button does, then closes it so no popup stays open.
    private static ContextMenu OpenMenu(RepositorySection section)
    {
        var button = ConfigureButton(section);
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        button.ContextMenu.IsOpen = false;
        return button.ContextMenu;
    }

    private static MenuItem PairingItem(ContextMenu menu) =>
        menu.Items.OfType<MenuItem>().Single(item => (string)item.Header == Item);

    private static void Choose(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

    private static bool Shown(UIElement element, RepositorySection section)
    {
        for (DependencyObject? at = element; at is not null && !ReferenceEquals(at, section); at = LogicalTreeHelper.GetParent(at))
        {
            if (at is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<string> Texts(RepositorySection section) =>
        [.. OpenWindows.Descendants(section).OfType<TextBlock>().Where(block => Shown(block, section)).Select(OpenWindows.TextOf).Where(text => text.Length > 0)];

    private static IReadOnlyList<Button> Buttons(RepositorySection section, string text) =>
        [.. OpenWindows.Descendants(section).OfType<Button>().Where(button => button.Content as string == text && Shown(button, section))];

    private static TextBox Box(RepositorySection section, string name) =>
        OpenWindows.Descendants(section).OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == name);

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        button.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
    }

    // The menu item.

    [WpfFact]
    public void The_menu_keeps_Clone_a_repo_and_Use_existing_repo_clone_beside_the_new_item()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];

        var menu = OpenMenu(Section());

        Assert.Equal(
            ["Clone a repo", "Use existing repo clone", Item], menu.Items.OfType<MenuItem>().Select(item => (string)item.Header));
    }

    [WpfFact]
    public void The_item_shows_while_the_list_names_a_repository()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];

        var item = PairingItem(OpenMenu(Section()));

        Assert.Equal(Visibility.Visible, item.Visibility);
    }

    [WpfFact]
    public void The_item_is_hidden_when_the_list_names_no_repository()
    {
        var item = PairingItem(OpenMenu(Section()));

        Assert.NotEqual(Visibility.Visible, item.Visibility);
    }

    [WpfFact]
    public void The_list_is_read_each_time_the_menu_opens_and_the_item_follows_it()
    {
        var section = Section();
        _shared.Unlinked = [new(First, ["Obsidian"])];
        Assert.Equal(Visibility.Visible, PairingItem(OpenMenu(section)).Visibility);

        _shared.Unlinked = [];
        Assert.NotEqual(Visibility.Visible, PairingItem(OpenMenu(section)).Visibility);

        _shared.Unlinked = [new(Second, ["Obsidian"])];
        Assert.Equal(Visibility.Visible, PairingItem(OpenMenu(section)).Visibility);
        Assert.Equal(3, _shared.Reads);
    }

    [WpfFact]
    public void A_list_that_cannot_be_read_hides_the_item_and_the_message_says_why_and_the_log_has_the_error()
    {
        var failure = new InvalidDataException("The file isn't a JSON object.");
        _shared.Failure = failure;
        var section = Section();

        var item = PairingItem(OpenMenu(section));

        Assert.NotEqual(Visibility.Visible, item.Visibility);
        Assert.Contains(
            "The list of repositories other Memoria apps use couldn't be read: The file isn't a JSON object.", Texts(section));
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    // The controls the item shows.

    [WpfFact]
    public void The_item_shows_a_row_for_each_repository_in_the_lists_order_with_its_address_and_the_apps_that_use_it()
    {
        _shared.Unlinked = [new(First, ["Obsidian"]), new(Second, ["Obsidian", "Other"])];
        var section = Section();

        Choose(PairingItem(OpenMenu(section)));

        var texts = Texts(section);
        Assert.True(texts.ToList().IndexOf(First) >= 0, "The first address isn't shown.");
        Assert.True(texts.ToList().IndexOf(First) < texts.ToList().IndexOf(Second), "The rows aren't in the list's order.");
        Assert.Contains("Used by Obsidian", texts);
        Assert.Contains("Used by Obsidian, Other", texts);
        Assert.Equal(2, Buttons(section, "Use").Count);
    }

    [WpfFact]
    public void The_item_shows_the_Local_Path_box_with_the_default_folder_and_hides_the_address_box_and_the_other_choices_buttons()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];
        var section = Section();

        Choose(PairingItem(OpenMenu(section)));

        var folder = Box(section, "Local folder");
        Assert.True(Shown(folder, section));
        Assert.Equal(RepositoryChange.DefaultSharedFolder, folder.Text);
        Assert.False(Shown(Box(section, "Repository address"), section));
        Assert.Empty(Buttons(section, "Set key"));
        Assert.Empty(Buttons(section, "Clone"));
        Assert.Empty(Buttons(section, "Use this clone"));
        Assert.Single(Buttons(section, "Browse…"));
    }

    // Use.

    [WpfFact]
    public void Use_clones_the_rows_address_into_the_trimmed_folder_adds_examples_and_syncs()
    {
        _shared.Unlinked = [new(First, ["Obsidian"]), new(Second, ["Obsidian"])];
        var section = Section();
        Choose(PairingItem(OpenMenu(section)));
        Box(section, "Local folder").Text = @"  C:\My pairing  ";

        Click(Buttons(section, "Use")[1]);

        Assert.Equal([(Second, @"C:\My pairing")], _sync.SetupControl.Clones);
        Assert.Equal([@"C:\My pairing"], _examples.Folders);
        Assert.Equal(1, _sync.SyncCount);
    }

    [WpfFact]
    public void Use_with_an_empty_Local_Path_shows_the_message_Clone_shows_and_clones_nothing()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];
        var section = Section();
        Choose(PairingItem(OpenMenu(section)));
        Box(section, "Local folder").Text = "  ";

        Click(Buttons(section, "Use").Single());

        Assert.Contains("Enter the repository's address and the local folder.", Texts(section));
        Assert.Empty(_sync.SetupControl.Clones);
    }

    [WpfFact]
    public void A_failed_Use_shows_the_error_and_the_rows_again()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];
        _sync.SetupControl.Failure = new IOException("The folder isn't empty.");
        var section = Section();
        Choose(PairingItem(OpenMenu(section)));

        Click(Buttons(section, "Use").Single());

        Assert.Contains("The folder isn't empty.", Texts(section));
        Assert.Contains(First, Texts(section));
        Assert.Single(Buttons(section, "Use"));
    }

    [WpfFact]
    public void A_successful_Use_hides_the_rows()
    {
        _shared.Unlinked = [new(First, ["Obsidian"])];
        var section = Section();
        Choose(PairingItem(OpenMenu(section)));

        Click(Buttons(section, "Use").Single());

        Assert.Empty(Buttons(section, "Use"));
        Assert.DoesNotContain(First, Texts(section));
    }
}
