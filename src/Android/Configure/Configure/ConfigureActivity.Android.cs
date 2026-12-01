using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using Android.Views;
using AndroidX.AppCompat.App;
using AndroidX.Core.View;
using Google.Android.Material.MaterialSwitch;
using Memoria.ToDo.Shared.Platform;
using Serilog;
using static Memoria.ToDo.Android.Configure.SetupListening;

namespace Memoria.ToDo.Android.Configure;

/// <summary>
/// The Configure page: Behavior, App Identity, and Sync settings in sections, one open at a time, under one message line.
/// The setup of the repository itself is <see cref="RepositorySetupActivity"/>.
/// </summary>
[Activity(Name = ConfigureActivityName.Value, Exported = false)]
internal sealed class ConfigureActivity : AppCompatActivity
{
    private const string OpenSectionKey = "configure.openSection";
    private const string KeyShownKey = "configure.keyShown";
    private ConfigureSettings _settings = null!;
    private ConfigureSetup _setup = null!;
    private ILogger _logger = null!;
    private SwipeControl _swipe = null!;
    private ConfigureMessageLine _messageLine = null!;
    private AccordionState _sections = null!;
    private KeyButtons _key = null!;
    private SetupListening _listening = null!;
    private TextView[] _headings = null!;
    private View[] _bodies = null!;
    private TextView _message = null!;
    private EditText _delay = null!;
    private MaterialSwitch _swapSides = null!;
    private TextView _swipeDescription = null!;
    private (ImageView Icon, TextView Action, ImageView NoteIcon, TextView Note) _left;
    private (ImageView Icon, TextView Action, ImageView NoteIcon, TextView Note) _right;
    private EditText _deviceName = null!;
    private Button _generateKey = null!;
    private Button _showKey = null!;
    private Button _shareKey = null!;
    private Button _copyKey = null!;
    private TextView _publicKey = null!;
    private TextView _repository = null!;
    private Button _changeRepository = null!;
    private TextView _syncStatus = null!;
    private Button _syncNow = null!;
    private Button _tryAgain = null!;
    private Button[] _setupButtons = null!;
    private bool _rendering;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.configure_configure);
        var parts = ConfigureServices.Current.Get();
        _settings = parts.Settings;
        _setup = parts.Setup;
        _logger = parts.Logger;
        _swipe = new SwipeControl(_settings);
        _messageLine = new ConfigureMessageLine(_settings, _setup);
        int? savedOpen = savedInstanceState?.ContainsKey(OpenSectionKey) == true ? savedInstanceState.GetInt(OpenSectionKey) : null;
        _sections = ConfigureSections.Open(savedOpen, _setup.State, _setup.Status, _logger);
        _key = new KeyButtons(_setup, savedInstanceState?.GetBoolean(KeyShownKey) ?? false);
        _listening = new SetupListening(_setup, RenderSetup);
        FindViews();
        WireViews();
        _settings.Delay.Refresh();
        RenderSections();
        RenderSettings();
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

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        outState.PutInt(OpenSectionKey, _sections.Open);
        outState.PutBoolean(KeyShownKey, _key.KeyShown);
    }

    private void FindViews()
    {
        _headings =
        [
            FindViewById<TextView>(Resource.Id.configure_heading_behavior)!,
            FindViewById<TextView>(Resource.Id.configure_heading_app_identity)!,
            FindViewById<TextView>(Resource.Id.configure_heading_sync_settings)!,
        ];
        _bodies =
        [
            FindViewById<View>(Resource.Id.configure_section_behavior)!,
            FindViewById<View>(Resource.Id.configure_section_app_identity)!,
            FindViewById<View>(Resource.Id.configure_section_sync_settings)!,
        ];
        _message = FindViewById<TextView>(Resource.Id.configure_message)!;
        _delay = FindViewById<EditText>(Resource.Id.configure_deletion_delay)!;
        _swapSides = FindViewById<MaterialSwitch>(Resource.Id.configure_swap_sides)!;
        _swipeDescription = FindViewById<TextView>(Resource.Id.configure_swipe_description)!;
        _left = (FindViewById<ImageView>(Resource.Id.configure_swipe_left_icon)!, FindViewById<TextView>(Resource.Id.configure_swipe_left_action)!,
            FindViewById<ImageView>(Resource.Id.configure_swipe_left_note_icon)!, FindViewById<TextView>(Resource.Id.configure_swipe_left_note)!);
        _right = (FindViewById<ImageView>(Resource.Id.configure_swipe_right_icon)!, FindViewById<TextView>(Resource.Id.configure_swipe_right_action)!,
            FindViewById<ImageView>(Resource.Id.configure_swipe_right_note_icon)!, FindViewById<TextView>(Resource.Id.configure_swipe_right_note)!);
        _deviceName = FindViewById<EditText>(Resource.Id.configure_device_name)!;
        _generateKey = FindViewById<Button>(Resource.Id.configure_generate_key)!;
        _showKey = FindViewById<Button>(Resource.Id.configure_show_key)!;
        _shareKey = FindViewById<Button>(Resource.Id.configure_share_key)!;
        _copyKey = FindViewById<Button>(Resource.Id.configure_copy_key)!;
        _publicKey = FindViewById<TextView>(Resource.Id.configure_public_key)!;
        _repository = FindViewById<TextView>(Resource.Id.configure_repository)!;
        _changeRepository = FindViewById<Button>(Resource.Id.configure_change_repository)!;
        _syncStatus = FindViewById<TextView>(Resource.Id.configure_sync_status)!;
        _syncNow = FindViewById<Button>(Resource.Id.configure_sync_now)!;
        _tryAgain = FindViewById<Button>(Resource.Id.configure_try_again)!;
    }

    private void WireViews()
    {
        for (var section = 0; section < _headings.Length; section++)
        {
            var index = section;
            ViewCompat.SetAccessibilityHeading(_headings[index], true);
            _headings[index].Click += (_, _) =>
            {
                if (_sections.Select(index))
                {
                    RenderSections();
                }
            };
        }

        FindViewById<Button>(Resource.Id.configure_save_delay)!.Click += (_, _) =>
        {
            _settings.Delay.Commit(_delay.Text ?? "");
            RenderSettings();
        };
        _swapSides.CheckedChange += (_, e) =>
        {
            if (!_rendering)
            {
                _swipe.SetSwapSides(e.IsChecked);
                RenderSettings();
            }
        };
        _showKey.Click += (_, _) =>
        {
            _key.ToggleKeyShown();
            RenderSetup();
        };
        _shareKey.Click += (_, _) => Run(_setup, "share the public key", ShareKey);
        _copyKey.Click += (_, _) => Run(_setup, "copy the public key", CopyKey);
        _changeRepository.Click += (_, _) => StartActivity(new Intent(this, typeof(RepositorySetupActivity)));
        OnClick(FindViewById<Button>(Resource.Id.configure_save_device_name)!, () => _setup.SetDeviceNameAsync(_deviceName.Text ?? ""));
        OnClick(_generateKey, _setup.GenerateKeyAsync);
        OnClick(_syncNow, _setup.SyncNowAsync);
        OnClick(_tryAgain, _setup.TryAgainAsync);
        _setupButtons = [FindViewById<Button>(Resource.Id.configure_save_device_name)!, _generateKey, _showKey, _shareKey, _copyKey, _changeRepository, _syncNow, _tryAgain];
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

    private void RenderSections()
    {
        for (var section = 0; section < _headings.Length; section++)
        {
            var open = section == _sections.Open;
            _bodies[section].Visibility = Shown(open);
            ViewCompat.SetStateDescription(_headings[section], GetString(open ? Resource.String.configure_section_open : Resource.String.configure_section_closed));
        }
    }

    private void RenderMessage()
    {
        _message.Text = _messageLine.Text;
        _message.Visibility = Shown(_messageLine.Visible);
    }

    private void RenderSettings()
    {
        _rendering = true;
        try
        {
            _delay.Text = _settings.Delay.Shown;
            _swapSides.Checked = _swipe.SwapSides;
            ShowSide(_left, _swipe.Left);
            ShowSide(_right, _swipe.Right);
            _swipeDescription.ContentDescription = _swipe.Description;
            RenderMessage();
        }
        finally
        {
            _rendering = false;
        }
    }

    private static void ShowSide((ImageView Icon, TextView Action, ImageView NoteIcon, TextView Note) views, SwipeSide side)
    {
        views.Icon.SetImageResource(side.Action == SwipeAction.Delete ? Resource.Drawable.platform_ic_delete : Resource.Drawable.platform_ic_resolve);
        views.Action.Text = side.Name;
        views.Note.Text = side.Note ?? "";
        views.Note.Visibility = Shown(side.Note is not null);
        views.NoteIcon.Visibility = Shown(side.Note is not null);
    }

    private void RenderSetup()
    {
        if (!_deviceName.HasFocus && _deviceName.Text != _setup.DeviceName)
        {
            _deviceName.Text = _setup.DeviceName;
        }

        _generateKey.Visibility = Shown(_key.GenerateVisible);
        _showKey.Visibility = Shown(_key.ShowHideVisible);
        _showKey.Text = _key.ShowHideLabel;
        _shareKey.Visibility = Shown(_key.ShareVisible);
        _copyKey.Visibility = Shown(_key.CopyVisible);
        _publicKey.Text = _key.KeyText ?? "";
        _publicKey.Visibility = Shown(_key.KeyTextVisible);
        var address = _setup.RepositoryAddress;
        _repository.Text = RepositorySummary.Line(address);
        _changeRepository.Text = RepositorySummary.ButtonLabel(address);
        var status = _setup.StatusVisible;
        _syncNow.Visibility = Shown(status);
        _syncStatus.Visibility = Shown(status);
        _syncStatus.Text = status ? string.Join("\n", new[] { _setup.LastSync, _setup.Details }.Where(line => line is not null)) : "";
        _tryAgain.Visibility = Shown(_setup.TryAgainVisible);
        foreach (var button in _setupButtons)
        {
            button.Enabled = !_setup.Busy;
        }

        RenderMessage();
    }
}
