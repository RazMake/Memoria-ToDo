using System.Text.Json;
using System.Text.Json.Serialization;
using Android.App;
using Android.OS;
using Android.Views;

namespace Memoria.ToDo.Android.TaskEditor;

[Activity(Name = EditActivityName.Value, Exported = false, WindowSoftInputMode = SoftInput.StateAlwaysVisible | SoftInput.AdjustResize)]
internal sealed class EditActivity : EditorActivity
{
    private const string StateKey = "memoria.edit.state";
    private EditEditor _editor = null!;
    private bool _reported;
    private OpeningEditScreen Services => EditActivityServices.Current.Get();
    protected override AddDependencies Dependencies => Services.Dependencies;

    protected override EditorFields OpenEditor(Bundle? saved, EditorPlace? place)
    {
        var snapshot = saved?.GetString(StateKey) is { } json
            ? JsonSerializer.Deserialize(json, EditStateJson.Default.DiscardedEdit)
            : Services.Pending;
        _editor = new EditEditor(Dependencies.Tasks, Dependencies.Contacts, Dependencies.TagColors, Dependencies.Time, Dependencies.Logger);
        _editor.Open(snapshot ?? throw new InvalidOperationException("Edit has no task to open."), place);
        return _editor;
    }

    protected override bool SaveChanges() => _editor.Save();

    protected override void SaveEditorState(Bundle state) =>
        state.PutString(StateKey, JsonSerializer.Serialize(_editor.Snapshot, EditStateJson.Default.DiscardedEdit));

    protected override void LeaveScreen()
    {
        var discarded = _editor.Leave();
        if (discarded is null && _editor.Message.Length > 0)
        {
            return;
        }

        Services.Report(discarded);
        _reported = true;
        Finish();
    }

    protected override void Stopped()
    {
        if (IsFinishing && !_reported)
        {
            Services.Report(_editor.Leave());
            _reported = true;
        }
    }
}

[JsonSerializable(typeof(DiscardedEdit))]
internal sealed partial class EditStateJson : JsonSerializerContext;
