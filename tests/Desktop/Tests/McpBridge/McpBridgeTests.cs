using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.McpBridge.Tests;

/// <summary>
/// The standalone bridge an AI assistant starts, through <c>McpBridge</c>: it copies standard input and output to and
/// from the app's pipe, and when there's no pipe it fails fast. It never starts the app, ends at once when the app
/// isn't running, retries for at most 2 seconds when the app runs, and writes its failure to standard error before
/// it ends with code 1. The app, the pipe, the streams, and the clock are fakes, so no process or pipe is started.
/// </summary>
[Unit]
public class McpBridgeTests
{
    private const string Prefix = "Memoria ToDo's MCP bridge failed:";
    private const string NotRunning = "Memoria ToDo isn't running. Start it, then restart this MCP server.";
    private const string NotLettingIn =
        "Memoria ToDo is running but isn't letting AI assistants in. Turn on AI assistant access in its Configure window, or read there why it's off. If the app has just started, restart this MCP server in a moment.";

    private static readonly TimeSpan TwoSeconds = TimeSpan.FromSeconds(2);

    private readonly FakeBridgeApp _app = new();
    private readonly FakeBridgePipe _pipe = new();

    private BridgeRun Run() => new(_app, _pipe);

    public class When_the_pipe_exists : McpBridgeTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Connects_at_once_whether_or_not_the_app_is_seen_running(bool running)
        {
            _app.Running = running;
            _pipe.Appear(out var app);
            var run = Run();

            run.Start();
            await run.Pipe.Connected.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

            Assert.Equal(1, _pipe.Attempts);
            run.AssistantWrites.CompleteWriting();
            Assert.Equal(0, await run.ExitCodeAsync());
            app.Dispose();
        }

        [Fact]
        public async Task Copies_what_the_assistant_writes_to_the_pipe_unchanged()
        {
            _pipe.Appear(out var app);
            var run = Run();
            run.Start();
            const string line = "{\"jsonrpc\":\"2.0\",\"method\":\"ping\",\"note\":\"é ✓\"}\r\n";

            run.AssistantWrites.WriteText(line);

            var expected = System.Text.Encoding.UTF8.GetBytes(line);
            Assert.Equal(expected, await app.ReadExactlyAsync(expected.Length));
            run.AssistantWrites.CompleteWriting();
            await run.ExitCodeAsync();
        }

        [Fact]
        public async Task Copies_what_the_app_writes_to_its_standard_output_unchanged()
        {
            _pipe.Appear(out var app);
            var run = Run();
            run.Start();
            byte[] reply = [0x7B, 0xC3, 0xA9, 0xFF, 0x00, 0x0D, 0x0A, 0x7D];

            app.Write(reply, 0, reply.Length);

            Assert.Equal(reply, await run.AssistantReads.ReadExactlyAsync(reply.Length));
            run.AssistantWrites.CompleteWriting();
            await run.ExitCodeAsync();
        }

        [Fact]
        public async Task Copies_both_ways_at_once()
        {
            _pipe.Appear(out var app);
            var run = Run();
            run.Start();

            run.AssistantWrites.WriteText("request\n");
            app.WriteText("response\n");

            Assert.Equal("request\n", System.Text.Encoding.UTF8.GetString(await app.ReadExactlyAsync(8)));
            Assert.Equal("response\n", System.Text.Encoding.UTF8.GetString(await run.AssistantReads.ReadExactlyAsync(9)));
            run.AssistantWrites.CompleteWriting();
            await run.ExitCodeAsync();
        }

        [Fact]
        public async Task Ends_with_zero_and_closes_the_pipe_when_the_assistant_closes_its_input()
        {
            _pipe.Appear(out var app);
            var run = Run();
            run.Start();

            run.AssistantWrites.CompleteWriting();

            Assert.Equal(0, await run.ExitCodeAsync());
            Assert.Equal(string.Empty, await app.ReadToEndAsync());
            Assert.Equal(string.Empty, run.Error);
        }

