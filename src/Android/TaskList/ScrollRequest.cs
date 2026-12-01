namespace Memoria.ToDo.Android.TaskList;

/// <summary>What newly shown content the list should bring into view.</summary>
internal enum ScrollKind
{
    /// <summary>A task, named by its ID.</summary>
    Task,

    /// <summary>The "N resolved" row and the resolved tasks under it.</summary>
    ResolvedList,

    /// <summary>A group's heading and its tasks, named by its tag, or null for "No tag".</summary>
    Group,
}

/// <summary>A request to scroll to <paramref name="Key"/>: a task's ID, a group's tag (null for "No tag"), or null for the resolved list.</summary>
internal readonly record struct ScrollRequest(ScrollKind Kind, string? Key);
