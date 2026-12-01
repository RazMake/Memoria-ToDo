using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;
using IContacts = Memoria.ToDo.Shared.Contacts.IContacts;

namespace Memoria.ToDo.Android.TaskList.Tests;

internal sealed class TaskViewTestServices : TasksOverFakeFiles
{
    public static ITaskViewScreen Create(IAddScreen add, Action settings, RecordingScreenOpener opener, Serilog.ILogger logger)
    {
        var services = new TaskViewTestServices();
        return TaskViewScreen.Create(services.Tasks, services.Contacts, services.TagOrder, services.TagColors, services.NewView,
            services.NewImageView, services.Browser, add, services.Edit, services.Sync, settings, services.Time, opener, logger);
    }

    public static ITaskViewScreen CreateWithSync(ISyncService sync) =>
        TaskViewScreen.Create(new TaskViewTestServices().Tasks, new TaskViewTestServices().Contacts, new FakeTagOrder(), new FakeTagColors(),
            () => new FakeDescriptionView(), () => new FakeDescriptionView(), new RecordingBrowser(), new CountingAddScreen(), new RecordingEditScreen(),
            sync, () => { }, TimeProvider.System, new RecordingScreenOpener(), new InMemoryLogSink().CreateLogger());

    /// <summary>Creates Task View with the given contacts, which may be null, and everything else as a default.</summary>
    public static ITaskViewScreen CreateWithContacts(IContacts? contacts) =>
        TaskViewScreen.Create(new TaskViewTestServices().Tasks, contacts!, new FakeTagOrder(), new FakeTagColors(),
            () => new FakeDescriptionView(), () => new FakeDescriptionView(), new RecordingBrowser(), new CountingAddScreen(),
            new RecordingEditScreen(), new FakeSyncService(), () => { }, TimeProvider.System, new RecordingScreenOpener(),
            new InMemoryLogSink().CreateLogger());

    /// <summary>Creates Task View with the given image viewer factory, which may be null, and everything else as a default.</summary>
    public static ITaskViewScreen CreateWithImageViews(Func<IDescriptionWebView>? imageViews) =>
        TaskViewScreen.Create(new TaskViewTestServices().Tasks, new TaskViewTestServices().Contacts, new FakeTagOrder(), new FakeTagColors(),
            () => new FakeDescriptionView(), imageViews!, new RecordingBrowser(), new CountingAddScreen(), new RecordingEditScreen(),
            new FakeSyncService(), () => { }, TimeProvider.System, new RecordingScreenOpener(), new InMemoryLogSink().CreateLogger());

    public TaskViewTestServices() : base("android-task-view-tests")
    {
        UseRepository();
        Contacts = TestContactStore.Create(Files).Contacts;
    }

    /// <summary>The real Contacts over the fake files. Empty until <see cref="UseContacts"/>.</summary>
    public IContacts Contacts { get; }

    /// <summary>Seeds a "team" group with the members, each <c>ContactFiles.Person(...)</c>, shown by their full names, and gives Contacts its folder.</summary>
    public void UseContacts(params string[] members) => Contacts.UseContacts(Files, Clone, ["{fullName}"], members);

    /// <summary>Rewrites the "team" group with the members and has Contacts read it again, as a sync does.</summary>
    public void ChangeContacts(params string[] members) => Contacts.ChangeContacts(Files, Clone, members);

    /// <summary>A mention of Ana as stored, with text that is no longer her current one.</summary>
    public const string OldAna = "[Old Name](contact:ana \"{fullName}\")";

    /// <summary>A mention of Bob as stored, with text that is no longer his current one.</summary>
    public const string OldBob = "[Old Bob](contact:bob \"{fullName}\")";

    public static string Ana(string fullName = "Ana Pop", string alias = "anap") => ContactFiles.Person("ana", fullName, ("alias", alias));

    public static string Bob(string fullName = "Bob Stan", string alias = "bobby") => ContactFiles.Person("bob", fullName, ("alias", alias));

