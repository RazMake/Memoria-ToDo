using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using Memoria.ToDo.Desktop.Fakes;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// How tests find and drive the editor's three fields. A field is the element whose automation id is "Title",
/// "Description", or "Tags", so the tests don't depend on the text control the editor uses. Shared test setup.
/// </summary>
internal static class EditorFields
{
    public const string Title = "Title";
    public const string Description = "Description";
    public const string Tags = "Tags";

    /// <summary>The tag control's add pill: "No tag" or "+", the element that has the keyboard focus after the last tag's x.</summary>
    public const string AddTagPill = "AddTagPill";

    /// <summary>The start of a tag pill's id: the pill of the tag is <c>TagPill {tag}</c>, a Tab stop, and its x <c>ClearTag {tag}</c>, the next one.</summary>
    public const string TagPill = "TagPill";

    /// <summary>The start of the id of a tag pill's x, which removes that tag.</summary>
    public const string ClearTag = "ClearTag";

    private static readonly string[] Names = [Title, Description, Tags, AddTagPill];

    /// <summary>The field with the name, found below <paramref name="root"/>.</summary>
    public static FrameworkElement Field(DependencyObject root, string name) => TextFields.Find(root, name);

    /// <summary>The element that lists the task's tags, in order, as the items of an items control.</summary>
    public const string TagList = "TagList";

    /// <summary>Sets what the user has typed in the field, as typing does.</summary>
    public static void Type(DependencyObject root, string name, string text) => TextFields.Type(Field(root, name), text);

    /// <summary>What the field's text holds now.</summary>
    public static string TextOf(DependencyObject root, string name) => TextFields.TextOf(Field(root, name));

    /// <summary>The element that lists the palette's colors, as the items of an items control, while the color list is open.</summary>
    public const string ColorList = "ColorList";

    /// <summary>Selects <paramref name="length"/> characters of the text field from <paramref name="start"/>; length 0 puts the cursor there.</summary>
    public static void Select(DependencyObject root, string name, int start, int length = 0) =>
        Editor(root, name).Select(start, length);

    /// <summary>Where the selection starts and how long it is in the text field; length 0 is the cursor.</summary>
    public static (int Start, int Length) SelectionOf(DependencyObject root, string name)
    {
        var editor = Editor(root, name);
        return (editor.SelectionStart, editor.SelectionLength);
    }

    /// <summary>Undoes the text field's last change, as Ctrl+Z does. Returns whether there was one to undo.</summary>
    public static bool Undo(DependencyObject root, string name)
    {
        var editor = Editor(root, name);
        var could = editor.CanUndo;
        editor.Undo();
        return could;
    }

    /// <summary>Copies the text field's selection to the clipboard, as Ctrl+C does. A simulated key press can't, since the editor reads the real keyboard's modifiers for its own shortcuts.</summary>
    public static void Copy(DependencyObject root, string name) => Editor(root, name).Copy();

    /// <summary>The element that lists the snippets Ctrl+/ offers, as the items of an items control, while the snippet list is open. An item is the snippet's name.</summary>
    public const string SnippetList = "SnippetList";

    /// <summary>Presses Ctrl+/ on the element that has the keyboard focus, which opens the snippet list in the Title and the Description.</summary>
    public static void PressSnippetListKey() => PressOnFocused(Key.LeftCtrl, Key.OemQuestion);

    /// <summary>The element that lists the tasks a reference can point to, as the items of an items control, while the task list is open. An item is the task's title as a reader sees it.</summary>
    public const string TaskReferenceList = "TaskReferenceList";

    /// <summary>
    /// The element that lists the contacts the typed "@" matches, shown in a popup, as the items of an items control, while the mention list is open.
    /// An item is the row's plain text "Full Name (alias)", the alias being the ID when the contact has none. Each row is a button named by that text,
    /// with the full name in bold and the alias in italics. Above the rows, the element with id <see cref="MentionHeader"/> is the header, the Formatted view's mention chip of the highlighted
    /// contact in the current template; under it, the text block with id <see cref="MentionHint"/> reads "Tab or click: next template", shown while there are two or more templates.
    /// </summary>
    public const string MentionList = "MentionList";

