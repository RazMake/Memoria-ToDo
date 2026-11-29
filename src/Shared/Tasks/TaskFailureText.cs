using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Tasks;

/// <summary>The words an editor shows when saving a task fails.</summary>
public static class TaskFailureText
{
    public const string TaskMissingMessage = "This task no longer exists.";

    public static string? ListMessageOf(Exception failure) => failure switch
    {
        TaskNotFoundException => TaskMissingMessage,
        AggregateException aggregate => StoreFailures.Incomplete(aggregate),
        _ => StoreFailures.MessageOf(failure),
    };

    /// <summary>
    /// "This task no longer exists. Copy your changes before leaving the editor." for <see cref="TaskNotFoundException"/>;
    /// <see cref="StoreFailures.Incomplete"/>'s words for <see cref="AggregateException"/>; "The task wasn't saved: " followed by the
    /// failure's own message for IOException, UnauthorizedAccessException, InvalidDataException, ArgumentException, and
    /// <see cref="ImageTooLargeException"/>; null for any other failure, <see cref="NoRepositoryFolderException"/> included.
    /// </summary>
    public static string? SaveMessageOf(Exception failure) => failure switch
    {
        TaskNotFoundException => "This task no longer exists. Copy your changes before leaving the editor.",
        AggregateException aggregate => StoreFailures.Incomplete(aggregate),
        IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or ImageTooLargeException =>
            $"The task wasn't saved: {failure.Message}",
        _ => null,
    };

    /// <summary>
    /// "The image wasn't added: ", the start of every message <see cref="ImageMessageOf"/> gives, for a caller that words an
    /// image failure only its own app throws, such as the desktop clipboard's.
    /// </summary>
    public const string ImageFailedPrefix = "The image wasn't added: ";

    /// <summary>
    /// The words an editor shows when an image couldn't be added: "The image wasn't added: it can't be shrunk to 1 MB." for
    /// <see cref="ImageTooLargeException"/>; "The image wasn't added: " followed by the failure's own message for IOException,
    /// UnauthorizedAccessException, and InvalidDataException; null for any other failure.
    /// </summary>
    public static string? ImageMessageOf(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return failure switch
        {
            ImageTooLargeException => ImageFailedPrefix + "it can't be shrunk to 1 MB.",
            IOException or UnauthorizedAccessException or InvalidDataException => ImageFailedPrefix + failure.Message,
            _ => null,
        };
    }
}
