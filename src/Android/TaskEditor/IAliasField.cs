using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>A plain text field's text and selection, which <see cref="AliasListState"/> reads and replaces a typed "@" in.</summary>
internal interface IAliasField
{
    /// <summary>The text and selection now. Setting it is the list's own change: the field doesn't report it back to the list.</summary>
    TextAndSelection Current { get; set; }
}
