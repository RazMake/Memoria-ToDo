# Platform and composition root: how the Android app starts

Status: Decided

The Android platform, `Memoria.ToDo.Android.Platform`, holds what two or more Android screens share. The composition root, `Memoria.ToDo.Android.App`, is the app Android installs: it builds every module when the app starts, before Android opens any screen.

## Behavior

### The composition root builds the app before Android opens a screen

Android makes each screen, an activity, itself. Before it makes the first one, it creates the app's one `Application` object and calls its `OnCreate`, in every process, including a process Android starts again to bring back a screen it closed ([Application.onCreate](https://developer.android.com/reference/android/app/Application#onCreate()), [process lifecycle](https://developer.android.com/guide/components/activities/process-lifecycle)). So the composition root's `Application` class builds the whole app there: the logger first, then each module through its create method, and Shell last.

Proposed, each a decision to confirm:

- **The app's name has one home**, the `Product` property that already names the desktop app, as the [technology stack](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) says. The composition root's project passes it to Android as the app's label.
- **The composition root logs the app's start at Information, with its version**, once it has built every module, as the desktop's platform [logs its start](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens). Android ends the app's process without telling it, so there's no entry for the end.
- **An error no module handles is logged at Fatal from "App", then Android ends the app** and shows its own message that the app stopped. Fatal is the [level](../logging.md#five-levels-say-what-an-entry-records) for an error that ends the app. The desktop [keeps running](../logging.md#errors-no-module-handles-are-logged-before-theyre-shown) after such an error on its UI thread; the phone doesn't, since Android ends the process anyway. One hook, .NET's [UnhandledException](https://learn.microsoft.com/en-us/dotnet/api/system.appdomain.unhandledexception), sees each such error on any thread, so it's logged once.
- **The app ID is `com.razmake.memoriatodo`, set once, in the composition root's project.** Android updates an installed app only when the new APK has the same ID and signing key ([application ID](https://developer.android.com/build/configure-app-module#set-application-id)), so the ID can't change after the first release. You chose it on November 26, 2026, the form the [proof on a phone](README.md#a-proof-on-a-phone-comes-before-any-other-android-work) used.

The composition root builds Tasks for the Task editor's Add. Decided by the session, each a decision to confirm:

- **Tasks gets the shared platform's synced repository.** The [synced repository](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) lives in the shared platform, not in Sync. The composition root creates it, hands it to Tasks with the phone's `device` folder, and selects the clone through [Configure's saved-folder rule](configure.md#each-setting-has-one-owner). Sync gets the same repository.
- **Tasks gets the Android file system** from the Android platform's create method, which wraps the [shared platform's file code](../modules.md#the-file-system-interface-reads-and-writes-whole-files) with Android's containment check, the system's clock, and the image shrinking below.
- **The image shrinking is an Android adapter in the composition root**, on Android's own bitmap code, as the [module rules](../modules.md#the-platform-serves-every-module-and-knows-none) put each app's implementations beside its composition root. It applies a photo's EXIF orientation, read with the framework's `android.media.ExifInterface`, as [Tasks](../tasks.md#images-are-at-most-1-mb-and-live-beside-their-task) requires. An orientation `ExifInterface` can't read throws `Java.IO.IOException`, not `System.IO.IOException`; the adapter then uses the photo as stored and logs the Warning Tasks asks for, under the `App` logger. No test project references the composition root, so it's checked by hand in step 3: a large photo comes out under 1 MB, still readable, and the right way up.

The composition root builds Sync with the phone's adapters. Decided by the session, each a decision to confirm:

- **Contacts is built in step 5**, before mentions, because [Sync's create method](../sync.md#public-interface) takes Contacts' file rules, as on the desktop. Building it adds to every start, including Add's, whose 1-second target is checked by hand on a phone.
- **The composition root selects the clone the phone saved**, not always the fixed `clone` folder, through [Sync's saved selection](../sync.md#both-apps-use-four-helpers-sync-publishes), as you chose on November 28, 2026 in [Configure](configure.md#each-setting-has-one-owner). It builds the stores first, since the [synced repository](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) takes no store after its first selection. Then it reads the saved folder and selects it, before it builds Sync and the screens, so no store is read from the wrong folder and Add never waits for Sync.
- **Sync gets no periodic interval and the phone's name as the default device name**, as [Shell](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background) and [Configure](configure.md#step-5-sets-up-sync-in-one-guided-section) decide.
- **Sync gets the Keystore key store from `Memoria.ToDo.Android.SyncAdapters`**, the Android project of Sync's adapters you chose on November 28, 2026, which also carries the committed libgit2 files, as [Configure](configure.md#the-key-is-made-inside-the-android-keystore-and-never-leaves-it) says. The composition root references it, and the APK it builds packs libgit2.

### The launcher icon is made from the desktop's icon when the app builds

The phone shows the desktop app's icon, so the user knows them as one app. The desktop's [one icon](../desktop/README.md#the-platform-runs-the-app-and-the-composition-root-builds-it), `src/Desktop/App/app.ico`, stays its only home: the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication) forbids a committed copy, so the build makes the phone's from it. Before step 10, the app had no icon, so Android showed its default.

Proposed for [delivery step 10](README.md#delivery-backlog), each a decision to confirm. Built in step 10; the hand check of how the icon looks on a phone hasn't been done yet:

- **A build step in the composition root writes the launcher icon from `app.ico` before each Android build**, into the build's output folder, as `Shortcuts.targets` writes the shortcuts' resources there today. Nothing it writes is committed.
- **It takes the icon file's 256-pixel image**, stored there as a PNG, and writes it unchanged as the icon's picture. Android scales it down for each screen.
- **It's an [adaptive icon](https://developer.android.com/develop/ui/views/launch/icon_design_adaptive)**, the kind every launcher since Android 8 expects, and the app runs on Android 8 and later. Its background is the picture's opaque top-left pixel, so the colour has no second home. Its foreground is the unchanged picture, inset about its centre; the matching blue around the checkmark blends into the background. The background contains no second checkmark for a launcher's movement to uncover.
- **The whole checkmark fits inside a round launcher's disk.** You chose on December 1, 2026 to change only Android, leaving the desktop's icon unchanged, with at least 1 dp between the checkmark and the disk's edge at the standard 48 dp display size, at rest. The softened edge pixels count too. The inset lives in the [build step](../../../src/Android/App/LauncherIcon.targets); its pixel checks allow for filtering when Android scales the picture. Other launcher sizes scale the gap with the icon.
- **The build regenerates every icon resource when the source or the build step changes**, and replaces a missing generated resource.
- Decided by the session, a decision to confirm: the source PNG must be non-interlaced, 8-bit RGB or RGBA, with an opaque top-left pixel. Reading that one pixel uses .NET's built-in decompression, with no image-library dependency.
- **The manifest names the icon** for the app, so the launcher, the app's settings, and the recent apps screen show it.
- **Integration tests on the PC build the icon resources** and measure the checkmark's clearance from the disk, including room for filtering. They also check the source colour, an invalid background, replacement of a missing resource, and the manifest's link to the icon. How it looks on a real launcher is checked by hand on a phone.

### Each project builds for the PC and Android, except the composition root

The [technology stack](../technology-stack.md#each-android-module-builds-for-both-the-pc-and-android) decides that each Android module builds for both, and where each project lives. Proposed, each a decision to confirm:

- **The composition root builds only for Android.** It holds only what needs Android: the `Application` class, the manifest, the log's [sink](#the-log-goes-to-androids-system-log), and Android adapters such as the image shrinking. Sync's adapters, the Keystore key and libgit2, sit in their [own project](../modules.md#the-android-apps-adapters-for-sync-have-their-own-project) instead, so the Android test app can check them. No test project references the composition root, as no desktop unit test references the desktop's.
- **Android-only public parts may name Android types**, in `.Android.cs` files and a second pair of `PublicAPI` files read only by the Android build. The pair keeps the common files' names, `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, in an `AndroidAPI` folder at the project's root; `Directory.Build.props` adds them only to `-android` builds of a project that has the folder. You chose this for step 4 on November 28, 2026, so Task View can use the Task editor's chips and a replaceable web view without copying native controls. A port used by both builds keeps its non-Android members in the common interface; an Android-only partial declaration adds its view. Android's build adds a public `Resource` class to every project, so `Directory.Build.props` sets `AndroidResourceDesignerClassModifier` to `internal`. A check build of step 1's declarations for both on November 26, 2026 passed the public API check only with that setting.
- **What a screen does when it's tapped sits in a plain class its activity calls**, built for both, so the module's own unit tests check it on the PC. The activity only passes each tap on and shows the result. What only Android does, such as opening and closing activities, Back, the theme, and the log's sink, is checked by hand in [delivery step 1](README.md#delivery-backlog), and by UX tests on an emulator from step 2.
- **An Android-only file's name ends in `.Android.cs`**, and `Directory.Build.props` leaves such files out of the PC build. .NET MAUI picks platform files by name the same way ([multi-targeting](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/configure-multi-targeting)). Android resources and the manifest build only for Android already.
- **Code names Android's own types through `using` directives at the top of the file, never as `Android.…` inside a namespace.** Inside `Memoria.ToDo.Android.Shell`, C# reads `Android.App.Activity` as `Memoria.ToDo.Android.App.Activity`, and the build fails; a `using Android.App;` above the namespace reads it from the global namespace. A probe build with the pinned SDK showed both on November 26, 2026. No type in the composition root may share a name with one of Android's, such as `Application`, since a match would compile and bind to ours.

### Screens get what they need from their module's create method

An activity's constructor takes no arguments, because Android calls it. So each module's create method stores what its screens need where its activities read it, through the platform's screen services below. Since the composition root runs before any screen, a screen Android brings back still finds them. You chose this on November 26, 2026. It keeps one screen per activity, as the [proof on a phone](README.md#a-proof-on-a-phone-comes-before-any-other-android-work) timed Add, and needs no new package:

- **Each kind of screen has one place for what it needs**, internal to its module. The module's create method sets it, and a later create replaces it, so each UX test passes its own fakes. Its cost: the place is static, so two UX tests of one screen can't run side by side.
- **A screen that finds nothing set fails at once**, naming what it needed, rather than showing an empty screen, as [Fail fast](../../../AGENTS.md#code-design) asks.

### Screens open through one opener the composition root supplies

Each screen's `Show` opens its activity, but it gets no Android context, so it can't start the activity from the screen that asked. Code outside an activity may start one only as a new task ([Context.startActivity](https://developer.android.com/reference/android/content/Context#startActivity(android.content.Intent))). That knowledge gets one home: the platform publishes a screen opener, which the composition root implements once with the app's context. Proposed, each a decision to confirm:

- **Each module's create method takes the opener**, and its `Show` asks the opener to open its activity. `Show` does the same in the PC build, so unit tests pass a fake opener and see the request. Nothing else calls `Show` on the PC, since the PC build has no app.
- **Each activity has a fixed name**, set through the `Name` of its `Activity` attribute from a constant its module keeps, and `Show` passes that constant to the opener. Without it, .NET names each activity from a hash of its .NET name ([Android manifest](https://learn.microsoft.com/en-us/dotnet/maui/android/manifest)), which the module couldn't name in the PC build, and which changes when the class moves. Names take the form `memoria.todo.<module>.<Screen>Activity`, such as `memoria.todo.taskeditor.AddActivity`.
- **The opener starts the activity from the app's context with Android's new-task flag, and the single-top flag so a screen already in front isn't opened twice.** The app's screens share one task by default, so the new-task flag puts the new screen on top of the one in front rather than in a task of its own, and Back returns to it ([tasks and the back stack](https://developer.android.com/guide/components/activities/tasks-and-back-stack)). A double tap on the floating Add button opens one Add, not two.

### Each screen keeps clear of the system bars

The app targets Android's newest API, so on Android 15 and later it draws behind the status bar and the navigation bar, and can't opt out ([edge-to-edge](https://developer.android.com/develop/ui/views/layout/edge-to-edge)). So each screen's layout sets Android's `fitsSystemWindows` attribute on its outermost element, which pads the screen by the bars' size: the top app bar sits below the status bar, and the floating Add button above the navigation bar. It needs no code. You chose this on November 26, 2026. Its cost: in landscape, a camera cutout at the screen's side may still touch the edge of the top app bar, which the hand check in [delivery step 1](README.md#delivery-backlog) looks for.

### The log goes to Android's system log

The composition root writes the log to Android's system log, Logcat, through a small Serilog sink of its own on `Android.Util.Log`, so it needs no new package. [Logging](../logging.md#the-android-app-passes-a-logger-too) left the phone's sink to this design, and the shared modules log as they do on the desktop. You chose this on November 26, 2026.

- **You read the log with `adb logcat` on a connected PC.** Android keeps only recent entries, so a problem on the phone is explainable only while it's connected, or soon after.
- **Each entry's tag is the component that wrote it**, such as "Task list", and its Logcat priority follows its level. Proposed, a decision to confirm.

### The swipe icons live in the Android platform

Task View's swipes and Configure's [swipe control](configure.md#behavior-shows-each-swipe-sides-action-and-one-switch-swaps-them) show the same three icons: a trash can for delete, a check mark for resolve, and an arrow for reopen. Configure may not use the Task list, so you chose on November 30, 2026 to move the icons from the Task list to the Android platform, as the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication) requires for a second use. They're the platform's first Android resources.

- **The icons keep their drawing, and only their names change**, to the platform's prefix, as each module's resources start with its own name: `platform_ic_delete`, `platform_ic_resolve`, and `platform_ic_reopen`. The Task list's row uses the moved icons.
- **Each screen picks the icons' color.** Task View draws them on Rendering's red and blue; Configure draws them in the theme's text color, since it doesn't use Rendering.
- Proposed, a decision to confirm: **the icons are Android vector drawables, which build only for Android**, so the platform's PC build and its public API files don't change.

## Public interface

The modules use two parts, proposed for [delivery step 1](README.md#delivery-backlog). The [screen opener](#screens-open-through-one-opener-the-composition-root-supplies) is proposed, a decision to confirm:

```csharp
namespace Memoria.ToDo.Android.Platform;

/// Opens the app's screens. The composition root implements it with Android's application context,
/// and tests pass a fake.
public interface IScreenOpener
{
    /// Opens the activity with this fixed name in front of the app's other screens, unless it's in front
    /// already. A name Android can't find throws.
    void Open(string activityName);
}

/// What one kind of screen needs. Android makes each screen itself and passes it nothing, so the screen's
/// module sets this from its create method, before Android can make the screen, and the screen reads it.
public sealed class ScreenServices<T> where T : class
{
    /// Sets what the screen needs, replacing what an earlier call set.
    /// Throws ArgumentNullException when services is null.
    public void Set(T services);

    /// What the screen needs. Throws InvalidOperationException, naming T, when nothing was set.
    public T Get();
}
```

The composition root implements the screen opener. It's the app, so nothing uses it.

From [delivery step 3](README.md#delivery-backlog), the platform also publishes the Android file system, on the shared file code the user chose; its declaration is in the [module rules](../modules.md#the-file-system-interface-reads-and-writes-whole-files). The platform's project then references the shared platform's.

From [delivery step 11](README.md#delivery-backlog), it also publishes the [swipe icons](#the-swipe-icons-live-in-the-android-platform), as Android resources the Task list's and Configure's layouts and code name.

## Failure modes

- **A screen opens before its module's create method ran**: it throws, naming what it needed. The error is logged as one no module handles, and Android ends the app.
- **The opener gets a name no activity has**: Android throws. The error is logged as one no module handles, and Android ends the app.
- **Building the app fails in `OnCreate`**: the failure is logged once, as an error no module handles, and Android ends the app before any screen shows.
- **The log can't be written**: the app carries on, as [Logging](../logging.md#a-log-that-cant-be-written-never-stops-the-app) decides.
- **The clone's folder can't be created or read at start**: the failure is logged, as an error no module handles, and Android ends the app. Decided by the session, a decision to confirm: the folder is in the app's own storage, so this means the phone is out of space or broken, and no screen could save a task anyway.
- **`app.ico` is missing, has no 256-pixel PNG, or its PNG doesn't meet the [source requirements](#the-launcher-icon-is-made-from-the-desktops-icon-when-the-app-builds)**: the Android build fails, naming the file and the problem, so no app ships without its icon.

## Ruled out

The options below were considered and rejected, grouped by decision.

- How each screen gets what it needs:
  - **One activity, with each screen as an AndroidX fragment made by a `FragmentFactory`** ([FragmentFactory](https://developer.android.com/reference/androidx/fragment/app/FragmentFactory)): every module's screen would become a fragment of Shell's one activity, and Add's start time, measured as its own activity, would need measuring again.
  - **Each activity asks the composition root's `Application` object**: every module would depend on the composition root, which [Modules](../modules.md#the-platform-serves-every-module-and-knows-none) forbids.
- Which application ID:
  - **`io.github.razmake.memoriatodo`**, built from `razmake.github.io`, a name you control through GitHub: offered, and not chosen.
- Where the log goes:
  - **Log files in private storage, like the desktop's**: only Android's backup tools or a later Logs screen could read them, and only the desktop's composition root may use the Serilog file packages, as the [architecture test](../technology-stack.md#architecture-tests-check-the-module-map) checks.
  - **No sink until a phone Logs screen is designed**: nothing on the phone would be explainable from the log, against [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens).
- How screens keep clear of the system bars:
  - **One helper in the Android platform that each screen calls**, padding for the bars and for cutouts in every orientation: the platform's public interface would hold an Android-only type, unlike every other part of it, so its PC and Android builds would need separate API lists.
- How the phone gets the desktop's icon:
  - **A committed copy of the icon as Android images**: two copies that must change together, against the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication).
  - **A legacy icon only**: launchers since Android 8 shrink it inside a white shape, so it wouldn't look like the desktop's.
  - **Moving `app.ico` to a folder both apps share**: the desktop's build and the release workflow name its path, and moving it gains the user nothing.