        [Fact]
        public async Task Ends_with_zero_when_the_app_closes_the_pipe_though_the_assistants_input_stays_open()
        {
            _pipe.Appear(out var app);
            var run = Run();
            run.Start();
            app.WriteText("last\n");
            await run.AssistantReads.ReadExactlyAsync(5);

            app.Dispose();

            Assert.Equal(0, await run.ExitCodeAsync());
            Assert.Equal(string.Empty, run.Error);
        }
    }

    public class When_there_is_no_pipe_and_the_app_does_not_run : McpBridgeTests
    {
        [Fact]
        public async Task Fails_with_code_1_after_one_try_without_waiting_for_the_clock()
        {
            _app.Running = false;
            var run = Run();

            run.Start();

            Assert.Equal(1, await run.ExitCodeAsync());
            Assert.Equal(1, _pipe.Attempts);
        }

        [Fact]
        public async Task Tells_the_user_on_standard_error_that_the_app_isnt_running_and_to_start_it_then_restart_the_MCP_server()
        {
            _app.Running = false;
            var run = Run();

            run.Start();
            await run.ExitCodeAsync();

            Assert.StartsWith(Prefix, run.Error);
            Assert.Contains(NotRunning, run.Error);
        }
    }

    public class When_there_is_no_pipe_and_the_app_runs : McpBridgeTests
    {
        public When_there_is_no_pipe_and_the_app_runs() => _app.Running = true;

        [Fact]
        public async Task Retries_while_it_waits_and_connects_when_the_pipe_appears_within_2_seconds()
        {
            var run = Run();
            run.Start();
            await run.ElapseAsync(TimeSpan.FromMilliseconds(500));
            Assert.False(run.Ended);

            _pipe.Appear(out var app);
            await run.ElapseUntilAsync(run.Pipe.Connected, TimeSpan.FromSeconds(1));
            run.AssistantWrites.WriteText("up\n");

            Assert.Equal("up\n", System.Text.Encoding.UTF8.GetString(await app.ReadExactlyAsync(3)));
            Assert.True(_pipe.Attempts > 1, "The bridge should have tried again while it waited.");
            run.AssistantWrites.CompleteWriting();
            Assert.Equal(0, await run.ExitCodeAsync());
            Assert.Equal(string.Empty, run.Error);
        }

        [Fact]
        public async Task Is_still_waiting_a_second_in_and_fails_with_code_1_by_the_end_of_the_2_seconds()
        {
            var run = Run();
            run.Start();
            await run.ElapseAsync(TimeSpan.FromSeconds(1));
            Assert.False(run.Ended);

            await run.ElapseUntilEndedAsync(TwoSeconds - TimeSpan.FromSeconds(1) + TimeSpan.FromMilliseconds(200));

            Assert.Equal(1, await run.ExitCodeAsync());
        }

        [Fact]
        public async Task Tells_the_user_on_standard_error_that_the_app_is_running_but_isnt_letting_AI_assistants_in()
        {
            var run = Run();
            run.Start();

            await run.ElapseUntilEndedAsync(TwoSeconds + TimeSpan.FromMilliseconds(200));

            await run.ExitCodeAsync();
            Assert.StartsWith(Prefix, run.Error);
            Assert.Contains(NotLettingIn, run.Error);
        }
    }

    public class When_the_pipe_cannot_be_used : McpBridgeTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Fails_at_once_with_code_1_and_the_reason_on_standard_error_whether_or_not_the_app_runs(bool running)
        {
            _app.Running = running;
            _pipe.Fails = new UnauthorizedAccessException("The pipe belongs to another user.");
            var run = Run();

            run.Start();

            Assert.Equal(1, await run.ExitCodeAsync());
            Assert.StartsWith(Prefix, run.Error);
            Assert.Contains("The pipe belongs to another user.", run.Error);
            Assert.Equal(1, _pipe.Attempts);
        }
    }
}
