using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Google.Android.Material.BottomSheet;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>A contact's card in a bottom sheet: the name in Rendering's heading color, the group's heading, and the common fields, with a button for every field. It reads the details once, when it opens.</summary>
internal static class ContactCardSheet
{
    public static BottomSheetDialog Show(Context context, ContactDetails details)
    {
        var dialog = new BottomSheetDialog(context);
        var content = LayoutInflater.From(context)!.Inflate(Resource.Layout.tasklist_contact_card, null)!;
        var dark = (context.Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;
        var heading = content.FindViewById<TextView>(Resource.Id.tasklist_card_heading)!;
        heading.Text = details.Heading;
        heading.SetTextColor(Color.ParseColor(TextLooks.Of(dark).HeadingColor(1)));
        content.FindViewById<TextView>(Resource.Id.tasklist_card_group_heading)!.Text = details.GroupHeading;
        var fields = content.FindViewById<LinearLayout>(Resource.Id.tasklist_card_fields)!;
        var showAll = content.FindViewById<Button>(Resource.Id.tasklist_card_show_all)!;
        ShowFields(context, fields, details.CardFields(false));
        showAll.Click += (_, _) =>
        {
            ShowFields(context, fields, details.CardFields(true));
            showAll.Visibility = ViewStates.Gone;
        };
        dialog.SetContentView(content);
        dialog.Behavior.State = BottomSheetBehavior.StateExpanded;
        dialog.Show();
        return dialog;
    }

    private static void ShowFields(Context context, LinearLayout into, IReadOnlyList<ContactDetailField> fields)
    {
        into.RemoveAllViews();
        var gap = (int)(8 * context.Resources!.DisplayMetrics!.Density);
        foreach (var field in fields)
        {
            var row = new LinearLayout(context) { Id = Resource.Id.tasklist_card_field, Orientation = global::Android.Widget.Orientation.Vertical };
            row.SetPadding(0, gap / 2, 0, gap / 2);
            row.AddView(new TextView(context) { Text = field.Label, Alpha = 0.7f, TextSize = 13 });
            foreach (var value in field.Values)
            {
                row.AddView(new TextView(context) { Text = value.Text, TextSize = 16 });
            }

            into.AddView(row);
        }
    }
}
