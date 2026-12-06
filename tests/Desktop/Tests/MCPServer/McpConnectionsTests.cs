using System.Text.Json;
using System.Text.RegularExpressions;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.MCPServer.Tests;

/// <summary>The copy-ready connection lines Configure shows for each assistant, and the checks Create makes of its arguments.</summary>
[Unit]
public partial class McpConnectionsTests
{
    private static string Escaped(string path) => path.Replace("\\", "\\\\", StringComparison.Ordinal);

    private static bool HoldsBridgePath(string text) =>
        text.Contains(McpHarness.BridgePath, StringComparison.Ordinal) || text.Contains(Escaped(McpHarness.BridgePath), StringComparison.Ordinal);

    [Fact]
    public void Offers_one_line_each_for_VS_Code_GitHub_Copilot_CLI_Claude_Desktop_Claude_Code_and_Codex_in_that_order()
    {
        var app = new McpHarness();

        var assistants = app.Server.Connections.Select(connection => connection.Assistant).ToList();

        Assert.Equal(5, assistants.Count);
        Assert.Contains("VS Code", assistants[0]);
        Assert.Contains("GitHub Copilot CLI", assistants[1]);
        Assert.Contains("Claude Desktop", assistants[2]);
        Assert.Contains("Claude Code", assistants[3]);
        Assert.Contains("Codex", assistants[4]);
    }

    [Fact]
    public void The_GitHub_Copilot_CLI_text_is_the_command_that_adds_the_bridge_with_a_quoted_path()
    {
        var app = new McpHarness();
        var other = app.Create(bridgePath: @"D:\Other place\Memoria.ToDo.Desktop.App.exe");

        var text = other.Connections.Single(connection => connection.Assistant == "GitHub Copilot CLI").Text;

        Assert.Equal(@"copilot mcp add memoria-todo -- ""D:\\Other place\\Memoria.ToDo.Desktop.App.exe""", text);
    }

    [Fact]
    public void Every_line_holds_the_path_of_the_bridge_and_gives_it_no_argument()
    {
        var app = new McpHarness();

        Assert.All(app.Server.Connections, connection =>
        {
            Assert.True(HoldsBridgePath(connection.Text), $"{connection.Assistant}: {connection.Text}");
            Assert.DoesNotContain("--mcp", connection.Text);
        });
    }

    [Fact]
    public void The_VS_Code_text_is_one_JSON_document_that_runs_the_bridge_over_stdio_without_arguments()
    {
        var app = new McpHarness();

        using var document = JsonDocument.Parse(TextOf(app, "VS Code"));

        var server = document.RootElement.GetProperty("servers").EnumerateObject().Single().Value;
        Assert.Equal("stdio", server.GetProperty("type").GetString());
        Assert.Equal(McpHarness.BridgePath, server.GetProperty("command").GetString());
        Assert.False(server.TryGetProperty("args", out _));
    }

    [Fact]
    public void The_Claude_Desktop_text_is_one_JSON_document_that_runs_the_bridge_without_arguments()
    {
        var app = new McpHarness();

        using var document = JsonDocument.Parse(TextOf(app, "Claude Desktop"));

        var server = document.RootElement.GetProperty("mcpServers").EnumerateObject().Single().Value;
        Assert.Equal(McpHarness.BridgePath, server.GetProperty("command").GetString());
        Assert.False(server.TryGetProperty("args", out _));
    }

    [Fact]
    public void The_Claude_Code_text_is_a_single_command_that_adds_the_bridge_with_a_quoted_path()
    {
        var app = new McpHarness();
        var other = app.Create(bridgePath: @"D:\Other place\Memoria.ToDo.Desktop.App.exe");

        var text = other.Connections.Single(connection => connection.Assistant == "Claude Code").Text.Trim();

        Assert.Equal(@"claude mcp add memoria-todo -- ""D:\\Other place\\Memoria.ToDo.Desktop.App.exe""", text);
    }

    [Fact]
    public void The_Codex_text_sets_the_bridge_as_the_command_without_arguments()
    {
        var app = new McpHarness();

        var lines = TextOf(app, "Codex").Split('\n').Select(line => line.Trim()).ToList();

        Assert.Contains("[mcp_servers.memoria-todo]", lines);
        Assert.Contains($@"command = ""{Escaped(McpHarness.BridgePath)}""", lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("args", StringComparison.Ordinal));
    }

