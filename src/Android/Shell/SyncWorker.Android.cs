using Android.Content;
using Android.Runtime;
using AndroidX.Work;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// The worker WorkManager starts for <see cref="BackgroundWork"/>. It runs <see cref="BackgroundRun"/> on WorkManager's
/// own thread, and stops waiting when WorkManager stops it. WorkManager finds it by its registered name, which must
/// not change, since it stays stored with scheduled work across updates.
/// </summary>
[Register("memoria.todo.shell.SyncWorker")]
internal sealed class SyncWorker(Context context, WorkerParameters parameters) : Worker(context, parameters)
{
    private readonly CancellationTokenSource _stopped = new();

    public override Result DoWork()
    {
        var kind = Enum.Parse<BackgroundKind>(InputData?.GetString(WorkManagerScheduler.KindKey)
            ?? throw new InvalidOperationException("The work has no kind."));
        try
        {
            var result = BackgroundServices.Current.Get().RunAsync(BackgroundWork.Of(kind), _stopped.Token).GetAwaiter().GetResult();
            return result == BackgroundResult.Retry ? Result.InvokeRetry()! : Result.InvokeSuccess()!;
        }
        catch (OperationCanceledException) when (_stopped.IsCancellationRequested)
        {
            // WorkManager stopped the run and ignores this result: it retries a stopped push itself.
            return Result.InvokeRetry()!;
        }
    }

    public override void OnStopped()
    {
        _stopped.Cancel();
        base.OnStopped();
    }
}
