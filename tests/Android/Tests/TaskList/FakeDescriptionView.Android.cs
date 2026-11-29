using Android.App;
using Android.Views;
using Android.Widget;

namespace Memoria.ToDo.Android.TaskList.Tests;

internal sealed partial class FakeDescriptionView
{
    private readonly TextView view = new(Application.Context);
    public View View => view;
}
