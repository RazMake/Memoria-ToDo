namespace Memoria.ToDo.Shared.Tasks;

/// <summary>One group of a Task View: the tasks whose first tag is <see cref="Tag"/>, or the untagged tasks when it is null.</summary>
public sealed record TaskGroup(string? Tag, IReadOnlyList<TaskItem> Tasks);

/// <summary>Sorts open tasks into the groups both apps' Task Views show.</summary>
public static class TagGroups
{
    /// <summary>The words that name the group of tasks with no tag, and the add pill of a task with none.</summary>
    public const string NoTagText = "No tag";

    /// <summary>
    /// A group for each first tag in the tag order's order, then the "No tag" group, with its tasks in the order given. A
    /// task is only in its first tag's group, so a tag that is never first has no group. Groups with no task are left out.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static IReadOnlyList<TaskGroup> Of(IReadOnlyList<TaskItem> open, ITagOrder tagOrder)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(tagOrder);
        var tagged = new Dictionary<string, List<TaskItem>>(StringComparer.Ordinal);
        List<TaskItem>? untagged = null;
        foreach (var task in open)
        {
            if (task.GroupTag is not { } tag)
            {
                (untagged ??= []).Add(task);
            }
            else if (tagged.TryGetValue(tag, out var group))
            {
                group.Add(task);
            }
            else
            {
                tagged[tag] = [task];
            }
        }

        var groups = new List<TaskGroup>(tagged.Count + 1);
        if (tagged.Count > 0)
        {
            foreach (var tag in tagOrder.Sort(tagged.Keys))
            {
                groups.Add(new TaskGroup(tag, tagged[tag]));
            }
        }

        if (untagged is not null)
        {
            groups.Add(new TaskGroup(null, untagged));
        }

        return groups;
    }
}
