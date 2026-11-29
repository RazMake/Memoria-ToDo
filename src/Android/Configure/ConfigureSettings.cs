using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.Configure;

internal sealed class ConfigureSettings : IPhoneSettings
{
    private readonly OnOffSettingFile _swipe;
    private readonly ILogger _logger;

    public ConfigureSettings(ISharedTaskSettings shared, OnOffSettingFile swipe, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(swipe);
        ArgumentNullException.ThrowIfNull(logger);
        _swipe = swipe;
        _logger = logger;
        Delay = new DeletionDelaySetting(shared, logger);
        (ResolveSwipesLeft, var failure) = swipe.Read();
        Message = failure ?? "";
    }

    public DeletionDelaySetting Delay { get; }
    public bool ResolveSwipesLeft { get; private set; }
    public string Message { get; private set; }
    public event EventHandler? Changed;

    public void SetResolveSwipesLeft(bool value)
    {
        if (ResolveSwipesLeft == value)
        {
            _logger.Debug("Configure left the swipe direction unchanged");
            return;
        }

        Message = "";
        if (!StoreFailures.Run(() => _swipe.Write(value), StoreFailures.MessageOf, message => Message = message, _logger))
        {
            return;
        }

        ResolveSwipesLeft = value;
        _logger.Information("Configure set swipe left to resolve: {Resolves}", value);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

internal static class ConfigureServices
{
    public static Platform.ScreenServices<ConfigureSettings> Current { get; } = new();
}
