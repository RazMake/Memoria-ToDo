namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// Why one pass was requested. A pass that only automatic requests asked for is dropped when it reaches the front of
/// the queue and the clone they expected is no longer selected; any other reason keeps it. Read and changed only
/// under the engine's lock.
/// </summary>
internal sealed class PassRequest
{
    public PassRequest(SyncTrigger trigger, string? expectedFolder)
    {
        Trigger = trigger;
        Add(trigger, expectedFolder);
    }

    /// <summary>What started the pass, as the log names it: the first request.</summary>
    public SyncTrigger Trigger { get; }

    /// <summary>The clone the newest automatic request expected, or null when none asked.</summary>
    public string? ExpectedFolder { get; private set; }

    /// <summary>Whether a request other than an automatic one for a clone joined the pass, so it runs on any selection.</summary>
    public bool IsRequired { get; private set; }

    /// <summary>Joins another request to the pass.</summary>
    public void Add(SyncTrigger trigger, string? expectedFolder)
    {
        if (trigger == SyncTrigger.Requested)
            ExpectedFolder = expectedFolder;
        else
            IsRequired = true;
    }

    /// <summary>Whether the pass should be dropped because only requests for another clone than <paramref name="selected"/> are left.</summary>
    public bool IsObsolete(string? selected) => !IsRequired && !string.Equals(ExpectedFolder, selected, StringComparison.Ordinal);
}
