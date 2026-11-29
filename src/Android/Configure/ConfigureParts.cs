using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.Configure;

/// <summary>What Configure's activity shows and drives: this phone's settings and the sync setup.</summary>
internal sealed record ConfigureParts(ConfigureSettings Settings, ConfigureSetup Setup);

/// <summary>What Configure's activity needs. Create sets it and the activity reads it.</summary>
internal static class ConfigureServices
{
    public static ScreenServices<ConfigureParts> Current { get; } = new();
}