    /// <summary>The header of the mention list, a mention chip.</summary>
    public const string MentionHeader = "MentionHeader";

    /// <summary>The help text block under the mention list's header.</summary>
    public const string MentionHint = "MentionHint";

    /// <summary>The contacts on offer, in order: empty while the mention list is closed.</summary>
    public static IReadOnlyList<string> ShownMentions(DependencyObject root) => ShownItems(root, MentionList);

    /// <summary>
    /// The "@" list of a plain text box, or null while it is closed. It shows in a popup, a window of its own, so it is found through the
    /// presentation sources, not through a window.
    /// </summary>
    public static FrameworkElement? ShownPopupMentionList() =>
        PresentationSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>()
            .Select(source => source.RootVisual)
            .OfType<FrameworkElement>()
            .Where(root => root is not Window)
            .Select(root => TextFields.FindShowing(root, MentionList))
            .FirstOrDefault(list => list is not null);

    /// <summary>The contacts the "@" list of a plain text box offers, in order: empty while it is closed.</summary>
    public static IReadOnlyList<string> ShownPopupMentions() =>
        ShownPopupMentionList() is System.Windows.Controls.ItemsControl list ? [.. list.Items.Cast<string>()] : [];

    /// <summary>Whether the open list with the automation id shows in a window of its own, as a menu does, not inside the window that holds <paramref name="root"/>.</summary>
    public static bool ListIsInAPopup(DependencyObject root, string listId) =>
        PresentationSource.FromDependencyObject(Field(root, listId)) is { } source
        && !ReferenceEquals(source, PresentationSource.FromDependencyObject(root));

    /// <summary>The open list's rectangle on the screen, in device pixels.</summary>
    public static Rect ListOnScreen(DependencyObject root, string listId)
    {
        var list = Field(root, listId);
        list.UpdateLayout();
        return new Rect(list.PointToScreen(new Point(0, 0)), list.PointToScreen(new Point(list.ActualWidth, list.ActualHeight)));
    }

    /// <summary>The rows of the open list, one rectangle each in the list's coordinates, in order: a row is the button that holds an item.</summary>
    public static IReadOnlyList<Rect> RowPlaces(DependencyObject root, string listId)
    {
        var list = Field(root, listId);
        list.UpdateLayout();
        return [.. VisualButtons(list).Select(button => new Rect(button.TranslatePoint(new Point(0, 0), list), new Size(button.ActualWidth, button.ActualHeight)))];
    }

    /// <summary>The texts of the text blocks the open list shows, which are its rows' names when it has no header and no help line.</summary>
    public static IReadOnlyList<string> TextsInList(DependencyObject root, string listId)
    {
        var list = Field(root, listId);
        list.UpdateLayout();
        return
        [
            .. VisualTree.Visuals(list).OfType<System.Windows.Controls.TextBlock>()
                .Where(block => block.IsVisible)
                .Select(OpenWindows.TextOf)
                .Where(text => text.Length > 0),
        ];
    }

    /// <summary>The text color of the open list's first row.</summary>
    public static Brush FirstRowTextBrush(DependencyObject root, string listId)
    {
        var list = Field(root, listId);
        list.UpdateLayout();
        var block = VisualTree.Visuals(VisualButtons(list).First()).OfType<System.Windows.Controls.TextBlock>().First();
        return block.Foreground;
    }

    /// <summary>The surface the open list is drawn on: the background of the nearest border around it that has one.</summary>
    public static Brush? SurfaceOfList(DependencyObject root, string listId) => FrameOf(root, listId)?.Background;

