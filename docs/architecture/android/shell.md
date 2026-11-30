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

The home-screen widget has an Add button and shows the top tasks. User-confirmed choices are marked below; the remaining choices are proposed:

- Decided by the user: it shows the top 5 open tasks in rank order, from the [Task list](task-list.md#public-interface), with titles in plain text.
- Tapping a task opens Task View with that task expanded.
- It updates after each sync and each change: Shell redraws it whenever the top tasks change ([widget updates](https://developer.android.com/develop/ui/views/appwidgets/advanced)).
- Until the phone is configured, or when the tasks can't be read, it shows only the Add button.

**Decided by the user for [delivery step 9](README.md#delivery-backlog): the widget has five fixed rows and an Add button, sent again whenever the top tasks or setup change.** Android draws a widget from a description the app sends it ([RemoteViews](https://developer.android.com/reference/android/widget/RemoteViews)). Shell redraws on the [Task list's notice](task-list.md#public-interface), on Sync's setup notice, and when Android asks, such as after a restart. Android's own timer is off. It needs no service, and a change shows as soon as the app's process sees it, which includes every sync.

Proposed for [delivery step 9](README.md#delivery-backlog), each a decision to confirm: the widget's taps go through Shell's entry screen, as the app shortcut does, and Shell logs each at Information as a way in. Which rows show is decided by a plain class the PC tests run; one device test checks that Android can draw them.

Decisions for [delivery step 9](README.md#delivery-backlog): user-confirmed choices are marked below; the remaining choices are proposed.

- **What it draws:**
  - It redraws only on the three notices above. Connecting it draws nothing; Android asks once the widget is placed.
  - The button reads "Add task".
  - Its background follows the phone's light or dark theme. It starts at 250×180 dp, and the user can resize it.
- **Its taps:**
  - A task tap opens Task View on that task at once, without waiting for Sync.
  - Each tap has its own action, logged at Information as a way in that names the widget.
  - Decided by the user: a tap with no task ID is refused.
- **It reads the top tasks on the thread that asks for the redraw.**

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

Decided by the user:

- The background sync runs every 4 hours, and also needs the battery not to be low.
- While the app is open, a failed sync retries as on the desktop. In the background, a failed sync waits for the next run, and a waiting push retries with WorkManager's growing waits.
- Sync's own 30-minute timer doesn't run on the phone: Shell passes Sync no periodic interval, as [Sync's public interface](../sync.md#public-interface) proposes.

Proposed, each a decision to confirm:

- "The app opens" includes coming back to it after leaving it.
- The app shows no notifications, so it never asks for that permission. Sync status shows in [Task View](task-list.md#task-view-shows-sync-status-and-banners) and [Configure](configure.md#configure-shows-how-sync-is-doing).

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm:

- **Shell starts Sync once, when the app's first screen starts**, as step 6's decision below on processes with no screen says. Sync's start runs the sync for an app that opens in a new process.
- **Coming back to the app asks for a sync when the phone is configured.** Shell counts the app's started screens through Android's [activity lifecycle callbacks](https://developer.android.com/reference/android/app/Application.ActivityLifecycleCallbacks), and asks for a pass when the first one starts after none was showing. It needs no new package.
- **A saved change syncs through Sync's own delay**, the desktop's [5 seconds](../sync.md#on-the-desktop-sync-runs-soon-after-a-change-and-every-30-minutes), so Shell has no code for it.
- **Sync keeps running while Android keeps the app's process**, also after the user leaves the app, so a waiting retry or a saved change's sync can still run. Shell never stops Sync: Android ends the process without notice, and step 6's background work covers what's left after that.
- **Shell reads whether the phone is configured from [Sync's setup](../sync.md#public-interface)**, not from Configure.
- **When setup finishes while Configure is open because Shell sent the user there, Shell opens Task View**, so the first setup ends in the list, not on the home screen.
- **Shell logs each pass it asks for at Debug, with why.** Sync logs the pass and its failures itself.
- **The first screen a process starts asks for no pass of its own**, since it starts Sync, whose start runs one. Only coming back to a running app does.
- **A notice that the phone is configured, arriving after the 5-second wait opened Configure, counts as setup finishing**, so Shell opens Task View.
- **Shell asks for each pass through Sync's [`SyncRequests`](../../../src/Shared/Sync/Service/SyncRequests.cs)**, as the screens do. So a pass Sync refuses, such as one with no key left, is logged as an Error there and never crashes the app.
- **Shell starts watching the app's screens when the composition root connects it**, not when its entry screen opens. So coming back syncs also in a process Android restarted straight into Task View or Add from the recent apps, which never runs the entry screen.
- **A screen Android recreates, such as after a rotation, isn't coming back.** Android stops the old screen before it starts the new one, so the start that follows a stop for a configuration change asks for no pass.
- **Configure counts as open while it's the app's screen in front**, which is while Android has it resumed. A screen can be started yet not in front, such as Configure under the share sheet. When setup finishes while the user is elsewhere, such as in the browser or in Add, Task View opens once that Configure is back in front. Opening the app again, from the launcher or the app shortcut, drops the waiting Task View, since the user went another way.

**Decided by the user for [delivery step 6](README.md#delivery-backlog): the push after leaving is scheduled when the app's last screen stops while changes wait** ([`ISyncStatus.HasPendingChanges`](../../../src/Shared/Sync/Status/ISyncStatus.cs)). Shell, which already counts the app's started screens, schedules one unique work, `memoria-push`, that needs a network, keeping one already waiting. It runs one pass, and asks WorkManager to retry with growing waits while the pass fails and changes still wait. Nothing is scheduled while the app is in front, so WorkManager isn't touched on each save.

**Decided by the user for [delivery step 6](README.md#delivery-backlog): a process with no screen runs only its own work's sync. Connecting Shell loads Sync's setup, and the app's first screen starts Sync.** WorkManager starts the app's process to run background work, and Android starts it to redraw the widget, so connecting Shell must not sync. Shell uses [Sync's `LoadSetup`](../sync.md#the-setup-can-load-before-automatic-sync-starts):

- **Connecting Shell loads Sync's setup**, after Shell starts listening for it. So the entry screen, the widget, and background work each get Sync's setup notice.
- **The first screen the process starts calls Sync's `Start`**, whose first pass is the sync for an app that opens. A later start after none was showing is coming back, which asks for a pass as before.
- **Background work in a process with no screen runs only its own pass**, through `SyncNowAsync`. So the periodic sync in battery saver runs no pass at all.
- **A failed background sync waits for the next run**, since Sync's retries start only with `Start`. A waiting push still retries through WorkManager.
- The desktop is unchanged.

Decisions for [delivery step 6](README.md#delivery-backlog): user-confirmed choices are marked below; the remaining choices are proposed.

- **The background work uses the Sync the composition root built.** WorkManager starts the app's process when it runs work, so the composition root has already built Sync and connected Shell. The work asks for one pass through Sync. Once a screen has started Sync, that pass joins one already running, such as the start's. In a process with no screen, it's the only pass.
- **The periodic sync is one unique work, `memoria-sync`**, which Shell schedules each time the composition root connects it, keeping the existing schedule. So it never runs twice, and an update keeps it.
- **Decided by the user: a background run waits up to 30 seconds for Sync's first setup notice**, then skips with a Warning. A run on a phone that isn't configured, or a periodic sync in battery saver, skips and counts as done, with an Information entry saying why.
- **Decided by the user: the push ignores battery saver**, which the table above sets only for the periodic sync, so a waiting change isn't held for hours.
- **Decided by the user: a push whose 30-second wait for the setup notice runs out asks WorkManager for a retry**, since changes still wait; the periodic sync counts it as done, since its next run is the retry.
- **Shell logs each work it schedules at Information, naming it.**
- **The periodic sync checks battery saver before it waits for the setup notice**, so a skipped run never waits 30 seconds. Decided by the session, a decision to confirm.
- **A run whose request for a pass throws logs an Error with the exception and counts as done**, for both works, since a Sync that isn't ready or is shutting down won't recover on a retry. A pass that runs logs its end state at Information. Decided by the session, a decision to confirm.
- **Decided by the user: the push's first retry waits 30 seconds, and each later one waits twice as long as the last** ([WorkManager's exponential backoff](https://developer.android.com/develop/background-work/background-tasks/persistent/getting-started/define-work#retries_backoff)).
- **The work runs on WorkManager's own thread and stops waiting when WorkManager stops it**, such as when the network drops or after its 10-minute limit. A stopped push is retried by WorkManager.
- **Shell's background rules sit in plain classes the PC tests run**: what to schedule, when a run skips, and what a run's result is. A thin Android class turns them into WorkManager calls, so only one device test checks that WorkManager starts the worker by its name.

### Nothing shows the passes that run before the phone is configured

Before setup, the stores read the `clone` folder, which isn't a Git repository. Once the phone has a key, Sync's start, a saved change, and Sync's retries each run a pass that fails with "The selected folder is not a Git repository" ([GitPass.cs](../../../src/Shared/Sync/Git/GitPass.cs)). Each logs an error, and the retries come up to every 15 minutes, until setup clones. A phone without a key runs no pass, since Sync treats it as [not ready](../sync.md#public-interface).

You chose on November 28, 2026 to let those passes fail and show nothing of them. Shell asks for no pass, and [Task View](task-list.md#task-view-shows-sync-status-and-banners) and [Configure](configure.md#step-5-sets-up-sync-in-one-guided-section) show no sync status, until the phone is configured. Sync doesn't change. Its cost: the log gets an error for each failed pass between making the key and finishing setup.

### Updates come from this repository's GitHub Releases

When the app opens, it checks this repository's GitHub Releases, at most once a day unless the last check found a newer version. The repository is public, so the check needs no token; GitHub allows 60 such requests an hour ([rate limits](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api)). A newer APK, the Android package file, shows a banner in Task View. Tapping it downloads the APK and opens Android's installer. The user allows the app to install apps once, the first time ([install permission](https://developer.android.com/reference/android/Manifest.permission#REQUEST_INSTALL_PACKAGES)).

Releases use the [independent Android pipeline](../android-releases.md). This check follows its [platform-filtered discovery rule](../android-releases.md#each-updater-finds-only-its-own-releases), not GitHub's repository-wide latest release. Android installs an update only when it's signed with the same key as the installed app ([app signing](https://developer.android.com/studio/publish/app-signing)).

Proposed, each a decision to confirm:

- Shell shows the update banner through the [Task list's banners](task-list.md#public-interface), so the Task list holds no update code.

Decided by the user: a failed check waits for the next day's check, with no banner, as on the desktop. Proposed, a decision to confirm: a failed download removes the banner until the app's next process, as detailed below.

**Decided by the user for [delivery step 7](README.md#delivery-backlog): the app shares the APK through a file provider and opens it with Android's view action.** Android installs an APK only through its installer, after the user allows the app to install apps ([unknown sources](https://developer.android.com/reference/android/provider/Settings#ACTION_MANAGE_UNKNOWN_APP_SOURCES)). Shell declares AndroidX's `FileProvider`, which already ships in the app through Material, for the cache folder that holds the download, and adds the `REQUEST_INSTALL_PACKAGES` permission. When the app isn't allowed yet, the tap opens Android's setting for it first, and the banner stays, so the next tap installs.

**Decided by the user for [delivery step 7](README.md#delivery-backlog): the app's manifest declares the `INTERNET` permission beside `REQUEST_INSTALL_PACKAGES`**, and a PC test reads the [manifest](../../../src/Android/App/AndroidManifest.xml) for both. Android grants the internet permission to debug builds by itself, but not to release builds, so without it a released APK couldn't sync or check for updates.

Decisions for [delivery step 7](README.md#delivery-backlog): user-confirmed choices are marked below; the remaining choices are proposed.

- **Decided by the user: the check runs when the app opens or comes back**, if the last check was 24 hours ago or more. Shell keeps the last check's time in a file in the device folder, so a new process doesn't check again. A failed check counts as a check; one that finds a newer version doesn't, as decided below.
- **Decided by the user: it reads every page of releases, 100 at a time**, as the desktop does, and keeps those the [shared release rule](../android-releases.md#each-updater-finds-only-its-own-releases) calls Android's, with exactly one `.apk` file. The highest version wins. It's newer when it's higher than the installed version, which the composition root reads from Android.
- **The banner says "Version 1.4.0 is available" and its action says "Install".** A tap downloads the APK into the app's cache, replacing any older download. Decided by the user: it checks the size, and SHA-256 when GitHub gives one; without a digest, authenticity relies on Android's same-signing-key check described above. While it downloads, the banner says "Downloading version 1.4.0…" with no action.
- **Shell logs the check and the download at Information**, a failure at Warning where it ends, and at Debug which release it chose and why.
- **The check's rules sit in plain classes the PC tests run**, with a fake GitHub. Only the handoff to Android's installer needs a device test.

**Decided by the user for [delivery step 7](README.md#delivery-backlog): the app's project sets a dev build's version to 0.0.0**, and the [release workflow](../android-releases.md) stamps each release's own version. So a dev build starts, since `Connect` accepts only three whole numbers, and sees every release as newer. Android refuses to install a release over it, because a dev build has another signing key.

Decisions for [delivery step 7](README.md#delivery-backlog): user-confirmed choices are marked below; the remaining choices are proposed.

- **When it checks:**
  - Every screen start asks for a check, and the 24 hours decide whether one runs. Once this process has found a newer version, no screen start checks again.
  - The check and the download run in the background, one at a time. A start while one runs starts nothing, and a second tap while a download runs is ignored.
- **The time file** is `last-update-check.txt` in the device folder, holding the time in UTC as ISO 8601.
  - A check writes it when it ends without an offer: when it fails or finds nothing newer. So both count, and one that finds a newer version doesn't.
  - A file that can't be read, or holds no time, logs one Warning, and the check runs now.
  - Decided by the user: a time in the future counts as due, so a wrong clock can't stop the checks.
  - A failed save logs one Warning, and the next screen start checks again.
- **Requests to GitHub** send `User-Agent: Memoria-ToDo/<version>` and the GitHub JSON type ([API headers](https://docs.github.com/en/rest/using-the-rest-api/getting-started-with-the-rest-api#headers)). The download asks for the file itself.
- **The download:**
  - It keeps the asset's file name.
  - Decided by the user: a digest other than SHA-256 fails it as unverifiable.
  - A failed download, or a wrong size or digest, removes the banner and leaves no file.
- **After the handoff to Android's installer,** the banner again says the version is available, with Install, since Shell can't learn whether the user installed it.
  - A handoff that throws logs one Warning with the exception, removes the banner, and keeps the file. The app's next process offers it again.
  - A tap that opens the install setting logs at Information.

**Decided by the user for [delivery step 7](README.md#delivery-backlog): a check that finds a newer version doesn't count toward the day.** Only the time file outlives the app's process. A counted offer would hide the banner for up to a day after Android ends the process, against the Task list's rule that an update shows [each time Task View opens, until the next version](task-list.md#task-view-shows-sync-status-and-banners).

- **After a check that found a newer version, each new process checks GitHub again**, at its first screen start, and shows the banner, until the version is installed.
- **Within one process, the offer stays shown**, and no screen start checks again.
- **Nothing new is stored.**

Decided by the session for [delivery step 7](README.md#delivery-backlog), each a decision to confirm:

- **The time is written when a check ends**, and holds the time it ended, since only then is it known whether the check found a newer version. A check the process ends halfway doesn't count, so the next process checks again.
- **A failed download, or a handoff that throws, removes the banner for the rest of the process.** The process checks nothing more, as for any offer, and the next process offers the version again.

**Decided by the session for [delivery step 7](README.md#delivery-backlog), a decision to confirm: Shell hands the APK to Android's installer only while one of the app's screens is started.** Android 10 and later block an app in the background from starting a screen ([background starts](https://developer.android.com/guide/components/activities/background-starts)), so a download that ends after the user left would hand off into nothing.

- **A screen counts as started from Android's start to its stop**, as Shell already counts screens for coming back. Shell checks the count and hands off together on the main thread, where Android reports starts and stops, so a stop can't fall between the two. Decided by the session after the second review.
- **A download that ends while a screen is started hands off at once.**
- **A download that ends with no screen started keeps the verified file**, and the banner says "Version 1.4.0 is ready to install", with Install.
- **A tap on that Install hands the kept file off**, without downloading it again. It follows the same rules as any tap: when the app may not install apps, the tap opens Android's setting and the banner stays. After the handoff, the banner offers the install again, as after any handoff. A handoff that throws follows the rule above: one Warning, no banner, and the file kept.
- **Shell never hands off by itself when a screen next starts**, so the installer can't cover Add or the screen the user opened.
- **The kept file serves only this process.** After Android ends the process, the next check offers the version again, and a tap downloads it again.
- **A tap on a kept file shows no "Downloading…" banner**, since nothing downloads. After its handoff, Shell lets go of the kept file, so a later tap on "available" downloads again. Decided by the session, a decision to confirm.

**Decided by the session for [delivery step 7](README.md#delivery-backlog), a decision to confirm: when opening Android's install setting throws, Shell logs one Warning with the exception and keeps the banner**, so the user can tap again.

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

Proposed for [delivery steps 6, 7, and 9](README.md#delivery-backlog), each a decision to confirm. Step 6 changes no declaration: step 5's `Connect` also schedules the background work. Steps 7 and 9 add a `Connect` that also takes the Task list's [top open tasks](task-list.md#public-interface), for the widget, and the installed version, for the update check. It replaces step 5's, with its callers adapted:

```csharp
namespace Memoria.ToDo.Android.Shell;

public static class AppEntry
{
    /// As step 5's Connect, except that it loads Sync's setup and starts Sync when the app's first screen starts.
    /// It also schedules the background sync, checks for updates and shows them through
    /// taskView's banner, comparing with installedVersion ("1.4.0"), keeps the last check's time in a file in
    /// deviceFolder, and draws the home-screen widget from topTasks. Throws ArgumentNullException when an argument
    /// is null, and ArgumentException when installedVersion isn't three whole numbers or deviceFolder isn't a full path.
    public static void Connect(
        Memoria.ToDo.Android.TaskList.ITaskViewScreen taskView,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.Configure.IConfigureScreen configure,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        Memoria.ToDo.Android.TaskList.ITopTasks topTasks,
        string installedVersion,
        Memoria.ToDo.Shared.Platform.IFileSystem files,
        string deviceFolder,
        Serilog.ILogger logger);
}
```

Decided by the user for [delivery steps 7 and 9](README.md#delivery-backlog): `Connect` takes the files and the device folder, as the desktop's [Updates](../desktop/updates.md) does, since only the composition root knows where the device folder is.

Android keeps these names after an update, so they never change, like the entry screen's:

- the background worker, `memoria.todo.shell.SyncWorker`, and its unique works, `memoria-sync` and `memoria-push`;
- the widget, `memoria.todo.shell.TaskWidget`;
- the provider that hands the downloaded APK to the installer, `memoria.todo.shell.UpdateFiles`, with the authority `<app ID>.updates`.

Shell reads GitHub with .NET's `HttpClient` and `System.Text.Json`, so the check adds no package. WorkManager adds [Xamarin.AndroidX.Work.Runtime](README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material), already listed.

## Failure modes

- **A background sync fails**: it tries again at the next run, and Task View and Configure show the error when the app opens.
- **Sync doesn't say whether the phone is configured within 5 seconds of opening the app**: Configure opens, and Shell logs a Warning.
- **An update can't be checked**: the app keeps its current version and checks again the next day.
- **An update can't be downloaded or handed to the installer**: the banner goes, Shell logs a Warning, and the app's next process offers the update again.
- **Android's setting for installing apps can't open**: the banner stays, so the user can tap again, and Shell logs a Warning.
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
- When the push after leaving is scheduled:
  - **After each saved change**: every save would schedule work, mostly for nothing, since Sync pushes 5 seconds later anyway.
  - **No push work, leaving it to the next periodic sync**: a change could wait up to 4 hours.
- How the widget draws and refreshes:
  - **A scrolling list, with a service Android asks for each row** ([collection widgets](https://developer.android.com/develop/ui/views/appwidgets/collections)): it fits a taller widget, but adds a service and its registration for five rows.
  - **Fixed rows, refreshed by Android's timer** every 30 minutes, its shortest: a new task could take 30 minutes to show, and each refresh wakes the phone.
  - **Jetpack Glance**, Android's newer widget library: it's for Kotlin only.
- Updates:
  - **Downloading each update by hand**, and **[Obtainium](https://github.com/ImranR98/Obtainium)**, an app that installs updates from GitHub Releases: offered, and not chosen.
- How the app hands the APK to Android:
  - **Android's `PackageInstaller` session**, which the app streams the APK into: the app would learn whether the install worked, but it needs a receiver for the installer's answers and a second way to ask the user, and Android limits starting screens from the background, so more can go wrong.
  - **Opening the release's page in the browser**: the user would download and install by hand, against the decided "tapping it downloads the APK and opens Android's installer".
  - **Android's older install action**: deprecated since Android 10.

## Open questions

None.
