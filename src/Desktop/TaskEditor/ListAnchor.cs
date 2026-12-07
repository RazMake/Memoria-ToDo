namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>The place in a text field's text that a popup list opens at: the "@", the cursor at Ctrl+/, or the start of a selection.</summary>
internal sealed record ListAnchor(IPopupPlace Place, int Offset)
{
    /// <summary>The anchor at the text offset of the field.</summary>
    /// <exception cref="InvalidOperationException">The field can't say where a place in its text shows.</exception>
    public static ListAnchor At(ITextField field, int offset) =>
        field is IPopupPlace place
            ? new ListAnchor(place, offset)
            : throw new InvalidOperationException("A popup list can only open in a field that says where its text shows.");
}
