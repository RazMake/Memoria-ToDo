using Android.Content;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Webkit;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.App;

internal sealed class DescriptionWebView : IDescriptionWebView
{
    private const string LoadFailure = "The description couldn't load";

    private readonly WebView _view;
    private readonly DescriptionRequests _requests;
    private readonly GestureDetector? _taps;
    private bool _disposed;
    private bool _failed;

    /// <summary>A web view for a description: as tall as its page, reporting links and taps on images.</summary>
    public static DescriptionWebView ForDescription(Context context, PageImages images) => new(context, images, viewer: false);

    /// <summary>A web view for one image: fills its space on black, and zooms by pinching.</summary>
    public static DescriptionWebView ForImage(Context context, PageImages images) => new(context, images, viewer: true);

    private DescriptionWebView(Context context, PageImages images, bool viewer)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(images);
        _requests = new DescriptionRequests(images, CloneAddress);
        _view = new WebView(context);
        var settings = _view.Settings;
        settings.JavaScriptEnabled = false;
        settings.AllowFileAccess = false;
        settings.AllowContentAccess = false;
        settings.BlockNetworkLoads = true;
        settings.DomStorageEnabled = false;
        _view.SetWebViewClient(new Client(this));

        if (viewer)
        {
            _view.SetBackgroundColor(Color.Black);
            _view.LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent);
            settings.SetSupportZoom(true);
            settings.BuiltInZoomControls = true;
            settings.DisplayZoomControls = false;
            // Without a wide viewport Android ignores the page's viewport tag, which sets the zoom limits.
            settings.UseWideViewPort = true;
            return;
        }

        _view.SetBackgroundColor(Color.Transparent);
        _view.LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        _view.LongClick += OnLongClick;
        _taps = new GestureDetector(context, new TapListener(this));
        // Only watches the touches: the web view still handles them, so links, scrolling and selection work.
        _view.Touch += (_, e) =>
        {
            _taps.OnTouchEvent(e.Event!);
            e.Handled = false;
        };
    }

    // A confirmed single tap isn't a double tap or the start of a long press.
    private sealed class TapListener(DescriptionWebView owner) : GestureDetector.SimpleOnGestureListener
    {
        public override bool OnSingleTapConfirmed(MotionEvent e)
        {
            // Android confirms a tap only after the double-tap time, by which time Task View may have released this web view.
            if (owner._disposed || owner._failed)
            {
                return false;
            }

            // An image inside a link is a SrcImageAnchorType, which stays a link.
            if (owner._view.GetHitTestResult() is { Type: HitTestResult.ImageType, Extra: { } address })
            {
                owner.ImageTapped?.Invoke(owner, address);
            }

            return false;
        }
    }

    // A long press on a link reports its address and stops Android from selecting the link's text; elsewhere Android selects as usual.
    private void OnLongClick(object? sender, View.LongClickEventArgs e)
    {
        var hit = _view.GetHitTestResult();
        if (hit is { Type: HitTestResult.SrcAnchorType or HitTestResult.SrcImageAnchorType, Extra: { } address })
        {
            LinkLongPressed?.Invoke(this, address);
            e.Handled = true;
        }
    }

    public View View => _view;
    public Uri CloneAddress { get; } = new("https://memoria-clone.invalid/");
    public event EventHandler<string>? LinkClicked;
    public event EventHandler<string>? LinkLongPressed;
    public event EventHandler<string>? ImageTapped;
    public event EventHandler<string>? Failed;

    public void Show(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_failed)
        {
            throw new InvalidOperationException("The description renderer has failed.");
        }

        _view.LoadDataWithBaseURL(CloneAddress.AbsoluteUri, page, "text/html", "UTF-8", null);
    }

    private void Fail(string reason)
    {
        if (_failed || _disposed)
        {
            return;
        }

        _failed = true;
        Failed?.Invoke(this, reason);
    }

    private WebResourceResponse? Read(IWebResourceRequest request)
    {
        if (_requests.Answer(request.Method ?? "", request.Url?.ToString() ?? "", request.IsForMainFrame) is not { } answer)
        {
            return null;
        }

        return new WebResourceResponse(answer.ContentType ?? "text/plain", "UTF-8", answer.Status,
            answer.Status == 200 ? "OK" : answer.Status == 404 ? "Not Found" : "Internal Server Error",
            new Dictionary<string, string>(), new MemoryStream(answer.Content ?? []));
    }

    private sealed class Client(DescriptionWebView owner) : WebViewClient
    {
        public override WebResourceResponse? ShouldInterceptRequest(WebView? view, IWebResourceRequest? request) =>
            request is null ? null : owner.Read(request);

        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
        {
            if (request?.Url?.ToString() is { } address)
            {
                owner.LinkClicked?.Invoke(owner, address);
            }

            return true;
        }

        public override bool OnRenderProcessGone(WebView? view, RenderProcessGoneDetail? detail)
        {
            owner.Fail("Android ended the description renderer.");
            return true;
        }

        public override void OnReceivedError(WebView? view, IWebResourceRequest? request, WebResourceError? error)
        {
            if (request?.IsForMainFrame == true)
            {
                owner.Fail(error?.Description?.ToString() ?? $"{LoadFailure}.");
            }
        }

        public override void OnReceivedHttpError(WebView? view, IWebResourceRequest? request, WebResourceResponse? errorResponse)
        {
            if (request?.IsForMainFrame == true)
            {
                owner.Fail($"{LoadFailure} (HTTP {errorResponse?.StatusCode}).");
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        (_view.Parent as ViewGroup)?.RemoveView(_view);
        _view.StopLoading();
        _view.Destroy();
        _view.Dispose();
        if (_taps is not null)
        {
            // Drops a tap Android hasn't confirmed yet, so it never reaches the released view.
            var now = SystemClock.UptimeMillis();
            var cancel = MotionEvent.Obtain(now, now, MotionEventActions.Cancel, 0, 0, 0)!;
            _taps.OnTouchEvent(cancel);
            cancel.Recycle();
            cancel.Dispose();
            _taps.Dispose();
        }
    }
}
