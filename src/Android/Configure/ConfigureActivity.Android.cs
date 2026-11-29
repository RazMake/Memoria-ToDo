using Android.App;
using Android.OS;
using Android.Widget;
using Android.Views;
using AndroidX.AppCompat.App;
using Google.Android.Material.MaterialSwitch;

namespace Memoria.ToDo.Android.Configure;

/// <summary>The Configure screen: an empty screen with a top app bar titled "Configure".</summary>
[Activity(Name = ConfigureActivityName.Value, Exported = false)]
internal sealed class ConfigureActivity : AppCompatActivity
{
    private ConfigureSettings _settings = null!;
    private EditText _delay = null!;
    private MaterialSwitch _swipe = null!;
    private TextView _message = null!;
    private bool _rendering;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.configure_configure);
        _settings = ConfigureServices.Current.Get();
        _delay = FindViewById<EditText>(Resource.Id.configure_deletion_delay)!;
        _swipe = FindViewById<MaterialSwitch>(Resource.Id.configure_swipe_left)!;
        _message = FindViewById<TextView>(Resource.Id.configure_message)!;
        FindViewById<Button>(Resource.Id.configure_save_delay)!.Click += (_, _) =>
        {
            _settings.Delay.Commit(_delay.Text ?? "");
            Render();
        };
        _swipe.CheckedChange += (_, e) =>
        {
            if (!_rendering)
            {
                _settings.SetResolveSwipesLeft(e.IsChecked);
                Render();
            }
        };
        _settings.Delay.Refresh();
        Render();
    }

    private void Render()
    {
        _rendering = true;
        try
        {
            _delay.Text = _settings.Delay.Shown;
            _swipe.Checked = _settings.ResolveSwipesLeft;
            _message.Text = string.Join("\n", new[] { _settings.Delay.Message, _settings.Message }.Where(message => !string.IsNullOrEmpty(message)));
            _message.Visibility = string.IsNullOrEmpty(_message.Text) ? ViewStates.Gone : ViewStates.Visible;
        }
        finally
        {
            _rendering = false;
        }
    }
}
