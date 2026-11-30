namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>A mention in a field: the range of its Markdown, and the contact's live text a chip shows over it.</summary>
internal sealed record MentionChip(int Start, int Length, string Text);
