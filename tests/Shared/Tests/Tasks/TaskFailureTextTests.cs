using System.Runtime.InteropServices;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Tasks.Tests;

/// <summary>The message each editor shows when saving a task fails.</summary>
[Unit]
public class TaskFailureTextTests
{
    [Fact]
    public void A_task_that_no_longer_exists_says_to_copy_the_changes()
    {
        Assert.Equal(
            "This task no longer exists. Copy your changes before leaving the editor.",
            TaskFailureText.SaveMessageOf(new TaskNotFoundException()));
    }

    [Fact]
    public void A_change_that_may_be_only_partly_saved_says_so_and_names_the_first_failure()
    {
        Assert.Equal(
            "The change may be only partly saved: x",
            TaskFailureText.SaveMessageOf(new AggregateException(new IOException("x"), new IOException("y"))));
    }

    [Fact]
    public void File_and_input_failures_say_the_task_wasnt_saved_and_why()
    {
        Assert.Equal("The task wasn't saved: disk full", TaskFailureText.SaveMessageOf(new IOException("disk full")));
        Assert.Equal("The task wasn't saved: denied", TaskFailureText.SaveMessageOf(new UnauthorizedAccessException("denied")));
        Assert.Equal("The task wasn't saved: bad", TaskFailureText.SaveMessageOf(new InvalidDataException("bad")));
        Assert.Equal("The task wasn't saved: odd", TaskFailureText.SaveMessageOf(new ArgumentException("odd")));
    }

    [Fact]
    public void An_image_that_cannot_be_shrunk_says_the_task_wasnt_saved_and_why()
    {
        var failure = new ImageTooLargeException();

        Assert.Equal($"The task wasn't saved: {failure.Message}", TaskFailureText.SaveMessageOf(failure));
    }

    [Fact]
    public void An_image_that_cannot_be_shrunk_says_the_image_wasnt_added_and_the_size_limit()
    {
        Assert.Equal(
            "The image wasn't added: it can't be shrunk to 1 MB.",
            TaskFailureText.ImageMessageOf(new ImageTooLargeException()));
    }

    [Fact]
    public void File_failures_say_the_image_wasnt_added_and_why()
    {
        Assert.Equal("The image wasn't added: disk full", TaskFailureText.ImageMessageOf(new IOException("disk full")));
        Assert.Equal("The image wasn't added: denied", TaskFailureText.ImageMessageOf(new UnauthorizedAccessException("denied")));
        Assert.Equal("The image wasn't added: bad", TaskFailureText.ImageMessageOf(new InvalidDataException("bad")));
    }

    [Fact]
    public void An_image_failure_the_editor_does_not_know_has_no_message()
    {
        Assert.Null(TaskFailureText.ImageMessageOf(new ArgumentException("odd")));
        Assert.Null(TaskFailureText.ImageMessageOf(new NoRepositoryFolderException()));
        Assert.Null(TaskFailureText.ImageMessageOf(new InvalidOperationException()));
        Assert.Null(TaskFailureText.ImageMessageOf(new ExternalException()));
    }

    [Fact]
    public void A_missing_repository_folder_has_no_message_so_that_each_app_words_it()
    {
        Assert.Null(TaskFailureText.SaveMessageOf(new NoRepositoryFolderException()));
    }

    [Fact]
    public void A_failure_the_editor_does_not_know_has_no_message()
    {
        Assert.Null(TaskFailureText.SaveMessageOf(new InvalidOperationException()));
        Assert.Null(TaskFailureText.SaveMessageOf(new ExternalException()));
    }
}
