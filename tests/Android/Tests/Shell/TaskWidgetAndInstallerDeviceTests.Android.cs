using Android.Appwidget;
using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.Core.Content;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// The home-screen widget is found by Android through its registered name, which must survive updates, so it is fixed, and its
/// rows are drawn from the layout the widget names. Runs only in the Android test app.
/// </summary>
[Integration]
public sealed class TaskWidget_registration
{
    private const string RegisteredName = "memoria.todo.shell.TaskWidget";

    private static global::Android.Content.Context AppContext => global::Android.App.Application.Context;

    private static int Id(string name) =>
        AppContext.Resources!.GetIdentifier(name, "id", AppContext.PackageName);

    [Fact]
    public void is_found_by_its_registered_name_as_an_app_widget_receiver()
    {
        var widget = RegisteredClass.Find(RegisteredName);

        Assert.NotNull(widget);
        Assert.True(Java.Lang.Class.FromType(typeof(AppWidgetProvider)).IsAssignableFrom(widget));
    }

    [Fact]
    public void is_registered_with_android_as_a_widget_the_user_can_add()
    {
        var component = new ComponentName(AppContext.PackageName!, RegisteredName);

        var info = AppWidgetManager.GetInstance(AppContext)!.InstalledProviders!
            .SingleOrDefault(provider => provider.Provider!.Equals(component));

        Assert.NotNull(info);
    }

    [Fact]
    public void draws_the_tasks_it_is_given_as_rows_and_hides_the_rest()
    {
        var tasks = new[] { new TopTask("a", "First task"), new TopTask("b", "Second task") };
        var views = WidgetViews.Build(AppContext, tasks);
        var parent = new FrameLayout(AppContext);

        var root = views.Apply(AppContext, parent)!;

        var first = root.FindViewById<TextView>(Id("shell_widget_row_1"))!;
        var second = root.FindViewById<TextView>(Id("shell_widget_row_2"))!;
        Assert.Equal("First task", first.Text);
        Assert.Equal("Second task", second.Text);
        Assert.Equal(ViewStates.Visible, first.Visibility);
        for (var row = 3; row <= 5; row++)
            Assert.Equal(ViewStates.Gone, root.FindViewById(Id($"shell_widget_row_{row}"))!.Visibility);
    }

    [Fact]
    public void always_draws_the_add_button()
    {
        var views = WidgetViews.Build(AppContext, []);

        var root = views.Apply(AppContext, new FrameLayout(AppContext))!;

        Assert.Equal(ViewStates.Visible, root.FindViewById(Id("shell_widget_add"))!.Visibility);
        Assert.Equal(ViewStates.Gone, root.FindViewById(Id("shell_widget_row_1"))!.Visibility);
    }
}

/// <summary>
/// The installer is handed a file in the cache folder through a content URI from the app's own provider, since Android
/// refuses file URIs. Runs only in the Android test app.
/// </summary>
[Integration]
public sealed class ApkInstaller_handoff
{
    private static global::Android.Content.Context AppContext => global::Android.App.Application.Context;

    [Fact]
    public void gives_a_content_uri_from_the_update_files_provider_for_a_file_in_the_cache_folder()
    {
        var installer = new ApkInstaller(AppContext);
        var path = Path.Combine(installer.DownloadFolder, "handoff-test.apk");
        Directory.CreateDirectory(installer.DownloadFolder);
        File.WriteAllBytes(path, [1, 2, 3]);

        var uri = ApkInstaller.ContentUriFor(AppContext, path);

        Assert.Equal("content", uri.Scheme);
        Assert.Equal($"{AppContext.PackageName}.updates", uri.Authority);
        File.Delete(path);
    }

    [Fact]
    public void keeps_the_download_folder_inside_the_cache_folder()
    {
        var installer = new ApkInstaller(AppContext);

        Assert.StartsWith(AppContext.CacheDir!.AbsolutePath, installer.DownloadFolder);
    }

    [Fact]
    public void registers_the_provider_by_its_fixed_name()
    {
        var provider = RegisteredClass.Find("memoria.todo.shell.UpdateFiles");
        Assert.NotNull(provider);

        Assert.True(Java.Lang.Class.FromType(typeof(FileProvider)).IsAssignableFrom(provider));
    }
}
