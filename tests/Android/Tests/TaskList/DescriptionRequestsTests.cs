using System.Text;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>
/// The rule the description web view applies to each request it is asked to answer: the page's own load is left to
/// Android, and a request for a clone image is answered by the shared page images. Everything else is "404 Not Found".
/// Files are in the shared fake file system and the paths are judged by Tasks' real file rules.
/// </summary>
[Unit]
public sealed class DescriptionRequests_answering
{
    private const string TaskId = "0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b";
    private const string Host = "https://memoria-clone.invalid";
    private static readonly byte[] Bytes = Encoding.ASCII.GetBytes("a picture");

    private readonly FakeFileSystem _files = new();
    private readonly string _clone = Path.GetFullPath("clone");
    private readonly DescriptionRequests _requests;

    public DescriptionRequests_answering()
    {
        var rules = TestTaskStore.Create(_files, new FakeImageEncoder(), new FakeTimeProvider(), Path.GetFullPath("device")).Synchronization.Files;
        _requests = new DescriptionRequests(
            new PageImages(_files, rules, [_clone], new InMemoryLogSink().CreateLogger()), new Uri(Host + "/"));
    }

    private void Image(string file) =>
        _files.WriteFile(Path.Combine(_clone, "images", TaskId, file), Bytes);

    private static string ImagePath(string file) => $"/images/{TaskId}/{file}";

    private PageImage? Get(string address, bool forMainFrame = false) => _requests.Answer("GET", address, forMainFrame);

    private static void AssertNotFound(PageImage? answer) => Assert.Equal(new PageImage(404, null, null), answer);

    [Fact]
    public void serves_an_existing_clone_image_with_its_type_and_bytes()
    {
        Image("a.png");

        var answer = Assert.NotNull(Get(Host + ImagePath("a.png")));

        Assert.Equal(200, answer.Status);
        Assert.Equal("image/png", answer.ContentType);
        Assert.Equal(Bytes, answer.Content);
    }

    [Fact]
    public void answers_a_missing_clone_image_with_not_found()
    {
        AssertNotFound(Get(Host + ImagePath("missing.png")));
    }

    [Fact]
    public void answers_a_failed_read_with_server_error()
    {
        Image("a.png");
        _files.FailReadsUnder(_clone, new IOException("Disk gone."));

        var answer = Assert.NotNull(Get(Host + ImagePath("a.png")));

        Assert.Equal(500, answer.Status);
        Assert.Null(answer.Content);
    }

    [Theory]
    [InlineData("data:text/html;charset=utf-8;base64,PGh0bWw+PC9odG1sPg==")]
    [InlineData(Host + "/images/0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b/a.png")]
    public void leaves_the_main_frame_request_to_android(string address)
    {
        Image("a.png");

        Assert.Null(Get(address, forMainFrame: true));
    }

    [Fact]
    public void answers_a_data_request_that_is_not_the_main_frame_with_not_found()
    {
        AssertNotFound(Get("data:text/html;charset=utf-8;base64,PGh0bWw+PC9odG1sPg=="));
    }

    [Theory]
    [InlineData("?v=1")]
    [InlineData("#x")]
    public void answers_an_existing_image_address_with_a_query_or_fragment_with_not_found(string suffix)
    {
        Image("a.png");

        AssertNotFound(Get(Host + ImagePath("a.png") + suffix));
    }

    [Theory]
    [InlineData("https://MEMORIA-CLONE.invalid")]
    [InlineData("https://memoria-clone.invalid:443")]
    public void answers_an_existing_image_path_on_the_clone_host_spelled_another_way_with_not_found(string origin)
    {
        Image("a.png");

        AssertNotFound(Get(origin + ImagePath("a.png")));
    }

    [Theory]
    [InlineData("https://other.invalid")]
    [InlineData("http://memoria-clone.invalid")]
    [InlineData("https://memoria-clone.invalid:8443")]
    public void answers_an_existing_image_path_on_another_host_scheme_or_port_with_not_found(string origin)
    {
        Image("a.png");

        AssertNotFound(Get(origin + ImagePath("a.png")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("images/0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b/a.png")]
    [InlineData("/images/0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b/a.png")]
    public void answers_an_address_that_is_not_absolute_with_not_found(string address)
    {
        Image("a.png");

        AssertNotFound(Get(address));
    }

    [Fact]
    public void passes_the_path_undecoded_so_an_escaped_name_is_not_found()
    {
        Image("a-b.png");

        AssertNotFound(Get(Host + ImagePath("a%2Db.png")));
    }

    [Fact]
    public void answers_a_request_that_is_not_a_get_with_not_found()
    {
        Image("a.png");

        AssertNotFound(_requests.Answer("POST", Host + ImagePath("a.png"), forMainFrame: false));
    }

    [Fact]
    public void rejects_a_null_method_or_address()
    {
        Assert.Throws<ArgumentNullException>(() => _requests.Answer(null!, Host + ImagePath("a.png"), false));
        Assert.Throws<ArgumentNullException>(() => _requests.Answer("GET", null!, false));
    }
}

[Unit]
public sealed class DescriptionRequests_creating
{
    private readonly PageImages _images;

    public DescriptionRequests_creating()
    {
        var files = new FakeFileSystem();
        var rules = TestTaskStore.Create(files, new FakeImageEncoder(), new FakeTimeProvider(), Path.GetFullPath("device")).Synchronization.Files;
        _images = new PageImages(files, rules, [Path.GetFullPath("clone")], new InMemoryLogSink().CreateLogger());
    }

    [Fact]
    public void rejects_null_images()
    {
        Assert.Throws<ArgumentNullException>(() => new DescriptionRequests(null!, new Uri("https://memoria-clone.invalid/")));
    }

    [Fact]
    public void rejects_a_null_address()
    {
        Assert.Throws<ArgumentNullException>(() => new DescriptionRequests(_images, null!));
    }

    [Fact]
    public void rejects_a_relative_address()
    {
        Assert.Throws<ArgumentException>(() => new DescriptionRequests(_images, new Uri("images/", UriKind.Relative)));
    }
}
