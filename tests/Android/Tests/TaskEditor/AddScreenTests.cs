using Memoria.ToDo.Android.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

[Unit]
public sealed class AddScreen_creating_and_showing
{
    private const string AddActivity = "memoria.todo.taskeditor.AddActivity";

    private readonly AddServices _services = new();

    private IAddScreen Create(bool nullTasks = false, bool nullContacts = false, bool nullTagColors = false, bool nullTime = false,
        bool nullOpener = false, bool nullLogger = false) =>
        AddScreen.Create(
            nullTasks ? null! : _services.Tasks,
            nullContacts ? null! : _services.Contacts,
            nullTagColors ? null! : _services.TagColors,
            nullTime ? null! : _services.Time,
            nullOpener ? null! : new RecordingScreenOpener(),
            nullLogger ? null! : _services.Log.CreateLogger());

    [Fact]
    public void rejects_null_tasks()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullTasks: true));
    }

    [Fact]
    public void rejects_null_contacts()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullContacts: true));
    }

    [Fact]
    public void rejects_null_tag_colors()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullTagColors: true));
    }

    [Fact]
    public void rejects_a_null_time_provider()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullTime: true));
    }

    [Fact]
    public void rejects_a_null_opener()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullOpener: true));
    }

    [Fact]
    public void rejects_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => Create(nullLogger: true));
    }

    [Fact]
    public void opens_the_add_activity_once_per_show()
    {
        var opener = new RecordingScreenOpener();
        var screen = AddScreen.Create(_services.Tasks, _services.Contacts, _services.TagColors, _services.Time, opener, _services.Log.CreateLogger());

        screen.Show();
        Assert.Equal([AddActivity], opener.Opened);

        screen.Show();
        Assert.Equal([AddActivity, AddActivity], opener.Opened);
    }

    [Fact]
    public void writes_nothing_at_information_or_above()
    {
        AddScreen.Create(_services.Tasks, _services.Contacts, _services.TagColors, _services.Time, new RecordingScreenOpener(), _services.Log.CreateLogger()).Show();

        _services.Log.Events.AssertNothingAtInformationOrAbove();
    }
}
