using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Opening the app leads to Task View, as it did before Shell knew about Sync.</summary>
internal sealed class TaskViewHome(ITaskViewScreen taskView, Serilog.ILogger logger) : IAppHome
{
    public Task OpenAsync()
    {
        logger.Debug("Opening the app leads to Task View");
        taskView.Show();
        return Task.CompletedTask;
    }
}
