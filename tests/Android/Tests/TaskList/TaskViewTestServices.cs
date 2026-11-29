using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList.Tests;

internal sealed class TaskViewTestServices : TasksOverFakeFiles
{
    public static ITaskViewScreen Create(IAddScreen add, Action settings, RecordingScreenOpener opener, Serilog.ILogger logger)
    {
        var services = new TaskViewTestServices();
        return TaskViewScreen.Create(services.Tasks, services.TagOrder, services.TagColors, services.NewView,
            services.Browser, add, services.Edit, services.Sync, settings, services.Time, opener, logger);
    }

    public static ITaskViewScreen CreateWithSync(ISyncService sync) =>
        TaskViewScreen.Create(new TaskViewTestServices().Tasks, new FakeTagOrder(), new FakeTagColors(), () => new FakeDescriptionView(),
            new RecordingBrowser(), new CountingAddScreen(), new RecordingEditScreen(), sync, () => { }, TimeProvider.System,
            new RecordingScreenOpener(), new InMemoryLogSink().CreateLogger());

    public TaskViewTestServices() : base("android-task-view-tests") => UseRepository();

    public FakeSyncService Sync { get; } = new();
    public FakeTagOrder TagOrder { get; } = new();
    public FakeTagColors TagColors { get; } = new();
    public RecordingEditScreen Edit { get; } = new();
    public RecordingBrowser Browser { get; } = new();
    public InMemoryLogSink Log { get; } = new();
    public List<FakeDescriptionView> Views { get; } = [];

    public TaskItem Add(string title, string description = "", params string[] tags) =>
        Tasks.Add(Tasks.StartDraft() with { Title = title, Description = description, Tags = tags });

    public FakeDescriptionView NewView()
    {
        var view = new FakeDescriptionView();
        Views.Add(view);
        return view;
    }

    public TaskViewModel Model() => new(Tasks, TagOrder, NewView, Browser, Edit, Time, Log.CreateLogger());

    public ITaskViewScreen Screen(CountingAddScreen? add = null, Action? settings = null, RecordingScreenOpener? opener = null) =>
        TaskViewScreen.Create(Tasks, TagOrder, TagColors, NewView, Browser, add ?? new CountingAddScreen(),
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
    public Exception? Failure { get; set; }
    public void Open(string address)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Opened.Add(address);
    }
}

internal sealed partial class FakeDescriptionView : IDescriptionWebView
{
    public Uri CloneAddress { get; } = new("https://clone.invalid/");
    public List<string> Pages { get; } = [];
    public bool Disposed { get; private set; }
    public event EventHandler<string>? LinkClicked;
    public event EventHandler<string>? Failed;
    public void Show(string page) => Pages.Add(page);
    public void Click(string address) => LinkClicked?.Invoke(this, address);
    public void Fail(string reason) => Failed?.Invoke(this, reason);
    public void Dispose() => Disposed = true;
}
