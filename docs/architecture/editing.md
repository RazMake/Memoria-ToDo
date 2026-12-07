# Editing: the formatting, snippet, and list commands

Status: Decided

Editing is the shared module that changes task text when the user formats it, inserts a snippet, or continues a list. Both apps use the same commands, so a command works the same on the desktop and the phone; each app decides which key or touch runs it.

## Behavior

### Commands take text and a selection, and return new text and a selection

Every command is a pure text operation. It takes the field's text and the selection, and returns the new text and the new selection.

- **No command reads a device.** Whatever a command needs from outside, such as the current time, a URL on the clipboard, a saved image's Markdown, or a task's link, the app passes in. That keeps the commands fast and testable, and the same on both apps.
- **Each app maps keys or touch to commands.** The desktop keys are in the [Task editor](desktop/task-editor.md#every-formatting-command-and-snippet-has-a-key), and the phone's toolbar is in the Android [Task editor](android/task-editor.md#a-toolbar-above-the-keyboard-runs-the-common-commands).
- **Some commands also work in the Title.** The Title is one line of inline Markdown, so commands that insert blocks or headings work only in the Description. The tables below say which work in the Title.

### Formatting commands wrap the selection

The table lists each formatting command, the Markdown it adds around the selection, and whether it works in the Title:

| Command | Markdown it adds | Title too |
| --- | --- | --- |
| Bold | `**text**` | Yes |
| Italic | `*text*` | Yes |
| Strikethrough | `~~text~~` | Yes |
| Inline code | `` `text` `` | Yes |
| Color | `:red(text)`, with a [palette](rendering.md#six-colors-read-well-in-light-and-dark-themes) name | Yes |
| Link | `[text](address)` | Yes |
| Heading 1, 2, or 3 | `#`, `##`, or `###` at the start of the line | No |

The color command is the quick way to color text: it wraps the selection in the chosen color's [markers](rendering.md#raw-html-shows-as-text-and-redtext-colors-text), such as `:red(` and `)`. The app passes in the chosen name and the palette's names, which [Rendering](rendering.md) owns. The command builds and recognizes the markers through the platform's [`ColorMarkers`](modules.md#a-colors-markers-have-one-home), as Rendering's reader does, so the two always agree. It writes only the parenthesis form; Rendering still reads the [older bracket form](rendering.md#raw-html-shows-as-text-and-redtext-colors-text), so the command recognizes it too. Which parentheses it escapes comes from Rendering's [`ColorText.Escaped`](rendering.md#public-interface), as below.

The link command and the [link snippet](#snippets-insert-common-blocks) are one command, so Editing has one way to insert a link.

Proposed, each a decision to confirm:

- With no selection, a command inserts both markers with the cursor between them.
- On text that already has the markers, the command removes them. The same heading level removes the heading, and another level replaces it.
- Choosing a text's own color again removes the color, and another color replaces it: blue turns `:red(urgent)` into `:blue(urgent)`.
- A URL on the clipboard becomes the link's address; otherwise the cursor waits in the empty address.

Decided by the session for the older bracket form, each a decision to confirm:

- **A color counts as the text's own only when its markers sit right around the selection**, in either form: `:red(` or `:red[` just before it, and the matching `)` or `]` just after.
- **Choosing an older color's own color removes its markers**, so red on `:red[urgent]` leaves `urgent`.
- **Choosing another color converts it to the parenthesis form**, so blue turns `:red[urgent]` into `:blue(urgent)`. Both of its markers change, and the selection keeps covering the same text.

### The color command escapes a parenthesis that doesn't pair, so the whole selection stays colored

The user decided on December 4, 2026 that the color command puts a backslash before each parenthesis in the selection that doesn't pair, so the color covers the whole selection: `smile :)` becomes `:red(smile :\))`. A [parenthesis color](rendering.md#raw-html-shows-as-text-and-redtext-colors-text) closes on the first `)` that pairs with nothing, so without the backslash "smile :" would show red and the `)` would fall outside. The command never changes what the text shows, and never removes or changes a backslash that's already there.

Decided by the session, each a decision to confirm:

- **An escaped parenthesis doesn't count, and stays as it is.** A character is escaped when an odd run of backslashes sits right before it, as in Markdown: `\)` is escaped, and in `\\)` the backslash is, and the `)` isn't.
- **The rest pair from left to right.** Each `(` pairs with the next `)` not yet taken. A `)` with no open `(` before it, and a `(` never closed, each get one backslash. Paired parentheses are left as they are, so `f(x)` stays `f(x)`. Parentheses in inline code, a link's address or title, or a typed web address don't count and stay as they are, since a backslash there would show, or change the address; in a link's text they pair only within that text. The user decided on December 4, 2026 that Rendering's [`ColorText.Escaped`](rendering.md#public-interface) applies this rule, since only Rendering reads Markdown, and that Editing may use Rendering for it. The command calls it on the selection's text after the edge rules below.
- **The selection's edges never split an escape**, since the markers would move a backslash onto the wrong character. When an odd run of backslashes sits right before the selection, the selection grows back over the run, so it can't escape the `:`. When the selection ends in an odd run of backslashes, it grows over the next character if that's ASCII punctuation or a line break, so the escape stays whole. Otherwise, before a letter, a space, or the end of the text, the run gets one more backslash, so it can't escape the closing `)`; it showed one backslash before, and still does.
- **With no selection**, the command inserts `:red()` with the cursor between the parentheses. When the cursor sits inside an escape, right after an odd run of backslashes, the edge rules above apply first, so the escape is colored whole.
- **Afterwards the selection covers the same text**, grown as above and with the added backslashes, right between the markers, so choosing the same color again removes them.
- **Removing a color takes away only its markers.** The backslashes inside stay, since the command can't tell the ones it added from the user's, and `\)` shows the same `)` either way. Coloring the text again adds none, since an escaped parenthesis doesn't count.
- **Changing a parenthesis color to another color replaces only its opening marker**, and leaves the text inside as it is.
- **Changing an older bracket color to another color escapes the inside as wrapping does**, since its parentheses count once it's a parenthesis color. Its own backslashes, such as before a `]`, stay. Removing an older color takes away only its markers, as above.

### Lists continue as you type

In the Description, Enter continues a bulleted or numbered list, and Enter on an empty item ends the list. Tab and Shift+Tab indent and outdent list items. Proposed: a continued numbered list counts on from the item above. This is a decision to confirm.

Proposed: a bulleted-list command adds `- ` at the start of each selected line in the Description, or removes it when every selected line has it. The Android toolbar's list button runs it, as the Android [Task editor](android/task-editor.md#a-toolbar-above-the-keyboard-runs-the-common-commands) decides. This is a decision to confirm. The desktop app has no key for it, so it joins the public interface with the Android Task editor, in [delivery step 3](android/README.md#delivery-backlog).

Decided by the session, each a decision to confirm:

- **A line counts as an item when it starts with `- `, `* `, or `+ `** after its indentation, as Markdown reads a bulleted item. Removing takes that marker away and keeps the indentation.
- **Adding puts `- ` after each line's indentation**, so an indented line stays nested. A numbered item, such as `1. `, swaps its number for `- `. Blank lines in the selection are left as they are, unless the cursor sits on one line only, which gets `- ` even when it's blank, so the user can start a list.
- **The selection keeps covering the same text**, moved by the markers added or taken away before it. A marker added where the selection starts goes before it, so a cursor at a line's start ends after the new `- `, ready to type.
- **Which lines are selected**: a selection that ends at the very start of a line leaves that line out, as in most editors, and a selection inside one line counts as the cursor sitting on that line. When some selected lines are items and others aren't, adding leaves the items as they are, so no line gets two markers.

### Snippets insert common blocks

The apps have a built-in set of snippets only. The table lists each snippet, what it inserts, what the app passes in, and whether it works in the Title:

| Snippet | Inserts | The app passes in | Title too |
| --- | --- | --- | --- |
| Date stamp | The local date, `yyyy-MM-dd` | The current time | Yes |
| Date and time stamp | The local date and time, `yyyy-MM-dd HH:mm` | The current time | Yes |
| Note, tip, or warning | An info block, such as `> [!NOTE]` | Nothing | No |
| Link | `[text](address)`, filled from a URL on the clipboard | The clipboard's text | Yes |
| Image | An image, from the clipboard or a file | The saved image's Markdown, from [Tasks](tasks.md#images-are-at-most-1-mb-and-live-beside-their-task) | No |
| Code block | A fenced code block | Nothing | No |
| Reference to another task | A link that opens the task, with its title as the text | The task's link address, from Tasks, and its title's own Markdown | Yes |
| Table | A table with 2 columns | Nothing | No |
| Horizontal line | `---` | Nothing | No |

For the task reference, each app lets the user pick a task, as the desktop [Task editor](desktop/task-editor.md#every-formatting-command-and-snippet-has-a-key) does, and [Tasks decides the link's address](tasks.md#a-time-ordered-id-names-each-task-its-file-and-links-to-it), `task:<id>`. The snippet writes the link around it.

Proposed, each a decision to confirm:

- A snippet of more than one line starts on a line of its own, with a blank line before it where Markdown needs one. For example, `---` right under a line of text would turn that text into a heading.
- The task reference's link text is the title's own Markdown, so `*urgent* milk` gives `[*urgent* milk](task:ID)`. The title's escapes stay as written, so `\*` still shows a star and a [mention's](contacts.md#a-mention-is-a-link-that-names-its-contact-and-its-template) escaped values show as written. Only what could break the link gets a backslash: each `[` or `]` that has none, and a backslash that ends the title. The user chose this. So the older form's brackets get one too, and a color such as `:red[late]`, in the title's own text or in a mention's, shows in the reference as written, not in red; the user accepted this. Decided by the session, a decision to confirm: the rule doesn't change for the parenthesis form. Its parentheses can't break a link's text, so they get no backslash, and `:red(late)` in a title shows in red in the reference, as the title's own Markdown.

### A slash or Ctrl+/ opens the snippet picker

Each snippet has a key, and a picker offers them all. The user decided on December 6, 2026 that each app opens it its own way, so a "/" in desktop text never pops the list up:

- **On the desktop, Ctrl+/ opens the list at the cursor**, anywhere in the line, and a typed "/" is plain text, as the desktop [Task editor](desktop/task-editor.md#ctrl-opens-the-snippet-list-at-the-cursor) says.
- **On the phone, whose keyboard has no Ctrl key, typing "/" at the start of a line or after a space opens it**, as does the toolbar's "/" button, as the Android [Task editor](android/task-editor.md#typing-a-slash-opens-the-snippet-list-and-lists-continue-on-enter) says.

The text typed after the opening point filters the list. Enter inserts the chosen snippet in place of that text, and of the "/" on the phone, and Esc closes the list. On December 5, 2026 the user decided the picker works in both the Title and the Description on both apps, offering only the snippets that [work in a Title](#snippets-insert-common-blocks) in the Title, as the desktop [Task editor](desktop/task-editor.md#the-snippet-list-opens-in-a-popup-at-the-cursor-in-the-title-too) says; on the phone, the Title picker is tracked for [delivery step 13](android/README.md#delivery-backlog) and leaves out the task reference while the phone has no task picker.

Editing decides which snippets match the typed text; each app draws the list. Proposed, each a decision to confirm:

- A snippet matches when any word of its name starts with the typed text, ignoring case.
- When nothing matches, the list closes and the typed text stays.

The user decided on 2026-11-28 that **`SnippetPicker` decides what the list shows and when it closes**, for both apps' lists. On December 6, 2026 the user added `ShownFrom`, for a list a key opened with no "/" in the text, beside `ShownAt`, for a list a "/" opened; `ShownAt` answers through `ShownFrom`, so the matching and closing rules keep one home. The cursor before where the list opened, or at or before its "/", a "/" that no longer opens the list, or nothing matching closes it. Each app passes the snippets it offers, so "nothing matches" counts only those: the phone leaves out the task reference, and the desktop passes `Snippets.All` in the Description and, in the Title, the snippets whose `WorksInTitle` is true. No `SlashBefore`, like the mention list's `AtBefore`, is added: each app keeps track of where its list opened itself, as the desktop's text anchor does, so a "/" that's deleted never reopens the list at an earlier "/" on the line, and the snippet list doesn't reopen after an erase, which is what `AtBefore` is for.

### Typing an at sign opens the mention list

Typing "@" at the start of the text, or right after any character that isn't a letter or a digit, opens a list of contacts to [mention](contacts.md#a-mention-is-a-link-that-names-its-contact-and-its-template), in the Title and in the Description. So "@" opens the list after a space, a line break, "(", or "-", but an email address such as `a@b.com` opens nothing. It follows the snippet picker's other rules: the text typed after the "@" filters the list, Enter inserts the chosen contact in place of the "@" and that text, and Esc closes the list.

Editing decides where the list opens, what text it searches with, and where the mention goes; [Contacts' search](contacts.md#search-matches-every-typed-word-in-any-field) decides which contacts match, [Contacts](contacts.md#a-mention-is-a-link-that-names-its-contact-and-its-template) makes the mention's Markdown, and each app draws the list. Proposed, each a decision to confirm:

- **The typed text may hold spaces**, so "@Aayushi Mo" still filters, since full names have them. The list closes when nothing matches, keeping the typed text, as the snippet picker's does.
- **The insertion is the mention's whole Markdown, as Contacts gives it, with the cursor right after it**, so Editing knows no mention format.
- **One list is open at a time.** While the snippet list is open, an "@" is filter text for it, and the other way around.

Editing alone decides when the mention list must close: when the "@" no longer opens a list, the cursor is at or before the "@", or a line break lies between them. Its query then answers nothing, and the app closes the list, so no app repeats these rules. [Contacts' search](contacts.md#search-matches-every-typed-word-in-any-field) splits on whitespace and would still match a query across two lines, which is why the line break is Editing's rule.

The "@" opens after more characters than the phone's "/" does, by your choice, so the two pickers keep separate opening rules.

The user asked that erasing back into a partial mention work as if the user had typed it: with `@ale` typed, erasing the "e" shows the list for `@al`, and so on. The user decided that Editing holds the rule for which "@" that is, so the Android Task editor uses the same one. Proposed, each a decision to confirm:

- **Editing finds the "@" whose query ends at the cursor**: the last "@" before the cursor, on the cursor's line, where the list opens and `QueryOf` answers a query. So `Ask @ana|` finds the "@" of `@ana`, `a@b|` finds none, and `@|` finds the "@" with an empty query. Its query may hold spaces, as a typed one may.
- **The app decides when to ask**: after an edit that only removes text, as the [Task editor](desktop/task-editor.md#typing-an-at-sign-mentions-a-contact) says. Editing doesn't see keys, so it can't tell an erase from a cursor move.

The desktop's Task View search box uses the same rules, through the Task editor's [alias list](desktop/task-editor.md#a-plain-text-box-can-offer-contacts-by-alias): there, the text Editing's insertion puts in place is "@" and the contact's alias, not a mention, so Editing doesn't change. Proposed, a decision to confirm.

## Public interface

Each app's Task editor uses these parts:

- **Formatting commands**: bold, italic, strikethrough, inline code, color, and headings, each from text and a selection to new text and a selection. A link is the Link snippet.
- **List commands**: Enter, Tab, and Shift+Tab in a list. Each returns null outside a list, so the key keeps its usual meaning.
- **The snippet catalog**: each snippet's name, whether it works in the Title, the input it needs, and its insertion.
- **The picker**: whether a typed "/" opens it, the snippets that match the text typed after a "/" or after where a key opened it, and the insertion in place of the "/" and that text.

Each app fills a snippet's input from a table keyed by what the snippet needs, never a `switch`, so a new snippet adds one entry. The code below is the whole interface, in `Memoria.ToDo.Shared.Editing`, and every member is a pure function:

```csharp
namespace Memoria.ToDo.Shared.Editing;

/// A field's text and its selection: the input and the result of every command.
public sealed record TextAndSelection
{
    /// Throws ArgumentOutOfRangeException when the selection isn't inside the text.
    public TextAndSelection(string text, int selectionStart, int selectionLength);
    public string Text { get; }
    public int SelectionStart { get; }
    public int SelectionLength { get; }

    /// The text with what lies from `from` to the end of the selection replaced by text, the cursor right after
    /// text, and no selection. `from` may be inside the selection. Every editor command that replaces typed text up
    /// to the cursor, such as a picker's insertion, uses it. Throws ArgumentOutOfRangeException when `from` is
    /// negative or past the selection's end, and ArgumentNullException for a null text.
    public TextAndSelection Replacing(int from, string text);
}

public static class Formatting
{
    public static TextAndSelection Bold(TextAndSelection field);
    public static TextAndSelection Italic(TextAndSelection field);
    public static TextAndSelection Strikethrough(TextAndSelection field);
    public static TextAndSelection InlineCode(TextAndSelection field);

    /// Wraps the selection in ":color(" and ")", first growing it so its edges split no escape and putting a backslash
    /// before each parenthesis in it that doesn't pair, through Rendering's ColorText.Escaped. When a palette color's markers, in either form, sit right around
    /// the selection, removes them if they name color, or puts ":color(" and ")" in their place if they name another,
    /// escaping an older bracket color's text as wrapping does. Never removes or changes a backslash already there.
    /// Throws ArgumentException when color isn't one of paletteNames.
    public static TextAndSelection Color(TextAndSelection field, string color, IReadOnlyCollection<string> paletteNames);

    /// Throws ArgumentOutOfRangeException when level isn't 1, 2, or 3.
    public static TextAndSelection Heading(TextAndSelection field, int level);
}

/// Each returns null when the cursor isn't in a list.
public static class Lists
{
    public static TextAndSelection? Enter(TextAndSelection field);
    public static TextAndSelection? Indent(TextAndSelection field);
    public static TextAndSelection? Outdent(TextAndSelection field);

    /// Adds "- " to each selected line, or removes the marker when every selected line has one.
    /// Proposed for the Android Task editor's List button. Throws ArgumentNullException when field is null.
    public static TextAndSelection ToggleBullets(TextAndSelection field);
}

public enum SnippetNeeds { None, Time, ClipboardText, ImageMarkdown, TaskToReference }

/// A built-in snippet. Apps list Snippets.All and never switch on a kind.
public interface ISnippet
{
    string Name { get; }
    bool WorksInTitle { get; }
    SnippetNeeds Needs { get; }

    /// Throws ArgumentException when the input this snippet needs is missing.
    TextAndSelection Insert(TextAndSelection field, SnippetInput input);
}

/// What the app passes in: only the part the snippet needs.
public sealed record SnippetInput
{
    public DateTimeOffset? Now { get; init; }
    public string? ClipboardText { get; init; }
    public string? ImageMarkdown { get; init; }
    public TaskToReference? Task { get; init; }
}

/// The task a reference links to: its address from Tasks, and its title's own Markdown.
public sealed record TaskToReference(string Address, string Title);

/// The built-in snippets; All lists them in the picker's order.
public static class Snippets
{
    public static ISnippet DateStamp { get; }
    public static ISnippet DateAndTimeStamp { get; }
    public static ISnippet Note { get; }
    public static ISnippet Tip { get; }
    public static ISnippet Warning { get; }
    public static ISnippet Link { get; }
    public static ISnippet Image { get; }
    public static ISnippet CodeBlock { get; }
    public static ISnippet TaskReference { get; }
    public static ISnippet Table { get; }
    public static ISnippet HorizontalLine { get; }
    public static IReadOnlyList<ISnippet> All { get; }
}

public static class SnippetPicker
{
    /// True when the character at slashIndex is a "/" at a line start or after a space.
    public static bool OpensAt(string text, int slashIndex);

    /// The snippets matching the text between the "/" and the cursor.
    /// Throws ArgumentOutOfRangeException when slashIndex isn't a "/" before the cursor.
    public static IReadOnlyList<ISnippet> Matching(TextAndSelection field, int slashIndex);

    /// The snippets the list shows: those in offered that match the text between the "/" and the cursor, in
    /// offered's order. Null when the list must close: the cursor is at or before slashIndex, OpensAt is false
    /// there, or nothing in offered matches. Throws ArgumentNullException for a null argument.
    public static IReadOnlyList<ISnippet>? ShownAt(TextAndSelection field, int slashIndex, IReadOnlyList<ISnippet> offered);

    /// The snippets a list opened at from with no "/", such as by a key, shows: those in offered that match the text
    /// between from and the cursor, in offered's order, and all of offered while nothing is typed. Null when the list
    /// must close: the cursor is before from, or nothing in offered matches, as when offered is empty. Throws
    /// ArgumentNullException for a null argument, and ArgumentOutOfRangeException when from is outside the text.
    public static IReadOnlyList<ISnippet>? ShownFrom(TextAndSelection field, int from, IReadOnlyList<ISnippet> offered);

    /// Inserts the snippet in place of the "/" and the text typed after it, through the selection's end,
    /// removed with TextAndSelection.Replacing. Throws as Matching does.
    public static TextAndSelection Insert(TextAndSelection field, int slashIndex, ISnippet snippet, SnippetInput input);
}
```

Each app's Task editor also uses the mention picker, beside the snippet picker, for the [mention list](#typing-an-at-sign-opens-the-mention-list), and it's a pure function too:

```csharp
namespace Memoria.ToDo.Shared.Editing;

public static class MentionPicker
{
    /// True when the character at atIndex is an "@" at the start of the text or after a character that isn't a letter or a digit.
    /// False for an atIndex outside the text.
    public static bool OpensAt(string text, int atIndex);

    /// The text typed between the "@" and the cursor, which the app searches contacts with; empty right after the "@".
    /// Null when the list must close: the "@" no longer opens a list, the cursor is at or before it, or a line break lies between them.
    public static string? QueryOf(TextAndSelection field, int atIndex);

    /// The index of the last "@" before the cursor, on the cursor's line, where OpensAt
    /// is true and QueryOf answers a query; null when there's none. The cursor is where QueryOf reads it.
    /// Throws ArgumentNullException for a null field.
    public static int? AtBefore(TextAndSelection field);

    /// Replaces the "@" and the text typed after it, through the selection's end, with the mention's Markdown,
    /// unchanged, through TextAndSelection.Replacing. Throws ArgumentOutOfRangeException when QueryOf would answer null, and ArgumentException for an empty mention.
    public static TextAndSelection Insert(TextAndSelection field, int atIndex, string mention);
}
```

The user decided on 2026-11-28 that **`TextAndSelection.Replacing` is the one home for replacing typed text through the selection's end.** Both pickers' `Insert`, the phone's Image snippet and "/" button, and the desktop's snippet and task lists use it, and none writes that edit itself. Its start may lie inside the selection: the desktop's task list, opened by a snippet's key, replaces from where the cursor was, and by then the selection may start before that.

## Failure modes

- **A selection outside the text** is a programming error: the command throws.
- **Missing input**, such as no time for a date stamp, is rejected before the text changes.
- **No URL on the clipboard** isn't a failure: the link waits for an address.

## Ruled out

The options below were considered and rejected, grouped by decision.

- Which snippets exist:
  - **Built-in snippets plus the user's own, synced through the repository**, or **only the user's own, seeded from the built-in set**: user snippets need a stored format, an editor for them, and sync; the built-in set covers the user's needs.
  - **A checklist item** and **a footnote**: offered as built-in snippets, and not chosen.
- How snippets are picked:
  - **Key shortcuts plus a Ctrl+Space picker**: the phone has no Ctrl key, so it would need another way. On December 6, 2026 the user chose a key picker on the desktop after all, Ctrl+/, with the phone keeping its "/".
  - **Key shortcuts only**: the same gap on the phone, and every snippet's key to remember.
- How a list opened by a key, with no "/", knows what to show (the user chose `SnippetPicker.ShownFrom` on December 6, 2026):
  - **The key types a "/" and opens the list as a typed one did**: no interface change, but a "/" lands in the text, and a space before it after a letter.
  - **Publish only the matching rule, such as `SnippetPicker.Matches(name, typed)`**: a smaller member, but the desktop would decide when its list closes itself, so "nothing matches closes" would have two homes.
- Where the palette names live:
  - **Editing reads the palette from Rendering**: the app passes the names in instead. Editing now uses Rendering for the color escape, but reading the palette there would change `Color`'s signature and every caller; decided by the session, a decision to confirm.
- How a snippet asks for its input:
  - **A typed input request on each snippet**, which the app answers: more types for the same five needs, and the app would still have to choose an answer for each kind.
- Who tells the app that the mention list must close:
  - **A separate `IsOpen` beside a throwing `QueryOf`**: two calls for each keystroke, and an app that skips `IsOpen` gets an exception or a query across lines.
  - **Each app checks the close cases itself**: the rules would live in both apps' editors.
- Who tells the app that the snippet list must close:
  - **`ShownAt` without `offered`, with the phone filtering afterwards**: the phone would repeat the "nothing left means close" check, so the rule would have two homes.
  - **An `includeTaskReference` flag**: an option for one caller, and which snippets an app offers is the app's choice.
- Where an "@" opens the list:
  - **Only at a line start or after a space, the same rule as "/"**: a mention right after "(" or "-" would need a space first.
- Where the rule for finding the "@" before the cursor lives:
  - **The desktop Task editor scans back itself, with `OpensAt` and `QueryOf`**: the rule for which "@" counts would live in the Task editor, and the Android app would copy it. The user chose `MentionPicker.AtBefore`.
- Where replacing typed text through the selection's end lives:
  - **Each caller writes it out**, as five places did: the same edit, and its bounds, in five homes. The user chose `TextAndSelection.Replacing`.
  - **`SnippetPicker.Remove`, for the "/" only**: the desktop's task list, opened from a shortcut with no "/", would keep its own copy.
  - **The phone's Image choice inserts an empty image through `SnippetPicker.Insert`**: no new member, but the desktop's copy would stay, and the phone would depend on an empty image inserting nothing.
- How the task reference escapes the title:
  - **A backslash before every `[`, `]`, and `\`**: each of the title's escapes would show its backslash, such as "ana\.pop" for a mentioned alias.
  - **The Task editor removes the escapes from a mention's text first**: a name such as `Ana *QA*` would show "QA" in italic in the reference.
  - **A backslash before a parenthesis color's colon, so it shows as written as the bracket form does** (decided by the session, a decision to confirm): the reference would stop being the title's own Markdown, to keep a limit the user only accepted.
- How the color command treats the older bracket form (decided by the session, a decision to confirm):
  - **It knows only the parenthesis form**: choosing a color on `:red[urgent]` would wrap it again, nesting a second color around the first.
  - **Changing the color keeps the bracket form**: brackets would keep being written after the user chose parentheses.
- How the color command treats a parenthesis that doesn't pair; the user chose a backslash before each one:
  - **It wraps the selection as it is**: `smile :)` would color "smile :" and leave the `)` outside the color.
- What removing a color does to the backslashes inside (decided by the session, a decision to confirm):
  - **It takes away the ones the command added**: it can't tell them from the user's, so it would silently rewrite the user's escapes.
- A selection edge inside an escape (decided by the session, a decision to confirm):
  - **The command leaves the edge where it is**: the opening marker would put the backslash before the `:`, or the closing `)` after it, so the color wouldn't open or wouldn't close.
- Which parentheses the color command escapes; the user chose Rendering's `ColorText.Escaped` on December 4, 2026:
  - **Editing skips complete inline code spans itself**, by Markdown's backtick rule: which parentheses count would live in two places, and a typed web address with a `(` that never closes, such as `https://x.org/a(b`, would take the color's `)`.
  - **Escape every parenthesis that doesn't pair, wherever it is**: inside inline code the backslash shows, so `` `f(` `` would show `f\(`.
- Whether the phone's Title opens the snippet list too (the user chose one shared rule for both apps, built in Android delivery step 13, on December 5, 2026):
  - **Built alongside the desktop fix**: would add a second module (Android Task editor) and Android tests for a bug reported only on the desktop.
  - **No: each app decides which fields offer the picker**: the two apps would differ on purpose, against Editing's promise.

## Open questions

None.
