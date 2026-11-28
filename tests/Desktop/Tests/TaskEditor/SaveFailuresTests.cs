using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

[Unit]
public class SaveFailuresTests
{
    [Fact]
    public void A_missing_repository_folder_says_to_choose_one_in_Configure()
    {
        Assert.Equal(
            "There is no repository folder yet. Open Configure, choose a repository folder, then save again.",
            SaveFailures.MessageOf(new NoRepositoryFolderException()));
    }
}