    public FakeSyncService Sync { get; } = new();
    public FakeTagOrder TagOrder { get; } = new();
    public FakeTagColors TagColors { get; } = new();
    public RecordingEditScreen Edit { get; } = new();
    public RecordingBrowser Browser { get; } = new();
    public InMemoryLogSink Log { get; } = new();
    public List<FakeDescriptionView> Views { get; } = [];

    public TaskItem Add(string title, string description = "", params string[] tags) =>
        Tasks.Add(Tasks.StartDraft() with { Title = title, Description = description, Tags = tags });

    /// <summary>The image viewer's web views, in the order Task View made them.</summary>
    public List<FakeDescriptionView> ImageViews { get; } = [];

    /// <summary>When set, <see cref="NewImageView"/> throws it, as a web view that can't start does.</summary>
    public Exception? ImageViewFailure { get; set; }

    public FakeDescriptionView NewView()
    {
        var view = new FakeDescriptionView();
        Views.Add(view);
        return view;
    }

    public FakeDescriptionView NewImageView()
    {
        if (ImageViewFailure is not null)
        {
            throw ImageViewFailure;
        }

        var view = new FakeDescriptionView();
        ImageViews.Add(view);
        return view;
    }

    public TaskViewModel Model() => new(Tasks, Contacts, TagOrder, NewView, NewImageView, Browser, Edit, Time, Log.CreateLogger());

    public ITaskViewScreen Screen(CountingAddScreen? add = null, Action? settings = null, RecordingScreenOpener? opener = null) =>
        TaskViewScreen.Create(Tasks, Contacts, TagOrder, TagColors, NewView, NewImageView, Browser, add ?? new CountingAddScreen(),
            Edit, Sync, settings ?? (() => { }), Time, opener ?? new RecordingScreenOpener(), Log.CreateLogger());
}

internal sealed class RecordingEditScreen : IEditScreen
{
    public List<DiscardedEdit> Opened { get; } = [];
    public event EventHandler<DiscardedEdit>? Discarded;
    public void Show(TaskItem task) => Opened.Add(new(task, new(task.Id, task.Title, task.Description, task.Tags)));
    public void Show(DiscardedEdit discarded) => Opened.Add(discarded);
    public void Leave(DiscardedEdit discarded) => Discarded?.Invoke(this, discarded);
}

internal sealed class RecordingBrowser : IDefaultBrowser
{
    public List<string> Opened { get; } = [];
    public List<string> OpenedWithChooser { get; } = [];
    public Exception? Failure { get; set; }
    public Exception? ChooserFailure { get; set; }
    public void Open(string address) => Record(Opened, address, Failure);
    public void OpenWithChooser(string address) => Record(OpenedWithChooser, address, ChooserFailure);

    private static void Record(List<string> opened, string address, Exception? failure)
    {
        if (failure is not null)
        {
            throw failure;
        }

        opened.Add(address);
    }
}

internal sealed partial class FakeDescriptionView : IDescriptionWebView
{
    public static readonly Uri Clone = new("https://clone.invalid/");

    /// <summary>The address of an image in the clone.</summary>
    public const string CloneImage = "https://clone.invalid/images/chart.png";

    // As the real web view does, a released one refuses further use, so code that keeps using it fails a test.
    public Uri CloneAddress => Disposed ? throw new ObjectDisposedException(nameof(FakeDescriptionView)) : Clone;
    public List<string> Pages { get; } = [];
    public bool Disposed { get; private set; }
    public event EventHandler<string>? LinkClicked;
    public event EventHandler<string>? LinkLongPressed;
    public event EventHandler<string>? ImageTapped;
    public event EventHandler<string>? Failed;
    public void Show(string page) => Pages.Add(Disposed ? throw new ObjectDisposedException(nameof(FakeDescriptionView)) : page);
    public void Click(string address) => LinkClicked?.Invoke(this, address);
    public void LongPress(string address) => LinkLongPressed?.Invoke(this, address);
    public void TapImage(string address) => ImageTapped?.Invoke(this, address);
    public void Fail(string reason) => Failed?.Invoke(this, reason);

    public void Dispose()
    {
        Disposed = true;
        ReleaseView();
    }

    // Where the Android build releases its native view, as the real web view does.
    partial void ReleaseView();
}
