# Task list: how the Android app shows and finds tasks

Status: Decided

The Task list is the Android app's Task View screen: one list of open tasks in rank order, where a tap expands a task in place, swipes resolve and delete, and a floating button adds a task. Pulling the list down syncs at once.

## Behavior

### One list in rank order, with one task open at a time

Task View shows the open tasks in one list, in rank order; the [desktop](../desktop/task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description) instead groups them by tag, beside the selected task's description. A tap expands a task in place to show its rendered description, and expanding another collapses it. Titles show their inline Markdown as styled text, from [Rendering](../rendering.md#titles-and-the-editor-get-styled-spans-not-html), and links work as [Rendering](../rendering.md#only-web-links-open-in-the-browser) decides.

A floating Add button opens Add from the [Task editor](task-editor.md#public-interface).

### One web view starts the first time a task expands

Proposed: one Android WebView shows every description, as [Rendering](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) allows. It's created the first time a task expands, not when Task View opens, so opening the app never waits for it. It's released when Task View closes. This is a decision to confirm.

Android screens get UX tests on an emulator, through the [DeviceRunners host](../technology-stack.md#devicerunners-runs-the-android-test-app), so the Task list gets its web view the way the desktop's [Formatted view](../desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser) does: through an interface it publishes, which the composition root implements with Android's WebView and UX tests replace with a fake. Links open through a second interface for the browser, as on the desktop. Its view is an Android-only public part under the [platform's rule](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root), chosen on November 28, 2026.

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **The web view runs no scripts, opens no files itself, and loads images only from the clone's address**, as [Rendering](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) requires. It answers each request to that address itself, through Android's [shouldInterceptRequest](https://developer.android.com/reference/android/webkit/WebViewClient#shouldInterceptRequest(android.webkit.WebView,%20android.webkit.WebResourceRequest)), with what [Tasks' page images](../tasks.md#both-apps-web-views-serve-images-through-one-rule) find. The phone has no edit preview, so the composition root gives page images the clone's folder only. It needs no package beyond Android's own WebView.
- **The web view never navigates.** It reports each link the user taps, and the Task list applies Rendering's [browser check](../rendering.md#only-web-links-open-in-the-browser). A link in a title works the same way, and tapping it doesn't also expand the task.
- **A task link expands that task and scrolls to it.** When the task is resolved, "N resolved" opens first; when a tag or search hides it, the filter clears. Filters that still match the target stay. The user decided that a link to a task awaiting deletion first uses that task's Undo, then opens it. When the task no longer exists, the list stays as it is and the message line says "This task no longer exists.", the desktop's words for a task deleted meanwhile.

### Swipes resolve and delete, and a long press moves a task

- **Swipe right resolves a task.** Swipe left deletes it, and an Undo bar shows. A setting in [Configure](configure.md#each-setting-has-one-owner) swaps the two directions.
- **A long press and drag moves a task.** The moved task gets its new rank from [Tasks](../tasks.md#rank-is-a-text-key-that-sorts-between-its-neighbors).
- **Edit opens the full-screen editor.** An expanded task has an Edit button, which opens it in the [Task editor](task-editor.md#edit-opens-the-same-screen-for-a-task-in-task-view).

RecyclerView's [ItemTouchHelper](https://developer.android.com/reference/androidx/recyclerview/widget/ItemTouchHelper) handles both swipes and the drag.

Proposed: the task's file is deleted when the Undo bar goes away or Task View closes, as on the [desktop](../desktop/task-list.md#keys-and-the-mouse-reorder-resolve-and-delete). This is a decision to confirm.

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **The Undo bar works as the desktop's**: it shows for about 10 seconds, one bar at a time, and a new delete or discarded edit finishes the earlier one at once. Resolve has no Undo bar, as on the [desktop](../desktop/task-list.md#resolved-tasks-wait-behind-a-count-at-the-bottom).
- **Task View closes when its screen stops**, Android's [onStop](https://developer.android.com/guide/components/activities/activity-lifecycle#onstop), which runs on Back, on Home, and when another app or screen comes in front. So a pending delete happens then, as Add keeps its draft then, since Android may end a stopped app without warning. A delete that fails then shows its message the next time Task View shows, as on the desktop.
- **A drag moves a task between the neighbors it's dropped between**, through Tasks' [move](../tasks.md#rank-is-a-text-key-that-sorts-between-its-neighbors), also while a tag or search narrows the list, as on the desktop. A task can't be dragged between the open and resolved lists.
- **Edit and its Undo follow the desktop's [discarded edit](../desktop/task-list.md#edit-description-turns-the-right-side-into-the-editor)**: Back from an Edit with changes shows the same Undo bar, labeled "Edit discarded", and the edit's waiting images are deleted when the bar goes away or Task View closes. Starting an Edit first finishes that task's pending Undo bar, then deletes any images an earlier edit of it left. You chose the Task editor's [discarded-edit event](task-editor.md#public-interface) on November 28, 2026: it gives the task as the edit started and the edited draft, and Undo reopens Edit with both, so a later Save still checks the task against where the edit started.
- **Opening Edit, Add, or Configure finishes every pending Undo bar**, not only the edited task's, because each screen comes in front and stops Task View, as the bullet above says. The desktop keeps other tasks' bars when an edit starts, since its editor opens beside the list.

### Tags and search narrow the list

The user decided that Task View's tag chips come in the [tags' order](../tasks.md#each-tags-place-orders-task-views-groups-and-androids-tag-chips) that Tasks keeps, the order of the desktop's [tag groups](../desktop/task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description). A group moved on the PC moves its chip on the phone after the next sync, and a tag never moved shows first. The composition root gives the Task list Tasks' tag order, as the desktop's does; the shared row and its filter states are described below.

Proposed, each a decision to confirm:

- Task View shows a chip for each tag an open task has, in one row that scrolls sideways, so every tag can filter. Add's chips keep their five most-used tags, as the desktop's + menu keeps its most-used order.
- The phone doesn't move tags: the order changes only by dragging groups on the desktop, and a long press and drag on the phone moves tasks only.
- Tag chips filter the list one tag at a time, keeping the tasks that have that tag anywhere in their tags, and choosing a tag again clears the filter; search works as on the [desktop](../desktop/task-list.md#search-narrows-the-list), and opens from a button in the top app bar. The desktop dropped its tag filter, since its tag groups collapse.

The filter's chips are colored as Add's are, since the user decided the [Task editor's chips](task-editor.md#tags-sit-as-chips-under-the-title) are colored. Task View supplies the [shared row](task-editor.md#public-interface) with one chip per tag in tag order, all enabled, with only the filter's tag checked. A tag changes only through Edit, as the Task editor's chips do nothing more. Decided by the session, each a decision to confirm: search matches as [Tasks' search](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) decides, a tag filter and search narrow the list together, and closing the search box with its button clears the search. An active search stays visible when Android recreates the screen.

**Decided by the user for [delivery step 8](README.md#delivery-backlog): typing "@" in the search box offers contacts by alias**, as the [desktop's search box](../desktop/task-editor.md#a-plain-text-box-can-offer-contacts-by-alias) does, with the editor's "@" list without its template button, inserting `@` and the alias.

Decided by the session for step 8, each a decision to confirm:

- **The search box attaches the Task editor's [`ContactAliasList`](task-editor.md#a-plain-text-field-can-offer-contacts-by-alias)**, so the list, its rows, and its rules have one home on the phone.
- **A word such as `@anap` finds every task that mentions that contact**, by the [desktop's rules](../desktop/task-list.md#search-narrows-the-list), whether it was chosen from the list or typed: Contacts' [`ContactSearch`](../contacts.md#both-apps-share-their-mention-rules-through-contacts) splits off the words that name a contact, Tasks' search matches the other words with the tag filter, and only the tasks that mention every named contact stay. A word whose rest finds no contact matches as a plain word. A pick changes the box's text, so the list narrows at once, as typing does.
- **The search follows contact changes**: when Contacts changes, Task View matches the box's text again, as it shows mentions again.
- **Task View logs at Debug how many contacts a changed search names**, beside the search it already logs, so a search that finds less than expected can be traced to a word that named a contact. A search reads only loaded tasks and contacts, so nothing in it can fail.
- **The splitting and the matching are checked by Contacts' PC tests**, and Task View's use of them by its own PC tests on the screen's plain class. One UX test on a device follows the common path: typing "@" and part of a name in the search box, tapping the contact, and seeing the box hold `@` and the alias and the list keep only the tasks that mention that contact. Task View then has at most seven UX tests: the five it has, this one, and at most one for step 7's banner, within the [ten a screen may have](../test-selection.md#each-screen-has-at-most-10-ux-tests).

### Resolved tasks wait behind a count at the bottom

Resolved tasks are hidden, as [purpose and scope](../purpose.md#resolved-tasks-stay-for-a-week-then-are-deleted) decides. Proposed: "N resolved" at the bottom of the list shows them, as on the [desktop](../desktop/task-list.md#resolved-tasks-wait-behind-a-count-at-the-bottom), and the resolve swipe reopens a resolved task. This is a decision to confirm.

### Mentions show each contact's current details

The user decided that the phone shows mentions as the desktop does, so a mention in a title or a description shows the contact's current details, as the [desktop's Task list](../desktop/task-list.md#mentions-show-each-contacts-current-details) says, on Rendering's mention background, and a tap on it does nothing. The composition root gives the Task list [Contacts](../contacts.md#public-interface) for it.

### Pulling the list down starts a sync

Opening the app starts a sync, as [Shell](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background) decides, and pulling the list down starts one at once, like the [desktop's Sync button](../desktop/task-list.md#task-view-syncs-when-it-opens-and-on-its-sync-button). Android's standard control for this gesture, [SwipeRefreshLayout](https://developer.android.com/develop/ui/views/touch-and-input/swipe/add-swipe-interface), handles it. Its package, [Xamarin.AndroidX.SwipeRefreshLayout](https://www.nuget.org/packages/Xamarin.AndroidX.SwipeRefreshLayout/1.2.0.3) 1.2.0.3, is a new dependency, listed with the [other libraries](README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material).

### Task View shows sync status and banners

Proposed, each a decision to confirm:

- When the phone is offline or sync fails, a line under the top app bar says so, with the last successful sync time. [Configure](configure.md#configure-shows-how-sync-is-doing) shows the details.
- A banner at the top shows a message with an action, such as a newer version to install. Shell uses it for [updates](shell.md#updates-come-from-this-repositorys-github-releases).

**Decided by the user for [delivery step 7](README.md#delivery-backlog): a banner has a message and at most one action, and no close button.** An update stays in view until it's installed; a user who doesn't want it sees it each time Task View opens, until the next version.

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm. Banners wait for [step 7](README.md#delivery-backlog):

- **The status line uses the desktop's words**, from [Sync's shared status words](../sync.md#both-apps-use-four-helpers-sync-publishes): why sync fails or can't reach the host, then the last successful sync. It shows only once the phone is configured, as you chose on November 28, 2026 with Shell's [rule for passes before setup](shell.md#nothing-shows-the-passes-that-run-before-the-phone-is-configured), and hides when a sync succeeds. Tapping it opens Configure through the same action as the Settings item.
- **Pulling down while a sync runs waits for that sync**, with the spinner showing, and starts no second one. The spinner shows while the sync this pull asked for runs, then hides.
- **A pull that fails shows why in the status line**, worded as the desktop's Sync button words it. A phone that isn't ready to sync, such as one with no key, shows Sync's reason. Decided by the session, a decision to confirm: a pull's own failure shows even before the phone is configured, since the user asked for that sync; only the sync status waits for setup.
- **The spinner mirrors whether a pass runs, and a pull's failure line drops when Sync publishes a new status.** So the spinner also shows for a pass started elsewhere, as on the desktop. Decided by the session, a decision to confirm.
- **Task View logs each pull at Information.** A failed pass is logged at Error where it ends, in the shared requests, as on the desktop.

### A Settings item opens Configure

The menu of Task View's top app bar has a Settings item, where Android apps usually put settings. It's how a configured phone reaches [Configure](configure.md), since [Shell](shell.md#four-ways-lead-into-the-app) opens Configure only until the phone is configured. The Task list can't use Configure, as the [module map](../modules.md#module-map) says, so the item calls an action the composition root passes to Task View's create method. You chose this on November 26, 2026.

## Public interface

Shell uses these parts:

- **Show Task View**: opens the screen, with one task expanded if Shell names it.
- **The swipe direction**: which way resolves. Shell sets it from Configure's setting, so the Task list doesn't use Configure.
- **Show a banner**: a message and its action, at the top of the list.
- **The top open tasks**: the first open tasks in rank order, with a notice when they change. Shell's widget shows them.

[Delivery step 4](README.md#delivery-backlog) gives Task View what it shows and changes, and its swipe direction. Banners and the top open tasks wait for later steps:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public interface ITaskViewScreen
{
    /// Opens Task View in front of the app's other screens.
    void Show();

    /// Whether swiping left resolves a task and swiping right deletes it. False, so swipe right resolves,
    /// until Shell sets it. A change applies from the next swipe.
    bool ResolveSwipesLeft { get; set; }
}

/// The system's default browser.
public interface IDefaultBrowser
{
    /// Opens the address. Task View passes only addresses that pass Rendering's browser check.
    /// Throws InvalidOperationException when no app can open it.
    void Open(string address);
}

public static class TaskViewScreen
{
    /// Prepares Task View. Its Show asks screens to open Task View's activity, which shows, moves, resolves,
    /// reopens, deletes, and searches tasks through tasks, orders the tag chips by tagOrder and colors them
    /// from tagColors, creates one web view from webViews the first time a task expands, opens web links
    /// through browser, opens add from its floating button and edit from Edit, and times its Undo bar with time.
    /// Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

Proposed for [delivery step 5](README.md#delivery-backlog), a decision to confirm: `Create` also takes Sync, for the pull-down and the status line. This declaration replaces step 4's, with its callers adapted, and the Task list's project gains a reference to Sync's, which the [module map](../modules.md#module-map) proposes:

```csharp
public static class TaskViewScreen
{
    /// As step 4's Create, and also runs a sync through sync when the list is pulled down, and shows sync's
    /// status under the top app bar. Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The web view's common interface follows the desktop's [port](../desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser), without the image resize the phone doesn't have. PC unit tests replace these members:

```csharp
namespace Memoria.ToDo.Android.TaskList;

/// The web view an expanded task's description shows in. Its members are used, and its events raised,
/// on the UI thread. Task View releases it when it closes.
public partial interface IDescriptionWebView : System.IDisposable
{
    /// The address the clone's images load from: absolute, http or https, and ending in "/".
    System.Uri CloneAddress { get; }

    /// Shows the page in place of the one shown, with scripts off.
    void Show(string page);

    /// Raised with the address of a link the user tapped. The web view opens nothing itself.
    event System.EventHandler<string>? LinkClicked;

    /// Raised once, with the reason, when the web view can't show pages any more, such as when Android
    /// ends its renderer.
    event System.EventHandler<string>? Failed;
}
```

Its Android-only partial declaration, in `IDescriptionWebView.Android.cs`, adds the native view. Its public API lines live in the module's `AndroidAPI` folder, as the [platform's rule](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root) says:

```csharp
using Android.Views;

namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView
{
    /// The view that shows the page, as tall as the shown page at the view's width.
    View View { get; }
}
```

The Task list's project gains references to Tasks' and Rendering's, which the [module map](../modules.md#module-map) allows. Each screen opens through the platform's [screen opener](platform.md#screens-open-through-one-opener-the-composition-root-supplies), as Add and Configure do.

**Decided by the user for [delivery step 9](README.md#delivery-backlog): the Task list publishes the widget's top tasks, as `ITopTasks` below**, so "open, in rank order" and "a title as plain text" keep one home on the phone, beside the list that shows the same tasks, and the map doesn't change.

Proposed for [delivery steps 7, 8, and 9](README.md#delivery-backlog), each a decision to confirm. `ITaskViewScreen` gains a `Show` that names a task, for the widget, and the banner, for updates:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public interface ITaskViewScreen
{
    // Show() and ResolveSwipesLeft as in step 4.

    /// Opens Task View with the task expanded and scrolled into view, clearing the search and the tag filter
    /// when they hide it, and showing resolved tasks when it's resolved. A task that no longer exists opens
    /// the list with the missing-task message. Throws ArgumentException when taskId is null or empty.
    void Show(string taskId);

    /// Shows banner at the top of Task View in place of the one shown, or removes it when null. It stays
    /// across Task View's closing and opening until replaced. Callable from any thread.
    void ShowBanner(TaskViewBanner? banner);
}

/// A message at the top of Task View, with one action. A tap on the action calls Act on the UI thread.
public sealed record TaskViewBanner(string Text, string? ActionLabel, System.Action? Act);

/// An open task as the widget shows it: its ID, and its title as plain text, with its mentions' current text.
public sealed record TopTask(string Id, string Title);

/// The open tasks in rank order, for the home-screen widget.
public interface ITopTasks
{
    /// The first count open tasks in rank order, or fewer. Throws ArgumentOutOfRangeException when count
    /// isn't positive, and the store's exception when the tasks can't be read.
    System.Collections.Generic.IReadOnlyList<TopTask> First(int count);

    /// Raised, on any thread, after the tasks or the contacts change.
    event System.EventHandler? Changed;
}

public static class TopTasks
{
    /// Reads the open tasks from tasks, and their mentions' text from contacts.
    /// Throws ArgumentNullException when an argument is null.
    public static ITopTasks Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Serilog.ILogger logger);
}
```

A banner with no action has both `ActionLabel` and `Act` null; one without the other throws `ArgumentException`. `Create` also takes Contacts, for the [mentions](#mentions-show-each-contacts-current-details), so step 8 replaces step 5's declaration, with its callers adapted. Its other arguments are step 5's, in the same order:

```csharp
public static class TaskViewScreen
{
    /// As step 5's Create, and also shows each mention with its contact's current text from contacts, offers
    /// contacts by alias in the search box, and matches search words that name a contact, showing and
    /// matching again when the contacts change. Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The Task list's project gains a reference to Contacts', which the module map allows. The search box's ["@" list and matching](#tags-and-search-narrow-the-list) add nothing more to the Task list's public interface: Task View uses the Task editor's `ContactAliasList` and Contacts' `ContactSearch`, with the contacts `Create` takes. Decided by the session, each a decision to confirm: the banner sits under the top app bar, above the status line; a tap on a mention in a title does nothing, as on the desktop; and Task View logs a banner's action at Information.

## Failure modes

- **The web view can't start, or a move, resolve, reopen, or delete can't be saved, or an edit's images can't be removed**: Task View handles it as the [desktop does](../desktop/task-list.md#failure-modes), including several failures at once (`AggregateException`) and a saved change whose notice failed (`NoticeFailedException`), with the words both apps share from the [shared platform](../modules.md#both-apps-word-and-log-a-failed-store-call-the-same-way) and [Tasks](../tasks.md#public-interface). Decided by the session, each a decision to confirm: the message shows in a line under the top app bar, as Add's does. When the web view fails, the line says "Descriptions can't show formatted: " and the reason, and the expanded task shows its description as plain Markdown text. The next time Task View starts, it tries a new web view again.
- **No app can open a web link**: the message line shows the browser's reason, and the list stays as it is.
- **A sync started from Task View fails**: the status line shows the error.
- **`tags.json` can't be read, or has a newer version**: the chips come in alphabetical order, as [Tasks](../tasks.md#failure-modes) says, and the list still loads.

## Ruled out

The options below were considered and rejected, grouped by decision.

- Resolving and deleting:
  - **A checkbox and buttons, with no swipes**: offered, and not chosen.
- Starting a sync by hand:
  - **A Sync button in the top app bar**: offered, and not chosen.
  - **Both pulling the list down and a Sync button**: offered, and not chosen.
- The order of the tag chips:
  - **Decided when the Android app is built**: the user wants one order everywhere now, set on the desktop.
- How a configured phone reaches Configure:
  - **A second app shortcut, "Settings", beside "Add task"**: few users find long-press shortcuts.
  - **A second icon in the app list that opens Configure**: the phone would show two icons for one app.
- Sharing native controls:
  - **Keep every public interface Android-independent and draw controls in each module**: duplicates the tag-chip controls and prevents replacing the web view in UX tests.
  - **Share chip data only**: still duplicates the native drawing code.
- Whether a banner can be closed:
  - **Also a "Later" button, which hides the banner until the next day's check**: the banner would gain a second action, and Shell would have to remember the choice.
- Where the widget's top tasks come from:
  - **Shell reads Tasks and Contacts itself**: Shell would gain three edges in the map, Tasks, Contacts, and Rendering, and hold rules the Task list also holds.
- Whether step 8 includes "@" in the search box:
  - **Leave it for a later row**: searching for a contact's name works without it, but the phone would differ from the desktop.
- Leaving an unsaved edit:
  - **Ask before discarding, with no Undo**: adds a tap and differs from the desktop.
  - **Save on Back**: saves a change the user meant to discard.

## Open questions

None.
