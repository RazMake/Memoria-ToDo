using Serilog;

namespace Memoria.ToDo.Shared.Tasks;

/// <summary>Opening Add's draft.</summary>
public static class DraftOpening
{
    private const string UnreadableMessage = "The kept draft couldn't be loaded, so Add opened empty.";

    /// <summary>
    /// The kept draft, or a new one from <see cref="ITasks.StartDraft"/> when there's none. When the kept draft can't be read
    /// (<see cref="InvalidDataException"/>), logs the failure at Error and returns a new draft with the message
    /// "The kept draft couldn't be loaded, so Add opened empty."
    /// </summary>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    public static OpenedDraft Open(ITasks tasks, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(logger);
        try
        {
            return new OpenedDraft(tasks.LoadDraft() ?? tasks.StartDraft(), "");
        }
        catch (InvalidDataException failure)
        {
            logger.Error(failure, "The kept draft couldn't be read, so Add opened empty");
            return new OpenedDraft(tasks.StartDraft(), UnreadableMessage);
        }
    }
}
