namespace Memoria.ToDo.Android.TaskList;

/// <summary>What a swipe does, which decides its icon.</summary>
internal enum SwipeKind
{
    Resolve,
    Reopen,
    Delete,
}

/// <summary>What a swipe shows: its action, and the name of its color in Rendering's palette. The view picks the color's value and draws the icon.</summary>
internal sealed record SwipeLook(SwipeKind Kind, string ColorName)
{
    /// <summary>The look of a swipe left or right on a task. The swipe toward <paramref name="resolveSwipesLeft"/>'s side resolves, or reopens a resolved task; the other deletes.</summary>
    public static SwipeLook Of(bool resolveSwipesLeft, bool taskResolved, bool left) =>
        left != resolveSwipesLeft
            ? new SwipeLook(SwipeKind.Delete, "red")
            : new SwipeLook(taskResolved ? SwipeKind.Reopen : SwipeKind.Resolve, "blue");
}
