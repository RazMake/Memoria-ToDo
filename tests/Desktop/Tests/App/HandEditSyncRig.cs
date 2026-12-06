using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// What the hand-edit sync tests share: <see cref="CloneReloads"/> and its <see cref="HandEditSyncWait"/> over a fake watcher,
/// a fake clock, fake Sync and Contacts' file rules, a real synced repository that has selected <see cref="Clone"/>, and a log.
/// Contacts' rules recognize <see cref="DataTypeFile"/>, <see cref="TemplatesFile"/>, and their parent folders.
/// </summary>
internal sealed class HandEditSyncRig : IDisposable
{
    public const string Clone = CloneReloadsRig.Clone;
    public const string Other = CloneReloadsRig.Other;

    /// <summary>The paths Contacts' fake rules recognize, as "/" paths.</summary>
    public const string DataTypeFile = ".autocomplete/dataTypes/pronouns.json";
    public const string TemplatesFile = ".autocomplete/dataTypes/mentionTemplates.json";
    public const string DataTypesFolder = ".autocomplete/dataTypes";
    public const string AutocompleteFolder = ".autocomplete";

    /// <summary>How long after the last recognized change the app asks Sync.</summary>
    public static readonly TimeSpan SyncWait = TimeSpan.FromSeconds(30);

    public HandEditSyncRig()
    {
        Rules.Affect(DataTypeFile, TemplatesFile, DataTypesFolder, AutocompleteFolder);
        Repository = new SyncedRepository(Logs.CreateLogger());
        Repository.Add(Part);
        Repository.Select(Clone);
        HandEdits = new HandEditSyncWait(Sync, Rules, Time, Logs.CreateLogger());
        Reloads = new CloneReloads(Watcher, Repository, HandEdits, Time, Logs.CreateLogger());
    }

    public FakeTimeProvider Time { get; } = new();
    public FakeFolderWatcher Watcher { get; } = new();
    public FakeSyncService Sync { get; } = new();
    public FakeContactFileRules Rules { get; } = new();
    public InMemoryLogSink Logs { get; } = new();
    public CloneReloadsRig.CountingPart Part { get; } = new();
    public SyncedRepository Repository { get; }
    public HandEditSyncWait HandEdits { get; }
    public CloneReloads Reloads { get; }

    /// <summary>Reloads the part has made since the rig's setup.</summary>
    public int Loads => Part.Loads - 1;

    /// <summary>A path as the Windows watcher reports it, with "\".</summary>
    public static string Windows(string path) => path.Replace('/', '\\');

    public void Dispose()
    {
        Reloads.Dispose();
        HandEdits.Dispose();
    }
}
