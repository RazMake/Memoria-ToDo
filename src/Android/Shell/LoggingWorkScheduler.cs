namespace Memoria.ToDo.Android.Shell;

/// <summary>Logs each work at Information, naming it, once <paramref name="inner"/> has scheduled it.</summary>
internal sealed class LoggingWorkScheduler(IWorkScheduler inner, Serilog.ILogger logger) : IWorkScheduler
{
    public void Schedule(BackgroundWork work)
    {
        inner.Schedule(work);
        logger.Information("Scheduled the background work {Work}", work.Name);
    }
}
