using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

[Unit, Collection(EntryServicesCollection.Name)]
public sealed class PhoneSettingBindingTests
{
    [Fact]
    public void applies_the_saved_direction_at_start_and_each_change_before_the_next_swipe()
    {
        var view = new CountingTaskViewScreen();
        var settings = new FakePhoneSettings { ResolveSwipesLeft = true };
        AppEntry.Connect(view, new CountingAddScreen(), settings, new InMemoryLogSink().CreateLogger());
        Assert.True(view.ResolveSwipesLeft);
        settings.ResolveSwipesLeft = false;
        settings.Notify();
        Assert.False(view.ResolveSwipesLeft);
    }
}
