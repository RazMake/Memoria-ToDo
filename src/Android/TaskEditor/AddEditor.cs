using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

internal sealed class AddEditor(ITasks tasks, IContacts contacts, ITagColors tagColors, TimeProvider time, ILogger logger)
    : EditorFields(tasks, contacts, tagColors, time, logger)
{
    public void Open(EditorPlace? kept = null)
    {
        var opened = DraftOpening.Open(_tasks, _logger);
        Load(opened.Draft);
        Message = opened.Message;
        if (Message.Length == 0)
        {
            RestorePlace(kept);
        }

        _logger.Debug("Add opened the draft {TaskId} with {Tags} tags", opened.Draft.TaskId, Tags.Count);
    }

    public void Stop() => _tasks.KeepDraft(Current());

    public bool Save()
    {
        if (!HasTitle())
        {
            return false;
        }

        Message = "";
        var saved = StoreFailures.Run(() => _tasks.Add(Current()), TaskFailureText.SaveMessageOf, message => Message = message, _logger);
        if (saved)
        {
            Load(_tasks.StartDraft());
        }

        return saved;
    }

    public void Clear()
    {
        _tasks.DiscardDraft();
        Load(_tasks.StartDraft());
        Message = "";
        _logger.Debug("Add cleared the draft");
    }
}
