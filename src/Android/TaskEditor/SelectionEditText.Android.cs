using Android.Content;
using Android.Runtime;
using Android.Util;
using AndroidX.AppCompat.Widget;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>A text field that says when its cursor or selection moves, which Android's EditText has no event for. Add's snippet and "@" lists and mention chips follow it.</summary>
[Register(RegisteredName)]
internal sealed class SelectionEditText : AppCompatEditText
{
    /// <summary>The Java name the layout uses.</summary>
    public const string RegisteredName = "memoria.todo.taskeditor.SelectionEditText";

    public SelectionEditText(Context context, IAttributeSet attributes) : base(context, attributes)
    {
    }

    // Inflating the layout runs TextView's Java constructor, which reports the first selection before the constructor above runs.
    // .NET for Android then makes this object through this constructor; without it, it makes a plain TextView whose
    // OnSelectionChanged calls back into this override until the stack overflows.
    public SelectionEditText(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership)
    {
    }

    public event EventHandler? SelectionMoved;

    protected override void OnSelectionChanged(int selStart, int selEnd)
    {
        base.OnSelectionChanged(selStart, selEnd);
        SelectionMoved?.Invoke(this, EventArgs.Empty);
    }
}
