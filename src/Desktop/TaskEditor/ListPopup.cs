using System.Windows;
using System.Windows.Controls.Primitives;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// Shows a <see cref="ChoiceList"/>'s content in a popup under its <see cref="ListAnchor"/>, aligned with it, which WPF keeps on the
/// screen. The popup never takes the keyboard focus, stays open until the list closes, follows the anchor as its field scrolls, and
/// closes the list when the anchor scrolls out of view. Every popup list of the Task editor is one of these, so they share the frame,
/// the placement, and the closing; what is inside is the content's own.
/// </summary>
internal sealed class ListPopup : Popup
{
    private readonly ChoiceList _list;
    private readonly Func<ListAnchor?> _anchor;
    private readonly Serilog.ILogger _logger;
    private IPopupPlace? _followed;

    /// <param name="list">The list the popup shows while it is open.</param>
    /// <param name="content">What the popup holds, in the theme's frame.</param>
    /// <param name="anchor">Where the list opens now, or null while no field shows it.</param>
    /// <param name="logger">Gets a Debug entry when the list closes because its anchor scrolled out of view.</param>
    public ListPopup(ChoiceList list, UIElement content, Func<ListAnchor?> anchor, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _list = list;
        _anchor = anchor;
        _logger = logger;
        Placement = PlacementMode.Bottom;
        StaysOpen = true;
        AllowsTransparency = true;
        var frame = PopupFrame.Make();
        frame.Child = content;
        Child = frame;
        list.Changed += Place;
    }

    // Opens under the anchor, closes the list when the anchor is out of view, else closes the popup.
    private void Place()
    {
        if (!_list.IsOpen || _anchor() is not { } anchor)
        {
            Follow(null);
            IsOpen = false;
            return;
        }

        Follow(anchor.Place);
        if (anchor.Place.AnchorOf(anchor.Offset) is not { } box)
        {
            _logger.Debug("A popup list closed because its anchor at {Offset} scrolled out of view", anchor.Offset);
            _list.Close();
            return;
        }

        PlacementTarget = anchor.Place.Target;
        PlacementRectangle = box;
        IsOpen = true;
    }

    // Places the popup again whenever the field the list is shown in scrolls.
    private void Follow(IPopupPlace? place)
    {
        if (ReferenceEquals(place, _followed))
        {
            return;
        }

        if (_followed is not null)
        {
            _followed.Scrolled -= Place;
        }

        _followed = place;
        if (place is not null)
        {
            place.Scrolled += Place;
        }
    }
}
