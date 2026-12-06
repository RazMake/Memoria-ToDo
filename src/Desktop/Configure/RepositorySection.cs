using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using Microsoft.Win32;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>
/// The repository part of the Sync settings section: the current repository's address, local path, and commit
/// identity, and a Configure button whose menu shows the controls to clone a repository, to use a clone the user
/// already has, or to use a repository another Memoria app uses. The first two share one address box and one folder box.
/// </summary>
internal sealed class RepositorySection : StackPanel
{
    private readonly RepositoryChange _change;
    private readonly TextBlock _remote = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _folder = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
    private readonly TextBlock _identity = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8) };
    private readonly TextBox _address = new() { Margin = new Thickness(0, 0, 0, 5) };
    private readonly TextBlock _addressLabel = Label("Repository address");
    private readonly SharedRepositoryRows _sharedRows;
    private readonly MenuItem _pairing = new() { Header = "Use existing Memoria repository", Visibility = Visibility.Collapsed };
    private readonly TextBox _localFolder = new();
    private readonly Button _clone = ConfigureButton.Make("Clone");
    private readonly Button _setKey = ConfigureButton.Make("Set key", new Thickness(0, 0, 6, 0));
    private readonly Button _use = ConfigureButton.Make("Use this clone");
    private readonly StackPanel _controls = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _message = ThemedText.Message();

    /// <param name="ui">The window's sync service and operations.</param>
    /// <param name="status">The sync status, which shows right after the three lines.</param>
    /// <param name="examples">Adds the examples to a new clone.</param>
    /// <param name="shared">The repositories other Memoria apps use, which the menu offers to use.</param>
    public RepositorySection(SyncUi ui, IRepositoryExamples examples, ISharedRepositories shared, UIElement status)
    {
        _change = new RepositoryChange(ui, examples, shared, Show);
        _sharedRows = new SharedRepositoryRows(async address => await _change.ChangeAsync(address, _localFolder.Text));
        AutomationProperties.SetName(_address, "Repository address");
        AutomationProperties.SetName(_localFolder, "Local folder");
        _clone.Click += async (_, _) => await _change.ChangeAsync(_address.Text, _localFolder.Text);
        _use.Click += async (_, _) => await _change.ChangeAsync(_address.Text, _localFolder.Text);
        _setKey.IsEnabled = false;
        _setKey.ToolTip = "Copies this device's public key, then opens the page where you add it, on the host of the typed address.";
        _setKey.Click += (_, _) => _change.SetKey(_address.Text);
        _address.TextChanged += (_, _) => _setKey.IsEnabled = _change.CanSetKey(_address.Text);
        _pairing.Click += (_, _) =>
        {
            _localFolder.Text = RepositoryChange.DefaultSharedFolder;
            _change.Choose(RepositoryChoice.UseSharedRepository);
        };

        _controls.Children.Add(_addressLabel);
        _controls.Children.Add(_address);
        _controls.Children.Add(_sharedRows);
        _controls.Children.Add(Label("Local folder"));
        _controls.Children.Add(FolderRow(_localFolder));
        var cloneRow = new StackPanel { Orientation = Orientation.Horizontal };
        cloneRow.Children.Add(_setKey);
        cloneRow.Children.Add(_clone);
        _controls.Children.Add(cloneRow);
        _controls.Children.Add(_use);

        Children.Add(ThemedText.Help("Your tasks are kept in a git repository.", new Thickness(0, 0, 0, 8)));
        Children.Add(_remote);
        Children.Add(_folder);
        Children.Add(_identity);
        Children.Add(status);
        Children.Add(ConfigureMenuButton());
        Children.Add(_controls);
        Children.Add(_message);
        Refresh();
    }

    /// <summary>Shows the repository, folder, and identity the setup holds now.</summary>
    public void Refresh() => _change.Refresh();

    // Shows what the change holds: the lines, the controls of the choice, and the message.
    private void Show()
    {
        var lines = _change.Lines;
        ShowLine(_remote, "Repository:", lines.Address);
        ShowLine(_folder, "Local Path:", lines.Folder);
        ShowLine(_identity, "Identity:", lines.Identity);
        var choice = _change.Choice;
        var sharing = choice == RepositoryChoice.UseSharedRepository;
        _addressLabel.Visibility = sharing ? Visibility.Collapsed : Visibility.Visible;
        _address.Visibility = _addressLabel.Visibility;
        _sharedRows.Visibility = sharing ? Visibility.Visible : Visibility.Collapsed;
        _sharedRows.Show(_change.SharedRepositories);
        _clone.Visibility = choice == RepositoryChoice.Clone ? Visibility.Visible : Visibility.Collapsed;
        _setKey.Visibility = _clone.Visibility;
        _use.Visibility = choice == RepositoryChoice.UseExisting ? Visibility.Visible : Visibility.Collapsed;
        _controls.Visibility = _change.ControlsVisible ? Visibility.Visible : Visibility.Collapsed;
        ThemedText.ShowMessage(_message, _change.Message);
    }

    private Button ConfigureMenuButton()
    {
        var button = ConfigureButton.Make("Configure");
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        menu.Items.Add(Choice("Clone a repo", RepositoryChoice.Clone));
        menu.Items.Add(Choice("Use existing repo clone", RepositoryChoice.UseExisting));
        menu.Items.Add(_pairing);
        button.ContextMenu = menu;
        button.Click += (_, _) =>
        {
            _change.ReadSharedRepositories();
            _pairing.Visibility = _change.SharedRepositories.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            menu.IsOpen = true;
        };
        return button;
    }

    private MenuItem Choice(string header, RepositoryChoice choice)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => _change.Choose(choice);
        return item;
    }

    private static TextBlock Label(string text) => new() { Text = text, Margin = new Thickness(0, 0, 0, 4) };

    private static Grid FolderRow(TextBox folder)
    {
        var browse = ConfigureButton.Make("Browse…", new Thickness(5, 0, 0, 0));
        browse.Click += (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Choose a folder" };
            if (dialog.ShowDialog() == true)
            {
                folder.Text = dialog.FolderName;
            }
        };
        var row = new Grid
        {
            Margin = new Thickness(0, 0, 0, 5),
            ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } },
        };
        Grid.SetColumn(browse, 1);
        row.Children.Add(folder);
        row.Children.Add(browse);
        return row;
    }

    // Shows a read-only line: the field's name in bold, then its value.
    private static void ShowLine(TextBlock line, string name, string value)
    {
        line.Inlines.Clear();
        line.Inlines.Add(new Run(name) { FontWeight = FontWeights.Bold });
        line.Inlines.Add(new Run($" {value}"));
    }
}
