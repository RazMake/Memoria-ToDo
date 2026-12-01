namespace Memoria.ToDo.Android.Configure;

/// <summary>The one line above the sections: every message, whichever section is open.</summary>
internal sealed class ConfigureMessageLine(ConfigureSettings settings, ConfigureSetup setup)
{
    /// <summary>The deletion delay's, the swipe setting's, and the setup's messages, each on its own line; empty when none.</summary>
    public string Text => string.Join('\n', new[] { settings.Delay.Message, settings.Message, setup.Message }.Where(message => !string.IsNullOrEmpty(message)));

    public bool Visible => Text.Length > 0;
}
