using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>One tag chip: its tag, whether it's checked, whether tapping it does anything, and its color.</summary>
internal sealed record TagChip(string Tag, bool IsChecked, bool IsEnabled, TagColor Color);
