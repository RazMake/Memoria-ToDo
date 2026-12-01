using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;
using AndroidX.AppCompat.App;
using Serilog;
using AndroidUri = Android.Net.Uri;
using static Memoria.ToDo.Android.Configure.SetupListening;

namespace Memoria.ToDo.Android.Configure;

/// <summary>
/// The Repository setup page: the SSH-address hint, the address field, and the setup's steps. It closes once a setup
/// started here succeeds. Back leaves it at any time, and a running step carries on.
/// </summary>
[Activity(Name = "memoria.todo.configure.RepositorySetupActivity", Exported = false)]
internal sealed class RepositorySetupActivity : AppCompatActivity
{
    private ConfigureSetup _setup = null!;
    private ILogger _logger = null!;
    private RepositorySetupPage _page = null!;
    private SetupListening _listening = null!;
    private EditText _address = null!;
    private View _hostKey = null!;
    private TextView _hostFingerprint = null!;
    private TextView _message = null!;
    private View _tryAgain = null!;
    private Button[] _stepButtons = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.configure_repository_setup);
        var parts = ConfigureServices.Current.Get();
        _setup = parts.Setup;
        _logger = parts.Logger;
        _page = new RepositorySetupPage(_setup);
        _page.CloseRequested += (_, _) =>
        {
            _logger.Debug("Repository setup closes, since the setup started on it succeeded");
            Finish();
        };
        _listening = new SetupListening(_setup, Render);
        _address = FindViewById<EditText>(Resource.Id.configure_repository_address)!;
        _hostKey = FindViewById<View>(Resource.Id.configure_repository_host_key)!;
        _hostFingerprint = FindViewById<TextView>(Resource.Id.configure_repository_host_fingerprint)!;
        _message = FindViewById<TextView>(Resource.Id.configure_repository_message)!;
        _tryAgain = FindViewById<View>(Resource.Id.configure_repository_try_again)!;
        FindViewById<TextView>(Resource.Id.configure_repository_hint)!.Text = RepositorySetupPage.Hint;
        if (savedInstanceState is null)
        {
            _address.Text = _page.InitialAddress;
        }

        var openKeyPage = FindViewById<Button>(Resource.Id.configure_repository_open_key_page)!;
        var setUp = FindViewById<Button>(Resource.Id.configure_repository_set_up)!;
        var accept = FindViewById<Button>(Resource.Id.configure_repository_accept_host_key)!;
        var tryAgain = FindViewById<Button>(Resource.Id.configure_repository_try_again)!;
        openKeyPage.Click += (_, _) => Run(_setup, "open the key page", OpenKeyPage);
        OnClick(setUp, () => _page.SetUpAsync(_address.Text ?? ""));
        OnClick(accept, _setup.AcceptHostKeyAsync);
        OnClick(tryAgain, _page.TryAgainAsync);
        _stepButtons = [openKeyPage, setUp, accept, tryAgain];
    }

    protected override void OnStart()
    {
        base.OnStart();
        _listening.Start();
    }

    protected override void OnStop()
    {
        _listening.Stop();
        base.OnStop();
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

    private void Render()
    {
        var fingerprint = _setup.HostKeyFingerprint;
        _hostFingerprint.Text = fingerprint;
        _hostKey.Visibility = Shown(fingerprint is not null);
        _message.Text = _setup.Message;
        _message.Visibility = Shown(_setup.Message.Length > 0);
        _tryAgain.Visibility = Shown(_setup.TryAgainVisible);
        foreach (var button in _stepButtons)
        {
            button.Enabled = !_setup.Busy;
        }
    }
}
