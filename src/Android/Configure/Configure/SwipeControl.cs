namespace Memoria.ToDo.Android.Configure;

internal enum SwipeAction
{
    Delete,
    Resolve,
}

/// <summary>What one swipe side shows: its action, the action's name, and a note under it, or null.</summary>
internal sealed record SwipeSide(SwipeAction Action, string Name, string? Note);

/// <summary>The swipe control: what each side does, and the one switch that swaps them.</summary>
internal sealed class SwipeControl(ConfigureSettings settings)
{
    private static readonly SwipeSide Delete = new(SwipeAction.Delete, "Delete", null);
    private static readonly SwipeSide Resolve = new(SwipeAction.Resolve, "Resolve", "Reopens resolved tasks");

    public SwipeSide Left => SwapSides ? Resolve : Delete;
    public SwipeSide Right => SwapSides ? Delete : Resolve;

    /// <summary>"Swap sides": on exactly when swiping left resolves.</summary>
    public bool SwapSides => settings.ResolveSwipesLeft;

    /// <summary>The one sentence TalkBack reads for both sides.</summary>
    public string Description => $"Swipe left {Verb(Left)}. Swipe right {Verb(Right)}.";

    /// <summary>Saves the switch's new value through the settings. A failed save leaves the sides and the switch as they were.</summary>
    public void SetSwapSides(bool value) => settings.SetResolveSwipesLeft(value);

    private static string Verb(SwipeSide side) => side.Action == SwipeAction.Delete ? "deletes" : "resolves, or reopens a resolved task";
}
