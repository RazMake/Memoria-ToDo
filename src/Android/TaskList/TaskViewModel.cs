using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Serilog;
using Serilog.Events;

namespace Memoria.ToDo.Android.TaskList;

internal sealed class TaskViewModel : IDisposable
{
    private readonly ITasks _tasks;
    private readonly IContacts _contacts;
    private readonly ITagOrder _tagOrder;
    private readonly Func<IDescriptionWebView> _webViews;
    private readonly IDefaultBrowser _browser;
    private readonly IEditScreen _edit;
    private readonly ILogger _logger;
    private readonly PendingUndo _pending;
    private volatile Action<Action> _post = action => action();
    private volatile TaskViewBanner? _banner;
    private string? _revealOnStart;
    private string? _pendingDelete;
    private string? _expandedId;
    private string? _shownDescription;
    private IDescriptionWebView? _webView;
    private bool _active;
    private bool _disposed;
    private bool _dark;
    private bool _descriptionFailed;
    private bool _showResolved;

    public TaskViewModel(ITasks tasks, IContacts contacts, ITagOrder tagOrder, Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser, IEditScreen edit, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagOrder);
        ArgumentNullException.ThrowIfNull(webViews);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _tasks = tasks;
        _contacts = contacts;
        _tagOrder = tagOrder;
        _webViews = webViews;
        _browser = browser;
        _edit = edit;
        _logger = logger;
        _pending = new PendingUndo(time, action => _post(action), Refresh);
        _edit.Discarded += EditDiscarded;
    }

    public IReadOnlyList<TaskItem> OpenTasks { get; private set; } = [];
    public IReadOnlyList<TaskItem> ResolvedTasks { get; private set; } = [];
    public IReadOnlyList<string> Tags { get; private set; } = [];
    public int ResolvedCount { get; private set; }
    public TaskItem? ExpandedTask { get; private set; }
    public string SearchText { get; private set; } = "";
    public string? TagFilter { get; private set; }
    public string Message { get; private set; } = "";
    public string? PlainDescription => _descriptionFailed ? ExpandedTask?.Description : null;
    public IDescriptionWebView? DescriptionView => _webView;
    public bool ResolveSwipesLeft { get; set; }
    public TaskViewBanner? Banner => _banner;
    public bool UndoPending => _pending.IsPending;
    public string UndoLabel => _pending.Label;
    public event EventHandler? Changed;
    public event EventHandler<string>? ScrollRequested;

    public void Start(Action<Action> post, bool dark)
    {
        ArgumentNullException.ThrowIfNull(post);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _post = post;
        _dark = dark;
        if (!_active)
        {
            _active = true;
            _tasks.Changed += DataChanged;
            _tagOrder.Changed += DataChanged;
            _contacts.Changed += DataChanged;
            _descriptionFailed = false;
        }

        _logger.Debug("Task View started with search {Search} and tag {Tag}", SearchText, TagFilter);
        if (_revealOnStart is { } id)
        {
            _revealOnStart = null;
            RevealNow(id);
        }

        Refresh();
    }

    public void Stop()
    {
        if (_active)
        {
            _active = false;
            _tasks.Changed -= DataChanged;
            _tagOrder.Changed -= DataChanged;
            _contacts.Changed -= DataChanged;
        }

        _pending.Commit();
        ReleaseDescription();
        _shownDescription = null;
        _logger.Debug("Task View stopped and finished its pending Undo");
    }

    public void SetSearch(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SearchText = text;
        _logger.Debug("Task View searched for {Search}", text);
        if (_logger.IsEnabled(LogEventLevel.Debug))
        {
            var search = ContactSearch.Of(_contacts, text);
            var contactWords = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length
                - (search.Words.Length == 0 ? 0 : search.Words.Split(' ').Length);
            _logger.Debug("Task View's search names {Count} contacts", contactWords);
        }

        Refresh();
    }

    /// <summary>The title's Markdown with each mention's current text, for the views to draw.</summary>
    public string TitleOf(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return LiveMentions.Of(_contacts, task.Title, title: true);
    }

    /// <summary>Keeps the banner, which outlives Start and Stop, and tells the views. Callable from any thread.</summary>
    public void ShowBanner(TaskViewBanner? banner)
    {
        _banner = banner;
        _logger.Information("Task View was given {Banner}", banner is null ? "no banner" : "a banner");
        _post(() => Changed?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>Handles a tap on the banner's action. The banner stays.</summary>
    public void BannerActionTapped()
    {
        if (_banner?.Act is { } act)
        {
            _logger.Information("Task View runs its banner's action");
            act();
        }
    }

    /// <summary>
    /// Expands the task and scrolls to it, as a link to it does. While stopped, it waits for the next <see cref="Start"/>.
    /// </summary>
    public void Reveal(string taskId)
    {
        ArgumentException.ThrowIfNullOrEmpty(taskId);
        _logger.Information("Task View was asked to show task {TaskId}", taskId);
        if (_active)
        {
            _post(() => RevealNow(taskId));
        }
        else
        {
            _revealOnStart = taskId;
        }
    }

    public void ToggleTag(string tag)
    {
        ArgumentException.ThrowIfNullOrEmpty(tag);
        TagFilter = TagFilter == tag ? null : tag;
        _logger.Debug("Task View chose tag filter {Tag}", TagFilter);
        Refresh();
    }

    public IReadOnlyList<TagChip> FilterChips(ITagColors colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        return [.. Tags.Select(tag => new TagChip(tag, tag == TagFilter, true, TagColors.ForTag(tag, colors.ColorOf(tag))))];
    }

    public void ToggleResolved()
    {
        _showResolved = !_showResolved;
        _logger.Debug("Task View shows resolved tasks: {ShowResolved}", _showResolved);
        Refresh();
    }

    public void Expand(string taskId)
    {
        if (!OpenTasks.Concat(ResolvedTasks).Any(task => task.Id == taskId))
        {
            MissingTask(taskId);
            return;
        }

        _expandedId = _expandedId == taskId ? null : taskId;
        _shownDescription = null;
        _logger.Debug("Task View expanded task {TaskId}", _expandedId);
        Refresh();
    }

    public void OpenLink(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (_tasks.TaskIdIn(address) is { } id)
        {
            if (RevealNow(id))
            {
                _logger.Information("Task View followed a link to task {TaskId}", id);
            }

            return;
        }

        if (!BrowserCheck.MayOpen(address))
        {
            _logger.Debug("Task View ignored a link that isn't a web or task address: {Address}", address);
            return;
        }

        try
        {
            _browser.Open(address);
            _logger.Information("Task View opened a web link");
        }
        catch (Exception failure) when (failure is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            _logger.Error(failure, "Task View couldn't open a web link");
            Message = failure.Message;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Swipe(string taskId, bool left)
    {
        if (left != ResolveSwipesLeft)
        {
            Delete(taskId);
            return;
        }

        var task = _tasks.All.FirstOrDefault(task => task.Id == taskId);
        if (task is null)
        {
            MissingTask(taskId);
            return;
        }

        var applied = Run(() =>
        {
            if (task.Resolved is null)
            {
                _tasks.Resolve(taskId);
            }
            else
            {
                _tasks.Reopen(taskId);
            }
        });
        if (applied)
        {
            _logger.Information("Task View applied the resolve swipe to task {TaskId}", taskId);
        }
    }

    public void Delete(string taskId)
    {
        if (!_tasks.All.Any(task => task.Id == taskId))
        {
            MissingTask(taskId);
            return;
        }

        _pending.Commit();
        _pendingDelete = taskId;
        _pending.Start("Task deleted", taskId,
            () =>
            {
                _pendingDelete = null;
                Run(() => _tasks.Delete(taskId));
            },
            () =>
            {
                _pendingDelete = null;
                _logger.Information("Task View undid deletion of task {TaskId}", taskId);
                Refresh();
            });
        _logger.Information("Task View deferred deletion of task {TaskId} for Undo", taskId);
    }

    public void Undo() => _pending.Undo();

    public void Move(string taskId, string targetId, bool before)
    {
        var source = _tasks.All.FirstOrDefault(task => task.Id == taskId);
        var target = _tasks.All.FirstOrDefault(task => task.Id == targetId);
        if (source is null || target is null)
        {
            MissingTask(source is null ? taskId : targetId);
            return;
        }

        if ((source.Resolved is null) != (target.Resolved is null))
        {
            _logger.Warning("Task View refused a drag between open and resolved tasks");
            throw new ArgumentException("Tasks cannot move between the open and resolved lists.");
        }

        if (taskId == targetId)
        {
            return;
        }

        var visible = (source.Resolved is null ? OpenTasks : ResolvedTasks).Where(task => task.Id != taskId).ToList();
        var index = visible.FindIndex(task => task.Id == targetId);
        if (index < 0)
        {
            _logger.Warning("Task View refused a drag to a hidden task {TaskId}", targetId);
            throw new ArgumentException("The target task is not visible.", nameof(targetId));
        }

        var insertion = index + (before ? 0 : 1);
        if (Run(() => _tasks.Move(taskId, insertion == 0 ? null : visible[insertion - 1].Id,
            insertion == visible.Count ? null : visible[insertion].Id)))
        {
            _logger.Information("Task View moved task {TaskId}", taskId);
        }
    }

    public void EditExpanded()
    {
        if (ExpandedTask is not { } task)
        {
            throw new InvalidOperationException("No task is expanded.");
        }

        _pending.CommitIfFor(task.Id);
        if (Run(() => _tasks.DiscardEditImages(task.Id)))
        {
            _edit.Show(task);
        }
    }

    private void EditDiscarded(object? sender, DiscardedEdit edit) => _post(() =>
    {
        _pending.Start("Edit discarded", edit.Started.Id,
            () => Run(() => _tasks.DiscardEditImages(edit.Started.Id)),
            () => _edit.Show(edit));
        _logger.Information("Task View offered Undo for discarded edit {TaskId}", edit.Started.Id);
    });

    private void DataChanged(object? sender, EventArgs args) => _post(() =>
    {
        if (_active)
        {
            Refresh();
        }
    });

    // Expands the task and scrolls to it, clearing the filters that hide it and showing the resolved tasks when it's resolved.
    // Returns false, with the missing-task message, when the task doesn't exist.
    private bool RevealNow(string id)
    {
        var target = _tasks.All.FirstOrDefault(task => task.Id == id);
        if (target is null)
        {
            MissingTask(id);
            return false;
        }

        if (_pendingDelete == id)
        {
            _pending.Undo();
        }

        if (!MatchingTasks().Any(task => task.Id == id))
        {
            SearchText = "";
            TagFilter = null;
            _logger.Debug("Task View cleared filters to reveal task {TaskId}", id);
        }

        _showResolved |= target.Resolved is not null;
        _logger.Debug("Task View reveals task {TaskId}; resolved section visible: {ShowResolved}", id, _showResolved);
        _expandedId = id;
        _shownDescription = null;
        Refresh();
        ScrollRequested?.Invoke(this, id);
        return true;
    }

    private bool Run(Action operation)
    {
        Message = "";
        var saved = StoreFailures.Run(operation, TaskFailureText.ListMessageOf, message => Message = message, _logger);
        Refresh();
        return saved;
    }

    private void MissingTask(string id)
    {
        Message = TaskFailureText.TaskMissingMessage;
        _logger.Warning("Task View could not find task {TaskId}", id);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private IReadOnlyList<TaskItem> MatchingTasks()
    {
        var search = ContactSearch.Of(_contacts, SearchText);
        var found = TagFilter is null ? _tasks.Search(search.Words) : _tasks.Search(search.Words, [TagFilter]);
        return search.NamesContacts ? [.. found.Where(task => search.MentionsAll(task.Title, task.Description))] : found;
    }

    private void Refresh()
    {
        var matches = MatchingTasks();
        OpenTasks = [.. matches.Where(task => task.Resolved is null && task.Id != _pendingDelete)];
        var resolved = matches.Where(task => task.Resolved is not null && task.Id != _pendingDelete).ToArray();
        ResolvedCount = resolved.Length;
        ResolvedTasks = _showResolved ? resolved : [];
        Tags = _tagOrder.Sort([.. _tasks.All.Where(task => task.Resolved is null && task.Id != _pendingDelete)
            .SelectMany(task => task.Tags).Distinct(StringComparer.Ordinal)]);
        ExpandedTask = OpenTasks.Concat(ResolvedTasks).FirstOrDefault(task => task.Id == _expandedId);
        if (ExpandedTask is null)
        {
            _expandedId = null;
        }
        else if (_active && !_descriptionFailed)
        {
            var live = LiveMentions.Of(_contacts, ExpandedTask.Description, title: false);
            if (_webView is null || _shownDescription != live)
            {
                ShowDescription(live);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ShowDescription(string description)
    {
        try
        {
            if (_webView is null)
            {
                _webView = _webViews() ?? throw new InvalidOperationException("The description view factory returned null.");
                _webView.LinkClicked += DescriptionLink;
                _webView.Failed += DescriptionFailed;
            }

            _webView.Show(DescriptionPage.Of(description, _dark, _webView.CloneAddress));
            _shownDescription = description;
        }
        catch (Exception failure) when (failure is IOException or InvalidOperationException)
        {
            FailDescription(failure.Message, failure);
        }
    }

    private void DescriptionLink(object? sender, string address) => OpenLink(address);

    private void DescriptionFailed(object? sender, string reason) => FailDescription(reason, null);

    private void FailDescription(string reason, Exception? failure)
    {
        _descriptionFailed = true;
        Message = $"Descriptions can't show formatted: {reason}";
        _logger.Error(failure, "Task View's description view failed: {Reason}", reason);
        ReleaseDescription();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ReleaseDescription()
    {
        if (_webView is { } view)
        {
            _webView = null;
            view.LinkClicked -= DescriptionLink;
            view.Failed -= DescriptionFailed;
            view.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _edit.Discarded -= EditDiscarded;
        _pending.Dispose();
        _disposed = true;
    }
}
