using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

[Unit]
public sealed class TaskViewBanner_having_at_most_one_action
{
    [Fact]
    public void rejects_an_action_label_without_an_action()
    {
        Assert.Throws<ArgumentException>(() => new TaskViewBanner("Update ready", "Install", null));
    }

    [Fact]
    public void rejects_an_action_without_an_action_label()
    {
        Assert.Throws<ArgumentException>(() => new TaskViewBanner("Update ready", null, () => { }));
    }

    [Fact]
    public void accepts_a_message_with_no_action()
    {
        var banner = new TaskViewBanner("Update ready", null, null);

        Assert.Equal("Update ready", banner.Text);
        Assert.Null(banner.ActionLabel);
        Assert.Null(banner.Act);
    }

    [Fact]
    public void accepts_a_message_with_an_action_label_and_an_action()
    {
        Action act = () => { };

        var banner = new TaskViewBanner("Update ready", "Install", act);

        Assert.Equal("Install", banner.ActionLabel);
        Assert.Same(act, banner.Act);
    }
}
