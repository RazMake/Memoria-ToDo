using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests.Integration;

/// <summary>The preparation step of a clone, against a real clone from the test SSH server.</summary>
[Integration]
public sealed class PreparedCloneIntegrationTests
{
    [Fact]
    public async Task A_real_clone_is_prepared_before_it_is_selected_and_is_selected_afterwards()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a");
            string? preparedFolder = null;
            var clonedBeforeSelecting = false;
            string? selectedWhilePreparing = "not seen";

            await a.ConnectAsync(ct, (folder, _) =>
            {
                preparedFolder = folder;
                clonedBeforeSelecting = Directory.Exists(Path.Combine(folder, ".git"));
                selectedWhilePreparing = a.Repository.Folder;
                return Task.CompletedTask;
            });

            Assert.Equal(a.CloneFolder, preparedFolder);
            Assert.True(clonedBeforeSelecting);
            Assert.Null(selectedWhilePreparing);
            Assert.Equal(a.CloneFolder, a.Repository.Folder);
            Assert.Equal(a.CloneFolder, a.Sync.Setup.State.RepositoryFolder);
        });
    }

    [Fact]
    public async Task A_failed_preparation_leaves_the_real_clone_on_disk_and_unselected()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a");
            var failure = new IOException("Carrying the tasks failed.");

            var thrown = await Assert.ThrowsAsync<IOException>(() => a.ConnectAsync(ct, (_, _) => Task.FromException(failure)));

            Assert.Same(failure, thrown);
            Assert.True(Directory.Exists(Path.Combine(a.CloneFolder, ".git")));
            Assert.Null(a.Repository.Folder);
            Assert.Null(a.Sync.Setup.State.RepositoryFolder);
            Assert.False(a.Sync.Setup.State.IsConfigured);
        });
    }
}
