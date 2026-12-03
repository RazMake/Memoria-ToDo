using System.IO;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

internal sealed class SharedHoverCardMode : IHoverCardMode, IDisposable
{
    private readonly ISharedTaskSettings _settings;
    private readonly ILogger _logger;
    private readonly object _gate = new();
    private volatile bool _opensOnHover = true;

    public SharedHoverCardMode(ISharedTaskSettings settings, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _logger = logger;
        _settings.Changed += OnChanged;
        try
        {
            Read();
        }
        catch
        {
            _settings.Changed -= OnChanged;
            throw;
        }
    }

    public bool OpensOnHover => _opensOnHover;

    public void Dispose() => _settings.Changed -= OnChanged;

    private void OnChanged(object? sender, EventArgs e) => Read();

    private void Read()
    {
        lock (_gate)
        {
            try
            {
                _opensOnHover = _settings.MentionCardsOnHover;
                _logger.Debug("Mention cards now open {Mode}", Describe(_opensOnHover));
            }
            catch (InvalidDataException failure)
            {
                _logger.Warning(failure, "The mention card setting couldn't be read, so cards keep opening {Mode}", Describe(_opensOnHover));
            }
        }
    }

    private static string Describe(bool onHover) => onHover ? "on hover" : "on a click";
}
