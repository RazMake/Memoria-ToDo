using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidResource = Android.Resource;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// A dropdown of text rows under a field that doesn't take the focus, so the keyboard stays up. It only shows rows and reports what the
/// user did: the callers' own rules decide what a chosen row or a closed list means.
/// </summary>
internal sealed class TextDropdown
{
    private readonly ListPopupWindow _popup;
    private readonly Context _context;
    private IReadOnlyList<string>? _shown;
    private bool _shownPrompt;

    /// <param name="context">What the rows' views are made in.</param>
    /// <param name="anchor">The view the dropdown opens under, unless <see cref="Show"/> names another.</param>
    public TextDropdown(Context context, View? anchor = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _popup = new ListPopupWindow(context)
        {
            AnchorView = anchor,
            Width = ViewGroup.LayoutParams.MatchParent,
            InputMethodMode = ListPopupWindowInputMethodMode.Needed,
        };
        _popup.ItemClick += (_, e) => Chosen?.Invoke(this, e.Position);
        _popup.DismissEvent += (_, _) =>
        {
            if (_shown is not null)
            {
                Dismissed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <summary>The user tapped the row at this position.</summary>
    public event EventHandler<int>? Chosen;

    /// <summary>The user closed the list, not <see cref="Hide"/> or a new <see cref="Show"/>. The owner decides whether that closes its list.</summary>
    public event EventHandler? Dismissed;

    /// <summary>The native dropdown, for tests to look into.</summary>
    internal ListPopupWindow Popup => _popup;

    /// <summary>
    /// Shows <paramref name="rows"/>, and does nothing when the same rows are already showing with a prompt in the same state.
    /// </summary>
    /// <param name="rows">One text per row; it must not change afterwards.</param>
    /// <param name="anchor">The view to open under, when it isn't the one given to the constructor or it moved.</param>
    /// <param name="prompt">A view shown above the rows, such as a button; null for none.</param>
    public void Show(IReadOnlyList<string> rows, View? anchor = null, View? prompt = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var hasPrompt = prompt is not null;
        if (_popup.IsShowing && _shown is not null && _shown.SequenceEqual(rows) && _shownPrompt == hasPrompt)
        {
            return;
        }

        if (_popup.IsShowing && _shownPrompt != hasPrompt)
        {
            Hide();
        }

        _shown = rows;
        _shownPrompt = hasPrompt;
        if (anchor is not null)
        {
            _popup.AnchorView = anchor;
        }

        if (!_popup.IsShowing)
        {
            _popup.SetPromptView(prompt);
        }

        _popup.SetAdapter(new ArrayAdapter<string>(_context, AndroidResource.Layout.SimpleListItem1, [.. rows]));
        _popup.Show();
    }

    /// <summary>Closes the list when it's showing, without telling <see cref="Dismissed"/>.</summary>
    public void Hide()
    {
        _shown = null;
        if (_popup.IsShowing)
        {
            _popup.Dismiss();
        }
    }
}
