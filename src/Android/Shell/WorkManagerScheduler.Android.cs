using Android.App;
using AndroidX.Work;
using Java.Util.Concurrent;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Turns <see cref="BackgroundWork"/> into WorkManager's unique work. The work starts <see cref="SyncWorker"/>, and tells
/// it which kind to run through its input data.
/// </summary>
internal sealed class WorkManagerScheduler : IWorkScheduler
{
    internal const string KindKey = "kind";

    // The wait before WorkManager's first retry of a push, which then doubles.
    private const long BackoffSeconds = 30;

    public void Schedule(BackgroundWork work)
    {
        var manager = WorkManager.GetInstance(Application.Context);
        var constraints = new Constraints.Builder()
            .SetRequiredNetworkType(work.RequiresNetwork ? NetworkType.Connected! : NetworkType.NotRequired!)
            .SetRequiresBatteryNotLow(work.RequiresBatteryNotLow)
            .Build();
        var input = new Data.Builder().PutString(KindKey, work.Kind.ToString()).Build();
        var worker = Java.Lang.Class.FromType(typeof(SyncWorker));

        if (work.Every is { } every)
        {
            var request = new PeriodicWorkRequest.Builder(worker, (long)every.TotalMinutes, TimeUnit.Minutes!)
                .SetConstraints(constraints)
                .SetInputData(input)
                .Build();
            manager.EnqueueUniquePeriodicWork(work.Name, ExistingPeriodicWorkPolicy.Keep!, (PeriodicWorkRequest)request);
        }
        else
        {
            var request = new OneTimeWorkRequest.Builder(worker)
                .SetConstraints(constraints)
                .SetInputData(input)
                .SetBackoffCriteria(BackoffPolicy.Exponential!, BackoffSeconds, TimeUnit.Seconds!)
                .Build();
            manager.EnqueueUniqueWork(work.Name, ExistingWorkPolicy.Keep!, (OneTimeWorkRequest)request);
        }
    }
}
