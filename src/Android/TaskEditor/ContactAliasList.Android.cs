using Android.Text;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Offers contacts by alias in a plain text field. See docs/architecture/android/task-editor.md.</summary>
public static class ContactAliasList
{
    /// <summary>
    /// Typing "@" in <paramref name="field"/> lists contacts from <paramref name="contacts"/> in a dropdown under it, each as its full name
    /// and alias, narrowing as the user types, with no template button. A tap on a contact leaves Contacts' search word for it, "@" and its
    /// alias or ID, in place of the "@" and what was typed after it, with the cursor after it. Back closes the open list before
    /// <paramref name="screen"/> sees it. The list closes when nothing matches, and when the field loses the focus. Logs to
    /// <paramref name="logger"/>. Call once per field, on the UI thread; the list lives as long as the field.
    /// Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static void Attach(ComponentActivity screen, EditText field, IContacts contacts, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(logger);
        new AttachedList(screen, field, contacts, logger);
    }

    // The field as the list's rules see it, and the dropdown, Back, and focus the list needs from Android.
    private sealed class AttachedList : IAliasField
    {
        private readonly EditText _field;
        private readonly AliasListState _state;
        private readonly TextDropdown _dropdown;
        private readonly BackCallback _back;
        private readonly SelectionWatcher _selection;
        private TextAndSelection _last;
        private bool _applying;

        public AttachedList(ComponentActivity screen, EditText field, IContacts contacts, Serilog.ILogger logger)
        {
            _field = field;
            _state = new AliasListState(this, contacts, logger);
            _last = EditTextSnapshot.Of(field);
            _dropdown = new TextDropdown(screen, field);
            _back = new BackCallback(() =>
            {
                _state.Back();
                Render();
            });
            _selection = new SelectionWatcher(SelectionMaybeMoved);
            _dropdown.Chosen += (_, position) =>
            {
                _state.Choose(position);
                Render();
            };
            _dropdown.Dismissed += (_, _) =>
            {
                _state.Back();
                Render();
            };
            field.AfterTextChanged += (_, _) => TextChanged();
            field.FocusChange += (_, e) =>
            {
                if (!e.HasFocus)
                {
                    _state.FocusLost();
                    Render();
                }
            };
            screen.OnBackPressedDispatcher.AddCallback(screen, _back);
            WatchSelection();
        }

        public TextAndSelection Current
        {
            get => EditTextSnapshot.Of(_field);
            set
            {
                _applying = true;
                try
                {
                    if (_field.Text != value.Text)
                    {
                        _field.Text = value.Text;
                    }

                    _field.SetSelection(value.SelectionStart, value.SelectionStart + value.SelectionLength);
                    _last = EditTextSnapshot.Of(_field);
                }
                finally
                {
                    _applying = false;
                }

                WatchSelection();
            }
        }

        // A text change replaces the field's text object when the app sets the text, so the watcher is put on again.
        private void WatchSelection()
        {
            var text = _field.EditableText!;
            if (text.GetSpanStart(_selection) < 0)
            {
                text.SetSpan(_selection, 0, text.Length(), SpanTypes.InclusiveInclusive);
            }
        }

        private void TextChanged()
        {
            WatchSelection();
            if (_applying)
            {
                return;
            }

            var before = _last;
            _last = Current;
            _state.Edited(before);
            Render();
        }

        // A move of the cursor or selection with the text as it was.
        private void SelectionMaybeMoved()
        {
            var now = Current;
            if (_applying || now.Text != _last.Text || now == _last)
            {
                return;
            }

            var before = _last;
            _last = now;
            _state.Edited(before);
            Render();
        }

        private void Render()
        {
            _back.Enabled = _state.Rows is not null;
            if (_state.Rows is not { } rows)
            {
                _dropdown.Hide();
                return;
            }

            _dropdown.Show([.. rows.Select(row => row.Text)]);
        }
    }

    private sealed class BackCallback(Action pressed) : OnBackPressedCallback(false)
    {
        public override void HandleOnBackPressed() => pressed();
    }

    // Android's EditText has no event for a moved cursor, so this hears the selection's own span move.
    private sealed class SelectionWatcher(Action changed) : Java.Lang.Object, ISpanWatcher
    {
        public void OnSpanAdded(ISpannable? text, Java.Lang.Object? what, int start, int end)
        {
        }

        public void OnSpanChanged(ISpannable? text, Java.Lang.Object? what, int oldStart, int oldEnd, int newStart, int newEnd) => changed();

        public void OnSpanRemoved(ISpannable? text, Java.Lang.Object? what, int start, int end)
        {
        }
    }
}
