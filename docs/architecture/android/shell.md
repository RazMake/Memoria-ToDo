# Shell: where each way into the Android app leads

Status: Decided

Shell is the Android app's entry point. It decides where the app icon, the app shortcut, and the home-screen widget lead, runs sync while the app is open and in the background, checks for updates, and sets the theme. It opens the [Task editor](task-editor.md), the [Task list](task-list.md), and [Configure](configure.md).

## Behavior

### Four ways lead into the app

The user chose four ways into the app. The table lists each and where it leads:

| Way in | Where it leads |
| --- | --- |
| Opening the app | Task View if the phone is configured, otherwise Configure, as [purpose and scope](../purpose.md#both-apps-offer-add-new-task-task-view-and-configure) decides |
| The floating Add button in Task View | Add. The [Task list](task-list.md) owns the button. |
| The app shortcut "Add task", from a long press on the app icon | Add, directly, even before the phone is configured |
| The home-screen widget | Its Add button opens Add. Proposed: a task in it opens Task View with that task expanded. |

The shortcut is a static shortcut, declared with the app, so it works from the first install ([app shortcuts](https://developer.android.com/develop/ui/views/launch/shortcuts/creating-shortcuts)).

You chose on November 28, 2026 that only opening the app waits to learn whether the phone is configured, and the app shortcut always opens Add. Sync knows whether the phone is configured only after it loads its setup on its own worker, then [tells its listeners](../../../src/Shared/Sync/Setup/ISyncSetup.cs). Add must open within 1 second from a cold start, as the [Task editor](task-editor.md#add-opens-full-screen-with-the-keyboard-up) decides, so it never waits for Sync:

- **Opening the app shows a see-through entry screen**, with Android's [translucent theme](https://developer.android.com/reference/android/R.style#Theme_Translucent_NoTitleBar), which waits for Sync's first setup notice, then opens Task View or Configure. A screen that shows nothing can't wait, since Android requires it to close first ([Theme.NoDisplay](https://developer.android.com/reference/android/R.style#Theme_NoDisplay)).
- **A notice that hasn't come after 5 seconds opens Configure**, and Shell logs a Warning.
- **Once Sync has told, later opens don't wait.**
- **The app shortcut opens Add even before setup.** Setup [carries tasks added then](configure.md#setup-carries-the-phones-tasks-into-the-new-clone) into the clone.

So, unlike the [desktop](../desktop/shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions), only opening the app leads to Configure until the phone is configured.

Decided by the session for [delivery step 3](README.md#delivery-backlog), each a decision to confirm:

- **The shortcut opens Shell's entry screen with an Add action of its own**, and the entry screen opens Add instead of Task View, then closes, as it does for the app icon. So where the shortcut leads stays Shell's. Its cost: one more screen starts before Add, which the [start-target check](task-editor.md#add-opens-full-screen-with-the-keyboard-up) measures from the shortcut. If that screen alone misses the target, the shortcut can name Add's screen instead, and step 5 decides again.
- **The shortcut's file is written by the composition root's build**, from the app ID and Shell's names for the entry screen and the action. Android needs the file to name all three, and each already has one home, so no one edits them in two places. The shortcut's label, "Add task", lives in Shell's strings.
- **Shell logs the app shortcut at Information, as a way in**, like the app icon.
- Not yet confirmed: whether Android starts a static shortcut's screen when the app doesn't let other apps start it. The step's hand check on a phone confirms it; if it fails, the entry screen is opened to other apps, which it already is as the launcher's screen.

### The widget shows the top tasks and an Add button

The home-screen widget has an Add button and shows the top tasks. Proposed, each a decision to confirm:

- It shows the top 5 open tasks in rank order, from the [Task list](task-list.md#public-interface), with titles in plain text.
- Tapping a task opens Task View with that task expanded.
- It updates after each sync and each change: Shell redraws it whenever the top tasks change ([widget updates](https://developer.android.com/develop/ui/views/appwidgets/advanced)).
- Until the phone is configured, or when the tasks can't be read, it shows only the Add button.

### Sync runs while the app is open, and every few hours in the background

The Android app isn't meant to always run, so it syncs when it opens, soon after a change, and in the background. The table lists what starts a sync on the phone; each runs the same [sync as on the desktop](../sync.md#each-sync-commits-fetches-merges-and-pushes-one-branch):

| When | What happens |
| --- | --- |
| The app opens | A sync starts, to pull other devices' changes |
| The user pulls Task View down | A sync starts at once, as the [Task list](task-list.md#pulling-the-list-down-starts-a-sync) decides |
| A change is saved | A sync starts about 5 seconds later |
| The user leaves the app with changes not yet pushed | Background work pushes them when the network returns |
| Every few hours | A background sync, only on a network and not in battery saver |

Background work runs through WorkManager, Android's library for work that must finish after the app closes ([WorkManager](https://developer.android.com/develop/background-work/background-tasks/persistent/getting-started/define-work)). WorkManager has no battery-saver condition, so the background sync checks battery saver itself and skips the run ([PowerManager](https://developer.android.com/reference/android/os/PowerManager#isPowerSaveMode())).

Proposed, each a decision to confirm:

- The background sync runs every 4 hours, and also needs the battery not to be low.
- "The app opens" includes coming back to it after leaving it.
- While the app is open, a failed sync retries as on the desktop. In the background, a failed sync waits for the next run, and a waiting push retries with WorkManager's growing waits.
- Sync's own 30-minute timer doesn't run on the phone: Shell passes Sync no periodic interval, as [Sync's public interface](../sync.md#public-interface) proposes.
- The app shows no notifications, so it never asks for that permission. Sync status shows in [Task View](task-list.md#task-view-shows-sync-status-and-banners) and [Configure](configure.md#configure-shows-how-sync-is-doing).

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm:

- **Shell starts Sync once, when the composition root connects it**, after it starts listening for Sync's setup. Sync's start runs the sync for an app that opens in a new process.
- **Coming back to the app asks for a sync when the phone is configured.** Shell counts the app's started screens through Android's [activity lifecycle callbacks](https://developer.android.com/reference/android/app/Application.ActivityLifecycleCallbacks), and asks for a pass when the first one starts after none was showing. It needs no new package.
- **A saved change syncs through Sync's own delay**, the desktop's [5 seconds](../sync.md#on-the-desktop-sync-runs-soon-after-a-change-and-every-30-minutes), so Shell has no code for it.
- **Sync keeps running while Android keeps the app's process**, also after the user leaves the app, so a waiting retry or a saved change's sync can still run. Shell never stops Sync: Android ends the process without notice, and step 6's background work covers what's left after that.
- **Shell reads whether the phone is configured from [Sync's setup](../sync.md#public-interface)**, not from Configure.
- **When setup finishes while Configure is open because Shell sent the user there, Shell opens Task View**, so the first setup ends in the list, not on the home screen.
- **Shell logs each pass it asks for at Debug, with why.** Sync logs the pass and its failures itself.
- **The first screen a new process starts asks for no pass**, since Sync's start already runs one. Only coming back to a running app does.
- **A notice that the phone is configured, arriving after the 5-second wait opened Configure, counts as setup finishing**, so Shell opens Task View.
- **Shell asks for each pass through Sync's [`SyncRequests`](../../../src/Shared/Sync/Service/SyncRequests.cs)**, as the screens do. So a pass Sync refuses, such as one with no key left, is logged as an Error there and never crashes the app.
- **Shell starts watching the app's screens when the composition root connects it**, not when its entry screen opens. So coming back syncs also in a process Android restarted straight into Task View or Add from the recent apps, which never runs the entry screen.
- **A screen Android recreates, such as after a rotation, isn't coming back.** Android stops the old screen before it starts the new one, so the start that follows a stop for a configuration change asks for no pass.
- **Configure counts as open while it's the app's screen in front**, which is while Android has it resumed. A screen can be started yet not in front, such as Configure under the share sheet. When setup finishes while the user is elsewhere, such as in the browser or in Add, Task View opens once that Configure is back in front. Opening the app again, from the launcher or the app shortcut, drops the waiting Task View, since the user went another way.

### Nothing shows the passes that run before the phone is configured

Before setup, the stores read the `clone` folder, which isn't a Git repository. Once the phone has a key, Sync's start, a saved change, and Sync's retries each run a pass that fails with "The selected folder is not a Git repository" ([GitPass.cs](../../../src/Shared/Sync/Git/GitPass.cs)). Each logs an error, and the retries come up to every 15 minutes, until setup clones. A phone without a key runs no pass, since Sync treats it as [not ready](../sync.md#public-interface).

You chose on November 28, 2026 to let those passes fail and show nothing of them. Shell asks for no pass, and [Task View](task-list.md#task-view-shows-sync-status-and-banners) and [Configure](configure.md#step-5-sets-up-sync-in-one-guided-section) show no sync status, until the phone is configured. Sync doesn't change. Its cost: the log gets an error for each failed pass between making the key and finishing setup.

### Updates come from this repository's GitHub Releases

At most once a day, the app checks this repository's GitHub Releases. The repository is public, so the check needs no token; GitHub allows 60 such requests an hour ([rate limits](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api)). A newer APK, the Android package file, shows a banner in Task View. Tapping it downloads the APK and opens Android's installer. The user allows the app to install apps once, the first time ([install permission](https://developer.android.com/reference/android/Manifest.permission#REQUEST_INSTALL_PACKAGES)).

Releases use the [independent Android pipeline](../android-releases.md). This check follows its [platform-filtered discovery rule](../android-releases.md#each-updater-finds-only-its-own-releases), not GitHub's repository-wide latest release. Android installs an update only when it's signed with the same key as the installed app ([app signing](https://developer.android.com/studio/publish/app-signing)).

Proposed, each a decision to confirm:

- Shell shows the update banner through the [Task list's banners](task-list.md#public-interface), so the Task list holds no update code.
- A failed check or download waits for the next day's check, with no banner, as on the desktop.

### The app follows the system theme

Proposed: the app follows the phone's light or dark setting. On Android 12 and later, it uses dynamic color, the colors Android takes from the wallpaper ([dynamic color](https://developer.android.com/develop/ui/views/theming/dynamic-colors)). Colored text keeps [Rendering's palette](../rendering.md#six-colors-read-well-in-light-and-dark-themes). This is a decision to confirm.

## Public interface

None. Shell is the Android app's entry point, and no module uses it. Only the composition root does, through one part; each [delivery step](README.md#delivery-backlog) adds the screens and services its ways in need.

Proposed for [delivery step 3](README.md#delivery-backlog), a decision to confirm: `Connect` takes Task View, and Add for the app shortcut:

```csharp
namespace Memoria.ToDo.Android.Shell;

/// The ways into the app.
public static class AppEntry
{
    /// Connects opening the app to Task View, and the app shortcut to Add. The composition root calls it
    /// once, last, before Android opens any screen. Throws ArgumentNullException when an argument is null.
    public static void Connect(
        Memoria.ToDo.Android.TaskList.ITaskViewScreen taskView,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Serilog.ILogger logger);
}
```

The shortcut's action, like the entry screen's name, is an internal constant in Shell, which the composition root's build reads from Shell's source. Shell's project gains a reference to the Task editor's, which the [module map](../modules.md#module-map) allows.

Proposed for [delivery step 4](README.md#delivery-backlog), a decision to confirm: a second `Connect` also takes this phone's settings, and sets Task View's swipe direction from them, at once and on each change, logging each value it applies at Debug. Step 3's `Connect` stays beside it:

```csharp
namespace Memoria.ToDo.Android.Shell;

public static class AppEntry
{
    /// Connects opening the app to Task View, the app shortcut to Add, and Task View's swipe direction to
    /// phoneSettings. The composition root calls it once, last, before Android opens any screen.
    /// Throws ArgumentNullException when an argument is null.
    public static void Connect(
        Memoria.ToDo.Android.TaskList.ITaskViewScreen taskView,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.Configure.IPhoneSettings phoneSettings,
        Serilog.ILogger logger);
}
```

Shell's project gains a reference to Configure's, which the module map allows.

Decided for [delivery step 5](README.md#delivery-backlog), by your choices of November 28, 2026 on [where each way in leads](#four-ways-lead-into-the-app) and [passes before setup](#nothing-shows-the-passes-that-run-before-the-phone-is-configured): a third `Connect` takes Configure and Sync, so opening the app can lead to Configure, and Shell runs the syncs above. It takes Configure's screen, whose phone settings set Task View's swipe direction as step 4's `Connect` does. The `Connect` of steps 3 and 4 stay beside it; the composition root calls only this one:

```csharp
namespace Memoria.ToDo.Android.Shell;

public static class AppEntry
{
    /// Connects opening the app to Task View when the phone is configured and to Configure until then,
    /// the app shortcut to Add, and Task View's swipe direction to Configure's phone settings. Starts sync,
    /// and asks it for a pass when the user comes back to the app once the phone is configured. The
    /// composition root calls it once, last, before Android opens any screen. Throws ArgumentNullException
    /// when an argument is null.
    public static void Connect(
        Memoria.ToDo.Android.TaskList.ITaskViewScreen taskView,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.Configure.IConfigureScreen configure,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        Serilog.ILogger logger);
}
```

Shell's project gains a reference to Sync's, which the module map allows.

Opening the app starts Shell's own entry screen, which is see-through and shows nothing of its own: it opens where the [ways in](#four-ways-lead-into-the-app) lead, then closes. So the way each start leads stays Shell's, even when Configure comes first. Proposed, each a decision to confirm:

- **Shell logs each way in used at Information**, naming it, as the desktop's Shell logs each tray item and shortcut ([Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens)). Where it leads is a Debug choice. The screens Shell opens log nothing of their own when they open.
- **The entry screen has a fixed name**, `memoria.todo.shell.EntryActivity`, like every [screen's](platform.md#screens-open-through-one-opener-the-composition-root-supplies). Android opens it itself, so Shell needs no screen opener.

## Failure modes

- **A background sync fails**: it tries again at the next run, and Task View and Configure show the error when the app opens.
- **Sync doesn't say whether the phone is configured within 5 seconds of opening the app**: Configure opens, and Shell logs a Warning.
- **An update can't be checked or downloaded**: the app keeps its current version and checks again the next day.
- **An update won't install**, such as an APK signed with another key: Android's installer says so, and the current version keeps running.
- **The widget can't read the tasks**: it shows only the Add button.

## Ruled out

The options below were considered and rejected, grouped by decision.

- Ways into the app:
  - **A share target**, which adds a task from text another app shares, and **a Quick Settings tile**: offered, and not chosen.
- Where each way in leads before Sync knows whether the phone is configured:
  - **Every way in waits for Sync**: Add's cold start would also wait for Sync to load, libgit2 included, and might miss its 1-second target.
  - **Nothing waits: opening the app shows Task View at once, and Shell opens Configure over it once Sync says the phone isn't configured**: a new phone would briefly show an empty Task View before Configure.
- What syncs before the phone is configured:
  - **Sync treats a selected folder with no Git repository as not ready**, as it treats a missing key: Sync would change for both apps, and on the desktop a deleted clone would no longer show as an error.
- Background sync:
  - **No background sync**, and **every 30 minutes**: offered, and not chosen.
- Updates:
  - **Downloading each update by hand**, and **[Obtainium](https://github.com/ImranR98/Obtainium)**, an app that installs updates from GitHub Releases: offered, and not chosen.

## Open questions

None.
