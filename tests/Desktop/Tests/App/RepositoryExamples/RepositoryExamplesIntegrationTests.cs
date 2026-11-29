using Memoria.ToDo.Shared.Sync.Tests.Integration;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The examples through the real Sync: a clone of an empty bare repository over the test SSH server, with the writer as the clone's
/// preparation step, then the first sync. The world, its server, and the bare repository are Sync's own integration helpers, compiled into this project.
/// </summary>
[Integration]
public sealed class RepositoryExamplesIntegrationTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task A_clone_of_an_empty_repository_pushes_the_examples_in_its_first_sync_commit()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var device = world.AddDevice("desktop");
            var bundle = ExampleBundle.Read();
            var writer = new RepositoryExamples(device.Files, device.Store.Synchronization.Files, device.Contacts.Files, bundle, Serilog.Core.Logger.None);
            var added = false;

            await device.ConnectAsync(ct, async (folder, token) => added = await writer.AddIfEmptyAsync(folder, token));
            var status = await device.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.True(added, "The empty clone didn't get examples.");
            Assert.Null(status.Failure);
            Assert.NotEmpty(bundle);
            Assert.All(bundle, file => Assert.Equal(file.Value, world.Origin.ReadBytesOnMain(file.Key)));
            Assert.NotNull(world.Origin.ReadOnMain("settings.json")); // The first sync's own settings initialization, beside the examples.
            Assert.NotEmpty(device.Store.All);
            Assert.NotNull(device.Contacts.Contacts.Me);
        });
    }
}
