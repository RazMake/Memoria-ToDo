using Memoria.ToDo.Android.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

[Unit]
public sealed class EditScreen_creating
{
    private readonly AddServices _services = new();

    private IEditScreen Create(bool nullTasks = false, bool nullContacts = false, bool nullTagColors = false, bool nullTime = false,
        bool nullOpener = false, bool nullLogger = false) =>
        EditScreen.Create(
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
}
