using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Input;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;


/// <summary>
/// The ports an editor test builds its windows on: the shared fakes, and a real Tasks module over the fake files.
/// Shared test setup, not a fake of a port.
/// </summary>
internal sealed class EditorServices
{
    private const string RootName = "editor-tests";

    private static readonly string Root = Path.Combine(Path.GetTempPath(), RootName);

    private readonly TasksOverFakeFiles _world = new(RootName);

    public FakeFileSystem Files => _world.Files;

    public FakeImageEncoder Encoder => _world.Encoder;

    public FakeTimeProvider Time => _world.Time;

    public FakeTheme Theme { get; } = new();

    public FakeTagColors TagColors { get; } = new();

    public FakeClipboard Clipboard { get; } = new();

    public FakeUpdateStatus Updates { get; } = new();

    public FakeImageFileChooser ImageFiles { get; } = new();

    public string Clone => _world.Clone;

    public string Device => _world.Device;

    public ITasks Tasks => _world.Tasks;

    /// <summary>The real Contacts over the fake files, which the editors list and show mentions from. Empty and with no repository until <see cref="UseContacts"/>.</summary>
    public IContacts Contacts { get; }

    /// <summary>While true, every change Tasks saves ends with failed notices, so Tasks throws after the change is saved. See <see cref="TasksOverFakeFiles.NoticesFail"/>.</summary>
    public bool NoticesFail
    {
        get => _world.NoticesFail;
        set => _world.NoticesFail = value;
    }

    public EditorServices()
    {
        Contacts = TestContactStore.Create(Files).Contacts;
    }

    /// <summary>
    /// Seeds a "team" group with the members, and the mention templates when given (else Contacts' default list), then gives Contacts
    /// its repository folder. A member is <c>ContactFiles.Person(...)</c>.
    /// </summary>
    public void UseContacts(string[]? templates, params string[] members) => Contacts.UseContacts(Files, Clone, templates, members);

    /// <summary>Rewrites the "team" group with the members and has Contacts read it again, as a sync does, which raises its Changed event on the calling thread.</summary>
    public void ChangeContacts(params string[] members) => Contacts.ChangeContacts(Files, Clone, members);

    /// <summary>Gives Tasks its repository folder, as Configure's choice does.</summary>
    public void UseRepository() => _world.UseRepository();

    /// <summary>The folder Tasks writes task files to; failing writes under it makes every save fail.</summary>
    public string TaskFolder => _world.TaskFolder;

    /// <summary>The file that holds this device's kept draft.</summary>
    public string DraftFile => _world.DraftFile;

    /// <summary>Leaves a draft file Tasks can't read.</summary>
    public void KeepUnreadableDraft() => _world.KeepUnreadableDraft();

    /// <summary>Saves a task with the tags, so they count as in use. Needs <see cref="UseRepository"/> first.</summary>
    public void AddTask(params string[] tags) =>
        Tasks.Add(Tasks.StartDraft() with { Title = $"Task {Tasks.All.Count + 1}", Tags = tags });

    /// <summary>Saves an open task with the title, at the top of the list. Needs <see cref="UseRepository"/> first.</summary>
    public TaskItem AddTaskTitled(string title) => Tasks.Add(Tasks.StartDraft() with { Title = title });

    /// <summary>Puts a resolved task with the title in the clone, as another device's sync would, and has Tasks read the clone again.</summary>
    public void AddResolvedTask(string title, string rank = "a0")
    {
        var id = $"01900000-0000-7000-8000-{Tasks.All.Count + 1:D12}";
        var quoted = JsonSerializer.Serialize(title);
        Files.WriteFile(Path.Combine(TaskFolder, id + ".json"), Encoding.UTF8.GetBytes(
            $$"""
            {
              "id": "{{id}}", "title": {{quoted}}, "description": "", "rank": "{{rank}}", "tags": [],
              "created": "2026-01-01T00:00:00.000Z", "updated": "2026-01-01T00:00:00.000Z",
              "resolved": "2026-01-02T00:00:00.000Z", "version": 1
            }
            """));
        UseRepository();
    }

    /// <summary>Saves <paramref name="count"/> tasks that each have the tag.</summary>
    public void UseTag(string tag, int count = 1) => _world.UseTag(tag, count);

    /// <summary>Like <see cref="UseTag"/>, but from a worker thread, so Tasks raises Changed there as a background sync does.</summary>
    public Task UseTagOnWorkerThread(string tag, int count = 1) => Task.Run(() => UseTag(tag, count));

    /// <summary>The Close window keys the Add window is attached to; a test sets them as Configure does.</summary>
    public CloseWindowKeys CloseWindowKeys { get; } = new();

    /// <summary>The Save keys every editor made here saves on. Ctrl+Enter, as Configure sets them at first; a test sets others as Configure does.</summary>
    public SaveKeys SaveKeys { get; } = CtrlEnter();

    public FakeDragPointer Pointer { get; } = new();
    public FakeHoverCardMode Mode { get; } = new();

    /// <summary>The message box the window made by <see cref="CreateAddWindow"/> shows its "saved, but" message in; it records the texts shown.</summary>
    public FakeMessageBox MessageBox { get; } = new();

    /// <summary>The entries the window made by <see cref="CreateAddWindow"/> logged, through the logger it was given.</summary>
    public InMemoryLogSink Log { get; } = new();

    public IAddWindow CreateAddWindow() => Memoria.ToDo.Desktop.TaskEditor.AddWindow.Create(Tasks, TagColors, Contacts, Palette.Colors, Theme, Time, Clipboard, ImageFiles, Files, CloseWindowKeys, Updates, SaveKeys, MessageBox, Pointer, Mode, Log.CreateLogger());

    public TaskEditorControl CreateEditor() => new(Tasks, TagColors, Contacts, Palette.Colors, Theme, Time, Clipboard, ImageFiles, Files, SaveKeys, Pointer, Mode, Serilog.Core.Logger.None);

    public TitleEditor CreateTitleEditor() => new(Tasks, Contacts, Palette.Colors, Theme, Time, Clipboard, SaveKeys, Pointer, Mode, Serilog.Core.Logger.None);

        public DescriptionEditor CreateDescriptionEditor() => new(Tasks, Contacts, Palette.Colors, Theme, Time, Clipboard, ImageFiles, Files, SaveKeys, Pointer, Mode, Serilog.Core.Logger.None);

    /// <summary>The tag control over this Tasks, these tag colors, and this theme.</summary>
    public TagEditor CreateTagEditor() => new(Tasks, TagColors, Theme, Pointer, Serilog.Core.Logger.None);

    public TagBadges CreateTagBadges() => new(TagColors, Theme);

    private static SaveKeys CtrlEnter()
    {
        var keys = new SaveKeys();
        keys.Set(ModifierKeys.Control, Key.Enter);
        return keys;
    }

    /// <summary>Puts an image file where the user "chooses" or "drops" it, and returns its path. The fake image tools read its bytes.</summary>
    public string PutImageFile(string name, byte[] image)
    {
        var path = Path.Combine(Root, "pictures", name);
        Files.WriteFile(path, image);
        return path;
    }

    /// <summary>Where this device keeps the draft's image that a description links to, as <c>images/&lt;task-id&gt;/&lt;file&gt;</c>.</summary>
    public string DraftImagePath(string link) => _world.DraftImagePath(link);
}
