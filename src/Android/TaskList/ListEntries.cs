using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>One row of the list, top to bottom: a group's heading, a task's card, or the "N resolved" row.</summary>
internal abstract record ListEntry
{
    /// <summary>The rows the model shows now: each group's heading and, unless collapsed, its tasks; then "N resolved" and, when open, the resolved tasks.</summary>
    public static IReadOnlyList<ListEntry> Of(TaskViewModel model)
    {
        List<ListEntry> entries = [];
        foreach (var group in model.Groups)
        {
            var collapsed = model.IsCollapsed(group.Tag);
            entries.Add(new GroupEntry(group.Tag, group.Tasks.Count, collapsed));
            if (!collapsed)
            {
                entries.AddRange(group.Tasks.Select(task => new TaskEntry(task)));
            }
        }

        if (model.ResolvedCount > 0)
        {
            entries.Add(new ResolvedEntry(model.ResolvedCount));
            entries.AddRange(model.ResolvedTasks.Select(task => new TaskEntry(task)));
        }

        return entries;
    }

    /// <summary>The first and last rows a scroll request brings into view, or null when nothing shows what it names, such as a task in a collapsed group.</summary>
    public static (int First, int Last)? SpanOf(IReadOnlyList<ListEntry> entries, ScrollRequest request)
    {
        var first = -1;
        for (var i = 0; i < entries.Count && first < 0; i++)
        {
            if (request.Kind switch
            {
                ScrollKind.Task => entries[i] is TaskEntry task && task.Task.Id == request.Key,
                ScrollKind.Group => entries[i] is GroupEntry group && group.Tag == request.Key,
                _ => entries[i] is ResolvedEntry,
            })
            {
                first = i;
            }
        }

        if (first < 0)
        {
            return null;
        }

        var last = first;
        if (request.Kind != ScrollKind.Task)
        {
            while (last + 1 < entries.Count && entries[last + 1] is TaskEntry)
            {
                last++;
            }
        }

        return (first, last);
    }
}

internal sealed record GroupEntry(string? Tag, int Count, bool Collapsed) : ListEntry;

internal sealed record TaskEntry(TaskItem Task) : ListEntry
{
    /// <summary>Whether a task may be dragged to the other's place: both are resolved, or both are open with the same group.</summary>
    public bool SharesListWith(TaskEntry other) =>
        (Task.Resolved is null) == (other.Task.Resolved is null) && (Task.Resolved is not null || Task.GroupTag == other.Task.GroupTag);
}

internal sealed record ResolvedEntry(int Count) : ListEntry;
