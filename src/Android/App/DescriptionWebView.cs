using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Webkit;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.App;

internal sealed class DescriptionWebView : IDescriptionWebView
{
    private readonly SizedWebView _view;
    private readonly PageImages _images;
    private bool _disposed;
    private bool _failed;

    public DescriptionWebView(Context context, PageImages images)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(images);
        _images = images;
        _view = new SizedWebView(context);
        _view.SetBackgroundColor(Color.Transparent);
        var settings = _view.Settings;
        settings.JavaScriptEnabled = false;
        settings.AllowFileAccess = false;
        settings.AllowContentAccess = false;
        settings.BlockNetworkLoads = true;
        settings.DomStorageEnabled = false;
        _view.SetWebViewClient(new Client(this));
    }

    public View View => _view;
    public Uri CloneAddress { get; } = new("https://memoria-clone.invalid/");
    public event EventHandler<string>? LinkClicked;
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

    private WebResourceResponse Read(IWebResourceRequest request)
    {
        var answer = Uri.TryCreate(request.Url?.ToString(), UriKind.Absolute, out var url)
            && url.GetLeftPart(UriPartial.Authority) == CloneAddress.GetLeftPart(UriPartial.Authority)
            && url.Query.Length == 0
            ? _images.Find(request.Method ?? "", url.AbsolutePath)
            : new PageImage(404, null, null);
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

        public override void OnPageFinished(WebView? view, string? url)
        {
            if (!owner._disposed && !owner._failed)
            {
                owner._view.FitContent();
            }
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
                owner.Fail(error?.Description?.ToString() ?? "The description couldn't load.");
            }
        }
    }

    private sealed class SizedWebView(Context context) : WebView(context)
    {
        public void FitContent()
        {
            var height = Math.Max(1, (int)Math.Ceiling(ContentHeight * Resources!.DisplayMetrics!.Density));
            if (LayoutParameters is { } parameters && parameters.Height != height)
            {
                parameters.Height = height;
                LayoutParameters = parameters;
            }
        }

        protected override void OnDraw(Canvas canvas)
        {
            base.OnDraw(canvas);
            FitContent();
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
    }
}
