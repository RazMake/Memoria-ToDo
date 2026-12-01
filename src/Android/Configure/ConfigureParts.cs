using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.Configure;

/// <summary>What Configure's pages show and drive: this phone's settings, the sync setup, and the log.</summary>
internal sealed record ConfigureParts(ConfigureSettings Settings, ConfigureSetup Setup, Serilog.ILogger Logger);

/// <summary>What Configure's pages need. Create sets it and the activities read it.</summary>
internal static class ConfigureServices
{
    public static ScreenServices<ConfigureParts> Current { get; } = new();
}
