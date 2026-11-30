using Android.App;
using Android.OS;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// The screen Android opens when the app starts, when the app shortcut "Add task" starts it with the Add action, and when
/// the home-screen widget's taps start it with the widget's actions.
/// It opens where the way in leads, then closes, so Back from that screen leaves the app. Its theme is see-through,
/// since opening the app can wait for Sync, and Android requires a screen with no display to close at once.
/// </summary>
[Activity(Name = EntryActivityName.Value, MainLauncher = true, Exported = true, Theme = "@android:style/Theme.Translucent.NoTitleBar")]
internal sealed class EntryActivity : Activity
{
    protected override async void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        await EntryServices.Current.Get().Open(Intent?.Action, Intent?.GetStringExtra(WidgetActionName.TaskIdExtra));
        Finish();
    }
}
