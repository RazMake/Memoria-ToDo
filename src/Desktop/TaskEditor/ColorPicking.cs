using ICSharpCode.AvalonEdit.Document;
using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>Ctrl+Shift+C opens a list of the palette's colors; choosing one colors the selection of the field that opened it. The list closes when that field loses the keyboard focus.</summary>
internal sealed class ColorPicking
{
    private readonly IReadOnlyList<string> _names;
    private readonly ChoiceList _list;
    private readonly PopupLists _popups;
    private readonly HashSet<ITextField> _watched = [];
    private ITextField? _target;
    private TextAnchor? _selectionStart;

    public ColorPicking(IReadOnlyList<string> names, ChoiceList list, PopupLists popups)
    {
        _names = names;
        _list = list;
        _popups = popups;
        list.Chosen += position => Apply(_names[position]);
    }

    /// <summary>Where the popup list opens: the start of the selection the colors apply to; null while the list is closed.</summary>
    public ListAnchor? Anchor =>
        _list.IsOpen && _target is { } target && _selectionStart is { IsDeleted: false } start ? ListAnchor.At(target, start.Offset) : null;

    /// <summary>Lists the colors; the one chosen goes to the field.</summary>
    public void Open(ITextField field)
    {
        if (_watched.Add(field))
        {
            field.FocusLost += () => CloseFor(field);
        }

        _target = field;
        _selectionStart = field.AnchorAt(field.SelectionStart, staysBefore: true);
        _popups.Show(_list, _names);
    }

    private void CloseFor(ITextField field)
    {
        if (_list.IsOpen && ReferenceEquals(_target, field))
        {
            _target = null;
            _list.Close();
        }
    }

    private void Apply(string name)
    {
        var field = _target ?? throw new InvalidOperationException("A color was chosen with no color list open.");
        _target = null;
        _list.Close();
        field.Run(text => Formatting.Color(text, name, _names));
        field.FocusField();
    }
}
