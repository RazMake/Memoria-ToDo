namespace Memoria.ToDo.Android.Shell;

/// <summary>Where opening the app leads. It completes once it has opened the screen.</summary>
internal interface IAppHome
{
    Task OpenAsync();
}
