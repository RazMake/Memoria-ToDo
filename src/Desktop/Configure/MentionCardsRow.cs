using System.Windows;
using System.Windows.Controls;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.Configure;

internal sealed class MentionCardsRow : StackPanel
{
    private readonly ISharedTaskSettings _settings;
    private readonly ILogger _logger;
    private readonly CheckBox _box = new() { Content = "Show @ mention tooltip on hover" };
    private readonly TextBlock _message = ThemedText.Message();
    private string? _saveProblem;
    private string? _readProblem;
    private bool _shown = true;
    private bool _refreshing;

    public MentionCardsRow(ISharedTaskSettings settings, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _logger = logger;
        _box.Checked += (_, _) => Switch(true);
        _box.Unchecked += (_, _) => Switch(false);
        Children.Add(_box);
        Children.Add(ThemedText.Help(
            "Shows a contact's card while the pointer rests on a mention. When off, click a mention to see its card.",
            new Thickness(28, 2, 0, 0)));
        Children.Add(_message);
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            _shown = _settings.MentionCardsOnHover;
            _readProblem = null;
        }
        catch (Exception error) when (DesktopStoreFailures.MessageOf(error) is { } reason)
        {
            _logger.Error(error, "Show @ mention tooltip on hover couldn't be read");
            _readProblem = $"The setting couldn't be read: {reason}";
        }

        Show();
    }

    private void Switch(bool on)
    {
        if (_refreshing)
        {
            return;
        }

        _logger.Information("Switching Show @ mention tooltip on hover {State}", on ? "on" : "off");
        _saveProblem = null;
        if (StoreFailures.Run(
            () => _settings.SetMentionCardsOnHover(on), DesktopStoreFailures.MessageOf, reason => _saveProblem = reason, _logger))
        {
            _shown = on;
        }

        Show();
    }

    private void Show()
    {
        ThemedText.ShowMessage(_message, _saveProblem ?? _readProblem);
        _refreshing = true;
        _box.IsChecked = _shown;
        _refreshing = false;
    }
}
