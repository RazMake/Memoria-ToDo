using Android.App;
using Android.OS;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// The screen Android opens when the app starts, and when the app shortcut "Add task" starts it with the Add action.
/// It opens where the way in leads, then closes, so Back from that screen leaves the app.
/// </summary>
[Activity(Name = EntryActivityName.Value, MainLauncher = true, Exported = true, Theme = "@android:style/Theme.NoDisplay")]
internal sealed class EntryActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        EntryServices.Current.Get().Open(Intent?.Action);
        Finish();
    }
}
