using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>Counts how often Task View was shown.</summary>
internal sealed class CountingTaskViewScreen : ITaskViewScreen
{
    public bool ResolveSwipesLeft { get; set; }
    public int Shown { get; private set; }

    public void Show() => Shown++;
}

/// <summary>Counts how often Add was shown.</summary>
internal sealed class CountingAddScreen : IAddScreen
{
    public int Shown { get; private set; }

    public void Show() => Shown++;
}

[Unit]
public sealed class AppEntry_connecting
{
    [Fact]
    public void rejects_a_null_task_view()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(null!, new CountingAddScreen(), new InMemoryLogSink().CreateLogger()));
    }

    [Fact]
    public void rejects_a_null_add()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(new CountingTaskViewScreen(), null!, new InMemoryLogSink().CreateLogger()));
    }

    [Fact]
    public void rejects_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(new CountingTaskViewScreen(), new CountingAddScreen(), null!));
    }
}

/// <summary>Opening goes through the static <see cref="EntryServices"/>, so every class that opens shares this collection and never runs side by side.</summary>
internal static class EntryServicesCollection
{
    public const string Name = "Entry services";
}

[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_opening_the_app
{
    [Fact]
    public void shows_task_view_exactly_once_and_not_add()
    {
        var taskView = new CountingTaskViewScreen();
        var add = new CountingAddScreen();
        AppEntry.Connect(taskView, add, new InMemoryLogSink().CreateLogger());

        EntryServices.Current.Get().Open(null);

        Assert.Equal(1, taskView.Shown);
        Assert.Equal(0, add.Shown);
    }

    [Fact]
    public void shows_task_view_for_an_action_it_does_not_know()
    {
        var taskView = new CountingTaskViewScreen();
        var add = new CountingAddScreen();
        AppEntry.Connect(taskView, add, new InMemoryLogSink().CreateLogger());

        EntryServices.Current.Get().Open("android.intent.action.MAIN");

        Assert.Equal(1, taskView.Shown);
        Assert.Equal(0, add.Shown);
    }

    [Fact]
    public void logs_one_information_entry_naming_the_way_in()
    {
        var sink = new InMemoryLogSink();
        AppEntry.Connect(new CountingTaskViewScreen(), new CountingAddScreen(), sink.CreateLogger());

        EntryServices.Current.Get().Open(null);

        Assert.Single(sink.Events, entry => entry.Level == LogEventLevel.Information);
        sink.Events.SingleAt(LogEventLevel.Information, "Opening the app");
    }

    [Fact]
    public void a_second_connect_replaces_the_first()
    {
        var first = new CountingTaskViewScreen();
        var second = new CountingTaskViewScreen();
        AppEntry.Connect(first, new CountingAddScreen(), new InMemoryLogSink().CreateLogger());
        AppEntry.Connect(second, new CountingAddScreen(), new InMemoryLogSink().CreateLogger());

        EntryServices.Current.Get().Open(null);

        Assert.Equal(0, first.Shown);
        Assert.Equal(1, second.Shown);
    }
}

/// <summary>The app shortcut starts the entry screen with the Add action.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_opening_from_the_app_shortcut
{
    [Fact]
    public void shows_add_exactly_once_and_not_task_view()
    {
        var taskView = new CountingTaskViewScreen();
        var add = new CountingAddScreen();
        AppEntry.Connect(taskView, add, new InMemoryLogSink().CreateLogger());

        EntryServices.Current.Get().Open(AddActionName.Value);

        Assert.Equal(1, add.Shown);
        Assert.Equal(0, taskView.Shown);
    }

    [Fact]
    public void logs_one_information_entry_naming_the_app_shortcut_as_the_way_in()
    {
        var sink = new InMemoryLogSink();
        AppEntry.Connect(new CountingTaskViewScreen(), new CountingAddScreen(), sink.CreateLogger());

        EntryServices.Current.Get().Open(AddActionName.Value);

        Assert.Single(sink.Events, entry => entry.Level == LogEventLevel.Information);
        sink.Events.SingleAt(LogEventLevel.Information, "shortcut");
    }

    [Fact]
    public void opens_add_again_each_time_the_shortcut_is_used()
    {
        var add = new CountingAddScreen();
        AppEntry.Connect(new CountingTaskViewScreen(), add, new InMemoryLogSink().CreateLogger());

        EntryServices.Current.Get().Open(AddActionName.Value);
        EntryServices.Current.Get().Open(AddActionName.Value);

        Assert.Equal(2, add.Shown);
    }
}
