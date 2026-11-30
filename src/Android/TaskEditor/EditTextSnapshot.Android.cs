using Android.Widget;
using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Reads what a text field holds as Editing's text and selection.</summary>
internal static class EditTextSnapshot
{
    /// <summary>The field's text and selection, the selection clamped to the text.</summary>
    public static TextAndSelection Of(EditText view)
    {
        var text = view.Text ?? "";
        var start = Math.Clamp(Math.Min(view.SelectionStart, view.SelectionEnd), 0, text.Length);
        var end = Math.Clamp(Math.Max(view.SelectionStart, view.SelectionEnd), start, text.Length);
        return new TextAndSelection(text, start, end - start);
    }
}
