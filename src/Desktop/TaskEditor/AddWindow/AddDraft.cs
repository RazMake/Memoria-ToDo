using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// The Add window's draft: restored when the window opens, kept when it hides, cleared on request, and replaced by a new
/// one when the task is saved. A kept draft that can't be read stays on disk until a draft that isn't blank is kept; Tasks enforces that.
/// </summary>
internal sealed class AddDraft
{
    private readonly ITasks _tasks;
    private readonly IDraftEditor _editor;
    private readonly IMessageBox _messageBox;
    private readonly ILogger _logger;

    public AddDraft(ITasks tasks, IDraftEditor editor, IMessageBox messageBox, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(messageBox);
        ArgumentNullException.ThrowIfNull(logger);
        _tasks = tasks;
        _editor = editor;
        _messageBox = messageBox;
        _logger = logger;
    }

    /// <summary>Fills the editor with the kept draft, or a new one when there is none or it can't be read.</summary>
    public void Restore()
    {
        // The window stays alive while hidden, so Tags text typed and not yet added is still in its line; setting the draft clears it.
        var typedTags = _editor.TypedTags;
        var opened = DraftOpening.Open(_tasks, _logger);
        _editor.Value = opened.Draft;
        _editor.ShowMessage(opened.Message);
        _editor.TypedTags = typedTags;
    }

    /// <summary>Keeps what the editor holds as the draft.</summary>
    public void Keep() => _tasks.KeepDraft(_editor.Value);

    /// <summary>Discards the kept draft, starts a new one, and puts the cursor in the Title.</summary>
    public void Clear()
    {
        _tasks.DiscardDraft();
        StartNew();
        _editor.FocusTitle();
    }

    /// <summary>
    /// Adds the editor's task and starts a new draft. Returns true when the window should hide, which is after a save
    /// that doesn't <paramref name="keepOpen"/>; false when nothing was saved or the window stays open. A task saved before
    /// a notice failed counts as saved: the new draft starts as usual, then the message box says what failed.
    /// </summary>
    public bool Save(bool keepOpen)
    {
        string? noticeFailure = null;
        if (!_editor.Save(draft => StoreFailures.Run(() => _tasks.Add(draft), _ => null, message => noticeFailure = message, _logger)))
        {
            return false;
        }

        StartNew();
        if (noticeFailure is not null)
        {
            _messageBox.Show(noticeFailure);
        }

        if (keepOpen)
        {
            _editor.FocusTitle();
            return false;
        }

        return true;
    }

    private void StartNew()
    {
        _editor.Value = _tasks.StartDraft();
        _editor.ShowMessage("");
    }
}
