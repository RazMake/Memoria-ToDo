using Android.Views;

namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView
{
    /// <summary>The view that shows the page: as tall as the page for a description, and filling its space for an image.</summary>
    View View { get; }
}
