using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What opening the app does. The entry activity calls it, then closes.</summary>
internal sealed class AppOpening(ITaskViewScreen taskView, IAddScreen add, Serilog.ILogger logger)
{
    private readonly ITaskViewScreen _taskView = taskView;
    private readonly IAddScreen _add = add;
    private readonly Serilog.ILogger _logger = logger;

    /// <summary>Opens Add when <paramref name="action"/> is the app shortcut's, and Task View for any other, or none.</summary>
    public void Open(string? action)
    {
        if (action == AddActionName.Value)
        {
            _logger.Information("Opening the app from the app shortcut");
            _logger.Debug("The app shortcut leads to Add");
            _add.Show();
            return;
        }

        _logger.Information("Opening the app");
        _logger.Debug("Opening the app leads to Task View, for the action {Action}", action);
        _taskView.Show();
    }
}
