namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView : IDisposable
{
    Uri CloneAddress { get; }
    void Show(string page);
    event EventHandler<string>? LinkClicked;
    event EventHandler<string>? LinkLongPressed;

    /// <summary>
    /// Raised with the address of an image the user tapped once, when the image isn't inside a link.
    /// The web view opens nothing itself.
    /// </summary>
    event EventHandler<string>? ImageTapped;
    event EventHandler<string>? Failed;
}

public interface IDefaultBrowser
{
    void Open(string address);
    void OpenWithChooser(string address);
}
