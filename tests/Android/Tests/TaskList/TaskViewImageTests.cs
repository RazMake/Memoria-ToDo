using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>
/// A tap on an image in a description opens it full screen in a second web view, which stays open while Task View stops and starts,
/// closes on Back, and closes with a message when it fails. The model decides all of it; the screen only shows the viewer's web view.
/// </summary>
[Unit]
public sealed class TaskViewModel_viewing_images
{
    private const string Outside = "https://example.com/images/chart.png";

    private readonly TaskViewTestServices _services = new();
    private readonly string _taskId;

    public TaskViewModel_viewing_images() => _taskId = _services.Add("Plan", "![chart](images/chart.png)").Id;

    private TaskViewModel ExpandedModel(bool dark = false)
    {
        var model = _services.Model();
        model.Start(action => action(), dark);
        model.Expand(_taskId);
        return model;
    }

    [Fact]
    public void opens_no_viewer_until_an_image_is_tapped()
    {
        using var model = ExpandedModel();

        Assert.Null(model.ImageView);
        Assert.Empty(_services.ImageViews);
    }

    [Fact]
    public void opens_the_viewer_in_a_new_web_view_showing_the_images_page_when_an_image_of_the_clone_is_tapped()
    {
        using var model = ExpandedModel();

        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        var viewer = Assert.Single(_services.ImageViews);
        Assert.Same(viewer, model.ImageView);
        Assert.Equal([ImagePage.Of(FakeDescriptionView.CloneImage, FakeDescriptionView.Clone)], viewer.Pages);
        Assert.False(viewer.Disposed);
    }

    [Fact]
    public void shows_the_same_page_in_both_themes()
    {
        using var model = ExpandedModel(dark: true);

        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        Assert.Equal([ImagePage.Of(FakeDescriptionView.CloneImage, FakeDescriptionView.Clone)], Assert.Single(_services.ImageViews).Pages);
    }

    [Fact]
    public void leaves_the_description_and_the_expanded_task_as_they_were_and_writes_nothing_above_debug_when_the_viewer_opens()
    {
        using var model = ExpandedModel();
        var description = _services.Views.Single();
        var pages = description.Pages.ToList();

        description.TapImage(FakeDescriptionView.CloneImage);

        Assert.Equal(_taskId, model.ExpandedTask!.Id);
        Assert.Same(description, model.DescriptionView);
        Assert.False(description.Disposed);
        Assert.Equal(pages, description.Pages);
        Assert.Empty(model.Message);
        Assert.DoesNotContain(_services.Log.Events, entry => entry.Level > LogEventLevel.Debug);
    }

    [Theory]
    [InlineData(Outside)]
    [InlineData("https://clone.invalid.example.com/images/chart.png")]
    [InlineData("https://clone.invalid")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("")]
    public void opens_nothing_for_an_address_outside_the_clone(string address)
    {
        using var model = ExpandedModel();

        _services.Views.Single().TapImage(address);

        Assert.Null(model.ImageView);
        Assert.Empty(_services.ImageViews);
        Assert.Empty(model.Message);
        Assert.DoesNotContain(_services.Log.Events, entry => entry.Level > LogEventLevel.Debug);
    }

    [Fact]
    public void back_closes_the_viewer_and_releases_its_web_view_with_the_task_still_expanded()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        model.CloseImage();

