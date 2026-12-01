using Android.Content;
using Android.Text.Style;
using Android.Views;
using Android.Widget;
using AndroidX.Core.View;
using Google.Android.Material.AppBar;
using Google.Android.Material.Chip;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// The Add screen in the native test app, over a real Tasks on fake files. Each test follows one whole path a user takes.
/// The views are found by the ids <c>taskeditor_title</c>, <c>taskeditor_description</c>, <c>taskeditor_message</c>, <c>taskeditor_tag_chips</c>
/// (a chip group: the five tag chips, then any extra ones), the toolbar buttons <c>taskeditor_bold</c> and <c>taskeditor_list</c>,
/// and the top app bar's menu items <c>taskeditor_save</c> and <c>taskeditor_clear</c>.
/// </summary>
[UX("Add"), Collection(NativeScreenCollection.Name)]
public sealed class AddUxTests
{
    private readonly AddServices _services = new();

    private void CreateAdd()
    {
        _services.UseRepository();
        AddScreen.Create(_services.Tasks, _services.Contacts, _services.TagColors, _services.Time, new RecordingScreenOpener(), _services.Log.CreateLogger());
    }

    private static EditText Field(AddActivity activity, int id) => Assert.IsAssignableFrom<EditText>(activity.FindViewById(id));

    private static void Tap(AddActivity activity, int menuItemId)
    {
        var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.taskeditor_toolbar));
        Assert.True(toolbar.Menu!.PerformIdentifierAction(menuItemId, 0));
    }

    private static List<Chip> ChipsOf(AddActivity activity)
    {
        var host = Assert.IsType<FrameLayout>(activity.FindViewById(Resource.Id.taskeditor_tag_chips));
        var scroll = Assert.IsType<HorizontalScrollView>(host.GetChildAt(0));
        var group = Assert.IsType<ChipGroup>(scroll.GetChildAt(0));
        return [.. Enumerable.Range(0, group.ChildCount).Select(index => Assert.IsType<Chip>(group.GetChildAt(index)))];
    }

    private static List<string?> Names(IEnumerable<Chip> chips) => [.. chips.Select(chip => chip.Text?.ToString())];

    private static void TapChip(AddActivity activity, string tag) =>
        Assert.True(ChipsOf(activity).Single(chip => chip.Text == tag).PerformClick());

    private static void Type(EditText field, string text)
    {
        field.Text = text;
        field.SetSelection(text.Length);
    }

    [Fact]
    public async Task shows_the_add_toolbar_in_the_native_screen()
    {
        CreateAdd();
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.taskeditor_toolbar));
            Assert.Equal("Add new task", toolbar.Title);
            Assert.True(toolbar.Width > 0);
            Assert.True(toolbar.Height > 0);
        });
    }

    [Fact]
    public async Task starts_in_the_title_refuses_a_blank_title_then_saves_the_typed_one_and_closes()
    {
        CreateAdd();
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.True(Field(activity, Resource.Id.taskeditor_title).HasFocus);

            Tap(activity, Resource.Id.taskeditor_save);
            Assert.False(activity.IsFinishing);
            Assert.Empty(_services.Tasks.All);

            Type(Field(activity, Resource.Id.taskeditor_title), "Buy milk");
            Type(Field(activity, Resource.Id.taskeditor_description), "2 liters");
            Tap(activity, Resource.Id.taskeditor_save);

            Assert.True(activity.IsFinishing);
            var task = Assert.Single(_services.Tasks.All);
            Assert.Equal(("Buy milk", "2 liters"), (task.Title, task.Description));
        });
    }

    [Fact]
    public async Task keeps_the_draft_when_the_user_leaves_and_shows_it_again_on_the_next_add()
    {
        CreateAdd();
        await using var first = await NativeScreen<AddActivity>.ShowAsync();
        await first.CheckAsync(activity =>
        {
            Type(Field(activity, Resource.Id.taskeditor_title), "Buy milk");
            Type(Field(activity, Resource.Id.taskeditor_description), "2 liters");
        });
        await first.FinishAsync();

        Assert.Equal("Buy milk", _services.Tasks.LoadDraft()?.Title);
        await using var second = await NativeScreen<AddActivity>.ShowAsync();
        await second.CheckAsync(activity =>
        {
            Assert.Equal("Buy milk", Field(activity, Resource.Id.taskeditor_title).Text);
            Assert.Equal("2 liters", Field(activity, Resource.Id.taskeditor_description).Text);
        });
    }

    [Fact]
    public async Task checks_tag_chips_that_never_move_and_saves_the_tags_in_the_order_they_were_checked()
    {
        _services.UseRepository();
        _services.UseSixTags();
        CreateAdd();
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(["t1", "t2", "t3", "t4", "t5"], Names(ChipsOf(activity)));
            Type(Field(activity, Resource.Id.taskeditor_title), "Tagged");

            TapChip(activity, "t3");
            TapChip(activity, "t1");
            TapChip(activity, "t5");
            TapChip(activity, "t3");

            Assert.Equal(["t1", "t2", "t3", "t4", "t5"], Names(ChipsOf(activity)));
            Assert.Equal(["t1", "t5"], Names(ChipsOf(activity).Where(chip => chip.Checked)));
            Tap(activity, Resource.Id.taskeditor_save);

            Assert.Equal(["t1", "t5"], _services.Tasks.All.Single(task => task.Title == "Tagged").Tags);
        });
    }

    [Fact]
    public async Task formats_the_description_with_the_toolbar_and_turns_the_list_button_off_in_the_title()
    {
        CreateAdd();
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var list = Assert.IsAssignableFrom<View>(activity.FindViewById(Resource.Id.taskeditor_list));
            var bold = Assert.IsAssignableFrom<View>(activity.FindViewById(Resource.Id.taskeditor_bold));
            Assert.False(list.Enabled);
            Assert.True(bold.Enabled);

            var description = Field(activity, Resource.Id.taskeditor_description);
            description.RequestFocus();
            Assert.True(list.Enabled);
            Type(description, "word");
            description.SetSelection(0, 4);
            Assert.True(bold.PerformClick());
            Assert.Equal("**word**", description.Text);

            description.SetSelection(0, description.Text!.Length);
            Assert.True(list.PerformClick());
            Assert.Equal("- **word**", description.Text);
        });
    }

    [Fact]
    public async Task clears_the_fields_and_the_kept_draft()
    {
        CreateAdd();
        await using var first = await NativeScreen<AddActivity>.ShowAsync();
        await first.CheckAsync(activity => Type(Field(activity, Resource.Id.taskeditor_title), "Buy milk"));
        await first.FinishAsync();
        await using var second = await NativeScreen<AddActivity>.ShowAsync();
        await second.CheckAsync(activity =>
        {
            Assert.Equal("Buy milk", Field(activity, Resource.Id.taskeditor_title).Text);

            Tap(activity, Resource.Id.taskeditor_clear);

            Assert.Equal("", Field(activity, Resource.Id.taskeditor_title).Text);
            Assert.Null(_services.Tasks.LoadDraft());
        });
    }

    [Fact]
    public async Task mentions_a_contact_from_the_at_list_shows_its_chip_and_deletes_it_whole_with_the_delete_key()
    {
        _services.UseContacts(["{fullName}"],
            ContactFiles.Person("ana", "Ana Pop", ("alias", "anap")),
            ContactFiles.Person("bob", "Bob Stan"));
        CreateAdd();
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var description = Field(activity, Resource.Id.taskeditor_description);
            description.RequestFocus();

            foreach (var key in "see @ana")
            {
                description.EditableText!.Insert(description.SelectionStart, new Java.Lang.String(key.ToString()));
            }

            var popup = activity.MentionPopup;
            Assert.True(popup.IsShowing);
            Assert.Equal(1, popup.ListView!.Count);
            Assert.Equal("Ana Pop (anap)", popup.ListView.Adapter!.GetItem(0)?.ToString());

            popup.ListView.PerformItemClick(null, 0, popup.ListView.Adapter.GetItemId(0));

            const string Mention = "[Ana Pop](contact:ana \"{fullName}\")";
            Assert.False(popup.IsShowing);
            Assert.Equal("see " + Mention, description.Text);
            var chips = description.EditableText!.GetSpans(0, description.Text!.Length, Java.Lang.Class.FromType(typeof(ReplacementSpan)));
            Assert.Single(chips!);

            Assert.True(description.DispatchKeyEvent(new KeyEvent(KeyEventActions.Down, Keycode.Del)));
            description.DispatchKeyEvent(new KeyEvent(KeyEventActions.Up, Keycode.Del));

            Assert.Equal("see ", description.Text);
        });
    }

    [Fact]
    public async Task pastes_an_image_into_the_description_shows_its_link_at_the_cursor_and_saves_the_task_with_the_image_in_its_folder()
    {
        CreateAdd();
        var cache = global::Android.App.Application.Context.CacheDir!;
        var file = new Java.IO.File(cache, "pasted.png");
        await File.WriteAllBytesAsync(file.AbsolutePath, FakeImageEncoder.Image(ImageFormat.Png, 100, 80));
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var description = Field(activity, Resource.Id.taskeditor_description);
            description.RequestFocus();
            Type(description, "ab");
            description.SetSelection(1);
            var clip = new ClipData(
                new ClipDescription("image", ["image/png"]),
                new ClipData.Item(global::Android.Net.Uri.FromFile(file)));

            var rest = ViewCompat.PerformReceiveContent(description, new ContentInfoCompat.Builder(clip, ContentInfoCompat.SourceClipboard).Build());

            Assert.Null(rest);
            var match = System.Text.RegularExpressions.Regex.Match(description.Text!, @"^a!\[\]\((?<path>images/[^/)]+/[^/)]+)\)b$");
            Assert.True(match.Success, description.Text);
            Type(Field(activity, Resource.Id.taskeditor_title), "With picture");

            Tap(activity, Resource.Id.taskeditor_save);

            var task = Assert.Single(_services.Tasks.All);
            Assert.Equal(match.Value, task.Description);
            var saved = Path.Combine(_services.Clone, match.Groups["path"].Value.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(_services.Files.FileExists(saved));
        });
    }

    [Fact]
    public async Task shows_a_failed_save_in_the_message_line_keeps_the_text_and_hides_the_message_when_typing_goes_on()
    {
        CreateAdd();
        _services.Files.FailWritesUnder(_services.TaskFolder);
        await using var screen = await NativeScreen<AddActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var message = Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.taskeditor_message));
            Type(Field(activity, Resource.Id.taskeditor_title), "Buy milk");

            Tap(activity, Resource.Id.taskeditor_save);

            Assert.False(activity.IsFinishing);
            Assert.Equal("Buy milk", Field(activity, Resource.Id.taskeditor_title).Text);
            Assert.False(string.IsNullOrEmpty(message.Text));

            Type(Field(activity, Resource.Id.taskeditor_title), "Buy milk now");

            Assert.True(string.IsNullOrEmpty(message.Text));
        });
    }
}