    /// <summary>The rectangle of the frame around the open list, which the popup lines up with its anchor, on the screen, in device pixels.</summary>
    public static Rect FrameOnScreen(DependencyObject root, string listId)
    {
        var frame = FrameOf(root, listId) ?? throw new InvalidOperationException($"The {listId} list has no frame.");
        frame.UpdateLayout();
        return new Rect(frame.PointToScreen(new Point(0, 0)), frame.PointToScreen(new Point(frame.ActualWidth, frame.ActualHeight)));
    }

    // The nearest border around the list: the popup's frame, whose background is null only in an unthemed test window.
    private static System.Windows.Controls.Border? FrameOf(DependencyObject root, string listId)
    {
        for (var parent = VisualTreeHelper.GetParent(Field(root, listId)); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is System.Windows.Controls.Border border)
            {
                return border;
            }
        }

        return null;
    }

    /// <summary>Whether the open list can scroll: some scroll viewer in it holds more than it shows.</summary>
    public static bool ListScrolls(DependencyObject root, string listId)
    {
        var list = Field(root, listId);
        list.UpdateLayout();
        return VisualTree.Visuals(list).OfType<System.Windows.Controls.ScrollViewer>().Any(viewer => viewer.ScrollableHeight > 0);
    }

    /// <summary>Whether the row of the item in the open list lies wholly in what its scroll viewer shows.</summary>
    public static bool RowIsInView(DependencyObject root, string listId, string item)
    {
        var button = ItemButton(root, listId, item);
        var viewer = VisualTree.Visuals(Field(root, listId)).OfType<System.Windows.Controls.ScrollViewer>().First(viewer => viewer.ScrollableHeight > 0);
        var bounds = button.TransformToAncestor(viewer).TransformBounds(new Rect(0, 0, button.ActualWidth, button.ActualHeight));
        return bounds.Top >= -0.5 && bounds.Bottom <= viewer.ActualHeight + 0.5;
    }

    /// <summary>The left edge and the bottom of the line at the offset in the text field, on the screen, in device pixels.</summary>
    public static (double Left, double LineBottom) PlaceOnScreen(DependencyObject root, string field, int offset)
    {
        var view = Editor(root, field).TextArea.TextView;
        var location = Editor(root, field).Document.GetLocation(offset);
        var position = new ICSharpCode.AvalonEdit.TextViewPosition(location.Line, location.Column);
        var bottom = view.GetVisualPosition(position, ICSharpCode.AvalonEdit.Rendering.VisualYPosition.LineBottom) - view.ScrollOffset;
        var onScreen = view.PointToScreen(new Point(bottom.X, bottom.Y));
        return (onScreen.X, onScreen.Y);
    }

    /// <summary>The height of the text field's first line, in device pixels.</summary>
    public static double LineHeightOnScreen(DependencyObject root, string field)
    {
        var view = Editor(root, field).TextArea.TextView;
        var top = view.GetVisualPosition(new ICSharpCode.AvalonEdit.TextViewPosition(1, 1), ICSharpCode.AvalonEdit.Rendering.VisualYPosition.LineTop);
        var bottom = view.GetVisualPosition(new ICSharpCode.AvalonEdit.TextViewPosition(1, 1), ICSharpCode.AvalonEdit.Rendering.VisualYPosition.LineBottom);
        return view.PointToScreen(new Point(0, bottom.Y)).Y - view.PointToScreen(new Point(0, top.Y)).Y;
    }

    /// <summary>The colors on offer, in order: empty while the color list is closed.</summary>
    public static IReadOnlyList<string> ShownColors(DependencyObject root) => ShownItems(root, ColorList);

    /// <summary>The button of the color in the open color list. Its content is the color's name.</summary>
    public static System.Windows.Controls.Button ColorButton(DependencyObject root, string color) =>
        ItemButton(root, ColorList, color);

    /// <summary>The snippets on offer, in order: empty while the snippet list is closed.</summary>
    public static IReadOnlyList<string> ShownSnippets(DependencyObject root) => ShownItems(root, SnippetList);

    /// <summary>The titles on offer, in order: empty while the task list is closed.</summary>
    public static IReadOnlyList<string> ShownTaskReferences(DependencyObject root) => ShownItems(root, TaskReferenceList);

    /// <summary>The button of the item in the open list with the automation id. Its content is the item.</summary>
    public static System.Windows.Controls.Button ItemButton(DependencyObject root, string listId, string item)
    {
        var list = Field(root, listId);
        Layout(list);
        return VisualButtons(list).Single(button => (string)button.Content == item);
    }

    /// <summary>Types the text into the element that has the keyboard focus, one character at a time, as the keyboard does: the preview event, then the event itself unless a handler took it. Each character goes to the element that has the focus then, so a handler that moves the focus gets the rest of the text.</summary>
    public static void TypeOnFocused(string text)
    {
        foreach (var character in text)
        {
            var element = (UIElement)Keyboard.FocusedElement;
            var composition = new TextComposition(InputManager.Current, element, character.ToString());
            var preview = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
            {
                RoutedEvent = TextCompositionManager.PreviewTextInputEvent,
            };
            element.RaiseEvent(preview);
            if (!preview.Handled)
            {
                element.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                {
                    RoutedEvent = TextCompositionManager.TextInputEvent,
                });
            }
        }
    }

    // The items of the list with the automation id while it is shown; none while it is closed.
    private static IReadOnlyList<string> ShownItems(DependencyObject root, string listId) =>
        OpenWindows.Descendants(root).OfType<FrameworkElement>()
            .SingleOrDefault(element => AutomationProperties.GetAutomationId(element) == listId) is { IsVisible: true }
            ? ItemsOf(root, listId)
            : [];

    private static ICSharpCode.AvalonEdit.TextEditor Editor(DependencyObject root, string name) =>
        Field(root, name) as ICSharpCode.AvalonEdit.TextEditor
            ?? throw new InvalidOperationException($"The {name} field isn't a styled text editor.");

    /// <summary>The first tag's pill's tag, or null when the task has none and the add pill shows "No tag".</summary>
    public static string? ShownTag(DependencyObject root) => TagControls.PillTag(root);

    /// <summary>The texts of the text blocks the user can see below <paramref name="root"/>, such as the message line when it is shown.</summary>
    public static IReadOnlyList<string> VisibleTexts(DependencyObject root) =>
    [
        .. OpenWindows.Descendants(root).OfType<System.Windows.Controls.TextBlock>()
            .Where(block => block.IsVisible)
            .Select(OpenWindows.TextOf)
            .Where(text => text.Length > 0),
    ];

    /// <summary>The name of the field that holds the keyboard focus, or null when focus is elsewhere.</summary>
    public static string? FocusedFieldName()
    {
        for (var element = Keyboard.FocusedElement as DependencyObject; element is not null; element = ParentOf(element))
        {
            var id = AutomationProperties.GetAutomationId(element);
            if (Names.Contains(id))
            {
                return id;
            }
        }

        return null;
    }

    /// <summary>Presses the keys on the element that has the keyboard focus, in order, and releases them in reverse.</summary>
    public static void PressOnFocused(params Key[] keys) =>
        SimulatedKey.Chord((UIElement)Keyboard.FocusedElement, keys);

    private static IReadOnlyList<string> ItemsOf(DependencyObject root, string name)
    {
        var list = (System.Windows.Controls.ItemsControl)Field(root, name);
        return [.. list.Items.Cast<object>().Select(item => (string)item)];
    }

    private static void Layout(DependencyObject element)
    {
        if (element is UIElement ui)
        {
            ui.UpdateLayout();
        }
    }

    private static IEnumerable<System.Windows.Controls.Button> VisualButtons(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.Button button)
            {
                yield return button;
            }

            foreach (var inner in VisualButtons(child))
            {
                yield return inner;
            }
        }
    }

    private static DependencyObject? ParentOf(DependencyObject element) =>
        (element is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(element) : null)
            ?? LogicalTreeHelper.GetParent(element);
}