    [Fact]
    public void The_Codex_text_has_only_table_headers_key_value_lines_and_blank_lines()
    {
        var app = new McpHarness();

        var lines = TextOf(app, "Codex").Split('\n').Select(line => line.Trim()).ToList();

        Assert.Contains(lines, line => TomlTable().IsMatch(line));
        Assert.All(lines, line => Assert.True(
            line.Length == 0 || TomlTable().IsMatch(line) || TomlPair().IsMatch(line), $"Not TOML: {line}"));
    }

    [GeneratedRegex(@"^\[[A-Za-z0-9_.\-]+\]$")]
    private static partial Regex TomlTable();

    [GeneratedRegex(@"^[A-Za-z0-9_\-]+\s*=\s*\S.*$")]
    private static partial Regex TomlPair();

    private static string TextOf(McpHarness app, string assistant) =>
        app.Server.Connections.Single(connection => connection.Assistant.Contains(assistant, StringComparison.Ordinal)).Text;

    [Fact]
    public void Follows_the_bridge_path_it_was_given()
    {
        var app = new McpHarness();
        var other = app.Create(bridgePath: @"D:\Other place\Memoria.ToDo.Desktop.App.exe");

        Assert.All(other.Connections, connection => Assert.Contains("Other place", connection.Text));
        Assert.All(other.Connections, connection => Assert.DoesNotContain("Apps", connection.Text));
    }

    [Fact]
    public void Gives_the_same_lines_every_time()
    {
        var app = new McpHarness();

        Assert.Equal(app.Server.Connections, app.Server.Connections);
    }

    [Fact]
    public void Create_refuses_a_relative_device_folder()
    {
        var app = new McpHarness();

        Assert.Throws<ArgumentException>(() => app.Create(deviceFolder: @"relative\device"));
    }

    [Fact]
    public void Create_refuses_a_relative_bridge_path()
    {
        var app = new McpHarness();

        Assert.Throws<ArgumentException>(() => app.Create(bridgePath: @"relative\app.exe"));
    }

    [Fact]
    public void Create_refuses_an_empty_pipe_name()
    {
        var app = new McpHarness();

        Assert.ThrowsAny<ArgumentException>(() => McpServer.Create(
            app.Tasks, app.Direct, app.TagColors, app.TagOrder, app.Settings, app.Contacts, app.Sync, app.Updates, app.StartWithWindows,
            app.Logs, app.Files, McpHarness.DeviceFolder, "", McpHarness.BridgePath, app.Time, app.Log.CreateLogger()));
    }

    [Fact]
    public void Create_refuses_a_missing_logger()
    {
        var app = new McpHarness();

        var failure = Assert.Throws<ArgumentNullException>(() => McpServer.Create(
            app.Tasks, app.Direct, app.TagColors, app.TagOrder, app.Settings, app.Contacts, app.Sync, app.Updates, app.StartWithWindows,
            app.Logs, app.Files, McpHarness.DeviceFolder, app.PipeName, McpHarness.BridgePath, app.Time, null!));

        Assert.Equal("logger", failure.ParamName);
    }

    [Fact]
    public void Create_refuses_a_missing_task_module()
    {
        var app = new McpHarness();

        var failure = Assert.Throws<ArgumentNullException>(() => McpServer.Create(
            null!, app.Direct, app.TagColors, app.TagOrder, app.Settings, app.Contacts, app.Sync, app.Updates, app.StartWithWindows,
            app.Logs, app.Files, McpHarness.DeviceFolder, app.PipeName, McpHarness.BridgePath, app.Time, app.Log.CreateLogger()));

        Assert.Equal("tasks", failure.ParamName);
    }

    [Fact]
    public void Create_refuses_missing_direct_task_changes()
    {
        var app = new McpHarness();

        var failure = Assert.Throws<ArgumentNullException>(() => McpServer.Create(
            app.Tasks, null!, app.TagColors, app.TagOrder, app.Settings, app.Contacts, app.Sync, app.Updates, app.StartWithWindows,
            app.Logs, app.Files, McpHarness.DeviceFolder, app.PipeName, McpHarness.BridgePath, app.Time, app.Log.CreateLogger()));

        Assert.Equal("direct", failure.ParamName);
    }
}
