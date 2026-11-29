using Android.Content;
using Android.Text;
using Android.Widget;
using AlertDialog = AndroidX.AppCompat.App.AlertDialog;
using AndroidResource = Android.Resource;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>The dialog the "+" chip opens: a field for a new tag, and the tags in use that contain what's typed.</summary>
internal static class AddTagDialog
{
    /// <summary>Asks for a tag; <paramref name="add"/> gets the typed text when the user confirms.</summary>
    public static void Show(Context context, EditorFields editor, Action<string> add)
    {
        var input = new EditText(context) { Hint = context.GetString(Resource.String.taskeditor_add_tag_hint) };
        input.SetSingleLine(true);
        var suggestions = new ListView(context);
        var layout = new LinearLayout(context) { Orientation = Orientation.Vertical };
        layout.SetPadding(48, 16, 48, 0);
        layout.AddView(input);
        layout.AddView(suggestions);

        void ShowSuggestions() => suggestions.Adapter = new ArrayAdapter<string>(
            context, AndroidResource.Layout.SimpleListItem1, [.. editor.SuggestTags(input.Text ?? "")]);

        input.AfterTextChanged += (_, _) => ShowSuggestions();
        suggestions.ItemClick += (_, e) =>
        {
            input.Text = (string?)suggestions.GetItemAtPosition(e.Position);
            input.SetSelection(input.Text?.Length ?? 0);
        };
        ShowSuggestions();

        new AlertDialog.Builder(context)
            .SetView(layout)!
            .SetPositiveButton(Resource.String.taskeditor_add_tag_confirm, (_, _) => add(input.Text ?? ""))!
            .SetNegativeButton(Resource.String.taskeditor_cancel, (_, _) => { })!
            .Show();
    }
}
