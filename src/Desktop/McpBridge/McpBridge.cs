namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>
/// The standalone bridge an AI assistant starts: it copies the assistant's standard input to the app's pipe and the
/// pipe to standard output, byte for byte. It never starts the app. It connects at once when the pipe exists, ends at
/// once when the app isn't running, and waits at most 2 seconds for the pipe when the app runs. A failure goes to
/// standard error, with exit code 1.
/// </summary>
internal sealed class McpBridge(IBridgeApp app, IBridgePipe pipe, TimeProvider time)
{
    private const string Prefix = "Memoria ToDo's MCP bridge failed: ";
    private const string NotRunning = "Memoria ToDo isn't running. Start it, then restart this MCP server.";
    private const string NotLettingIn =
        "Memoria ToDo is running but isn't letting AI assistants in. Turn on AI assistant access in its Configure window, or read there why it's off. If the app has just started, restart this MCP server in a moment.";
    private const int BufferSize = 16 * 1024;

    private static readonly TimeSpan PipeWait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Runs until the assistant closes <paramref name="input"/> or the app closes the pipe, and returns 0; or until a
    /// failure, which it writes to <paramref name="error"/>, and returns 1.
    /// </summary>
    public async Task<int> RunAsync(Stream input, Stream output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        try
        {
            var connection = await ConnectAsync(cancellationToken);
            if (connection is null)
            {
                return await FailAsync(error, app.IsRunning() ? NotLettingIn : NotRunning);
            }

            await using (connection)
            {
                await CopyBothWaysAsync(input, output, connection, cancellationToken);
            }

            return 0;
        }
        catch (UnauthorizedAccessException failure)
        {
            return await FailAsync(
                error,
                $"{failure.Message} The pipe belongs to another user, or this program runs as administrator while the app doesn't.");
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            return await FailAsync(error, failure.Message);
        }
    }

    private static async Task<int> FailAsync(TextWriter error, string reason)
    {
        await error.WriteLineAsync(Prefix + reason);
        return 1;
    }

    /// <summary>The pipe's stream, or null when it isn't there and the app isn't running or doesn't open it within the wait.</summary>
    private async Task<Stream?> ConnectAsync(CancellationToken cancellationToken)
    {
        if (await pipe.TryConnectAsync(cancellationToken) is { } connected)
        {
            return connected;
        }

        var started = time.GetTimestamp();
        while (app.IsRunning() && time.GetElapsedTime(started) < PipeWait)
        {
            await Task.Delay(PollEvery, time, cancellationToken);
            if (await pipe.TryConnectAsync(cancellationToken) is { } stream)
            {
                return stream;
            }
        }

        return null;
    }

    private static async Task CopyBothWaysAsync(Stream input, Stream output, Stream pipe, CancellationToken cancellationToken)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var toApp = CopyAsync(input, pipe, stop.Token);
        var toAssistant = CopyAsync(pipe, output, stop.Token);
        var first = await Task.WhenAny(toApp, toAssistant);
        // One side ended, so the other is stopped: a read on the real standard input can't be cancelled, and the process ends instead.
        await stop.CancelAsync();
        await first;
    }

    private static async Task CopyAsync(Stream from, Stream to, CancellationToken cancellationToken)
    {
        var buffer = new byte[BufferSize];
        int count;
        while ((count = await from.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await to.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
            await to.FlushAsync(cancellationToken);
        }
    }
}
