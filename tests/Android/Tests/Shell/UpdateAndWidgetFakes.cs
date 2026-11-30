using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>One file of a fake release. GitHub reports its size, and its SHA-256 as "sha256:&lt;hex&gt;" when it has one.</summary>
internal sealed record FakeAsset(string Name, byte[] Content, string? Digest = null, long? ReportedSize = null)
{
    /// <summary>The digest GitHub reports for <paramref name="content"/>.</summary>
    public static string DigestOf(byte[] content) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>An APK with content that differs for each <paramref name="seed"/>, which reports no digest.</summary>
    public static FakeAsset Apk(string name, string seed = "apk") =>
        new(name, Encoding.UTF8.GetBytes("APK bytes of " + seed), Digest: null);
}

/// <summary>A release as GitHub's list of releases gives it.</summary>
internal sealed record FakeRelease(string Tag, IReadOnlyList<FakeAsset> Assets, bool Draft = false, bool Prerelease = false)
{
    /// <summary>An Android release of this repository: the tag <c>android-v&lt;version&gt;</c> with one APK.</summary>
    public static FakeRelease Android(string version, bool draft = false, bool prerelease = false) =>
        new("android-v" + version, [FakeAsset.Apk($"memoria-todo-{version}.apk", version)], draft, prerelease);

    /// <summary>A desktop release, which the phone must ignore.</summary>
    public static FakeRelease Desktop(string version) =>
        new("v" + version, [new FakeAsset($"Memoria-{version}-Setup.exe", [1, 2, 3])]);
}

/// <summary>
/// A fake GitHub, as the <see cref="HttpMessageHandler"/> of the client Shell reads releases and downloads APKs with. It
/// serves <c>GET .../releases?per_page=100&amp;page=N</c> as GitHub's JSON, and each asset at its download URL. A request for
/// another page size answers 400, so a Shell that asks for the wrong one fails its check.
/// </summary>
internal sealed class FakeGitHub : HttpMessageHandler
{
    private const string DownloadBase = "https://github.test/download/";

    private readonly Lock _gate = new();
    private readonly List<int> _pages = [];
    private int _downloads;
    private TaskCompletionSource? _releaseGate;
    private TaskCompletionSource? _downloadGate;
    private readonly TaskCompletionSource _listRequested = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The releases GitHub lists, newest first.</summary>
    public List<FakeRelease> Releases { get; } = [];

    /// <summary>When set, the list of releases answers with this status and no releases.</summary>
    public HttpStatusCode? ReleaseListStatus { get; set; }

    /// <summary>When set, the list answers 200 with exactly this text, such as one that isn't JSON.</summary>
    public string? ReleaseListBody { get; set; }

    /// <summary>When set, the list's page with this number answers 500.</summary>
    public int? FailingPage { get; set; }

    /// <summary>When set, every request throws it, as when the phone has no network.</summary>
    public Exception? ThrowOnSend { get; set; }

    /// <summary>When set, every asset download answers with this status and no file.</summary>
    public HttpStatusCode? DownloadStatus { get; set; }

    /// <summary>The page number of each request for the list of releases, in order.</summary>
    public IReadOnlyList<int> ListedPages
    {
        get { lock (_gate) { return [.. _pages]; } }
    }

    /// <summary>How many asset downloads were requested.</summary>
    public int Downloads => Volatile.Read(ref _downloads);

    /// <summary>Completes when the first request for the list of releases arrives.</summary>
    public Task ReleaseListRequested => _listRequested.Task;

    /// <summary>A client that talks to this fake.</summary>
    public HttpClient CreateClient() => new(this, disposeHandler: false);

