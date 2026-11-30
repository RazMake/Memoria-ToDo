using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

internal sealed class EditEditor(ITasks tasks, IContacts contacts, ITagColors tagColors, TimeProvider time, ILogger logger)
    : EditorFields(tasks, contacts, tagColors, time, logger)
{
    private TaskItem _started = null!;
    private bool _saved;

    public bool HasChanges => !_saved && (Title.Text != _started.Title || Description.Text != _started.Description || !Tags.SequenceEqual(_started.Tags));
    public DiscardedEdit Snapshot => new(_started, Current());

    public void Open(DiscardedEdit edit, EditorPlace? kept = null)
    {
        ArgumentNullException.ThrowIfNull(edit);
        if (edit.Started.Id != edit.Edited.TaskId)
        {
            throw new ArgumentException("The edit's task ID differs from its starting task.", nameof(edit));
        }

        _started = edit.Started;
        _saved = false;
        Load(edit.Edited);
        RestorePlace(kept);
        _logger.Information("Edit opened task {TaskId}", _started.Id);
    }

    public bool Save()
    {
        if (!HasTitle())
        {
            return false;
        }

        Message = "";
        _saved = StoreFailures.Run(() => _tasks.SaveEdit(_started, Current()), TaskFailureText.SaveMessageOf, message => Message = message, _logger);
        if (_saved)
        {
            _logger.Information("Edit saved task {TaskId}", _started.Id);
            StoreFailures.Run(
                () => _tasks.DiscardEditImages(_started.Id),
                error => TaskFailureText.ListMessageOf(error) is { } reason
                    ? $"The task was saved, but its unused editing images could not be removed. {reason}"
                    : null,
                message => Message = Message.Length == 0 ? message : $"{Message} {message}",
                _logger);
        }

        return _saved;
    }

    public DiscardedEdit? Leave()
    {
        Message = "";
        if (HasChanges)
        {
            _logger.Information("Edit left unsaved changes for task {TaskId}", _started.Id);
            return Snapshot;
        }

        if (!_saved)
        {
            StoreFailures.Run(() => _tasks.DiscardEditImages(_started.Id), TaskFailureText.ListMessageOf, message => Message = message, _logger);
        }

        return null;
    }
}
