using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.McpBridge.Tests;

/// <summary>
/// The one-instance signal's name and its read-only check, which the app and its bridge share through
/// <c>OneInstanceSignal</c>. The check against real Windows semaphores is in <c>OneInstanceSignalIntegrationTests</c>.
/// </summary>
[Unit]
public class OneInstanceSignalTests
{
    [Fact]
    public void The_apps_signal_name_is_its_product_name_followed_by_OneInstance()
    {
        Assert.Equal($"{AppName.Value}.OneInstance", OneInstanceSignal.AppSignalName);
    }

    [Fact]
    public void Scopes_a_name_to_the_signed_in_session()
    {
        Assert.Equal(@"Local\Some.Signal", OneInstanceSignal.ScopedName("Some.Signal"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Refuses_a_blank_name_for_the_scoped_name_and_the_check(string blank)
    {
        Assert.Throws<ArgumentException>(() => OneInstanceSignal.ScopedName(blank));
        Assert.Throws<ArgumentException>(() => OneInstanceSignal.IsClaimed(blank));
    }

    [Fact]
    public void Refuses_a_missing_name_for_the_scoped_name_and_the_check()
    {
        Assert.Throws<ArgumentNullException>(() => OneInstanceSignal.ScopedName(null!));
        Assert.Throws<ArgumentNullException>(() => OneInstanceSignal.IsClaimed(null!));
    }
}
