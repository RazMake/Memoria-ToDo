using System.IO;
using System.Text;
using System.Text.Json;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>
/// Task View's saved split: the right side's share of the width, in one small versioned JSON file on this device.
/// A share that can't be used means the first-open split, 0.32, with a Warning naming the file.
/// </summary>
[Unit]
public class SavedSplitTests
{
    private const string Folder = @"C:\Memoria\Device";
    private const string Path = Folder + @"\task-view-split.json";

    private readonly FakeFileSystem _files = new();
    private readonly InMemoryLogSink _log = new();

    private SavedSplit Create() => new(_files, Path, _log.CreateLogger());

    private void Save(string text) => _files.WriteFile(Path, Encoding.UTF8.GetBytes(text));

    private IReadOnlyList<LogEvent> Warnings() => _log.Events.Where(e => e.Level == LogEventLevel.Warning).ToList();

    [Fact]
    public void Starts_at_a_right_share_of_0_32_with_no_Warning_when_there_is_no_file()
    {
        Assert.Equal(0.32, Create().Read());
        Assert.Empty(Warnings());
    }

    [Fact]
    public void Reads_the_right_share_the_file_holds()
    {
        Save("""{"version":1,"rightShare":0.45}""");

        Assert.Equal(0.45, Create().Read());
        Assert.Empty(Warnings());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"version":2,"rightShare":0.45}""")]
    [InlineData("""{"rightShare":0.45}""")]
    [InlineData("""{"version":1}""")]
    [InlineData("""{"version":1,"rightShare":"0.45"}""")]
    [InlineData("""{"version":1,"rightShare":null}""")]
    [InlineData("""{"version":1,"rightShare":0}""")]
    [InlineData("""{"version":1,"rightShare":1}""")]
    [InlineData("""{"version":1,"rightShare":-0.2}""")]
    [InlineData("""{"version":1,"rightShare":1.5}""")]
    public void Starts_at_0_32_and_logs_a_Warning_naming_the_file_when_the_file_cannot_be_used(string text)
    {
        Save(text);

        Assert.Equal(0.32, Create().Read());
        Assert.Contains(Path, Assert.Single(Warnings()).RenderMessage());
    }

    [Fact]
    public void Starts_at_0_32_and_logs_a_Warning_naming_the_file_when_the_file_cannot_be_opened()
    {
        Save("""{"version":1,"rightShare":0.45}""");
        _files.FailReadsUnder(Folder);

        Assert.Equal(0.32, Create().Read());
        Assert.Contains(Path, Assert.Single(Warnings()).RenderMessage());
    }

    [Fact]
    public void Saves_the_share_as_versioned_JSON_in_the_device_folder()
    {
        Create().Write(0.41);

        using var document = JsonDocument.Parse(_files.ReadFile(Path));
        Assert.Equal(1, document.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(0.41, document.RootElement.GetProperty("rightShare").GetDouble());
        Assert.Equal(2, document.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public void Reads_back_the_share_it_saved_replacing_what_the_file_held()
    {
        Save("not json");
        var split = Create();

        split.Write(0.6);
        split.Write(0.27);

        Assert.Equal(0.27, split.Read());
        Assert.Empty(Warnings());
    }

    [Fact]
    public void A_failed_save_does_not_throw_logs_a_Warning_with_the_path_and_keeps_the_old_file()
    {
        Save("""{"version":1,"rightShare":0.45}""");
        _files.FailWritesUnder(Folder);
        var split = Create();

        split.Write(0.6);

        var warning = Assert.Single(Warnings());
        Assert.IsType<IOException>(warning.Exception);
        Assert.Contains(Path, warning.RenderMessage());
        _files.StopFailing();
        Assert.Equal(0.45, split.Read());
    }
}
