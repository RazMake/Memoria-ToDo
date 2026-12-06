using System.Windows;
using System.Windows.Controls;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>One row for each repository other Memoria apps use: its address, the apps that use it, and a Use button.</summary>
internal sealed class SharedRepositoryRows : StackPanel
{
    private readonly Action<string> _use;
    private IReadOnlyList<SharedRepository>? _shown;

    /// <param name="use">Called with the address of the row whose Use button the user clicked.</param>
    public SharedRepositoryRows(Action<string> use)
    {
        _use = use;
    }

    /// <summary>Shows a row for each repository, in order. Does nothing when this list is already shown.</summary>
    public void Show(IReadOnlyList<SharedRepository> repositories)
    {
        if (ReferenceEquals(_shown, repositories))
        {
            return;
        }

        _shown = repositories;
        Children.Clear();
        foreach (var repository in repositories)
        {
            Children.Add(Row(repository));
        }
    }

    private UIElement Row(SharedRepository repository)
    {
        var use = ConfigureButton.Make("Use", new Thickness(8, 0, 0, 0));
        use.Click += (_, _) => _use(repository.Address);
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = repository.Address, TextWrapping = TextWrapping.Wrap });
        text.Children.Add(ThemedText.Help($"Used by {string.Join(", ", repository.Apps)}", new Thickness(0, 2, 0, 0)));
        var row = new Grid
        {
            Margin = new Thickness(0, 0, 0, 8),
            ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } },
        };
        Grid.SetColumn(use, 1);
        row.Children.Add(text);
        row.Children.Add(use);
        return row;
    }
}
