# Task editor: how the Android app adds a task in seconds

Status: Decided

The Task editor is the Android app's Add screen: full screen, with the keyboard up and the cursor in the Title, so typing starts at once. Task View edits a task with the same screen.

## Behavior

### Add opens full screen, with the keyboard up

Add fills the screen, shows the keyboard, and puts the cursor in the Title. It has the same three fields as the [desktop Add window](../desktop/task-editor.md#add-opens-at-once-with-the-cursor-in-the-title): Title, Description, and Tag. Title and Description use the standard Android text field that [How the apps fit together](../overview.md#each-app-edits-in-its-own-text-box-with-shared-commands) picks.

Proposed, each a decision to confirm:

- Add accepts typing within 1 second of a cold start, when the app isn't running, and within 300 milliseconds of a warm start, when it is. The [proof on a phone](README.md#a-proof-on-a-phone-comes-before-any-other-android-work) measured both, as below.
- The keyboard's Next key in the Title moves to the Description, as Enter does on the desktop.
- A Save button in the top app bar saves the task and closes Add. A task with an empty Title can't be saved, as on the desktop.

The proof measured Add on a Pixel 10 Pro, from when Android started to open it. A warm start adds about 25 ms before the app's own clock starts, so its slide-in figure is an estimate:

| Start | Runs | Keyboard starts to appear | Keyboard finishes sliding in |
| --- | ---: | ---: | ---: |
| Cold | 10 | 259 ms median, 371 ms at most | 574 ms median, 802 ms at most, in the 9 runs that recorded it |
| Warm | 2 | 144 and 157 ms | about 460 ms |

The cold start meets its target either way. The warm start meets its target only if typing counts from when the keyboard starts to appear. The slide-in, which Android runs, takes about 300 ms by itself. Proposed, a decision to confirm: Add accepts typing once the keyboard starts to appear with the cursor in the Title, and the slide-in doesn't count.

[Delivery step 3](README.md#delivery-backlog) checks the built Add against these targets, opened from the [app shortcut](shell.md#four-ways-lead-into-the-app). Decided by the session, each a decision to confirm:

- **The check is by hand, on a phone, not a test.** An emulator draws its screens in software, so its times say nothing about a phone, and no workflow has a phone. You run Add 10 times cold and 5 times warm from the shortcut, on a release build, and the results join the table above, beside the proof's.
- **Add logs at Debug how long it took to accept typing**, from when Android started the app's process for a cold start, or from when Android asked for Add for a warm one, to when the keyboard starts to appear. It counts from Add's own screen, which opens after Shell's entry screen, so for a warm start from the shortcut the hand check counts instead from Shell's Information entry "Opening the app from the app shortcut" to Add's Debug entry, by logcat's timestamps, and the entry screen's cost is in the figure. So the hand check reads its times with `adb logcat`, and a slow start can be explained from the log.
- **A run that misses a target doesn't block the step**, since the proof measured these targets on the same screen. It's recorded, and its cause becomes a backlog item.

The app loads the tasks in the clone when it starts, before Add shows, as the [composition root](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) does. Until [sync](README.md#delivery-backlog) brings the desktop's tasks, the clone holds only what the phone added, so the load costs little. Step 5 measures it again with a full clone.

### A toolbar above the keyboard runs the common commands

A phone keyboard has no Ctrl key, so a toolbar sits just above the keyboard. The table lists its buttons and the [Editing](../editing.md) command each runs:

| Button | What it runs |
| --- | --- |
| Bold | Bold |
| Italic | Italic |
| List | The bulleted-list command, which [Editing proposes](../editing.md#lists-continue-as-you-type) |
| Color | Color, after the user picks from a list of the palette's colors |
| Image | The image snippet, with a picture the user picks |
| / | Types a "/" at the cursor, which opens the [snippet list](#typing-a-slash-opens-the-snippet-list-and-lists-continue-on-enter), the one picker the phone has |

Proposed, each a decision to confirm:

- Editing's other commands, such as strikethrough and headings, have no button: the user types their Markdown or picks a snippet.
- A button that doesn't work in the focused field is turned off. In the Title, List and Image stay turned off since Editing runs them only in the Description; "/" stays turned off in the Title until [delivery step 13](README.md#delivery-backlog) brings Editing's Title snippet picker to the phone.
- The Image button and the "/" list's Image open Android's Photo Picker, which needs no storage permission and falls back to the system's file picker on phones without it ([Photo Picker](https://developer.android.com/training/data-storage/shared/photopicker)). An image can also be [pasted or dropped into the Description](#pasting-or-dropping-an-image-into-the-description-keeps-it-as-on-the-desktop), proposed for step 10.

Pictures are shrunk with Android's own image tools, as [Tasks](../tasks.md#images-are-at-most-1-mb-and-live-beside-their-task) decides. The composition root supplies them, as the [platform](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) says. Decided by the session, each a decision to confirm:

- **The Add screen reads the picked picture's bytes itself**, from the content address the Photo Picker returns, in Android-only code inside the Task editor. Then it hands them to Tasks, which saves the image beside the draft and gives back its Markdown, and the image snippet inserts that at the cursor. So the picker needs no port of its own: the plain class behind Add gets bytes, and its unit tests pass bytes too.
- **The image's alt text is empty.** The desktop's [Image](../desktop/task-editor.md#every-formatting-command-and-snippet-has-a-key) passes a file's name, but a picked picture's name is a number the phone made up, such as `1000012345.jpg`.
- **The "/" picker offers every snippet but the task reference**, until [Edit and Task View](README.md#delivery-backlog) bring a way to pick a task on the phone. The user decided step 3 adds no task picker, since adding a task in seconds rarely needs one. More generally, the picker leaves out any snippet whose input the phone can't give yet.
- **The link snippet reads Android's clipboard when it runs**, which shows Android's own notice that the app read it, on Android 12 and later ([clipboard access](https://developer.android.com/about/versions/12/behavior-changes-all#clipboard-access-notifications)).

### Pasting or dropping an image into the Description keeps it, as on the desktop

The user asked that a pasted image work as on the desktop, where [pasting or dropping an image](../desktop/task-editor.md#keys-save-close-and-move-between-fields) runs the image snippet: the Description gets the image's link, and the image is kept in the task's images folder. Before step 10, the phone inserted no pasted image. Proposed for [delivery step 10](README.md#delivery-backlog), each a decision to confirm. Built in step 10; its tests on an Android emulator haven't run yet, nor the hand check of an image from a real keyboard:

- **An image that reaches the Description runs the image route the Image button runs**: Tasks keeps the image, shrunk to [1 MB](../tasks.md#images-are-at-most-1-mb-and-live-beside-their-task), and the image snippet inserts its Markdown at the cursor, in place of the selection. In Add, the image waits beside the draft, and in Edit, it [waits in Tasks' edit images folder until Save](#edit-opens-the-same-screen-for-a-task-in-task-view), as a picked picture does.
- **Three ways reach it**: the keyboard's own image insertion, such as Gboard's clipboard, stickers, and GIFs; Paste from the text's menu, when Android's clipboard holds an image; and a drop from another app on a split screen. Android delivers all three through one hook, AndroidX's [OnReceiveContentListener](https://developer.android.com/develop/ui/views/receive-rich-content), which the editor's fields already support, since they're AndroidX text fields. AndroidX Core comes with the packages the app has, so nothing new is added.
- **The Description tells keyboards it takes images**, so a keyboard sends the image itself, not a link to it. The Title doesn't, so keyboards don't offer images there.
- **The Title ignores images**, as on the desktop: an image pasted or dropped there inserts nothing, and text pastes as usual.
- **Content with no image keeps Android's usual paste**, so text pastes as text, as the desktop's Ctrl+V does.
- **The rules that choose what to insert sit in a plain class**, which PC unit tests run with described content, as the other editor rules do. Reading the bytes stays in the Android-only code that reads a picked picture.

Decided by the session, each a decision to confirm:

- **When content holds an image, only its first image is inserted, and the rest is ignored**, text included. The desktop's Ctrl+V takes the clipboard's image alone, and its drop uses only the first file.
- **The image is read at once, when it arrives**, before the editor returns to Android. A keyboard grants access to its image only for a moment.
- **A pasted image's alt text is empty**, as a [picked picture's](#a-toolbar-above-the-keyboard-runs-the-common-commands) is, so the phone has one rule. The desktop writes `image` when the image has no name.
- **An animated GIF from the keyboard keeps only its first frame**, since Tasks [saves every format but PNG and JPEG as PNG](../tasks.md#images-are-at-most-1-mb-and-live-beside-their-task), as the desktop does.
- **The Image button still opens the Photo Picker and doesn't read the clipboard**, unlike the desktop's Ctrl+Shift+I, since Paste already inserts the clipboard's image, and reading the clipboard shows Android's notice.
- **The Task editor logs at Debug where an image came from**, the keyboard, Paste, or a drop, and how many other items it ignored. Tasks already logs the kept image, and a failure is logged where it ends, as for a picked picture.

One new [UX test](../test-selection.md#each-screen-has-at-most-10-ux-tests) on Add follows the common path: pasting an image into the Description, seeing its link at the cursor, and saving the task with the image in its folder. Add then has nine UX tests, and Edit keeps its one, since Edit inserts through the same rules, which unit tests cover. A real keyboard's image insertion is checked by hand on a phone, as [step 10](README.md#delivery-backlog) says.

### Typing a slash opens the snippet list, and lists continue on Enter

The user decided on 2026-11-28 that step 3 brings both, as the desktop then had them. On December 6, 2026 the desktop moved its list to [Ctrl+/](../desktop/task-editor.md#ctrl-opens-the-snippet-list-at-the-cursor), and the user decided the phone keeps the typed "/", since its keyboard has no Ctrl key:

- **Typing "/" in the Description, at a line start or after a space, opens a dropdown under the field** listing Editing's [matching snippets](../editing.md#a-slash-or-ctrl-opens-the-snippet-picker), without the task reference, as [above](#a-toolbar-above-the-keyboard-runs-the-common-commands). It narrows as the user types. A tap inserts the snippet in place of the "/" and the typed text. Back closes it and keeps the text, as the [mention list](#typing-an-at-sign-mentions-a-contact) does; otherwise Editing's [`ShownAt`](../editing.md#a-slash-or-ctrl-opens-the-snippet-picker) decides what it shows and when it closes, keeping the text, given the snippets the phone offers. In [delivery step 13](README.md#delivery-backlog), the Title opens the same list with only the snippets that [work in a Title](../editing.md#snippets-insert-common-blocks) (still without the task reference while the phone has no task picker), and the toolbar's "/" button turns on in the Title.
- **The toolbar's "/" button types a "/" at the cursor**, which opens the same list, so the phone has one picker, not a dialog of its own.
- **Enter in a Description list item runs Editing's [list Enter rule](../editing.md#lists-continue-as-you-type)**: the keyboard's line break continues the list, or ends it on an empty item, as on the desktop.

Decided by the session, each a decision to confirm:

- **Tapping the Image snippet in the list removes the "/" and the typed text, then opens the Photo Picker at that cursor**, as the Image button does.
- **The phone has no Tab key, so it has no indent or outdent.** No backlog row adds them; a later design would add toolbar buttons if they're wanted.
- **The toolbar's "/" button types " /", a space then the slash, when the cursor sits right after a character that isn't a space on its line**, so the list always opens, since Editing [opens it](../editing.md#a-slash-or-ctrl-opens-the-snippet-picker) only at a line start or after a space. With text selected, the button replaces the selection, as typing would.

### Tags sit as chips under the Title

The five most-used tags show as chips under the Title, and tapping one chooses it. They're counted as [Tasks](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) decides.

Proposed, each a decision to confirm:

- A chosen tag shows as a checked chip, and tapping it again clears it.
- A "+" chip opens a field that suggests the tags in use, for a tag that isn't among the five.

The user's earlier decision followed one tag per task, with one chip at most checked. A task now has [several tags in order](../tasks.md#a-tasks-tags-are-an-ordered-list-and-the-first-one-groups-it), and the first one groups it. Proposed, a decision to confirm: several chips can be checked, and the task's tags take the order the chips were checked in, so the first chip checked groups the task. Choosing a tag in the "+" field adds it at the end. A task opened in Edit keeps its tags' order, and clearing a chip removes only that tag. Tags typed in the "+" field follow [Tasks' tag rule](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case), through `TagName.Normalize`, and once a task has 15 tags, unchecked chips and the "+" chip are turned off, as Tasks' [limit](../tasks.md#a-tasks-tags-are-an-ordered-list-and-the-first-one-groups-it) and the desktop's add pill do.

The user decided the chips are colored, and do nothing more. Each chip takes the color its tag [shows](../rendering.md#thirty-tag-colors-stay-distinct-in-both-themes), from Rendering's `TagColors.ForTag`: its kept color, or its default, as the user decided on 2026-11-28 for both apps. Rendering's text color goes on it, so a tag looks the same on both apps and in Task View's group headings. Unlike the desktop's [pills](../desktop/task-editor.md#a-tasks-tags-are-pills-in-order-and-a-drag-reorders-them), the phone has no color picking, no larger first chip, and no drag: the task's tags keep the order the chips were checked in. So until a later design adds it, the phone can't show which tag groups the task, or change a tag's color. [Tasks](../tasks.md#each-tags-color-is-kept-in-one-synced-file) keeps each tag's color in the clone, and [Rendering](../rendering.md#thirty-tag-colors-stay-distinct-in-both-themes) names the 30 colors and picks a tag's default.

Decided by the session, a decision to confirm: **the five chips are the five most-used tags, whether checked or not**, so a chip never moves while the user taps it. A tag chosen in the "+" field that isn't among the five shows as an extra checked chip after them, and clearing it removes it. The desktop's [menu](../desktop/task-editor.md#a-tasks-tags-are-pills-in-order-and-a-drag-reorders-them) counts eight and leaves out the task's own tags, since it lists only tags to add; the phone's chips show both.

### Back keeps a draft on this phone

Proposed: drafts work as on the [desktop](../desktop/task-editor.md#closing-without-saving-keeps-a-draft-on-this-device). Back, or leaving the app, keeps Add's text as a draft, the next Add opens with it, and a Clear button in the top app bar clears it. The draft is saved in the app's private storage, outside the clone, and never syncs. This is a decision to confirm.

The draft and its images live in the phone's [device folder](configure.md#each-setting-has-one-owner), which the composition root passes to Tasks as the desktop's does. Decided by the session, each a decision to confirm:

- **Add keeps the draft when its screen stops**, Android's [onStop](https://developer.android.com/guide/components/activities/activity-lifecycle#onstop), which runs on Back, on Home, and when another app comes in front. Android may end a stopped app's process without warning, so a later moment could lose the text.
- **Add keeps the focused field and both fields' cursors when Android recreates its screen**, on rotation, or when the process ended while the Photo Picker was in front, so a picked picture lands where the cursor was. The text comes back from the draft Add kept on stop.
- **Save closes Add**: once Tasks saved the task, Add starts a new, empty draft and closes. A task saved before a notice failed counts as saved, as on the desktop, and Add closes once its [message](#failure-modes) is dismissed.
- **A draft that can't be read** opens Add empty, with the desktop's message, and the unreadable file stays until the user types something to replace it. The user decided this rule lives in [Tasks](../tasks.md#a-draft-waits-on-this-device-until-its-saved), so both apps' Add screens follow it: keeping a blank draft never replaces a kept draft that can't be read, and Clear still deletes it. The desktop's Add drops its own copy of the rule in the same change, with its behavior unchanged.

### Edit opens the same screen for a task in Task View

An expanded task's Edit button in [Task View](task-list.md#swipes-resolve-and-delete-and-a-drag-moves-a-task) opens this screen with the task. Saving works as in Add.

Back discards the change, and Task View shows an Undo bar, as Esc does on the [desktop](../desktop/task-list.md#edit-description-turns-the-right-side-into-the-editor). You chose the discarded-edit event for this on November 28, 2026.

The user reported that saving an edit closes the app, and that Back in Edit leaves the app. Proposed for [delivery step 12](README.md#delivery-backlog): **closing Edit, by Save or by Back, shows Task View again**, with the task still expanded, and a Back there leaves the app. The cause is most likely a crash in Task View when it shows again, so the fix is in the [Task list](task-list.md#task-view-shows-again-when-edit-closes), and Edit's own rules don't change. Edit opens with the keyboard up, and Android's Back first hides the keyboard. You chose to keep that order on November 30, 2026, as in every Android app: Back hides the keyboard, the next Back closes Edit, and one more leaves the app. A user who hides the keyboard first, or taps outside the fields, gets the two Backs.

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **Edit is its own screen, `memoria.todo.taskeditor.EditActivity`, on the same fields, toolbar, and chips as Add.** It has no Clear button and no draft: an edit's text lives only while the screen is open, as on the desktop.
- **Edit keeps the task it started from, its text, and its cursors when Android recreates its screen**, through Android's saved screen state, so rotating the phone or a process ended while the Photo Picker was in front loses nothing. The state holds a JSON copy of the starting task and the edited draft, written by a source-generated serializer, beside the focused field and both fields' cursors.
- **An edit has changes when its title, description, or tags differ from the task it started from**, tags in order, as on the [desktop](../desktop/task-list.md#tags-changed-during-an-edit-save-with-the-edit). Back with no changes deletes the edit's waiting images, closes Edit, and reports nothing. When the images can't be deleted, Edit stays open and shows why, in Task View's [words for a failed change](task-list.md#failure-modes).
- **A successful Save also deletes the edit's waiting images**, even when nothing changed, since the saved task no longer needs the ones it doesn't link. When they can't be deleted, the task stays saved: Edit shows "The task was saved, but its unused editing images could not be removed." with the reason in a dialog, as for a [saved task whose notice failed](#failure-modes), closes when the user dismisses it, and logs the failure at Error.
- **A picture picked in Edit waits in Tasks' edit images folder until Save**, as the desktop's pasted images do, and Task View deletes it when a discarded edit's Undo bar goes away.
- **The "/" list still leaves out the task reference**, since step 4 brings no task picker; tapping a task link is how the phone follows one.

### The editor styles Markdown in place, with no preview

As on the [desktop](../desktop/task-editor.md#the-editor-styles-markdown-in-place-with-no-preview), the fields show Markdown source styled in place, from [Rendering's styled spans](../rendering.md#titles-and-the-editor-get-styled-spans-not-html). Add has no preview and no web view, so it never waits for one. A saved new task goes to the top of the order.

Decided by the session, each a decision to confirm:

- **Each style takes its color and size from [Rendering's text look](../rendering.md#headings-links-code-and-italic-text-have-one-look-in-each-theme)** for the phone's light or dark theme, so a heading or a link looks as it does on the desktop. Markers are dimmed to the text look's [marker opacity](../rendering.md#titles-and-the-editor-get-styled-spans-not-html). Code shows in Android's monospace font, since the phone has no Consolas.
- **The fields restyle after each change**, from Rendering's spans of the whole field. A task's text is short, so restyling all of it costs less than tracking what changed; Rendering's [spans](../rendering.md#titles-and-the-editor-get-styled-spans-not-html) never overlap, so the field drops its old styles and applies the new ones.

### Typing an at sign mentions a contact

The user decided that the phone gets the full "@" list and the mention chips, as the [desktop](../desktop/task-editor.md#typing-an-at-sign-mentions-a-contact) has them: the same search, the same rows, the same templates, chips that show each contact's [live text](../contacts.md#a-mentions-text-is-rebuilt-from-the-contact-each-time-it-shows), and a chip that a deletion removes whole and the cursor can't enter. Only what a touch screen changes differs. Proposed, each a decision to confirm:

- **The list opens as a dropdown under the field being typed in**, and a tap chooses a contact. It closes as the desktop's does, including when its field loses the focus, such as when the user taps the other field, and on Back.
- **A button at the list's top shows the current template, and a tap on it moves to the next one**, since a phone keyboard has no Tab key. Decided by the session, a decision to confirm: the button shows the first row's contact in the current template, as the desktop's header does with no contact moved to, and shows only while there are two or more templates, since with one a tap would do nothing.
- **The title and the description both take mentions and chips**, as the desktop's fields do.
- **Tapping a contact moves its template to the top of the list**, as on the [desktop](../desktop/task-editor.md#the-list-starts-on-the-template-used-last), so the phone also starts on the template used last.
- **The toolbar gets no "@" button**, since every phone keyboard has the key.

**Decided by the user for [delivery step 8](README.md#delivery-backlog): a chip is drawn with an Android [ReplacementSpan](https://developer.android.com/reference/android/text/style/ReplacementSpan) over the mention's Markdown**, which draws the live text on Rendering's mention background. The field's text stays the task's Markdown, so saving keeps every mention as it is. The field moves the cursor out of a chip to its nearer side, and widens a deletion that touches a chip to the whole mention, through Rendering's [`Mentions.Outside` and `Mentions.Widened`](../rendering.md#public-interface), so the keyboard's delete key removes it whole. The keyboard still reads the hidden Markdown, so its suggestions may act on it; the user accepted this.

Proposed for [delivery step 8](README.md#delivery-backlog), each a decision to confirm:

- **The list shows up to seven contacts, opens again when an erase leaves the cursor after a partial mention, and starts on the first template**, as the desktop's does, through the [shared rules](#both-apps-share-the-mention-rules-through-contacts-and-rendering).
- **A failed template move keeps the mention** and shows the desktop's words in Add's message line.
- **A mention in a title in Task View shows as the same chip**, through the shared [title helper](#public-interface), so a mention looks the same in both screens.
- **The list's rules sit in plain classes the PC tests run.** UX tests on a device check only the common path: typing "@", tapping a contact, seeing its chip, and deleting it whole.
- **While Add or Edit is started, it redraws its chips each time Contacts changes**, such as after a sync renames a contact. It keeps the text and the cursor where they are, and stops listening when the screen stops, as Task View does for its [mentions](task-list.md#mentions-show-each-contacts-current-details). When the screen starts again, it redraws its chips once, since Contacts may have changed while it was stopped. Decided by the session after the independent review, a decision to confirm.
- **The snippet list, the "@" list, and the search box's "@" list draw one shared dropdown**, so its look and its keyboard handling have one home. Decided by the session after the independent review.

### Both apps share the mention rules through Contacts and Rendering

The desktop holds mention rules that aren't about WPF, which the phone needs too, and a copy is ruled out by the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication). **The user decided for [delivery step 8](README.md#delivery-backlog) that each rule moves to the shared module that owns its data, and that Contacts may use Rendering**, a new edge in the [module map](../modules.md#module-map). Rendering uses no module, so no loop forms; Sync, which uses Contacts, then builds with Rendering too. The desktop calls the shared rules instead of its own copies, with its behavior unchanged:

- **[Contacts](../contacts.md#both-apps-share-their-mention-rules-through-contacts)** publishes the "@" list's choices, a row's text, and the live texts, from the desktop's [ContactPicking.cs](../../../src/Desktop/TaskEditor/ContactPicking.cs), [MentionPicking.cs](../../../src/Desktop/TaskEditor/MentionPicking.cs), [MentionRow.cs](../../../src/Desktop/TaskEditor/MentionRow.cs), [MentionChips.cs](../../../src/Desktop/TaskEditor/MentionChips.cs), and [LiveMentions.cs](../../../src/Desktop/TaskList/LiveMentions.cs).
- **[Rendering](../rendering.md#public-interface)** publishes the chip's ranges, from [MentionChips.cs](../../../src/Desktop/TaskEditor/MentionChips.cs), and a title as plain text, from [TaskReferencePicking.cs](../../../src/Desktop/TaskEditor/TaskReferencePicking.cs), which the widget needs too.

Where "@" opens the list, and how a choice replaces what was typed, stay Editing's, through its [mention picker](../editing.md#public-interface).

### A plain text field can offer contacts by alias

The user decided that typing "@" in Task View's [search box](task-list.md#search-narrows-the-list) offers contacts by alias, as the [desktop's search box](../desktop/task-editor.md#a-plain-text-box-can-offer-contacts-by-alias) does. Decided by the session for [delivery step 8](README.md#delivery-backlog), each a decision to confirm:

- **The Task editor publishes the list for any plain text field**, as `ContactAliasList` [below](#public-interface), as the desktop's Task editor does. So the dropdown, its rows, and its opening and closing rules have one home on the phone, shared with the editor's "@" list.
- **It opens and closes as the editor's "@" list does**, by Editing's rule, including after an erase, with the same rows, but no template button, since what it inserts isn't a mention.
- **A tap on a contact replaces the "@" and the text typed after it with Contacts' [search word](../contacts.md#both-apps-share-their-mention-rules-through-contacts) for it**, "@" and its alias, through Editing's mention picker, with the cursor right after it and no space added. It moves no template.
- **While it's open, Back closes it first**, so the field's screen sees Back only while the list is closed. A phone has no Tab, Down, or Up to take.
- **It logs at Debug** when it opens, including after an erase, when it closes because nothing matches, and the ID of a contact chosen. It writes no Information entry, since a pick only changes the box's text, and nothing in it can fail: Contacts' search reads the loaded contacts.
- **Its rules sit in the plain classes the editor's "@" list uses**, which the PC tests run with a fake field. The one [UX test](task-list.md#search-narrows-the-list) is Task View's.

## Public interface

Shell and the Task list use these parts:

- **Show Add**: opens Add, with the draft if there is one. Shell calls it from the app shortcut and the widget, and the Task list from its floating button.
- **Edit a task**: opens this screen with one task, and reports whether the user saved or left. The Task list calls it from Edit.
- **The tag chips**: the tags its caller gives, as chips in that order, reporting the chosen tags in the order they were checked. Add gives the five most-used tags. The Task list gave its tags in the tags' order, to filter, with one chip at most checked; proposed for [delivery step 10](README.md#delivery-backlog), a decision to confirm, it gives each [group heading's](task-list.md#open-tasks-show-grouped-by-their-first-tag-with-one-task-open-at-a-time) tag as one chip, not checked.
- **The "@" list for a plain text field**: contacts by alias, for Task View's search box.

The composition root gives the Task editor [Contacts](../contacts.md#public-interface), for the "@" list and the chips, as the desktop's does.

Proposed for [delivery step 3](README.md#delivery-backlog), a decision to confirm: `Create` takes what Add saves into and shows. The tag colors color the chips:

```csharp
namespace Memoria.ToDo.Android.TaskEditor;

/// The Add screen.
public interface IAddScreen
{
    /// Opens Add in front of the app's other screens.
    void Show();
}

public static class AddScreen
{
    /// Prepares Add. Its Show asks screens to open Add's activity, which adds each task to tasks and keeps
    /// the draft there, colors the tag chips from tagColors, and dates the date stamps with time.
    /// Throws ArgumentNullException when an argument is null.
    public static IAddScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The palette's names come from [Rendering](../rendering.md#six-colors-read-well-in-light-and-dark-themes), which the Task editor may use, so `Create` doesn't take them.

For [delivery step 4](README.md#delivery-backlog), Edit is created as Add is. Saving reports nothing, since Task View shows the saved task when it comes back in front:

```csharp
namespace Memoria.ToDo.Android.TaskEditor;

/// An edit the user left with changes, without saving: the task it started from, and its text and tags then.
public sealed record DiscardedEdit(Memoria.ToDo.Shared.Tasks.TaskItem Started, Memoria.ToDo.Shared.Tasks.TaskDraft Edited);

/// The Edit screen.
public interface IEditScreen
{
    /// Opens Edit in front of the app's other screens, with the task's title, description, and tags.
    void Show(Memoria.ToDo.Shared.Tasks.TaskItem task);

    /// Opens Edit again with an edit the user left, for Undo, as if it had never closed.
    void Show(DiscardedEdit discarded);

    /// Raised on the UI thread when the user leaves an edit with changes, without saving.
    event System.EventHandler<DiscardedEdit>? Discarded;
}

public static class EditScreen
{
    /// Prepares Edit. Its Show asks screens to open Edit's activity, which saves the edit through tasks,
    /// colors the tag chips from tagColors, and dates the date stamps with time.
    /// Throws ArgumentNullException when an argument is null.
    public static IEditScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The user decided that each caller supplies the shared row with chips it has already worked out. Add and Edit keep their selection and tag-limit rules in the editor; Task View supplies its group headings' chips. The value type has no Android types and builds for both targets, with its API lines in the module's common public API file:

```csharp
namespace Memoria.ToDo.Android.TaskEditor;

public sealed record TagChip(string Tag, bool IsChecked, bool IsEnabled, Memoria.ToDo.Shared.Rendering.TagColor Color);
```

The row hands over an Android view, so it builds only for Android under the [platform's rule](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root), chosen on November 28, 2026. Its public API lines live in the module's `AndroidAPI` folder. The user also chose to remove its unused color-service argument: the caller has already chosen the colors.

```csharp
using Android.Content;
using Android.Views;

namespace Memoria.ToDo.Android.TaskEditor;

/// A row of tag chips that scrolls sideways, each in its tag's color. Used on the UI thread.
public interface ITagChipRow
{
    /// The view that shows the row.
    View View { get; }

    /// Shows the chips in order, each checked, enabled, and colored as it says, in the phone's theme.
    void Show(System.Collections.Generic.IReadOnlyList<TagChip> chips);

    /// Raised with a chip's tag when the user taps it. The row doesn't check or clear the chip itself.
    event System.EventHandler<string>? Tapped;
}

public static class TagChipRow
{
    /// Makes a chip row in context. Throws ArgumentNullException when context is null.
    public static ITagChipRow Create(Context context);
}
```

Task View's titles show with the same styling as the editor's fields, so the Task editor shares it, Android-only too. Decided by the session for step 4, a decision to confirm: one public helper, rather than a copy of the field styling in the Task list:

```csharp
using Android.Widget;

namespace Memoria.ToDo.Android.TaskEditor;

public static class MarkdownText
{
    /// Shows a title's Markdown in view as styled text, from Rendering's spans in the phone's theme, with the
    /// Markdown markers hidden. A tap on a link calls openLink with its address, without triggering the view's
    /// ordinary click action. Other taps still reach that action; the view opens nothing itself.
    /// Throws ArgumentNullException when an argument is null.
    public static void ShowTitle(TextView view, string markdown, System.Action<string> openLink);
}
```

Proposed for [delivery step 10](README.md#delivery-backlog), each a decision to confirm, and built: Task View's titles become [selectable by a long press](task-list.md#a-long-press-selects-text-to-copy), and a long press on a mention [shows its card](task-list.md#a-long-press-on-a-mention-shows-the-contacts-card). Both are in how a title's view handles touches, which `ShowTitle` owns, so it takes one more action and replaces the declaration above, with Task View adapted. Add and Edit don't call it, so their fields don't change:

```csharp
public static class MarkdownText
{
    /// Shows a title's Markdown in view as styled text, as above, and makes it selectable: a long press on a word
    /// selects it, with Android's Copy action, and a long press on a mention calls showContact with its address and
    /// selects nothing. A tap on a link calls openLink with its address. While text is selected, a tap only clears the
    /// selection; otherwise other taps still reach the view's ordinary click action. The view opens nothing itself.
    /// Throws ArgumentNullException when an argument is null.
    public static void ShowTitle(
        TextView view, string markdown, System.Action<string> openLink, System.Action<string> showContact);
}
```

For [delivery step 12](README.md#delivery-backlog), `ShowTitle` keeps this declaration. How it now finds the mention or link under a finger is in [Task list](task-list.md#a-long-press-on-a-mention-shows-the-contacts-card).

Proposed for [delivery step 8](README.md#delivery-backlog), a decision to confirm: Add's and Edit's `Create` also take Contacts, as this page [says above](#public-interface). These declarations replace steps 3's and 4's, with their callers adapted. `ShowTitle` keeps its declaration and draws a mention as a chip; Task View passes it the title with its mentions' current text:

```csharp
public static class AddScreen
{
    /// As step 3's Create, and also offers contacts from contacts in the "@" list, and shows mentions as chips.
    /// Throws ArgumentNullException when an argument is null.
    public static IAddScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}

public static class EditScreen
{
    /// As step 4's Create, with contacts as AddScreen's. Throws ArgumentNullException when an argument is null.
    public static IEditScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The Task editor's project gains a reference to Contacts', which the [module map](../modules.md#module-map) allows.

Decided by the session for [delivery step 8](README.md#delivery-backlog), a decision to confirm: the [list for a plain text field](#a-plain-text-field-can-offer-contacts-by-alias), Android-only, with its public API lines in the module's `AndroidAPI` folder. It takes the screen, whose Back it needs:

```csharp
using Android.Widget;

namespace Memoria.ToDo.Android.TaskEditor;

public static class ContactAliasList
{
    /// Typing "@" in field lists contacts from contacts in a dropdown under it, each as its full name and alias,
    /// narrowing as the user types, with no template button. A tap on a contact leaves Contacts' search word
    /// for it, "@" and its alias, in place of the "@" and what was typed after it, with the cursor after
    /// it. Back closes the open list before screen sees it. The list closes when nothing matches, and when
    /// field loses the focus. Logs to logger. Call once per field, on the UI thread; the list lives as long as
    /// the field. Throws ArgumentNullException when an argument is null.
    public static void Attach(
        AndroidX.Activity.ComponentActivity screen,
        EditText field,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Serilog.ILogger logger);
}
```

## Failure modes

- **Saving fails, an image can't be saved, or the draft can't be read**: Add handles it as the [desktop does](../desktop/task-editor.md#failure-modes), with the words both apps share from the [shared platform](../modules.md#both-apps-word-and-log-a-failed-store-call-the-same-way) and [Tasks](../tasks.md#both-apps-add-show-the-same-words-for-a-failed-save-and-an-unreadable-draft), as the user decided on 2026-11-28. Decided by the session, a decision to confirm: Add shows the message in a line under the top app bar, which stays until the next save, Clear, or edit, rather than in a bar that disappears on its own.
- **No repository folder is selected** (`NoRepositoryFolderException`): not a failure Add knows. The phone's clone folder is fixed and the [composition root](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) selects it at start, so no message tells the user to choose a folder, and the failure passes on as an error no module handles. The user decided this on 2026-11-28.
- **The task is saved, but a notice or the local save report fails after it** (`NoticeFailedException`): the task counts as saved, so Add starts a new, empty draft, as a save does. The user decided on 2026-11-28 that the shared "Saved, but the app couldn't finish updating" message then shows in a dialog over Add, and Add closes when the user dismisses it, as the desktop's message box shows it after Add closes. The failure is logged once, at Error.
- **The user leaves the Photo Picker without a picture**: nothing is inserted, with no message.
- **The picked picture can't be read, or isn't a picture Android can decode**: nothing is inserted, and Add shows why, as for an image that can't be saved, in the [words both apps share](../tasks.md#both-apps-add-show-the-same-words-for-a-failed-save-and-an-unreadable-draft), from Tasks' `TaskFailureText.ImageMessageOf`, as the user decided on 2026-11-28.
- **A pasted or dropped image can't be read, isn't an image Android can decode, can't be shrunk to 1 MB, or can't be kept**: the same as for a picked picture. Nothing is inserted, the message line shows why, the text, cursor, and focus stay as they were, and the next image added clears the message, as on the [desktop](../desktop/task-editor.md#keys-save-close-and-move-between-fields). Proposed, a decision to confirm.

## Ruled out

The options below were considered and rejected.

- **The chip row recomputing selection, enabled state, and color from tag names**: the editor's rules would have two homes. Keeping a color-service argument that it no longer uses would also make its public interface misleading.
- **An expanding bottom sheet**, and **full screen with "/" only, and no toolbar**: offered, and not chosen.
- **Mentions only shown on the phone, with no "@" list until a later design**: the user chose the full list and the chips on the phone too.
- **Following one tag per task only when the Android app is built**, with the Deferred tag questions: fewer edits now, but this page would describe several checked chips that Tasks rejects. Superseded once Tasks took [several tags in order](../tasks.md#a-tasks-tags-are-an-ordered-list-and-the-first-one-groups-it).
- **Copying the desktop Add's rule for an unreadable draft into the phone's Add**: the rule would have two homes, which the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication) forbids.
- **Timing Add on an emulator in a test**: an emulator draws in software, so its times say nothing about a phone, and a timing test would fail at random.
- How the tag chips look:
  - **The desktop's pills on the phone**, with a long press that picks one of the 30 colors, a larger first tag, and a drag that reorders: full parity, but about as much screen work as the rest of Add, for something the desktop already does.
  - **Plain chips, with no color**: the least work, but a tag would look different on each app.
- Where the rule for an unreadable draft lives:
  - **A shared Add flow in Tasks**, which both apps' Add screens drive through a small port: one home for the whole flow, but a larger interface shaped by two different screens, since the desktop hides a window and can stay open after a save, while the phone closes a screen.
- **A task picker dialog in step 3**, with a search field and the tasks it finds: every snippet would work from the start, for one more dialog that adding a task rarely needs.
- How a pasted image reaches the editor:
  - **Only the text menu's Paste, by overriding the field's paste**: keyboards' images and drops wouldn't work, and Gboard's clipboard is how most phone users paste.
  - **Moving a pasted image into the Description when it lands in the Title**: the desktop ignores it there, and the cursor would jump to another field.
- When the phone gets the typed "/" list and list continuation:
  - **Both deferred to a backlog row**: step 3's Add would differ from the desktop's in two common habits.
  - **List continuation now, the typed "/" list later**: the toolbar's "/" would keep a dialog of its own, so the phone would have two pickers.
- Where Add shows that a saved task's notices failed:
  - **A toast after Add closes**: it disappears on its own, which this page already turned down for Add's other messages.
  - **Add stays open on a new, empty draft, with the message in its line**: a save that counts as saved would then not close Add, unlike every other save.
- Where the mention rules both editors share live:
  - **The same split with no new edge**: the list's choices go to Contacts, the ranges and plain text to Rendering, and each caller looks up a chip's live text through Contacts and falls back to the stored text itself. No map change, but the fallback would have a home in each app.
  - **A new shared module, Mentions**, using Contacts, Editing, and Rendering, holding every mention rule both editors share: one home for all of them, but a new project and map row for about 150 lines, which [Modules](../modules.md#ruled-out) turned down for a smaller case.
- How a chip is drawn:
  - **A field that holds the shown text**, with a map from shown offsets to Markdown offsets that the editor keeps up to date and turns back into Markdown on save: the keyboard would see only what the user sees, but every edit and the Undo history would go through the map, about as much code again as the chips.
- How Back works while the keyboard shows; you chose Android's own order on November 30, 2026:
  - **One Back closes Edit even with the keyboard up**, by catching Back before the keyboard does: Android 13 and later move Back to [predictive back](https://developer.android.com/guide/navigation/custom-back/predictive-back-gesture), where the keyboard handles Back before the screen, so it may not work on newer phones, and Add would differ from Edit or change too.
- Whether the phone follows the desktop's Ctrl+/ (the user chose that it keeps the typed "/" on December 6, 2026):
  - **Yes, now: the toolbar's "/" button opens the list at the cursor without typing a "/", and a typed "/" is plain text**: one rule on both apps, but the Android Task editor, its tests, and an emulator run would join a change asked for on the desktop.
  - **Yes, later, as a new [delivery backlog](README.md#delivery-backlog) row**: one rule in the end, but the phone's keyboard usually hides "/" behind its symbols page, so the conflict is rarer there.

## Open questions

None.
