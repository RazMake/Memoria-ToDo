using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.McpBridge.Tests;

/// <summary>
/// The one-instance signal's read-only check against real Windows semaphores, through <c>OneInstanceSignal</c>.
/// Every check uses its own unique name, never the app's.
/// </summary>
[Integration]
public class OneInstanceSignalIntegrationTests
{
    private static string UniqueName() => $"Memoria.ToDo.Tests.{Guid.NewGuid():N}";

    [Fact]
    public void Finds_no_claim_when_nothing_holds_the_name()
    {
        Assert.False(OneInstanceSignal.IsClaimed(UniqueName()));
    }

    [Fact]
    public void Finds_the_claim_while_a_semaphore_of_the_scoped_name_exists_and_not_after_it_is_gone()
    {
        var name = UniqueName();
        var semaphore = new Semaphore(0, 1, OneInstanceSignal.ScopedName(name));
        try
        {
            Assert.True(OneInstanceSignal.IsClaimed(name));
        }
        finally
        {
            semaphore.Dispose();
        }

        Assert.False(OneInstanceSignal.IsClaimed(name));
    }

    [Fact]
    public void Looking_never_changes_the_semaphores_count()
    {
        var name = UniqueName();
        using var semaphore = new Semaphore(1, 2, OneInstanceSignal.ScopedName(name));

        Assert.True(OneInstanceSignal.IsClaimed(name));
        Assert.True(OneInstanceSignal.IsClaimed(name));

        Assert.True(semaphore.WaitOne(0), "The count should still be 1.");
        Assert.False(semaphore.WaitOne(0), "Looking must not have added to the count.");
    }
}
