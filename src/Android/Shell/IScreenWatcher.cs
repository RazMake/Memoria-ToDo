namespace Memoria.ToDo.Android.Shell;

/// <summary>What opening the app and the app's screens resuming and pausing mean to a way in. Android reports them on the main thread.</summary>
internal interface IScreenWatcher
{
    /// <summary>The app is being opened again, so anything the previous open waited for no longer applies.</summary>
    void Opening();

    /// <summary>One of the app's screens, named by its class name, came to the front: Android resumed it.</summary>
    void ScreenResumed(string screen);

    /// <summary>One of the app's screens, named by its class name, left the front: Android paused it.</summary>
    void ScreenPaused(string screen);
}
