namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Where the user was in Add: the focused field and both selections. Android recreates the activity and hands it back.</summary>
internal sealed record EditorPlace(EditorField Focused, int TitleStart, int TitleLength, int DescriptionStart, int DescriptionLength);
