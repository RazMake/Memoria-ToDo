namespace Memoria.ToDo.Android.Configure;

/// <summary>The settings screen. See docs/architecture/android/configure.md, "Public interface".</summary>
public interface IConfigureScreen
{
    IPhoneSettings PhoneSettings { get; }
    /// <summary>Opens Configure in front of the app's other screens.</summary>
    void Show();
}
