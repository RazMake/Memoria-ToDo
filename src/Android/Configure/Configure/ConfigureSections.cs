using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Android.Configure;

/// <summary>The three sections in order, and which one is open when the page opens.</summary>
internal static class ConfigureSections
{
    public const int Behavior = 0;
    public const int AppIdentity = 1;
    public const int SyncSettings = 2;
    public const int Count = 3;

    /// <summary>
    /// The sections with the one to open: <paramref name="savedOpen"/> when a rotation kept one, otherwise the opening
    /// rule's (no key: App Identity; key, not configured: Sync settings; configured and failing: Sync settings; else Behavior).
    /// </summary>
    public static AccordionState Open(int? savedOpen, ISyncSetupState setup, ISyncStatus status, ILogger logger)
    {
        var sections = new AccordionState(Count);
        if (savedOpen is { } kept)
        {
            sections.Select(kept);
            logger.Debug("Configure kept section {Section} open, which it had before the page was recreated", kept);
            return sections;
        }

        var (section, reason) =
            setup.PublicKey is null ? (AppIdentity, "the phone has no key")
            : !setup.IsConfigured ? (SyncSettings, "the phone has a key but isn't configured")
            : SyncStatusText.IsFailure(status) ? (SyncSettings, $"the phone is configured and sync is {status.State}")
            : (Behavior, "the phone is configured and sync is fine");
        sections.Select(section);
        logger.Debug("Configure opened section {Section}, since {Reason}", section, reason);
        return sections;
    }
}
