using Serilog.Core;
using Serilog.Events;
using Velopack.Logging;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Forwards Serilog entries to Velopack's own log, so an install, update, or uninstall hook that runs before the app's log exists leaves no log file of its own.</summary>
internal sealed class VelopackLogSink(IVelopackLogger velopackLog) : ILogEventSink
{
    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        velopackLog.Log(LevelOf(logEvent.Level), logEvent.RenderMessage(), logEvent.Exception);
    }

    private static VelopackLogLevel LevelOf(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => VelopackLogLevel.Trace,
        LogEventLevel.Debug => VelopackLogLevel.Debug,
        LogEventLevel.Information => VelopackLogLevel.Information,
        LogEventLevel.Warning => VelopackLogLevel.Warning,
        LogEventLevel.Error => VelopackLogLevel.Error,
        _ => VelopackLogLevel.Critical,
    };
}
