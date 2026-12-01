using Android.App;
using Android.Views;
using Android.Widget;

namespace Memoria.ToDo.Android.TaskList.Tests;

internal sealed partial class FakeDescriptionView
{
    private readonly TextView view = CreateTall();
    public View View => view;

    // The real web view releases its Android view when disposed, so any later use of it throws ObjectDisposedException.
    partial void ReleaseView() => view.Dispose();

    // A real description is as tall as its text, so the fake is tall enough for the scroll tests to matter.
    private static TextView CreateTall()
    {
        var text = new TextView(Application.Context);
        text.SetHeight(600);
        return text;
    }
}
