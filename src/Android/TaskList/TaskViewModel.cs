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
    private readonly Func<IDescriptionWebView> _imageViews;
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
    private IDescriptionWebView? _imageView;

    // The image the viewer should show. It outlives the viewer's web view, which Stop releases, so Start can open the viewer again.
    private string? _imageAddress;
    private bool _active;
    private bool _disposed;
    private bool _dark;
    private bool _descriptionFailed;
    private bool _showResolved;
    private bool _listTouched;

    // The groups the user collapsed. They live as long as the model, which outlives Edit and Android's recreating the screen, and nothing stores them.
    private readonly HashSet<string?> _collapsed = [];

    public TaskViewModel(ITasks tasks, IContacts contacts, ITagOrder tagOrder, Func<IDescriptionWebView> webViews,
        Func<IDescriptionWebView> imageViews, IDefaultBrowser browser, IEditScreen edit, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagOrder);
        ArgumentNullException.ThrowIfNull(webViews);
        ArgumentNullException.ThrowIfNull(imageViews);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _tasks = tasks;
        _contacts = contacts;
        _tagOrder = tagOrder;
        _webViews = webViews;
        _imageViews = imageViews;
        _browser = browser;
        _edit = edit;
        _logger = logger;
        _pending = new PendingUndo(time, action => _post(action), Refresh);
        _edit.Discarded += EditDiscarded;
    }

    /// <summary>The open tasks that match the search, in rank order and ungrouped.</summary>
    public IReadOnlyList<TaskItem> OpenTasks { get; private set; } = [];

    /// <summary>The open tasks in groups, as Tasks' rule makes them. A collapsed group still lists its tasks, so its heading can count them.</summary>
    public IReadOnlyList<TaskGroup> Groups { get; private set; } = [];
    public IReadOnlyList<TaskItem> ResolvedTasks { get; private set; } = [];
    public int ResolvedCount { get; private set; }
    public TaskItem? ExpandedTask { get; private set; }
    public string SearchText { get; private set; } = "";

    /// <summary>Whether the search box is shown. Opening it, or typing in it, sets this; only <see cref="CloseSearch"/> clears it, so an empty open box survives a recreation.</summary>
    public bool SearchOpen { get; private set; }
    public string Message { get; private set; } = "";
    public string? PlainDescription => _descriptionFailed ? ExpandedTask?.Description : null;
    public IDescriptionWebView? DescriptionView => _webView;

    /// <summary>The open image viewer's web view. Null when no viewer is open, and while Task View is stopped.</summary>
    public IDescriptionWebView? ImageView => _imageView;
    public bool ResolveSwipesLeft { get; set; }
    public TaskViewBanner? Banner => _banner;
    public bool UndoPending => _pending.IsPending;
    public string UndoLabel => _pending.Label;
    public event EventHandler? Changed;

    /// <summary>Raised when newly shown content should come into view. Never for a collapse.</summary>
    public event EventHandler<ScrollRequest>? ScrollRequested;

    /// <summary>Raised with the card to show when a long press names a contact's mention.</summary>
    public event EventHandler<ContactDetails>? CardRequested;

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

        _logger.Debug("Task View started with search {Search} and {Collapsed} collapsed groups", SearchText, _collapsed.Count);
        if (_revealOnStart is { } id)
        {
            _revealOnStart = null;
            RevealNow(id);
        }

        if (_imageAddress is not null && _imageView is null)
        {
            ShowImage();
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
        ReleaseImage();
        _shownDescription = null;
        _logger.Debug("Task View stopped and finished its pending Undo");
    }

    public void OpenSearch()
    {
        SearchOpen = true;
        _logger.Information("Task View opened the search box");
        Refresh();
    }

    /// <summary>Hides the search box and clears its filter, leaving the groups as they are.</summary>
    public void CloseSearch()
    {
        SearchOpen = false;
        _logger.Information("Task View closed the search box");
        SetSearch("");
    }

    public void SetSearch(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SearchText = text;
        if (text.Length > 0 && !SearchOpen)
        {
            SearchOpen = true;
            _logger.Debug("Task View opened the search box because text was typed");
        }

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

    /// <summary>Whether the group of the tag, or of the untagged tasks when null, is collapsed.</summary>
    public bool IsCollapsed(string? tag) => _collapsed.Contains(tag);

    /// <summary>Collapses the group, or expands it again and asks to scroll to it. The expanded task stays expanded while its group is collapsed.</summary>
    public void ToggleGroup(string? tag)
    {
        var expanding = _collapsed.Remove(tag);
        if (!expanding)
        {
            _collapsed.Add(tag);
        }

        _logger.Debug("Task View {Change} the group {Tag}", expanding ? "expanded" : "collapsed", tag ?? TagGroups.NoTagText);
        Refresh();
        if (expanding)
        {
            ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.Group, tag));
        }
    }

    public void ToggleResolved()
    {
        _showResolved = !_showResolved;
        _logger.Debug("Task View shows resolved tasks: {ShowResolved}", _showResolved);
        Refresh();
        if (_showResolved)
        {
            ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.ResolvedList, null));
        }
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
        if (_expandedId is not null)
        {
            _listTouched = false;
            ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.Task, taskId));
        }
    }

    /// <summary>Records that the user touched the list, so a late description height no longer scrolls it.</summary>
    public void ListTouched() => _listTouched = true;

    /// <summary>
    /// Asks again to scroll to the expanded task, as its description's height arrives after the page draws, unless the user touched the
    /// list since the task expanded. Does nothing with no task expanded, or while the task's group is collapsed.
    /// </summary>
    public void DescriptionHeightChanged()
    {
        if (ExpandedTask is not { } task || _listTouched || (task.Resolved is null && IsCollapsed(task.GroupTag)))
        {
            _logger.Debug("Task View ignored a description height change");
            return;
        }

        _logger.Debug("Task View asks again to scroll to task {TaskId}", task.Id);
        ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.Task, task.Id));
    }

    /// <summary>Shows the card of the contact the mention's address names, when there is one.</summary>
    public void ShowContactCard(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (ContactDetails.OfMention(_contacts, address) is not { } card)
        {
            _logger.Debug("Task View found no contact card for {Address}", address);
            return;
        }

        _logger.Debug("Task View shows the card of {Address}", address);
        CardRequested?.Invoke(this, card);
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
            var chooseApp = IsTeamsLink(address);
            _logger.Debug("Task View opens a web link through {Handler}", chooseApp ? "the app picker" : "the default handler");
            if (chooseApp)
            {
                _browser.OpenWithChooser(address);
            }
            else
            {
                _browser.Open(address);
            }

            _logger.Information("Task View opened a web link");
        }
        catch (Exception failure) when (failure is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            _logger.Error(failure, "Task View couldn't open a web link");
            Message = failure.Message;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static bool IsTeamsLink(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.Equals(uri.Host, "teams.microsoft.com", StringComparison.OrdinalIgnoreCase);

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
                if (_tasks.All.FirstOrDefault(task => task.Id == taskId) is { } restored)
                {
                    ShowInList(restored);
                }

                Refresh();
                ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.Task, taskId));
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

        if (source.Resolved is null && source.GroupTag != target.GroupTag)
        {
            _logger.Warning("Task View refused a drag between groups");
            throw new ArgumentException("Tasks cannot move between groups.");
        }

        if (taskId == targetId)
        {
            return;
        }

        var shown = source.Resolved is null ? Groups.FirstOrDefault(group => group.Tag == source.GroupTag)?.Tasks ?? [] : ResolvedTasks;
        var visible = shown.Where(task => task.Id != taskId).ToList();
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

    // Expands the task and scrolls to it, clearing the search that hides it, expanding its group when collapsed, and showing the
    // resolved tasks when it's resolved. Returns false, with the missing-task message, when the task doesn't exist.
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

        ShowInList(target);
        _expandedId = id;
        _shownDescription = null;
        _listTouched = false;
        Refresh();
        ScrollRequested?.Invoke(this, new ScrollRequest(ScrollKind.Task, id));
        return true;
    }

    // Makes the list show the task's row: clears the search that hides it, expands its collapsed group, and shows the
    // resolved tasks when it's resolved. The caller refreshes.
    private void ShowInList(TaskItem target)
    {
        var id = target.Id;
        if (!MatchingTasks().Any(task => task.Id == id))
        {
            SearchText = "";
            _logger.Debug("Task View cleared the search to reveal task {TaskId}", id);
        }

        if (target.Resolved is null && _collapsed.Remove(target.GroupTag))
        {
            _logger.Debug("Task View expanded the group of task {TaskId}", id);
        }

        _showResolved |= target.Resolved is not null;
        _logger.Debug("Task View reveals task {TaskId}; resolved section visible: {ShowResolved}", id, _showResolved);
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
        var found = _tasks.Search(search.Words);
        return search.NamesContacts ? [.. found.Where(task => search.MentionsAll(task.Title, task.Description))] : found;
    }

    private void Refresh()
    {
        var matches = MatchingTasks();
        OpenTasks = [.. matches.Where(task => task.Resolved is null && task.Id != _pendingDelete)];
        Groups = TagGroups.Of(OpenTasks, _tagOrder);
        var resolved = matches.Where(task => task.Resolved is not null && task.Id != _pendingDelete).ToArray();
        ResolvedCount = resolved.Length;
        ResolvedTasks = _showResolved ? resolved : [];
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
                _webView.LinkLongPressed += DescriptionLongPress;
                _webView.ImageTapped += DescriptionImageTapped;
                _webView.Failed += DescriptionFailed;
            }

            _webView.Show(DescriptionPage.WithMentionLinks(description, _dark, _webView.CloneAddress));
            _shownDescription = description;
        }
        catch (Exception failure) when (failure is IOException or InvalidOperationException)
        {
            FailDescription(failure.Message, failure);
        }
    }

    private void DescriptionLink(object? sender, string address) => OpenLink(address);

    private void DescriptionLongPress(object? sender, string address) => ShowContactCard(address);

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
            view.LinkLongPressed -= DescriptionLongPress;
            view.ImageTapped -= DescriptionImageTapped;
            view.Failed -= DescriptionFailed;
            view.Dispose();
        }
    }

    private void DescriptionImageTapped(object? sender, string address)
    {
        if (_webView is not { } description || !address.StartsWith(description.CloneAddress.AbsoluteUri, StringComparison.Ordinal))
        {
            _logger.Debug("Task View ignored a tap on an image outside the clone: {Address}", address);
            return;
        }

        ReleaseImage();
        _imageAddress = address;
        ShowImage();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Closes the image viewer and releases its web view. Does nothing when no viewer is open.</summary>
    public void CloseImage()
    {
        if (_imageAddress is null)
        {
            return;
        }

        _logger.Debug("Task View closed the image {Address}", _imageAddress);
        _imageAddress = null;
        ReleaseImage();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ShowImage()
    {
        try
        {
            _imageView = _imageViews() ?? throw new InvalidOperationException("The image view factory returned null.");
            _imageView.Failed += ImageFailed;
            _imageView.Show(ImagePage.Of(_imageAddress!, _imageView.CloneAddress));
            _logger.Debug("Task View opened the image {Address}", _imageAddress);
        }
        catch (Exception failure) when (failure is IOException or InvalidOperationException)
        {
            FailImage(failure.Message, failure);
        }
    }

    private void ImageFailed(object? sender, string reason) => FailImage(reason, null);

    private void FailImage(string reason, Exception? failure)
    {
        _imageAddress = null;
        Message = $"The image can't show: {reason}";
        _logger.Error(failure, "Task View's image view failed: {Reason}", reason);
        ReleaseImage();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ReleaseImage()
    {
        if (_imageView is { } view)
        {
            _imageView = null;
            view.Failed -= ImageFailed;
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
