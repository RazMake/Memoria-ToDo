using Android.App;
using Android.Views;
using Android.Widget;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>What Configure's two pages' UX tests do with views, in one place.</summary>
internal static class ConfigureUxViews
{
    public static T Find<T>(Activity activity, int id) where T : View => Assert.IsAssignableFrom<T>(activity.FindViewById(id));

    /// <summary>Clicks the view as a tap does, and fails when it ignores clicks.</summary>
    public static void Tap(Activity activity, int id) => Assert.True(Find<View>(activity, id).PerformClick());

    public static bool IsShown(Activity activity, int id) => Find<View>(activity, id).Visibility == ViewStates.Visible;

    public static string TextOf(Activity activity, int id) => Find<TextView>(activity, id).Text ?? "";

    /// <summary>The view's top edge on the screen, so tests compare where headings sit.</summary>
    public static int ScreenY(Activity activity, int id)
    {
        var location = new int[2];
        Find<View>(activity, id).GetLocationOnScreen(location);
        return location[1];
    }
}
