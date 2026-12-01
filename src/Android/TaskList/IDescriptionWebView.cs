namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView : IDisposable
{
    Uri CloneAddress { get; }
    void Show(string page);
    event EventHandler<string>? LinkClicked;
    event EventHandler<string>? LinkLongPressed;
    event EventHandler<string>? Failed;
}

public interface IDefaultBrowser
{
    void Open(string address);
}
