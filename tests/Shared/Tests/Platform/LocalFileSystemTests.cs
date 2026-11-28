using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Platform.Tests;

/// <summary>What LocalFileSystem promises beyond the file system contract: it asks the directory identity for the containment check. Its file calls run in the desktop's integration tests.</summary>
[Unit]
public sealed class LocalFileSystemTests
{
    [Fact]
    public void Refuses_to_be_made_without_a_directory_identity()
    {
        Assert.Throws<ArgumentNullException>(() => new LocalFileSystem(null!));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Answers_the_containment_check_with_what_the_directory_identity_answers(bool answer)
    {
        var files = new LocalFileSystem(new StubIdentity((_, _) => answer));

        Assert.Equal(answer, files.IsSameOrDescendantDirectory("/a/b", "/a"));
    }

    [Fact]
    public void Asks_the_directory_identity_with_the_directory_first_and_the_ancestor_second()
    {
        var asked = new List<(string Directory, string Ancestor)>();
        var files = new LocalFileSystem(new StubIdentity((directory, ancestor) =>
        {
            asked.Add((directory, ancestor));
            return true;
        }));

        files.IsSameOrDescendantDirectory("/a/b", "/a");

        Assert.Equal([("/a/b", "/a")], asked);
    }

    [Fact]
    public void Fails_with_the_exception_the_directory_identity_throws()
    {
        var files = new LocalFileSystem(new StubIdentity((_, _) => throw new UnauthorizedAccessException("denied")));

        var failure = Assert.Throws<UnauthorizedAccessException>(() => files.IsSameOrDescendantDirectory("/a/b", "/a"));

        Assert.Equal("denied", failure.Message);
    }

    private sealed class StubIdentity(Func<string, string, bool> answer) : IDirectoryIdentity
    {
        public bool IsSameOrDescendant(string directory, string ancestor) => answer(directory, ancestor);
    }
}
