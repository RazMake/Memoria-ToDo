using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Waits for Sync's first setup notice, the sign that Sync knows whether the phone is configured. It listens from its
/// construction, so the first notice is never missed.
/// </summary>
internal sealed class FirstSetupNotice
{
    private readonly TimeProvider _time;
    private readonly TaskCompletionSource _told = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FirstSetupNotice(ISyncSetup setup, TimeProvider time)
    {
        _time = time;
        setup.Changed += (_, _) => _told.TrySetResult();
    }

    /// <summary>
    /// Completes with true when the notice has come, at once when it already has, and with false when <paramref name="timeout"/>
    /// runs out first. Throws <see cref="OperationCanceledException"/> when <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    public async Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (_told.Task.IsCompleted)
        {
            return true;
        }

        try
        {
            await _told.Task.WaitAsync(timeout, _time, cancellationToken);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}
