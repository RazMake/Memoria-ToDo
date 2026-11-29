using Memoria.ToDo.Android.Configure;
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
        var settings = new PhoneSettings { ResolveSwipesLeft = true };
        AppEntry.Connect(view, new CountingAddScreen(), settings, new InMemoryLogSink().CreateLogger());
        Assert.True(view.ResolveSwipesLeft);
        settings.ResolveSwipesLeft = false;
        settings.Notify();
        Assert.False(view.ResolveSwipesLeft);
    }

    private sealed class PhoneSettings : IPhoneSettings
    {
        public bool ResolveSwipesLeft { get; set; }
        public event EventHandler? Changed;
        public void Notify() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
