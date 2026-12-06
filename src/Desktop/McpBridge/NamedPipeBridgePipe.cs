using System.IO.Pipes;

namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>The real pipe client. It connects only to a pipe the same user made, so another user's program can't pose as the app.</summary>
internal sealed class NamedPipeBridgePipe(string pipeName) : IBridgePipe
{
    public async Task<Stream?> TryConnectAsync(CancellationToken cancellationToken)
    {
        var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try
        {
            await client.ConnectAsync(0, cancellationToken);
            return client;
        }
        catch (TimeoutException)
        {
            await client.DisposeAsync();
            return null;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }
}
