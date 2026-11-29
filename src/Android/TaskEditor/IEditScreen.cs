using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskEditor;

public sealed record DiscardedEdit(TaskItem Started, TaskDraft Edited);

public interface IEditScreen
{
    void Show(TaskItem task);
    void Show(DiscardedEdit discarded);
    event EventHandler<DiscardedEdit>? Discarded;
}
