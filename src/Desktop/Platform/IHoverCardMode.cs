namespace Memoria.ToDo.Desktop.Platform;

/// <summary>How hover cards open: while the pointer rests on their part, or when the part is clicked.</summary>
public interface IHoverCardMode
{
    /// <summary>
    /// True while cards open on hover; false while they open on a click. Never throws and does no I/O,
    /// so a hover card can ask at every pointer move. Shows a change, local or synced, once its notice has run.
    /// </summary>
    bool OpensOnHover { get; }
}
