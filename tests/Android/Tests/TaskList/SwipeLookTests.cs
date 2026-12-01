using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>
/// What a swipe does and shows, by its direction: delete is red with a trash can, resolve is blue with a check mark, and a resolved
/// task's resolve swipe reopens it, in blue with a reopen arrow. The colors are names of Rendering's palette; the view picks their
/// light-theme values and draws the icon each kind names.
/// </summary>
[Unit]
public sealed class SwipeLook_by_direction
{
    [Theory]
    [InlineData(false, false, "Resolve", "blue")]
    [InlineData(true, false, "Delete", "red")]
    public void maps_a_swipe_on_an_open_task_when_swiping_right_resolves(bool left, bool taskResolved, string kind, string color)
    {
        var look = SwipeLook.Of(resolveSwipesLeft: false, taskResolved, left);

        Assert.Equal((kind, color), (look.Kind.ToString(), look.ColorName));
    }

    [Theory]
    [InlineData(true, false, "Resolve", "blue")]
    [InlineData(false, false, "Delete", "red")]
    public void maps_a_swipe_on_an_open_task_when_the_setting_swaps_the_directions(bool left, bool taskResolved, string kind, string color)
    {
        var look = SwipeLook.Of(resolveSwipesLeft: true, taskResolved, left);

        Assert.Equal((kind, color), (look.Kind.ToString(), look.ColorName));
    }

    [Theory]
    [InlineData(false, false, "Reopen", "blue")]
    [InlineData(false, true, "Delete", "red")]
    [InlineData(true, true, "Reopen", "blue")]
    [InlineData(true, false, "Delete", "red")]
    public void maps_a_swipe_on_a_resolved_task_to_reopening_or_deleting(bool resolveSwipesLeft, bool left, string kind, string color)
    {
        var look = SwipeLook.Of(resolveSwipesLeft, taskResolved: true, left);

        Assert.Equal((kind, color), (look.Kind.ToString(), look.ColorName));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void names_only_colors_that_exist_in_the_palette(bool resolveSwipesLeft, bool taskResolved, bool left)
    {
        var look = SwipeLook.Of(resolveSwipesLeft, taskResolved, left);

        Assert.Contains(look.ColorName, Palette.Colors.Select(color => color.Name));
    }
}
