namespace Memoria.ToDo.Android.Shell;

/// <summary>Hands background work to WorkManager. A work already scheduled under the same name is kept when it asks to be.</summary>
internal interface IWorkScheduler
{
    void Schedule(BackgroundWork work);
}
