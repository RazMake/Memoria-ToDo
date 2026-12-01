namespace Memoria.ToDo.Android.Configure;

/// <summary>
/// What the Repository setup page shows and does over the shared setup: the SSH hint, the address to start from, and
/// Set up and Try again, which ask the page to close once a step started here succeeds.
/// </summary>
internal sealed class RepositorySetupPage(ConfigureSetup setup)
{
    /// <summary>The SSH-address line with its example, which is also the example the refusal message gives.</summary>
    public static string Hint => $"Use your repository's SSH address, not its HTTPS one. For example: {RepositoryAddressExample.Value}.";

    /// <summary>The address the field starts with: the current one, or empty.</summary>
    public string InitialAddress => setup.RepositoryAddress ?? "";

    /// <summary>Raised on the UI thread once a step this page started succeeded.</summary>
    public event EventHandler? CloseRequested;

    public Task SetUpAsync(string address) => RunAsync(() => setup.SetUpAsync(address));

    public Task TryAgainAsync() => RunAsync(setup.TryAgainAsync);

    // A step the setup ignores because another one runs didn't start here, so it can't close the page.
    private async Task RunAsync(Func<Task> step)
    {
        var started = !setup.Busy;
        await step();
        if (started && setup.Message.Length == 0 && !setup.TryAgainVisible)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
