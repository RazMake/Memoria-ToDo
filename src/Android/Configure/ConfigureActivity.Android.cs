using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;
using AndroidX.AppCompat.App;
using Google.Android.Material.MaterialSwitch;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.Configure;

/// <summary>The Configure screen: the guided sync setup, the deletion delay, and the swipe direction.</summary>
[Activity(Name = ConfigureActivityName.Value, Exported = false)]
internal sealed class ConfigureActivity : AppCompatActivity
{
    private static readonly Handler Ui = new(Looper.MainLooper!);
    private ConfigureSettings _settings = null!;
    private ConfigureSetup _setup = null!;
    private EditText _delay = null!;
    private MaterialSwitch _swipe = null!;
    private TextView _message = null!;
    private EditText _deviceName = null!;
    private EditText _address = null!;
    private TextView _publicKey = null!;
    private View _keyActions = null!;
    private View _hostKey = null!;
    private TextView _hostFingerprint = null!;
    private View _tryAgain = null!;
    private TextView _setupMessage = null!;
    private View _syncNow = null!;
    private TextView _syncStatus = null!;
    private Button[] _setupButtons = null!;
    private bool _rendering;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.configure_configure);
        var parts = ConfigureServices.Current.Get();
        _settings = parts.Settings;
        _setup = parts.Setup;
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
        CreateSetup();
    }

    protected override void OnStart()
    {
        base.OnStart();
        _setup.Changed += SetupChanged;
        _setup.Start(action => Ui.Post(action));
        RenderSetup();
    }

    protected override void OnStop()
    {
        _setup.Changed -= SetupChanged;
        _setup.Stop();
        base.OnStop();
    }

    private void CreateSetup()
    {
        _deviceName = FindViewById<EditText>(Resource.Id.configure_device_name)!;
        _address = FindViewById<EditText>(Resource.Id.configure_address)!;
        _publicKey = FindViewById<TextView>(Resource.Id.configure_public_key)!;
        _keyActions = FindViewById<View>(Resource.Id.configure_key_actions)!;
        _hostKey = FindViewById<View>(Resource.Id.configure_host_key)!;
        _hostFingerprint = FindViewById<TextView>(Resource.Id.configure_host_fingerprint)!;
        _tryAgain = FindViewById<View>(Resource.Id.configure_try_again)!;
        _setupMessage = FindViewById<TextView>(Resource.Id.configure_setup_message)!;
        _syncNow = FindViewById<View>(Resource.Id.configure_sync_now)!;
        _syncStatus = FindViewById<TextView>(Resource.Id.configure_sync_status)!;
        _setupButtons =
        [
            Click(Resource.Id.configure_save_device_name, () => _setup.SetDeviceNameAsync(_deviceName.Text ?? "")),
            Click(Resource.Id.configure_generate_key, _setup.GenerateKeyAsync),
            Click(Resource.Id.configure_set_up, () => _setup.SetUpAsync(_address.Text ?? "")),
            Click(Resource.Id.configure_accept_host_key, _setup.AcceptHostKeyAsync),
            Click(Resource.Id.configure_try_again, _setup.TryAgainAsync),
            Click(Resource.Id.configure_sync_now, _setup.SyncNowAsync),
        ];
        FindViewById<Button>(Resource.Id.configure_share_key)!.Click += (_, _) => Run("share the public key", ShareKey);
        FindViewById<Button>(Resource.Id.configure_copy_key)!.Click += (_, _) => Run("copy the public key", CopyKey);
        FindViewById<Button>(Resource.Id.configure_open_key_page)!.Click += (_, _) => Run("open the key page", OpenKeyPage);
    }

    // A button that runs a setup step. The step never throws, so the handler can be async.
    private Button Click(int id, Func<Task> step)
    {
        var button = FindViewById<Button>(id)!;
        button.Click += async (_, _) => await step();
        return button;
    }

    private void Run(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception failure)
        {
            _setup.ShowFailure(what, failure);
        }
    }

    private void ShareKey()
    {
        var send = new Intent(Intent.ActionSend);
        send.SetType("text/plain");
        send.PutExtra(Intent.ExtraText, _setup.PublicKey);
        StartActivity(Intent.CreateChooser(send, GetString(Resource.String.configure_share_title)));
    }

    private void CopyKey()
    {
        var clipboard = (ClipboardManager)GetSystemService(ClipboardService)!;
        clipboard.PrimaryClip = ClipData.NewPlainText(GetString(Resource.String.configure_key_label), _setup.PublicKey);
    }

    private void OpenKeyPage()
    {
        if (_setup.AddKeyPage(_address.Text ?? "") is { } page)
        {
            StartActivity(new Intent(Intent.ActionView, AndroidUri.Parse(page.AbsoluteUri)));
        }
        else
        {
            Toast.MakeText(this, "Add the key in your repository host's settings.", ToastLength.Long)!.Show();
        }
    }

    private void SetupChanged(object? sender, EventArgs args) => Ui.Post(RenderSetup);

    private void RenderSetup()
    {
        if (!_deviceName.HasFocus && _deviceName.Text != _setup.DeviceName)
        {
            _deviceName.Text = _setup.DeviceName;
        }

        var key = _setup.PublicKey;
        _publicKey.Text = key ?? "";
        _publicKey.Visibility = Shown(key is not null);
        _keyActions.Visibility = Shown(key is not null);
        var fingerprint = _setup.HostKeyFingerprint;
        _hostFingerprint.Text = fingerprint;
        _hostKey.Visibility = Shown(fingerprint is not null);
        _tryAgain.Visibility = Shown(_setup.TryAgainVisible);
        _setupMessage.Text = _setup.Message;
        _setupMessage.Visibility = Shown(_setup.Message.Length > 0);
        var status = _setup.StatusVisible;
        _syncNow.Visibility = Shown(status);
        _syncStatus.Visibility = Shown(status);
        _syncStatus.Text = status ? string.Join("\n", new[] { _setup.LastSync, _setup.Details }.Where(line => line is not null)) : "";
        foreach (var button in _setupButtons)
        {
            button.Enabled = !_setup.Busy;
        }
    }

    private static ViewStates Shown(bool shown) => shown ? ViewStates.Visible : ViewStates.Gone;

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
