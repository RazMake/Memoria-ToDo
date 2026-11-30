namespace Memoria.ToDo.Android.Shell;

/// <summary>What a screen's start means for the app.</summary>
internal enum ScreenStart
{
    /// <summary>The first start in this process.</summary>
    First,

    /// <summary>The start of the screen Android recreated, which is still counted as started.</summary>
    Recreated,

    /// <summary>A start when no screen was started: the user came back to the app.</summary>
    ComingBack,

    /// <summary>A start while another screen is started, as when the user moves between the app's screens.</summary>
    Another,
}

/// <summary>
/// Counts the app's started screens. A screen Android stops only to recreate it still counts as started, and the start of
/// its new instance isn't counted again. Android reports starts and stops on the main thread, which alone changes the
/// count; <see cref="AnyStarted"/> may be read from any thread.
/// </summary>
internal sealed class StartedScreens
{
    private int _started;
    private int _recreating;
    private bool _anyStartSeen;

    /// <summary>Whether at least one screen is started, including one Android is recreating.</summary>
    public bool AnyStarted => Volatile.Read(ref _started) > 0;

    /// <summary>A screen started: counts it, and says what the start means.</summary>
    public ScreenStart Started()
    {
        if (_recreating > 0)
        {
            _recreating--;
            return ScreenStart.Recreated;
        }

        var first = !_anyStartSeen;
        _anyStartSeen = true;
        var before = Volatile.Read(ref _started);
        Volatile.Write(ref _started, before + 1);
        return first ? ScreenStart.First : before == 0 ? ScreenStart.ComingBack : ScreenStart.Another;
    }

    /// <summary>
    /// A screen stopped. Returns whether it was the last started screen, which means the user left the app. A screen
    /// Android stops to recreate stays counted as started.
    /// </summary>
    public bool Stopped(bool recreating)
    {
        if (recreating)
        {
            _recreating++;
            return false;
        }

        var before = Volatile.Read(ref _started);
        if (before == 0)
            return false;
        Volatile.Write(ref _started, before - 1);
        return before == 1;
    }
}
