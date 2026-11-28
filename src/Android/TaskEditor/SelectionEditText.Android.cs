using Android.Content;
using Android.Runtime;
using Android.Util;
using AndroidX.AppCompat.Widget;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>A text field that says when its cursor or selection moves, which Android's EditText has no event for. Add's snippet list closes then.</summary>
[Register(RegisteredName)]
internal sealed class SelectionEditText(Context context, IAttributeSet attributes) : AppCompatEditText(context, attributes)
{
    /// <summary>The Java name the layout uses.</summary>
    public const string RegisteredName = "memoria.todo.taskeditor.SelectionEditText";

    public event EventHandler? SelectionMoved;

    protected override void OnSelectionChanged(int selStart, int selEnd)
    {
        base.OnSelectionChanged(selStart, selEnd);
        SelectionMoved?.Invoke(this, EventArgs.Empty);
    }
}