        Assert.Null(model.ImageView);
        Assert.True(Assert.Single(_services.ImageViews).Disposed);
        Assert.Equal(_taskId, model.ExpandedTask!.Id);
        Assert.False(_services.Views.Single().Disposed);
    }

    [Fact]
    public void back_with_no_viewer_open_does_nothing()
    {
        using var model = ExpandedModel();

        model.CloseImage();

        Assert.Empty(_services.ImageViews);
        Assert.Equal(_taskId, model.ExpandedTask!.Id);
        Assert.Empty(model.Message);
    }

    [Fact]
    public void opens_the_viewer_again_for_a_later_tap_after_back()
    {
        using var model = ExpandedModel();
        var description = _services.Views.Single();
        description.TapImage(FakeDescriptionView.CloneImage);
        model.CloseImage();

        description.TapImage(FakeDescriptionView.CloneImage);

        Assert.Equal(2, _services.ImageViews.Count);
        Assert.Same(_services.ImageViews[1], model.ImageView);
    }

    [Fact]
    public void keeps_the_viewer_open_across_stop_and_start_in_a_new_web_view_and_releases_the_old_one_on_stop()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        var before = _services.ImageViews.Single();

        model.Stop();

        Assert.True(before.Disposed);
        Assert.Null(model.ImageView);
        model.Start(action => action(), false);

        var after = Assert.Single(_services.ImageViews, view => !ReferenceEquals(view, before));
        Assert.Same(after, model.ImageView);
        Assert.False(after.Disposed);
        Assert.Equal([ImagePage.Of(FakeDescriptionView.CloneImage, FakeDescriptionView.Clone)], after.Pages);
        Assert.Equal(_taskId, model.ExpandedTask!.Id);
    }

    [Fact]
    public void does_not_bring_back_a_viewer_that_back_closed_when_task_view_stops_and_starts()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        model.CloseImage();

        model.Stop();
        model.Start(action => action(), false);

        Assert.Null(model.ImageView);
        Assert.Single(_services.ImageViews);
    }

    [Fact]
    public void keeps_the_viewer_open_across_several_stops_and_starts()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        for (var turn = 0; turn < 3; turn++)
        {
            model.Stop();
            model.Start(action => action(), false);
        }

        Assert.NotNull(model.ImageView);
        Assert.All(_services.ImageViews.SkipLast(1), view => Assert.True(view.Disposed));
        Assert.False(_services.ImageViews[^1].Disposed);
        Assert.Equal(4, _services.ImageViews.Count);
    }

    [Fact]
    public void shows_the_description_in_a_new_web_view_when_task_view_starts_again_with_the_viewer_open()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        model.Stop();
        model.Start(action => action(), false);

        Assert.True(_services.Views[0].Disposed);
        Assert.Equal(2, _services.Views.Count);
        Assert.Same(_services.Views[1], model.DescriptionView);
        Assert.Contains("chart", Assert.Single(_services.Views[1].Pages));
    }

    [Fact]
    public void uses_no_released_web_view_when_task_view_stops_and_starts_with_a_task_expanded_and_a_viewer_open()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        // A released fake throws ObjectDisposedException when it's used, as the real web view does.
        model.Stop();
        model.Start(action => action(), false);
        model.Stop();
        model.Start(action => action(), false);

        Assert.Equal(3, _services.Views.Count);
        Assert.All(_services.Views.SkipLast(1), view => Assert.True(view.Disposed));
        Assert.Empty(model.Message);
    }

    [Fact]
    public void ignores_an_image_tap_from_a_description_view_that_was_released()
    {
        using var model = ExpandedModel();
        var released = _services.Views.Single();

        model.Stop();
        released.TapImage(FakeDescriptionView.CloneImage);

        Assert.Empty(_services.ImageViews);
        Assert.Null(model.ImageView);
    }

    [Fact]
    public void ignores_a_link_and_a_long_press_from_a_viewer_that_was_released()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        var viewer = _services.ImageViews.Single();

        model.CloseImage();
        viewer.Click("https://example.com/");
        viewer.TapImage(FakeDescriptionView.CloneImage);

        Assert.Empty(_services.Browser.Opened);
        Assert.Single(_services.ImageViews);
        Assert.Null(model.ImageView);
    }

    [Fact]
    public void shows_the_reason_closes_the_viewer_and_logs_an_error_when_the_viewers_web_view_fails()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        var viewer = _services.ImageViews.Single();

        viewer.Fail("Renderer ended");

        Assert.Equal("The image can't show: Renderer ended", model.Message);
        Assert.Null(model.ImageView);
        Assert.True(viewer.Disposed);
        Assert.Contains(_services.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.RenderMessage().Contains("Renderer ended"));
    }

    [Fact]
    public void keeps_the_description_as_it_was_when_the_viewers_web_view_fails()
    {
        using var model = ExpandedModel();
        var description = _services.Views.Single();
        description.TapImage(FakeDescriptionView.CloneImage);

        _services.ImageViews.Single().Fail("Renderer ended");

        Assert.Equal(_taskId, model.ExpandedTask!.Id);
        Assert.Null(model.PlainDescription);
        Assert.Same(description, model.DescriptionView);
        Assert.False(description.Disposed);
    }

    [Fact]
    public void does_not_open_the_viewer_again_when_task_view_starts_after_its_web_view_failed()
    {
        using var model = ExpandedModel();
        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        _services.ImageViews.Single().Fail("Renderer ended");

        model.Stop();
        model.Start(action => action(), false);

        Assert.Null(model.ImageView);
        Assert.Single(_services.ImageViews);
    }

    [Fact]
    public void opens_a_new_viewer_for_the_next_tap_after_a_failure()
    {
        using var model = ExpandedModel();
        var description = _services.Views.Single();
        description.TapImage(FakeDescriptionView.CloneImage);
        _services.ImageViews.Single().Fail("Renderer ended");

        description.TapImage(FakeDescriptionView.CloneImage);

        Assert.Equal(2, _services.ImageViews.Count);
        Assert.Same(_services.ImageViews[1], model.ImageView);
    }

    [Fact]
    public void shows_the_reason_and_opens_no_viewer_when_the_viewers_web_view_cant_start()
    {
        _services.ImageViewFailure = new InvalidOperationException("No WebView installed");
        using var model = ExpandedModel();

        _services.Views.Single().TapImage(FakeDescriptionView.CloneImage);

        Assert.Equal("The image can't show: No WebView installed", model.Message);
        Assert.Null(model.ImageView);
        Assert.Contains(_services.Log.Events, entry => entry.Level == LogEventLevel.Error);
        Assert.Equal(_taskId, model.ExpandedTask!.Id);
        Assert.Null(model.PlainDescription);
    }

    [Fact]
    public void rejects_a_null_image_view_factory()
    {
        var services = _services;

        Assert.Throws<ArgumentNullException>(() => new TaskViewModel(services.Tasks, services.Contacts, services.TagOrder, services.NewView,
            null!, services.Browser, services.Edit, services.Time, services.Log.CreateLogger()));
    }
}

[Unit]
[Collection(TaskViewServicesCollection.Name)]
public sealed class TaskViewScreen_creating_with_an_image_viewer
{
    [Fact]
    public void rejects_a_null_image_view_factory()
    {
        Assert.Throws<ArgumentNullException>(() => TaskViewTestServices.CreateWithImageViews(null));
    }

    [Fact]
    public void accepts_an_image_view_factory()
    {
        Assert.NotNull(TaskViewTestServices.CreateWithImageViews(() => new FakeDescriptionView()));
    }
}
