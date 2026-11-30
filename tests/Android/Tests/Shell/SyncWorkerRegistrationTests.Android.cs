using AndroidX.Work;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// WorkManager starts a worker by the class name it has stored with the work, and the name must survive updates, so it is
/// fixed. Runs only in the Android test app.
/// </summary>
[Integration]
public sealed class SyncWorker_registration
{
    private const string RegisteredName = "memoria.todo.shell.SyncWorker";

    [Fact]
    public void is_found_by_its_registered_name_as_a_workmanager_worker()
    {
        var worker = Java.Lang.Class.ForName(RegisteredName);

        Assert.NotNull(worker);
        Assert.True(Java.Lang.Class.FromType(typeof(ListenableWorker)).IsAssignableFrom(worker));
    }
}
