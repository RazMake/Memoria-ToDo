namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// A wait that starts over each time something happens and calls <c>onElapsed</c> on a timer thread once nothing has for the whole wait.
/// It owns only the timer and when it last restarted; its owner decides what the wait is for and what happens when it ends.
/// It has no lock: call every member except <see cref="Dispose"/> under the owner's lock, which also keeps the owner's state
/// and the restart time consistent. <c>onElapsed</c> should take that lock, then ask <see cref="WaitOutRest"/>.
/// </summary>
internal sealed class QuietPeriod : IDisposable
{
    private readonly TimeProvider _time;
    private readonly TimeSpan _wait;
    private readonly ITimer _timer;
    private long _restarted;

    public QuietPeriod(TimeProvider time, TimeSpan wait, Action onElapsed)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(onElapsed);
        _time = time;
        _wait = wait;
        _timer = time.CreateTimer(_ => onElapsed(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Starts the whole wait over.</summary>
    public void Restart()
    {
        _restarted = _time.GetTimestamp();
        _timer.Change(_wait, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Stops the wait, so <c>onElapsed</c> isn't called until the next <see cref="Restart"/>. A call already queued still arrives; see <see cref="WaitOutRest"/>.</summary>
    public void Cancel() => _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

    /// <summary>
    /// For <c>onElapsed</c>: a call queued before the last restart can't be taken back, so this tells whether it came early.
    /// When it did, it schedules the rest of the wait and returns true with the time left; the caller then does nothing more.
    /// Otherwise it returns false and the wait is over.
    /// </summary>
    public bool WaitOutRest(out TimeSpan left)
    {
        left = _wait - _time.GetElapsedTime(_restarted);
        if (left <= TimeSpan.Zero)
            return false;
        _timer.Change(left, Timeout.InfiniteTimeSpan);
        return true;
    }

    public void Dispose() => _timer.Dispose();
}
