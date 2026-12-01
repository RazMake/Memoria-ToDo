using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

[Unit]
public sealed class TaskViewModel_search_box
{
    [Theory]
    [InlineData("")]
    [InlineData("Find")]
    public void closing_a_search_hides_the_box_clears_its_filter_and_keeps_the_groups_as_the_user_left_them(string text)
    {
        var services = new TaskViewTestServices();
        services.Add("Find work", "", "work");
        services.Add("Other work", "", "work");
        services.Add("Find home", "", "home");
        services.Add("Other home", "", "home");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.ToggleGroup("work");
        Assert.False(model.SearchOpen);

        if (text.Length == 0)
        {
            model.OpenSearch();
        }
        else
        {
            model.SetSearch(text);
        }

        Assert.True(model.SearchOpen);
        Assert.Equal(text.Length == 0 ? 4 : 2, model.OpenTasks.Count);
        model.SetSearch("");
        Assert.True(model.SearchOpen);
        model.Stop();
        model.Start(action => action(), false);
        Assert.True(model.SearchOpen);
        model.SetSearch(text);

        model.CloseSearch();

        Assert.False(model.SearchOpen);
        Assert.Equal("", model.SearchText);
        Assert.Equal(4, model.OpenTasks.Count);
        Assert.Equal(2, model.Groups.Single(group => group.Tag == "work").Tasks.Count);
        Assert.Equal(2, model.Groups.Single(group => group.Tag == "home").Tasks.Count);
        Assert.True(model.IsCollapsed("work"));
        Assert.False(model.IsCollapsed("home"));
    }
}
