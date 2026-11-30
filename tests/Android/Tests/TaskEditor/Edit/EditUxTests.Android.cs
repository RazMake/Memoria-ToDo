using Android.Widget;
using Google.Android.Material.AppBar;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Edit;

[UX("Edit"), Collection(NativeScreenCollection.Name)]
public sealed class EditUxTests
{
    [Fact]
    public async Task edits_a_saved_task_with_the_shared_fields_and_saves_without_a_clear_command()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        await MainThread.InvokeOnMainThreadAsync(() =>
            EditScreen.Create(services.Tasks, services.Contacts, services.TagColors, services.Time,
                new RecordingScreenOpener(), services.Log.CreateLogger()).Show(task));
        await using var screen = await NativeScreen<EditActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var title = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.taskeditor_title));
            Assert.Equal("Original", title.Text);
            title.Text = "Edited on phone";
            var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.taskeditor_toolbar));
            Assert.Null(toolbar.Menu!.FindItem(Resource.Id.taskeditor_clear));
            Assert.True(toolbar.Menu.PerformIdentifierAction(Resource.Id.taskeditor_save, 0));
            Assert.Equal("Edited on phone", services.Tasks.All.Single().Title);
            Assert.Equal(task.Id, services.Tasks.All.Single().Id);
        });
    }
}
