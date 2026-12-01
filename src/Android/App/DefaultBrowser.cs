using Android.Content;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Rendering;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.App;

internal sealed class DefaultBrowser(Context context) : IDefaultBrowser
{
    public void Open(string address) => Start(address, false);

    public void OpenWithChooser(string address) => Start(address, true);

    private void Start(string address, bool chooseApp)
    {
        if (!BrowserCheck.MayOpen(address))
        {
            throw new ArgumentException("Only an absolute HTTP or HTTPS address may open in the browser.", nameof(address));
        }

        try
        {
            var intent = new Intent(Intent.ActionView, AndroidUri.Parse(address));
            if (chooseApp)
            {
                intent = Intent.CreateChooser(intent, (string?)null)
                    ?? throw new InvalidOperationException("The app picker couldn't open.");
            }

            context.StartActivity(intent.AddFlags(ActivityFlags.NewTask));
        }
        catch (Exception failure) when (failure is ActivityNotFoundException or Java.Lang.SecurityException)
        {
            throw new InvalidOperationException($"The link couldn't open: {failure.Message}", failure);
        }
    }
}
