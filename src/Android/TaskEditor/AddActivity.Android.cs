using Android.App;
using Android.OS;
using Android.Views;

namespace Memoria.ToDo.Android.TaskEditor;

[Activity(Name = AddActivityName.Value, Exported = false, WindowSoftInputMode = SoftInput.StateAlwaysVisible | SoftInput.AdjustResize)]
internal sealed class AddActivity : EditorActivity
{
    private AddEditor _editor = null!;
    protected override AddDependencies Dependencies => AddActivityServices.Current.Get();
    protected override Action? ClearCommand => _editor.Clear;

    protected override EditorFields OpenEditor(Bundle? saved, EditorPlace? place)
    {
        _editor = Dependencies.NewEditor();
        _editor.Open(place);
        return _editor;
    }

    protected override bool SaveChanges() => _editor.Save();
    protected override void Stopped() => _editor.Stop();
}
