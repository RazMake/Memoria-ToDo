using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>What Task View does when tapped. Its activity passes each tap on.</summary>
internal sealed class TaskViewActions(
    IAddScreen add, Action openSettings, TaskViewModel model, ITagColors tagColors, TaskViewSync sync, IContacts contacts, Serilog.ILogger logger)
{
    public IContacts Contacts => contacts;
    public Serilog.ILogger Logger => logger;
    public TaskViewModel Model => model;
    public TaskViewSync Sync => sync;
    public ITagColors TagColors => tagColors;
    private readonly IAddScreen _add = add;
    private readonly Action _openSettings = openSettings;

    /// <summary>Handles a tap on the floating button.</summary>
    public void AddTapped() => _add.Show();

    /// <summary>Handles a tap on the Settings item.</summary>
    public void SettingsTapped() => _openSettings();
}
