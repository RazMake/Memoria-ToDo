using Android.OS;
using Android.Views;
using Android.Widget;

namespace Memoria.ToDo.Android.Configure;

/// <summary>What both of Configure's pages do with the shared setup: listen while started, and wire buttons to its steps.</summary>
internal sealed class SetupListening(ConfigureSetup setup, Action render)
{
    private static readonly Handler Ui = new(Looper.MainLooper!);
    private IDisposable? _handle;

    /// <summary>Starts listening and draws once. Call from OnStart.</summary>
    public void Start()
    {
        setup.Changed += Changed;
        _handle = setup.Start(action => Ui.Post(action));
        render();
    }

    /// <summary>Stops listening. Call from OnStop.</summary>
    public void Stop()
    {
        setup.Changed -= Changed;
        _handle?.Dispose();
        _handle = null;
    }

    private void Changed(object? sender, EventArgs args) => Ui.Post(render);

    /// <summary>Runs a setup step when the button is tapped. The step never throws, so the handler can be async.</summary>
    public static void OnClick(Button button, Func<Task> step) => button.Click += async (_, _) => await step();

    /// <summary>Runs an Android action, and shows its failure on the page instead of letting it escape.</summary>
    public static void Run(ConfigureSetup setup, string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception failure)
        {
            setup.ShowFailure(what, failure);
        }
    }

    public static ViewStates Shown(bool shown) => shown ? ViewStates.Visible : ViewStates.Gone;
}
