using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.Platform.Tests;

/// <summary>The desktop's messages for the failures every store call can throw.</summary>
[Unit]
public class DesktopStoreFailuresTests
{
    [Fact]
    public void Tells_the_user_to_choose_a_repository_folder_when_there_is_none()
    {
        Assert.Equal(
            "There is no repository folder yet. Open Configure and choose one.",
            DesktopStoreFailures.MessageOf(new NoRepositoryFolderException()));
    }
}