    /// <summary>From now on, requests for the list wait until the returned source is completed.</summary>
    public TaskCompletionSource HoldReleaseList() => _releaseGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>From now on, asset downloads wait until the returned source is completed.</summary>
    public TaskCompletionSource HoldDownloads() => _downloadGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (ThrowOnSend is { } failure) throw failure;
        var uri = request.RequestUri!;
        if (uri.AbsolutePath.EndsWith("/releases", StringComparison.Ordinal)) return await ListAsync(uri, cancellationToken);
        if (uri.AbsoluteUri.StartsWith(DownloadBase, StringComparison.Ordinal)) return await DownloadAsync(uri, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> ListAsync(Uri uri, CancellationToken cancellationToken)
    {
        var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2)).ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : "");
        var page = query.TryGetValue("page", out var pageText) && int.TryParse(pageText, out var number) ? number : 1;
        lock (_gate) { _pages.Add(page); }
        _listRequested.TrySetResult();
        if (_releaseGate is { } gate) await gate.Task.WaitAsync(cancellationToken);
        if (!query.TryGetValue("per_page", out var size) || size != "100") return new HttpResponseMessage(HttpStatusCode.BadRequest);
        if (ReleaseListStatus is { } status) return new HttpResponseMessage(status);
        if (FailingPage == page) return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        if (ReleaseListBody is { } body) return Json(body);
        var array = new JsonArray();
        foreach (var release in Releases.Skip((page - 1) * 100).Take(100)) array.Add(ToJson(release));
        return Json(array.ToJsonString());
    }

    private async Task<HttpResponseMessage> DownloadAsync(Uri uri, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _downloads);
        if (_downloadGate is { } gate) await gate.Task.WaitAsync(cancellationToken);
        if (DownloadStatus is { } status) return new HttpResponseMessage(status);
        var asset = Releases.SelectMany(release => release.Assets.Select(a => (release, a)))
            .FirstOrDefault(pair => UrlOf(pair.release, pair.a) == uri.AbsoluteUri).a;
        return asset is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(asset.Content) };
    }

    private static string UrlOf(FakeRelease release, FakeAsset asset) => DownloadBase + release.Tag + "/" + asset.Name;

    private static HttpResponseMessage Json(string text) =>
        new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, "application/json") };

    private static JsonObject ToJson(FakeRelease release)
    {
        var assets = new JsonArray();
        foreach (var asset in release.Assets)
        {
            var json = new JsonObject
            {
                ["name"] = asset.Name,
                ["size"] = asset.ReportedSize ?? asset.Content.Length,
                ["browser_download_url"] = UrlOf(release, asset),
            };
            if (asset.Digest is not null) json["digest"] = asset.Digest;
            assets.Add(json);
        }

        return new JsonObject
        {
            ["tag_name"] = release.Tag,
            ["draft"] = release.Draft,
            ["prerelease"] = release.Prerelease,
            ["assets"] = assets,
        };
    }
}

/// <summary>Android's installer handoff, which a test steers by hand and which keeps what it was handed.</summary>
internal sealed class FakeApkInstaller(IFileSystem files, string downloadFolder) : IApkInstaller
{
    private readonly Lock _gate = new();
    private readonly List<(string Path, byte[] Content)> _installs = [];

    public string DownloadFolder => downloadFolder;

    /// <summary>Whether the user has allowed the app to install apps.</summary>
    public bool MayInstallApps { get; set; } = true;

    /// <summary>How many times the app opened Android's setting for the permission.</summary>
    public int SettingOpened { get; private set; }

    /// <summary>Each file handed over, with its content at that moment, oldest first.</summary>
    public IReadOnlyList<(string Path, byte[] Content)> Installs
    {
        get { lock (_gate) { return [.. _installs]; } }
    }

    /// <summary>When set, the handoff throws it, as when no app opens the APK.</summary>
    public Exception? InstallFailure { get; set; }

    /// <summary>When set, opening the setting throws it, after counting the attempt, as when no screen can show Android's setting.</summary>
    public Exception? OpenSettingFailure { get; set; }

    public void OpenInstallSetting()
    {
        SettingOpened++;
        if (OpenSettingFailure is { } failure) throw failure;
    }

    public void Install(string apkPath)
    {
        if (InstallFailure is { } failure) throw failure;
        var content = files.ReadFile(apkPath);
        lock (_gate) { _installs.Add((apkPath, content)); }
    }
}

/// <summary>Keeps what Shell asked the widget to draw: the open tasks it shows, besides the Add button that is always there.</summary>
internal sealed class FakeWidgetDrawer : IWidgetDrawer
{
    private readonly Lock _gate = new();
    private readonly List<IReadOnlyList<TopTask>> _draws = [];

    public IReadOnlyList<IReadOnlyList<TopTask>> Draws
    {
        get { lock (_gate) { return [.. _draws]; } }
    }

    public IReadOnlyList<TopTask> Last
    {
        get { lock (_gate) { return _draws[^1]; } }
    }

    public void Draw(IReadOnlyList<TopTask> tasks)
    {
        lock (_gate) { _draws.Add([.. tasks]); }
    }
}

/// <summary>The Task list's top tasks, which a test changes by hand.</summary>
internal sealed class FakeTopTasks : ITopTasks
{
    public List<TopTask> Tasks { get; } = [];

    /// <summary>When set, <see cref="First"/> throws it, as when the store can't read the tasks.</summary>
    public Exception? Failure { get; set; }

    /// <summary>How many times <see cref="First"/> was called.</summary>
    public int Requests { get; private set; }

    /// <summary>The count of the last call of <see cref="First"/>.</summary>
    public int LastCount { get; private set; }

    public event EventHandler? Changed;

    public void Raise() => Changed?.Invoke(this, EventArgs.Empty);

    public IReadOnlyList<TopTask> First(int count)
    {
        Requests++;
        LastCount = count;
        if (Failure is { } failure) throw failure;
        return [.. Tasks.Take(count)];
    }

    /// <summary>The task with this number: its ID is "task-&lt;number&gt;" and its title "Task &lt;number&gt;".</summary>
    public static TopTask Sample(int number) => new("task-" + number, "Task " + number);
}
