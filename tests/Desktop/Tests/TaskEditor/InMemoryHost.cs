using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Memoria.ToDo.Desktop.Fakes;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Holds an element in a presentation source that has no window to show, so key events can be raised on the element and what
/// holds it, through the routing the editors wire, with no window on screen and no application. Shared test setup.
/// Dispose it to release the source.
/// </summary>
internal sealed class InMemoryHost : IDisposable
{
    private const int MessageOnlyWindow = -3; // HWND_MESSAGE: a window that is never shown.

    private static readonly (ModifierKeys Modifier, Key Key)[] ModifierKeysToPress =
    [
        (ModifierKeys.Control, Key.LeftCtrl),
        (ModifierKeys.Shift, Key.LeftShift),
        (ModifierKeys.Alt, Key.LeftAlt),
        (ModifierKeys.Windows, Key.LWin),
    ];

    private readonly HwndSource _source;

    /// <summary>Makes the element the root of a source and lays it out in the size.</summary>
    public InMemoryHost(UIElement root, double width = 480, double height = 300)
    {
        _source = new HwndSource(new HwndSourceParameters("In-memory host") { ParentWindow = new IntPtr(MessageOnlyWindow) })
        {
            RootVisual = root,
        };
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(0, 0, width, height));
        root.UpdateLayout();
    }

    /// <summary>
    /// Presses the modifiers' keys, then the key with those modifiers held, then releases them, each as a key event raised on
    /// the element, as the keyboard sends them. Returns whether a handler took the key press.
    /// </summary>
    public static bool Press(UIElement element, ModifierKeys modifiers, Key key)
    {
        var held = ModifierKeysToPress.Where(pair => modifiers.HasFlag(pair.Modifier)).Select(pair => pair.Key).ToList();
        var taken = false;
        try
        {
            foreach (var modifier in held)
            {
                SimulatedKey.RaiseOne(element, modifier, Keyboard.PreviewKeyDownEvent);
            }

            HeldModifiers.While(modifiers, () => taken = SimulatedKey.RaiseOne(element, key, Keyboard.PreviewKeyDownEvent));
        }
        finally
        {
            foreach (var modifier in Enumerable.Reverse(held))
            {
                SimulatedKey.RaiseOne(element, modifier, Keyboard.PreviewKeyUpEvent);
            }
        }

        return taken;
    }

    public void Dispose() => _source.Dispose();
}
