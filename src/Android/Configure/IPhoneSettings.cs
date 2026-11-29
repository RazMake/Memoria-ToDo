namespace Memoria.ToDo.Android.Configure;

public interface IPhoneSettings
{
    bool ResolveSwipesLeft { get; }
    event EventHandler? Changed;
}
