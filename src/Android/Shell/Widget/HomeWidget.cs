using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Decides what the home-screen widget shows and draws it again whenever that may have changed: the top 5 open tasks once the
/// phone is configured, and only the Add button until then or when the tasks can't be read. It draws when the Task list's
/// top tasks change, when Sync tells that setup changed, and when Android asks, and reads the tasks again each time.
/// </summary>
internal sealed class HomeWidget
{
    private const int Rows = 5;

    private readonly ITopTasks _topTasks;
    private readonly ISyncSetup _setup;
    private readonly IWidgetDrawer _drawer;
    private readonly Serilog.ILogger _logger;
    private readonly Lock _gate = new();

    /// <summary>Starts listening at once, so no change is missed. It draws nothing until a change or <see cref="Redraw"/>.</summary>
    public HomeWidget(ITopTasks topTasks, ISyncSetup setup, IWidgetDrawer drawer, Serilog.ILogger logger)
    {
        _topTasks = topTasks;
        _setup = setup;
        _drawer = drawer;
        _logger = logger;
        topTasks.Changed += (_, _) => Redraw();
        setup.Changed += (_, _) => Redraw();
    }

    /// <summary>Reads the tasks and draws them. Android calls it when it asks the widget to draw, such as after a restart.</summary>
    public void Redraw()
    {
        // Changes come from any thread, so reading and drawing stay together to keep the last change last.
        lock (_gate)
        {
            var tasks = Read();
            _logger.Debug("Drawing the widget with {Count} tasks", tasks.Count);
            _drawer.Draw(tasks);
        }
    }

    private IReadOnlyList<TopTask> Read()
    {
        if (!_setup.State.IsConfigured)
        {
            _logger.Debug("The widget shows only the Add button, since the phone isn't configured");
            return [];
        }

        try
        {
            return _topTasks.First(Rows);
        }
        catch (Exception failure)
        {
            _logger.Warning(failure, "The widget can't read the tasks, so it shows only the Add button");
            return [];
        }
    }
}
