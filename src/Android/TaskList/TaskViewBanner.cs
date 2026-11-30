namespace Memoria.ToDo.Android.TaskList;

/// <summary>
/// A message at the top of Task View, with at most one action. A tap on the action calls <see cref="Act"/> on the UI thread.
/// Both <see cref="ActionLabel"/> and <see cref="Act"/> are null for a banner with no action.
/// </summary>
public sealed record TaskViewBanner
{
    /// <summary>Throws <see cref="ArgumentNullException"/> when text is null, and <see cref="ArgumentException"/> when only one of actionLabel and act is given.</summary>
    public TaskViewBanner(string text, string? actionLabel, Action? act)
    {
        ArgumentNullException.ThrowIfNull(text);
        if ((actionLabel is null) != (act is null))
        {
            throw new ArgumentException("A banner's action label and action are given together, or both left out.");
        }

        Text = text;
        ActionLabel = actionLabel;
        Act = act;
    }

    public string Text { get; }
    public string? ActionLabel { get; }
    public Action? Act { get; }
}
