using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Desktop.McpBridge.Tests;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// Settings copied from an older version still start the app's own program with <c>--mcp</c>. It tells the user to copy the
/// new connection lines from Configure's Examples dialog, on standard error, and ends with code 1.
/// </summary>
public static class LegacyMcpBridgeTests
{
    [Unit]
    public sealed class Message
    {
        [Fact]
        public void Ends_with_code_1()
        {
            Assert.Equal(1, LegacyMcpBridge.Run(new StringWriter()));
        }

        [Fact]
        public void Tells_the_user_to_copy_the_new_connection_lines_from_Configures_Examples_dialog()
        {
            var error = new StringWriter();

            LegacyMcpBridge.Run(error);

            Assert.Contains("Configure", error.ToString());
            Assert.Contains("Examples", error.ToString());
        }
    }

    /// <summary>The real app program, as an old assistant setting starts it. It needs the real app not to run, so it can tell whether the start claimed the one-instance signal.</summary>
    [Integration]
    public sealed class Process
    {
        [Fact]
        public async Task The_real_program_started_with_mcp_writes_the_message_to_standard_error_and_ends_with_code_1_without_claiming_the_one_instance()
        {
            RealBridge.RequireTheRealAppNotRunning();
            var program = RealBridge.Start(Path.Combine(AppContext.BaseDirectory, "Memoria.ToDo.Desktop.App.exe"), "--mcp");
            try
            {
                await RealBridge.ExitsAsync(program, 1);

                var error = await program.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
                Assert.Contains("Configure", error);
                Assert.Contains("Examples", error);
                Assert.Equal(string.Empty, await program.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
                Assert.False(OneInstanceSignal.IsClaimed(OneInstanceSignal.AppSignalName));
            }
            finally
            {
                RealBridge.Stop(program);
            }
        }
    }
}
