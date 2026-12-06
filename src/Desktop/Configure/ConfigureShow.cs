using System.Windows;
using System.Windows.Controls;
using Memoria.ToDo.Desktop.KeepAwake;
using Memoria.ToDo.Desktop.MCPServer;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Desktop.Updates;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>Configure's Show part: its window, opened one at a time by the platform's <see cref="SingleWindow"/>.</summary>
internal sealed class ConfigureShow : IConfigureWindow
{
    private readonly SingleWindow _window;
    private readonly ISharedTaskSettings _settings;
    private readonly UiNotices _notices = new();
    private readonly ShortcutSetting _addNewTask;
    private readonly ShortcutSetting _manageTasks;
    private readonly ShortcutSetting _contacts;
    private readonly ShortcutSetting _configure;
    private readonly ShortcutSetting[] _globals;
    private readonly CloseWindowSetting _closeWindow;
    private readonly SaveSetting _save;
    private readonly CloseWindowKeys _closeWindowKeys;
    private readonly ITheme _theme;
    private readonly IUpdateStatus _updates;
    private readonly AiAssistantsSetting _aiAssistants;
    private readonly IMcpServerStatus _mcpServer;
    private readonly IKeepAwakeStatus _keepAwake;
    private readonly IRepositoryExamples _examples;
    private readonly ISharedRepositories _sharedRepositories;
    private readonly ILogger _logger;
    private Window? _open;
    private Action? _refreshOpen;
    private bool _disposed;

    public ConfigureShow(
        IStartWithWindows startWithWindows, ISharedTaskSettings settings, ISyncService sync, ISetupActions setupActions,
        CloseWindowKeys closeWindowKeys, ITheme theme, IUpdateStatus updates, IMcpServerStatus mcpServer, SaveKeys saveKeys,
        IKeepAwakeStatus keepAwake, IRepositoryExamples examples, ISharedRepositories sharedRepositories, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(startWithWindows);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(setupActions);
        ArgumentNullException.ThrowIfNull(closeWindowKeys);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(mcpServer);
        ArgumentNullException.ThrowIfNull(saveKeys);
        ArgumentNullException.ThrowIfNull(keepAwake);
        ArgumentNullException.ThrowIfNull(examples);
        ArgumentNullException.ThrowIfNull(sharedRepositories);
        ArgumentNullException.ThrowIfNull(logger);
        _examples = examples;
        _sharedRepositories = sharedRepositories;
        _updates = updates;
        _aiAssistants = new AiAssistantsSetting(mcpServer, setupActions, logger);
        _mcpServer = mcpServer;
        _keepAwake = keepAwake;
        _logger = logger;
        _theme = theme;
        _settings = settings;
        _closeWindowKeys = closeWindowKeys;
        _closeWindow = new CloseWindowSetting(() => settings.CloseWindowShortcut, settings.SetCloseWindowShortcut, closeWindowKeys.Set, logger);
        _save = new SaveSetting(() => settings.SaveShortcut, settings.SetSaveShortcut, saveKeys.Set, logger);
        _addNewTask = new("Add new task", Shortcut.AddNewTaskDefault,
            () => settings.AddNewTaskShortcut, settings.SetAddNewTaskShortcut, logger);
        _manageTasks = new("Task View", Shortcut.ManageTasksDefault,
            () => settings.ManageTasksShortcut, settings.SetManageTasksShortcut, logger);
        _contacts = new("Contacts", Shortcut.ContactsDefault,
            () => settings.ContactsShortcut, settings.SetContactsShortcut, logger);
        _configure = new("Configure", Shortcut.ConfigureDefault,
            () => settings.ConfigureShortcut, settings.SetConfigureShortcut, logger);
        _globals = [_addNewTask, _manageTasks, _contacts, _configure];
        _window = new SingleWindow(() => NewWindow(startWithWindows, sync, setupActions), logger);
        settings.Changed += OnSettingsChanged;
    }

    public void Show()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var setting in _globals)
        {
            setting.RegisterAgain();
        }

        _refreshOpen?.Invoke();
        _window.Show();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.Changed -= OnSettingsChanged;
        _notices.Stop();
        _open?.Close();
    }

    public bool IsOpen => _window.IsOpen;

    public void Close() => _open?.Close();

    public bool ConnectShortcuts(IShortcutAction addNewTask, IShortcutAction manageTasks, IShortcutAction configure, IShortcutAction contacts)
    {
        ArgumentNullException.ThrowIfNull(addNewTask);
        ArgumentNullException.ThrowIfNull(manageTasks);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(contacts);
        (ShortcutSetting Setting, IShortcutAction Action)[] connections =
            [(_addNewTask, addNewTask), (_manageTasks, manageTasks), (_contacts, contacts), (_configure, configure)];
        var allConnected = true;
        foreach (var (setting, action) in connections)
        {
            allConnected &= setting.Connect(action);
        }

        return allConnected;
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => _notices.Post(() =>
    {
        foreach (var setting in _globals)
        {
            setting.SettingsChanged();
        }

        _closeWindow.SettingsChanged();
        _save.SettingsChanged();
        _refreshOpen?.Invoke();
    });

    private Window NewWindow(IStartWithWindows startWithWindows, ISyncService sync, ISetupActions setupActions)
    {
        var shortcuts = new ShortcutSection(_addNewTask, _manageTasks, _contacts, _configure, _closeWindow, _save);
        var application = new ApplicationSection(new UpdateCard(_updates, _logger), shortcuts, _theme);
        var mentionCards = new MentionCardsRow(_settings, _logger);
        var behavior = new BehaviorSection(
            new StartWithWindowsRow(startWithWindows, _logger),
            new KeepAwakeRow(_keepAwake, _logger),
            mentionCards,
            new AiAssistantsRow(_aiAssistants, _mcpServer,
                owner => ExamplesDialog.Show(owner, _aiAssistants, _closeWindowKeys, _logger)));
        var delay = new DeletionDelayRow(_settings, _logger);
        var ui = new SyncUi(sync, setupActions, _notices.Post, _logger);
        var syncSettings = new SyncSettingsSection(ui, _examples, _sharedRepositories, delay, _theme);
        var sections = new Accordion(
            _theme,
            ("Application", application),
            ("Behavior", behavior),
            ("Sync settings", syncSettings))
        { Margin = new Thickness(24, 24, 24, 24) };
        var window = new Window
        {
            Title = "Configure",
            Width = 800,
            Height = Math.Min(850, SystemParameters.MaximumWindowTrackHeight),
            SizeToContent = SizeToContent.Manual,
            ResizeMode = ResizeMode.NoResize,
            Content = sections,
        };
        _closeWindowKeys.Attach(window);
        EscCloses.Attach(window);
        _open = window;
        _refreshOpen = () =>
        {
            shortcuts.Refresh();
            delay.Refresh();
            mentionCards.Refresh();
        };
        window.Closed += (_, _) =>
        {
            shortcuts.WindowClosed();
            ui.Dispose();
            _open = null;
            _refreshOpen = null;
        };
        return window;
    }
}
