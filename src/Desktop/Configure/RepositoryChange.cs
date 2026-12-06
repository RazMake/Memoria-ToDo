using System.IO;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>
/// Changing the repository: the lines that show the current one, the choice to clone one or to use a clone the user
/// already has, and the change itself. The change hides the controls at once, runs one sync after it, and shows the
/// controls again, with why, when it fails.
/// </summary>
internal sealed class RepositoryChange
{
    private readonly SyncUi _ui;
    private readonly IRepositoryExamples _examples;
    private readonly ISharedRepositories _shared;
    private readonly Action _changed;
    private bool _readFailed;
    private bool _sharedReadFailed;

    private const string ExamplesAddedMessage = "The repository was empty, so the app added examples. Change or delete them as you like.";

    /// <param name="ui">The window's sync service and operations.</param>
    /// <param name="examples">Adds the examples to a new clone, before Sync selects it.</param>
    /// <param name="shared">The repositories other Memoria apps on this PC use.</param>
    /// <param name="changed">Called whenever something shown here changed, so the window shows it.</param>
    public RepositoryChange(SyncUi ui, IRepositoryExamples examples, ISharedRepositories shared, Action changed)
    {
        _ui = ui;
        _examples = examples;
        _shared = shared;
        _changed = changed;
    }

    /// <summary>Where the clone of a repository another Memoria app uses goes unless the user picks another folder.</summary>
    public static string DefaultSharedFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), AppName.Value);

    /// <summary>The repositories other Memoria apps use that this app doesn't, as of the last <see cref="ReadSharedRepositories"/>; none before it.</summary>
    public IReadOnlyList<SharedRepository> SharedRepositories { get; private set; } = [];

    /// <summary>The change the user chose, or none yet.</summary>
    public RepositoryChoice Choice { get; private set; }

    /// <summary>Whether the address and folder boxes, and the button of the choice, show.</summary>
    public bool ControlsVisible { get; private set; }

    /// <summary>What to tell the user, or null when there is nothing to say.</summary>
    public string? Message { get; private set; }

    /// <summary>The repository, folder, and identity the setup held at the last <see cref="Refresh"/>.</summary>
    public RepositoryLines Lines { get; private set; }

    /// <summary>Reads the lines from the setup. A failure to read them becomes the message.</summary>
    public void Refresh()
    {
        try
        {
            Lines = SyncText.Repository(_ui.Sync.Setup.State);
            if (_readFailed)
            {
                _readFailed = false;
                Message = null;
            }
        }
        catch (Exception error)
        {
            _readFailed = true;
            _ui.Logger.Error(error, "The repository couldn't be read");
            Message = $"The repository couldn't be read: {error.Message}";
        }

        _changed();
    }

    /// <summary>
    /// Reads the shared list again. A failure to read it leaves no repository to offer and becomes the message; a later
    /// read that works removes that message.
    /// </summary>
    public void ReadSharedRepositories()
    {
        try
        {
            SharedRepositories = _shared.ReadUnlinked();
            if (_sharedReadFailed)
            {
                _sharedReadFailed = false;
                Message = null;
            }
        }
        catch (Exception error)
        {
            SharedRepositories = [];
            _sharedReadFailed = true;
            _ui.Logger.Error(error, "The list of repositories other Memoria apps use couldn't be read");
            Message = $"The list of repositories other Memoria apps use couldn't be read: {error.Message}";
        }

        _changed();
    }

    /// <summary>Shows the controls of a choice and clears the message of an earlier attempt.</summary>
    public void Choose(RepositoryChoice choice)
    {
        Choice = choice;
        ControlsVisible = true;
        Message = null;
        _sharedReadFailed = false;
        _changed();
    }

    public bool CanSetKey(string address) => _ui.Sync.Setup.CheckAddress(address.Trim(), out _);

    public void SetKey(string address)
    {
        var setup = _ui.Sync.Setup;
        if (!setup.CheckAddress(address.Trim(), out var page))
        {
            return;
        }

        if (setup.State.PublicKey is not { } key)
        {
            Show(DeviceActions.NoKeyMessage);
            return;
        }

        try
        {
            _ui.Actions.CopyPublicKey(key);
            if (page is null)
            {
                Show("Copied. Add the key in your repository host's settings.");
            }
            else
            {
                _ui.Actions.OpenKeyPage(page);
                Show(null);
            }
        }
        catch (Exception error)
        {
            _ui.Logger.Error(error, "Copying the public key or opening the key page failed");
            Show(error.Message);
        }
    }

    /// <summary>
    /// Clones or uses the clone, by the choice, then runs one sync. Missing input changes nothing. A failure shows
    /// the controls again.
    /// </summary>
    public async Task ChangeAsync(string address, string folder)
    {
        if (Choice == RepositoryChoice.None)
        {
            throw new InvalidOperationException("Choose to clone a repository or to use an existing clone first.");
        }

        address = address.Trim();
        folder = folder.Trim();
        if (address.Length == 0 || folder.Length == 0)
        {
            Show("Enter the repository's address and the local folder.");
            return;
        }

        ControlsVisible = false;
        Show(null);
        var choice = Choice;
        if (choice == RepositoryChoice.UseSharedRepository)
        {
            _ui.Logger.Information("Using the shared repository {Address} in {Folder}", address, folder);
        }

        var failed = false;
        var addedExamples = false;
        await _ui.RunAsync(
            async token =>
            {
                var setup = _ui.Sync.Setup;
                await (choice != RepositoryChoice.UseExisting
                    ? setup.CloneAsync(address, folder, async (cloneFolder, prepareToken) =>
                        addedExamples = await _examples.AddIfEmptyAsync(cloneFolder, prepareToken), token)
                    : setup.UseExistingAsync(address, folder, token));
                var syncFailed = false;
                await _ui.SyncNowAsync(
                    details =>
                    {
                        syncFailed = true;
                        Show(details);
                    },
                    token);
                if (addedExamples && !syncFailed)
                {
                    Show(ExamplesAddedMessage);
                }
            },
            error =>
            {
                failed = true;
                Show(error);
            });
        if (failed)
        {
            ControlsVisible = true;
            _changed();
        }
    }

    private void Show(string? message)
    {
        Message = message;
        _changed();
    }
}
