# How the desktop app is built

The desktop app is a Windows Presentation Foundation (WPF) app that lives in the notification area (the tray) and opens Add new Task, Task View, Contacts, Configure, and Logs. This page lists its ten modules, each with one design file in this folder, and the other designs they rely on. It also says how the app starts and the steps it's built in.

## Ten modules make up the desktop app

Each module is a project of its own, and the [module map](../modules.md#module-map) says which modules each may use. The table lists them in the order a user meets them:

| Module | What its design file decides |
| --- | --- |
| [Shell](shell.md) | The tray icon and its menu, the four global shortcuts, one running instance, what each start shows, the installer, and how sync status shows |
| [Task editor](task-editor.md) | The Add window: its fields, keys, draft, and tags. Task View edits a task's title or description with the same fields. |
| [Task list](task-list.md) | Task View: tasks grouped by tag, in groups that collapse, beside the selected task's description, editing a description or title in place, search, resolving, deleting, its saved size and place, and the Sync button, the Prevent screen saver icon, and the version in the status bar |
| [Contact list](contact-list.md) | The Contacts window: contacts grouped by file beside the selected contact's details, with search, editing in place, adding, deleting, and reordering groups |
| [Formatted view](formatted-view.md) | A task's title and description as a reader sees them, with no Markdown characters, the web view the description shows in, and which links open in the default browser |
| [Configure](configure.md) | The settings window: the four global shortcuts, the Close window and Save shortcuts, starting with Windows, Prevent screen saver, AI assistant access and its connection examples, the shared deletion delay, and sync status details |
| [Updates](updates.md) | When the app checks for a new version, Check for updates, the status bar Add and Task View share, What is new, Auto update, and how an update restarts the app |
| [Logs](logs.md) | The window the tray menu opens to read the app's [log](../logging.md): entries newest first, with filters by time, severity, and component, and a quick search; and the one filter the window and the MCP server's log tool share |
| [MCP server](mcp-server.md) | What an AI assistant on this PC may do through the Model Context Protocol while the app runs, how it connects through a named pipe and a bridge, and who may connect |
| [Keep awake](keep-awake.md) | Prevent screen saver: keeping the screen on while the app runs, pausing while the PC is locked, and the state the status bar shows. Proposed, a decision to confirm. |
| [Local API](../local-api.md) | The gRPC server, with no window, that lets your own programs on this PC reach tasks, contacts, sync, and shared settings over a named pipe only your account opens. Its design file sits beside the shared modules' pages, with the [contract](../local-api-contract.md) its clients share. |

The composition root creates the Local API with the task store, Contacts, Sync, its pipe name, and its logger, and passes its lifetime to Shell, which [starts and stops it](shell.md#public-interface) as it does Updates.

Every module logs its operations and failures through Serilog, as [Logging](../logging.md) decides.

Three shared modules serve the desktop app's screens: [Editing](../editing.md) holds the formatting and snippet commands, [Rendering](../rendering.md) turns Markdown into HTML and styled text, and [Contacts](../contacts.md) holds the contacts and each mention's text. [How the apps fit together](../overview.md) picks the main libraries, such as AvalonEdit for the editor and WebView2 for rendered descriptions.

Proposed: each window module names its own window, [Configure](configure.md#the-window-shows-its-settings-in-labeled-sections) names the global shortcuts, and Shell names its [tray menu items](shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions). The tray items match the shortcuts' names, Add new task, Task View, Configure, and Contacts, by choice, not by a rule, so either can change alone; the windows keep their own titles. This is a decision to confirm.

Each window module keeps its screens' state and logic in internal [view models](../overview.md#each-app-keeps-thin-view-models-rules-live-in-shared-modules), which the window shows and passes the user's actions to. A view model holds no WPF element and needs no WPF dispatcher, so the module's unit tests create it with fakes on any thread, as [Modules](../modules.md#a-module-is-one-capability-behind-a-small-interface) lets a module's own tests do. Logic that sits in a window today moves to a view model one module at a time, keeping its behavior.

## The platform runs the app, and the composition root builds it

The desktop platform, `Memoria.ToDo.Desktop.Platform`, holds the app's startup, as [Modules](../modules.md#the-platform-serves-every-module-and-knows-none) decides. The composition root, `Memoria.ToDo.Desktop.App`, builds the app from the modules and hands it to the platform to run.

The platform's public interface has these parts: the three below, which are decided; a third part that [opens windows](#windows-open-on-the-screen-with-the-mouse-pointer), a fourth that [makes them again](#a-closed-window-is-made-again-on-the-next-show), and a fifth, the app's name, each proposed further down; the app's [version](#the-apps-version-has-one-home), which the user decided; and the [keyboard parts](#window-modules-read-keys-through-the-platform) the window modules share; and, proposed, [Close window keys](#the-close-window-shortcut-closes-any-of-the-apps-windows) and the theme follower, below the theme; and [Save keys](#the-save-shortcut-saves-in-any-window-that-edits), which the user decided; and [Start with Windows](#start-with-windows-is-a-port-the-platform-publishes), which the user decided; and the [message box](#the-message-box-is-a-port-the-platform-publishes), which the user decided. The [on-or-off setting file](#an-on-or-off-setting-file-keeps-one-switch-on-this-device) it used to hold is now the shared platform's. The decided parts are:

- **The app's lifetime**: an interface with two steps, start and stop. Start receives a way to end the app. [Shell](shell.md#public-interface) implements it, so the platform names no module. Proposed: the way to end the app works from any thread. The platform passes the call to the UI thread and returns without waiting, so a module that ends the app from a background task needs no thread rule of its own. This is a decision to confirm.
- **Run the app**: takes a function that builds the lifetime, a positive finite shutdown grace period, and its logger, and returns the process's exit code. The composition root supplies 40 seconds; the platform does not know the modules' cleanup budgets. Invalid arguments fail before WPF or any shutdown work starts. In order, it:
  1. rejects a call from a thread that isn't a single-threaded apartment (STA) thread, which WPF needs ([threading model](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model)), before doing anything else;
  2. creates the WPF application, which ends only when told to, not when its last window closes, since a tray app has no main window ([ShutdownMode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.application.shutdownmode));
  3. sets the WPF application's theme to follow Windows' light or dark setting, before any window exists, so every window and the tray menu follow it ([ThemeMode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.application.thememode));
  4. builds the lifetime and starts it on the UI thread, so the modules' windows are made after the WPF application exists;
  5. when the lifetime ends the app, or Windows ends the session ([SessionEnding](https://learn.microsoft.com/en-us/dotnet/api/system.windows.application.sessionending)), stops the lifetime once, then lets WPF shut down, and returns.
- **The theme, the sixth part, says whether windows show the light or the dark theme**, and reports when Windows switches it. Run the app's third step already makes every window follow Windows' light or dark setting. This part reads that setting the way the pinned WPF does, only to tell modules which theme windows show: the app mode in Windows' settings; with no app mode, the Windows mode; with neither, dark ([WPF's source](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ThemeManager.cs#L454-L465)). The [Task editor](task-editor.md#the-editor-styles-markdown-in-place-with-no-preview) and the Task list need it to pick each [palette color's](../rendering.md#six-colors-read-well-in-light-and-dark-themes) value. The composition root passes it to the modules, so their UX tests use a [fake](../technology-stack.md#each-port-has-one-hand-written-fake-shared-by-every-test):

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  /// Whether the app's windows show the light or the dark theme, which follows Windows' setting.
  public interface ITheme
  {
      /// True while windows show the dark theme.
      bool IsDark { get; }

      /// Raised on the UI thread after Windows switches between light and dark.
      event System.EventHandler? Changed;
  }
  ```

  The platform's implementation is a public class that reads Windows' setting through a second interface, so tests can pass a fake setting and switch it. The platform implements that interface from Windows. The composition root makes both on the UI thread, in the function it passes to Run the app, after the WPF application exists, and passes the theme to each module that takes it:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  /// Windows' light or dark setting, read the way WPF reads it to pick the windows' theme.
  public interface IThemeSetting
  {
      /// Reads the setting now: true when windows show the dark theme.
      bool ReadIsDark();

      /// Raised, on any thread, when Windows may have changed the setting; reading tells whether it did.
      event System.EventHandler? MayHaveChanged;
  }

  /// The signed-in user's setting, from Windows. Making it reads and watches nothing.
  public sealed class WindowsThemeSetting : IThemeSetting
  {
      public WindowsThemeSetting();
      public bool ReadIsDark();
      public event System.EventHandler? MayHaveChanged;
  }

  /// The theme Windows' light or dark setting sets for the app's windows.
  public sealed class WindowsTheme : ITheme
  {
      public WindowsTheme(IThemeSetting setting);
      public bool IsDark { get; }

      /// Raised on the thread that made this object.
      public event System.EventHandler? Changed;
  }
  ```

  Making the theme fails at once, before it touches the setting. A missing setting throws ArgumentNullException, as the platform's other parts check their arguments. No WPF application, or a thread other than its UI thread, throws InvalidOperationException. Only then does the theme start watching the setting and read it, so a switch while it's being made isn't lost.

  Changed reports only the switches the UI thread sees. When the UI thread finds the setting changed since IsDark last said, it sets IsDark, then raises Changed once. Switches it never sees, such as to dark and straight back, raise nothing. A failure while it handles a switch, including one in a module's Changed handler, is an error no module handles, so it's shown and the app ends, as described below.

  The theme watches the setting until the WPF application's UI thread has shut down, then stops. Windows' setting watches Windows only while something listens: from the first listener added to the last one removed. So after shutdown, nothing watches Windows and nothing keeps the theme alive. The theme has no Dispose method, since the app's shutdown is its end.

  A setting value that isn't a number counts as missing, as WPF reads it, so IsDark still names the theme windows show.

  Not confirmed by a test: that Windows' setting reports a real switch, and what it reads when a value is missing or isn't a number. Only changing the signed-in user's own settings shows them, so no test does. Tests switch a fake setting instead, and read Windows' setting only to check what the real one reads.

  Seven options were ruled out:

  - **Run the app makes the theme and passes it to the function that builds the lifetime**: Run the app's built signature, its tests, and the composition root would change.
  - **Each window module reads WPF's theme itself**: the same code in two modules, and their UX tests couldn't switch between light and dark.
  - **With no app mode, the theme says light**: WPF then shows the Windows mode, or dark, so modules would color text for a theme no window shows.
  - **Changed is raised for every switch Windows makes**: switches the UI thread never sees would make modules recolor for a theme no window showed.
  - **The theme reads Windows itself, with no setting interface**: no test could make it see a switch, or fail while it handles one, without changing the user's setting.
  - **The theme needs only a WPF dispatcher, so its switch tests are unit tests**: a theme made on a background thread with its own dispatcher would work, and raise Changed where no window lives.
  - **An integration test that switches Windows' setting and switches it back**: it changes the user's own theme for every app, and a test that stops midway leaves it switched.

**Every button in the app shows the hand pointer**, as the user asked, so the user sees what can be clicked. Run the app sets this once, right after the theme in its third step, for every window and menu the app makes, so no module sets it and none can forget it. It covers push buttons and toggle buttons, such as Configure's section titles and the tag control's pill and x. It doesn't cover check boxes, radio buttons, or a scroll bar's arrows, which WPF also builds from button classes, since they don't read as buttons. A module may still show the hand over other things a click acts on, as [Task View's checkboxes](task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description) do. It adds nothing to the platform's public interface. The rule holds for the whole process, so its test is one of Run the app's integration tests, each in a program of its own. The user decided that Run the app registers one class-wide rule for buttons ([Mouse.QueryCursor](https://learn.microsoft.com/en-us/dotnet/api/system.windows.input.mouse.querycursor), [EventManager.RegisterClassHandler](https://learn.microsoft.com/en-us/dotnet/api/system.windows.eventmanager.registerclasshandler)). An app-wide button style was ruled out, since it replaces the Fluent theme's button style unless based on it; so was a part each window attaches, since each new window and menu must remember it.

**Proposed: a platform part, the theme follower, calls a module back when the theme switches, but only while an element is on screen**, and once when the element comes back on screen, since the theme may have switched while it was away. So a closed window holds no subscription. The Formatted view has it today, and the Task editor keeps a copy of the same rule; Configure's [section titles](configure.md#the-window-shows-its-settings-in-labeled-sections) would be a third user, so it moves to the platform, as [code shared by two modules](../modules.md#the-platform-serves-every-module-and-knows-none) does. This is a decision to confirm:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// Calls themeChanged when the theme switches, while element is loaded, and once each time it loads.
/// Disposing it stops the calls.
public sealed class ThemeFollower : System.IDisposable
{
    /// Throws ArgumentNullException for a null argument.
    public ThemeFollower(System.Windows.FrameworkElement element, ITheme theme, System.Action themeChanged);
    public void Dispose();
}
```

**Cleanup runs while the lifetime's Windows resources still work.** The platform begins
[`IAppLifetime.StopAsync`](../../../src/Desktop/Platform/IAppLifetime.cs) on the UI thread and awaits its one owned
shutdown before ending the dispatcher ([integration tests](../../../tests/Desktop/Tests/Platform/AppRunnerIntegrationTests.cs)).
Repeated exit requests join that shutdown; they do not retry failed cleanup. A cleanup failure is logged and gives
a non-zero exit code, after the remaining cleanup is attempted.

The STA `Main` and [`AppRunner.Run`](../../../src/Desktop/Platform/AppRunner.cs) keep their synchronous signatures:
WPF's native message pump is not a wait on a Task. An async shutdown handler awaits cleanup while that pump remains
alive, then calls WPF shutdown. Startup failures and UI errors that end the app use the same path. There is no `.Wait()`,
`.Result`, or `GetAwaiter().GetResult()` bridge, and no async work left to a synchronous `finally` after the pump ends.
Event handlers may be async only at this event boundary, with their failures observed and reported.

Windows session ending and a fatal runtime exception can force process termination before
async cleanup finishes. They request the same once-only shutdown without cancelling Windows' logoff or promising
an impossible join. Normal Exit awaits cleanup within the deadline below.

The SessionEnding handler starts that owned cleanup and returns without setting `Cancel`. It neither blocks nor
uses an unfinished shutdown Task as a reason to veto logoff. Cleanup observes its own failures while the process
and dispatcher remain alive; Windows may end either before completion. Only ordinary app exit keeps the dispatcher
alive until cleanup finishes or the deadline ends the process. These paths share the once-only cleanup, not the same completion guarantee.

**Shutdown has one deadline that does not depend on the UI thread.** The user chose 40 seconds for graceful cleanup, then an exit request, with forced termination 3 seconds later if the process remains alive.

- **A deadline starts at the first request to end the app**, from any thread, before the request reaches the UI thread. So a blocked UI thread can't stop it from starting. Later requests join it and never move it.
- **Cleanup that finishes in time ends the app as today**: exit code 0, or 1 after a failed step.
- **When the deadline passes, the platform ends its own process.** It logs a Fatal entry that names the deadline, then the end with exit code 1, then asks .NET to exit, so the composition root's [log flush](../logging.md#a-slow-disk-never-holds-up-the-app) can run. An independent backstop terminates this process with exit code 1 after the additional 3 seconds, even if reporting the failure, the exit request, or an exit handler blocks or throws. It never ends another process, such as Velopack's updater.
- **The deadline remains armed until the process ends.** It also covers WPF shutdown, work after Run returns, and process-exit handlers. It does not keep an otherwise finished process alive. It replaces the separate allowance for fatal errors on another thread.
- **No message box waits for the user once shutdown has begun.** Unhandled cleanup or thread failures give exit code 1. The [logging contract](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) separates immediate cleanup diagnostics from the Fatal exit summary. Unobserved task errors retain their [Error-only handling](../logging.md#errors-no-module-handles-are-logged-before-theyre-shown).
- **A forced end abandons unfinished work.** Pending writes or sync can be interrupted, and a caller may not receive its result. File replacement follows the [store contract](../modules.md#the-file-system-interface-reads-and-writes-whole-files); recovery of interrupted native work is not guaranteed. Cleanup retains the [Shell order](shell.md#shutdown-joins-owned-work-without-blocking-the-dispatcher): no updater is started by skipping a blocked step. Existing save/discard/cancel questions still happen before an update asks the app to end.

Forced termination is a last resort, not a guarantee against an operating-system or runtime failure. Entries that cannot be flushed before it may be lost.

Alternatives ruled out for this deadline:

- **5 or 15 seconds for cleanup:** they can interrupt a normal slow sync.
- **Only ask .NET to exit:** an exit handler can hang indefinitely.
- **Terminate immediately at the cleanup deadline:** it gives queued diagnostics no chance to flush.
- **Keep shutdown error dialogs:** they require a click or disappear when the deadline expires. Shutdown failures belong in the log.
- **Give every Shell step its own timeout and continue past it:** an unfinished MCP call could then use Sync while Sync is being disposed.

**The theme is experimental in WPF, so the build allows that at its one call.** The pinned SDK marks the theme setting with the compiler's experimental-API error, WPF0001 ([what's new in WPF for .NET 9](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net90)). The build allows WPF0001 only at the platform's one call, never for a whole project. Two options were ruled out:

- **Shell sets the theme when it starts**: it would change app-wide state the platform created, after the hidden Add window already exists.
- **The classic light look until the theme is no longer experimental**: the app would have no dark mode.

When the app starts, the composition root calls the create part of the [Task editor](task-editor.md#public-interface), the [Task list](task-list.md#public-interface), and [Configure](configure.md#public-interface), giving Configure and the [MCP server](mcp-server.md#public-interface) the platform's [Start with Windows](#start-with-windows-is-a-port-the-platform-publishes), and the Task list the [Formatted view's](formatted-view.md#the-app-supplies-the-web-view-and-the-browser) web view and default browser. It builds Shell's lifetime from the results, the implementations of [Shell's ports](shell.md#public-interface), and whether the app started at sign-in, and passes it to Run the app. The windows themselves stay `internal`, as all of a module's code does ([Modules](../modules.md#a-module-is-one-capability-behind-a-small-interface)).

For the Sync step, App creates one
[synced repository](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) first,
then one `ITaskStore` on it, and constructs one [`ISyncService`](../../../src/Shared/Sync/ISyncService.cs) with the
repository, that store's synchronization capability, the system
clock, the device data folder, the machine name, and the desktop interval specified by [Sync](../sync.md#public-interface).
Only App chooses the filesystem, secure-key, repository-selection, and setup-action adapters. It passes Tasks'
typed settings to Configure and the same Sync instance to Configure, Task list, and Shell. No factory gets a dummy
service, optional test switch, or old overload unused by production. For colored tags, it passes the store's
[tag colors](../tasks.md#tag-colors-are-a-capability-of-their-own) to the Task editor and the Task list.

Proposed, with [Contacts](../contacts.md#contacts-is-a-shared-module-of-its-own), a
decision to confirm: App also gives the repository to a new Contacts store, and Sync the Contacts store's file rules,
so both stores load the same folder at once. It passes the Contacts store's `IContacts` to the
[Contact list](contact-list.md#public-interface), the [Task editor](task-editor.md#public-interface), and the
[Task list](task-list.md#public-interface), and the Contacts window to Shell. The store and Sync's part are built.
Slice (e) of step 15 makes the Contacts window with the store's `IContacts`, the theme, the system clock, the Close
window keys, the Save keys, and the one `MousePointer` Task View gets, and passes it to Shell after Task View's window.
The Task editor and the Task list get `IContacts` in later slices.

The selection adapter reuses `repository-folder.txt`, selects through the synced repository, and never clones, invokes Git, or
stores a second path. Failed adoption restores the previous saved path and selection; rollback failures
retain the original error too. Its initial load follows [Sync's approved initialization boundary](../sync.md#public-interface),
not composition. Client Git/SSH operations belong only to Sync. The web-view factory reads the
selected folder from the synced repository when making each new web view, and gives it the store's
[folder of waiting edit images](../tasks.md#step-5-publishes-small-capabilities-without-growing-task-operations) too, so an edit's
Preview shows [images not saved yet](formatted-view.md#the-clones-address-also-serves-an-open-edits-waiting-images). The setup-action adapter reuses App's existing clipboard
and default-browser components, without adding dependencies between Configure and the window modules.

Decision to confirm: App supplies `%LocalAppData%` joined with the platform's `AppName.Value` as the device folder.
That is the existing selected-path file's home, not a new Sync subfolder: the file stays in place, with no second
copy or migration. The app-name value still comes from the build's Product property, not another literal.
The existing draft and browser-data folders stay where they are. Sync enforces the
[device-folder boundary](../sync.md#configure-keeps-the-selected-clone-or-makes-a-new-one) when accepting a clone.
For multi-app sync, the device folder Sync gets is now `%LocalAppData%\Memoria`, shared with the Obsidian
plugin, while the selected-path file stays here, as [below](#both-apps-share-one-device-folder-on-this-pc) says.

The secure-key adapter implements [Sync's key port](../../../src/Shared/Sync/DeviceKeys/IDeviceKeyStore.cs), using
the [approved Windows envelope](../sync.md#the-windows-key-file-is-encrypted-and-only-the-users-account-unlocks-it).
Its constructor does no I/O or crypto; all key operations run on Sync's owned worker. ProtectedData is already in the pinned WindowsDesktop framework's WPF reference and runtime sets, so App needs no
additional package. The runtime, SDK, and tools are unchanged.

**An error no module handles is logged, then shown; once the app has started, an error on the UI thread doesn't end it.** The user decided this, so the app survives one bad click. The platform first [logs the error](../logging.md#errors-no-module-handles-are-logged-before-theyre-shown), then shows its message in a message box:

- **On the UI thread, after the app has started** ([DispatcherUnhandledException](https://learn.microsoft.com/en-us/dotnet/api/system.windows.application.dispatcherunhandledexception)): the platform marks the error handled, and the app keeps running. The box adds that the app keeps running and the details are in the log. Only one such box shows at a time: an error while it's open is only logged.
- **While the app starts or stops**: the box shows, then the app ends with a non-zero exit code, as before, since there's no tray icon to keep.
- **On any other thread** ([UnhandledException](https://learn.microsoft.com/en-us/dotnet/api/system.appdomain.unhandledexception)): the box shows, then the app ends, since .NET ends the process anyway.
- **In a task nobody waited for** ([UnobservedTaskException](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.taskscheduler.unobservedtaskexception)): it's only logged, and marked observed, so nothing else changes.

This keeps [fail fast](../../../AGENTS.md#code-design): no error is swallowed or turned into success. Each is logged and shown, and the operation that failed has stopped. Stores save each file whole, so a failed click leaves no half-written file behind. Each module still reports its own expected failures, such as a sync error. Ruled out, by the user: **ending the app after every such error**, which loses the tray app over one bad click; and **catching every error at the start of each background thread and timer** and going on, which would let a background loop, such as Sync's worker, run on in a broken state with no one told. Catching nothing, WPF's default, was ruled out earlier: the app would vanish from the tray with no message.

Proposed, each a decision to confirm:

- **A fifth part of the platform's public interface, App name, gives the app's name** to the message box and Shell's tray tooltip. Its only home is the build's `Product` property, as the [technology stack](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) proposes:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  /// The app's name as users see it, such as in the error box's title and the tray icon's tooltip.
  public static class AppName
  {
      /// The name. Its only home is the build's Product property in Directory.Build.props.
      public static string Value { get; }
  }
  ```

- **The message box is titled with the app's name, with an error icon and one OK button, and the exit code is 1.**
- **After an error, the platform stops the lifetime once before the app ends**, so the tray icon goes away. It stops it whenever Start was called, even if Start failed, so a half-started lifetime cleans up too.
- **After an error on another thread, the platform stops the lifetime on the UI thread, waiting at most 5 seconds, then ends the process itself.** Otherwise .NET would end it as a crash, with Windows' error report ([UnhandledException](https://learn.microsoft.com/en-us/dotnet/api/system.appdomain.unhandledexception)).
- **Run the app's thread check has a unit test; its other steps have integration tests, each in a test program of its own.** A process can create only one WPF application ([Application](https://learn.microsoft.com/en-us/dotnet/api/system.windows.application)), so each test starts a small program that runs the app with the lifetime the test picks, then checks its exit code and output. The program lives in a test folder of its own, as the [technology stack](../technology-stack.md#code-and-tests-sit-in-mirrored-trees-by-part-in-one-solution) proposes.
- **One icon serves the tray, every window, the app's file, and the installer.** Until you supply one, it's a placeholder: a white check mark on a blue square. It's one file, `src/Desktop/App/app.ico`, beside the composition root, and it holds at least the 16, 20, 24, 32, 48, and 256 pixel sizes, since the tray uses 16 to 32 pixels depending on the screen's scale ([icon sizes](https://learn.microsoft.com/en-us/windows/apps/design/iconography/app-icon-construction)). Four things use it, and none keeps a copy:
  - **The app's file and every window.** The composition root's project sets it as the app's icon. A WPF window that sets no icon shows the first icon in the running program's file ([Window.Icon](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.icon), [WPF's source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/AppModel/IconHelper.cs)), so no module's window names the file. Not confirmed by a run.
  - **The tray icon.** The tray adapter in the composition root loads the same file, built into the composition root.
  - **The installer.** The [release workflow](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) passes the same file to Velopack's packing step ([vpk options](https://docs.velopack.io/reference/cli/content/vpk-windows)).
  - **The Android app's launcher icon.** Proposed, a decision to confirm, and built: the Android build makes it from the file's 256-pixel image, which must be stored as a PNG, as the [Android composition root](../android/platform.md#the-launcher-icon-is-made-from-the-desktops-icon-when-the-app-builds) says.

### Both apps share one device folder on this PC

Status: Implemented for [multi-app sync](../multi-app-sync.md#both-apps-share-one-device-folder-and-ssh-key-on-desktop), its slice 1, in [DeviceFolderMove](../../../src/Desktop/App/DeviceFolders/DeviceFolderMove.cs), [RepositoriesFile](../../../src/Desktop/App/DeviceFolders/RepositoriesFile.cs), and [RepositoriesRecorder](../../../src/Desktop/App/DeviceFolders/RepositoriesRecorder.cs).

The Obsidian plugin and this app use one SSH key and one list of trusted hosts per PC, so the user registers one key. The composition root moves this device's identity to `%LocalAppData%\Memoria\` and leaves everything else in `%LocalAppData%\Memoria-ToDo\`:

| Files | Owner | Home |
| --- | --- | --- |
| `device-key.json` | [WindowsDeviceKeyStore](../../../src/Desktop/App/DeviceKeys/WindowsDeviceKeyStore.cs) | `%LocalAppData%\Memoria\` |
| `known-hosts.json`, `device-name.txt` | Sync's [DeviceMetadata](../../../src/Shared/Sync/Setup/DeviceMetadata.cs) | `%LocalAppData%\Memoria\` |
| `repositories.json` | [RepositoriesFile](../../../src/Desktop/App/DeviceFolders/RepositoriesFile.cs), for this app's part | `%LocalAppData%\Memoria\` |
| `repository-folder.txt`, the on-or-off settings, the window places, `draft\`, `WebView2\`, and the logs | [Program.cs](../../../src/Desktop/App/Program.cs) and each owner | `%LocalAppData%\Memoria-ToDo\` |

1. **Sync and the key store get the shared folder** as the device folder they already take, so neither's constructor changes. The folder's name, `Memoria`, has one home in the composition root. Sync's check that a clone doesn't contain the device folder then covers the shared folder only; this app's own folder holds no file a sync would commit. The move takes Sync's file names, and its join of two trust files, from [one helper Sync publishes](../sync.md#the-desktop-moves-syncs-device-files-through-one-more-helper), and the key file's name from the key store, so each name and format keeps one home.
2. **At every start, before Sync is created, the composition root moves each of the three identity files**:
   - Only the old folder has it: move it, which never replaces a file.
   - Both have the same bytes: delete the old one.
   - Both differ: `device-name.txt` keeps the shared name, logs a Warning naming both, and deletes the old file, so the Warning shows once and the old name stays in the log. `known-hosts.json` keeps every host of both, the shared file's key winning for a host and port both list, writes that whole, then deletes the old one. `device-key.json` keeps the shared key, and the old file is renamed to `device-key.unused.json` in this app's folder, with one Warning naming both. When that name is taken, from an earlier conflict, it takes the first free name of `device-key.unused-2.json`, `device-key.unused-3.json`, and so on. Nothing is lost, and the app starts; if the host doesn't have the shared key, sync fails with the existing message to add the public key on the host. This happens when the Obsidian plugin made a key before this app was updated. Ruled out: stopping the start with an error until the user deletes one key by hand, and leaving the old file in place with a Warning at every start. Decisions to confirm, taken while you were away: deleting the old name, and the numbered names.
   - An unreadable file, or a trust file with an unknown `version` or a malformed entry, changes nothing, with a Warning naming it, and the app starts.
3. **An old file is deleted only after the shared one is written.** A failed move or write fails the start, through the [startup error box](#the-platform-runs-the-app-and-the-composition-root-builds-it), and the next start tries again; the app never falls back to the old folder. A failed delete after a successful write logs a Warning, and the next start finds the same bytes and deletes it.
4. **Generating a key never replaces one another app just made.** The key store writes the envelope to a temporary file, then moves it into place with the file system's move, which fails when the file exists. When the move finds a key, the store deletes its temporary file and fails as it does when a key exists, and the existing key is kept.
5. **A small component of the composition root keeps `repositories.json`**, in the [format multi-app sync gives](../multi-app-sync.md#both-apps-share-one-device-folder-and-ssh-key-on-desktop). At start, and each time Sync's setup state reports a configured clone, [RepositoriesRecorder](../../../src/Desktop/App/DeviceFolders/RepositoriesRecorder.cs) records this app's clone under the clone's address, removes this app from every other entry, drops entries left with no app, and keeps other apps' entries and fields it doesn't know. It reads the file just before writing, keeps every entry it doesn't own, and replaces the file whole, as [multi-app sync's write rule](../multi-app-sync.md#both-apps-share-one-device-folder-and-ssh-key-on-desktop) says. Addresses match exactly as written. A file it can't read, with a missing or unknown `version`, or with an entry lacking a `remoteUrl` or an `apps` object, isn't written, and sync goes on. The same component gives [Configure's list](configure.md#use-existing-memoria-repository-pairs-this-app-in-one-click) of repositories to pair with, reading the file with the same shape checks and never writing it.
6. **Logging**, as [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) requires: Information for each file moved, joined, or deleted, and each write of `repositories.json`; a Warning for a differing name or key, a file left unchanged because it can't be read, or a failed delete; an Error for a `repositories.json` that can't be read or written; Debug when there's nothing to move or no change to write. A failed start logs through the startup error.

Android has no shared folder: the phone runs one app.

### The app's version has one home

The user decided that the app's version, which Task View's [status bar](task-list.md#a-status-bar-holds-the-sync-button-and-the-version) shows, comes from a platform part, App version, beside App name, so no module's `Create` takes it. Its only home is the build: the [release workflow](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) builds the app with the version tag's number, and a local build is 1.0.0, the .NET SDK's default.

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// The app's version as users see it, such as 1.4.2.
public static class AppVersion
{
    /// The version the build stamps into the platform assembly's informational version,
    /// without the "+" and commit the .NET SDK adds after it.
    /// Throws InvalidOperationException when the assembly has no informational version.
    public static string Value { get; }
}
```

Proposed, each a decision to confirm:

- **It reads the platform assembly's informational version**, as App name reads its product, so the whole app shows one version: the build passes the same `Version` to every project.
- **Its tests are unit tests**: the version has the form of numbers with dots, and holds no `+`.
- **Updates' install adapter reads it too.** The adapter in the composition root gives [Updates](updates.md#public-interface) Velopack's version when the app is installed, and otherwise the build's: that one is App version's value, so the adapter reads no informational version of its own. An installed copy's two versions match, since a [version tag](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) gives its number to both the app's files and its Velopack package.

### Windows open on the screen with the mouse pointer

Add, Task View, and Configure open the same way, so the rule has one home: the platform, since [code shared by two modules moves to the platform](../modules.md#the-platform-serves-every-module-and-knows-none). Proposed, each a decision to confirm:

- **A third part of the platform's public interface, Show on the pointer's screen, opens a module's window.** The [Task editor](task-editor.md#public-interface) calls it with its Add window. The [Task list](task-list.md#public-interface) and [Configure](configure.md#public-interface) reach it through the [fourth part](#a-closed-window-is-made-again-on-the-next-show). These two, the [theme](#the-platform-runs-the-app-and-the-composition-root-builds-it), the [keyboard parts](#window-modules-read-keys-through-the-platform), the [question dialog](#later-designs-answer-what-these-files-leave-open), the [modal dialog](#windows-open-on-the-screen-with-the-mouse-pointer), and the [split panes, search band, and drag parts](#split-panes-search-band-and-drag-parts-serve-every-window-that-needs-them) are the platform parts the window modules use:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  public static class WindowPlacement
  {
      /// A hidden window: shown centered on the work area of the screen with the mouse pointer,
      /// then activated. A window shown for the first time stays invisible on the screen until WPF
      /// has drawn it, which happens after this call returns. A visible window stays where it is:
      /// restored if minimized, then activated. Logs its choices at Debug through logger, the
      /// caller's own.
      /// Throws ArgumentNullException when logger is null, InvalidOperationException off the
      /// window's UI thread, and Win32Exception when Windows can't give the pointer's position, or
      /// its screen's work area or scale, or move, restore, or cloak the window.
      public static void ShowOnPointerScreen(System.Windows.Window window, Serilog.ILogger logger);
  }
  ```

- **The work area is the screen minus the taskbar**, so a window never opens under it. A window wider or taller than the work area starts at the work area's left or top edge, so its title bar stays on the screen, and stays centered in the other direction.
- **Activated means in front of other windows, with the keyboard focus, but not always on top.** Windows may refuse to bring a window to the front while the user works in another app, and flashes its taskbar button instead ([SetForegroundWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow)). Not confirmed by a run: that a click on the tray icon, or a global shortcut, lets the app come to the front.
- **A window hidden while minimized opens in the normal state**, centered like any hidden window. This happens when the user closes the minimized Add window from its taskbar button. Windows can't restore a window without showing it, so the platform restores it while it's cloaked, invisible to the user, and hides it again before placing it ([DWMWA_CLOAK](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute)). Proposed, a decision to confirm. Not confirmed by eye: that nothing flashes on the screen or the taskbar.
- **A window shown for the first time stays invisible until WPF has drawn it**, so it never shows a white frame before the theme's colors. Windows puts a new window on the screen before WPF has drawn into it, and that first frame is white, even in the dark theme. So the platform cloaks the window before it shows it, as it does to restore a minimized one. It uncloaks the window once the window has loaded and WPF has drawn it: at the step where WPF raises the window's [ContentRendered](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.contentrendered) event, which comes after the first frame ([WPF's source](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs#L3506-L3535)). That step comes for every window, with content or not, so no window waits for good and no timer is needed. The call returns before that: the window is placed and active, and WPF counts it as visible, but the user sees it a few frames later. A window hidden and shown again isn't cloaked: it never showed white. The user decided this rule covers every window drawn by WPF that the app shows: the windows Show on the pointer's screen opens, and the dialogs the modal dialog part below opens.
  - **Measured outside the repository, not by a test.** On Windows build 26300 in the dark theme, a tool read one pixel of a WPF window on every frame Windows drew. The first window a fresh app showed was white for 32 to 92 milliseconds in 4 of 4 runs. A window hidden and shown again was white in none of 8 runs. A cloaked window became the active window, in front of other windows, while still cloaked. Then the tool called the platform's own Show on the pointer's screen and Modal dialog. Their first window or dialog was white in none of 11 runs, against 6 of 6 for WPF's plain Show and ShowDialog. It showed the theme's colors about 35 milliseconds later than a plain window: 277 to 312 milliseconds after the call, against 246 to 277. It was active, in front, and uncloaked in every run.
  - **Failures.** When Windows can't cloak the window, the call throws Win32Exception and the window doesn't show. When Windows can't uncloak it, the call has already returned, so the failure is an [error no module handles](#the-platform-runs-the-app-and-the-composition-root-builds-it): it's logged and shown, the app keeps running, and the window stays invisible. Not confirmed by a test: no test can make Windows refuse. A window closed before that step is left alone: it's already gone from the screen. When WPF's own Show throws after the cloak, the window stays cloaked, and the failure reaches the caller as it would without the cloak. Proposed, a decision to confirm.
  - **Not confirmed by a run**: what the window's taskbar button shows while it's cloaked.
  - **Ruled out.** Waiting for ContentRendered itself: WPF raises it only for a window with content, so an empty window would stay invisible, or need a rule against it. Uncloaking anyway after a time limit: the window could still show white, and each open would start a timer. Covering only the windows Show on the pointer's screen opens, or those and the question dialog: the other dialogs would still show white. Showing the window see-through until drawn: WPF makes a window see-through only when it allows transparency, which needs a window with no system frame ([AllowsTransparency](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.allowstransparency)). Showing each window once, cloaked, when it's made, then hiding it: every window would be drawn twice, and Task View, Configure, Logs, and Contacts are made only when they open.
- **Each show logs its choices at Debug**, so a window that never appears can be traced from the log, as [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) requires. The user decided that the caller passes its own logger, so each entry names the module whose window it is. Proposed, each a decision to confirm:
  - **Show on the pointer's screen writes one entry per call, before it shows the window.** For a hidden window, it names the window's type, `Window`; whether it was cloaked for its first show, `FirstShow`; whether a window hidden while minimized was restored while cloaked, `RestoredWhileCloaked`; and the work area it opened on, in pixels, `WorkArea`. For a visible window, it names `Window` and whether it was restored from minimized, `Restored`.
  - **Modal dialog writes one entry per call, before it shows the dialog**, naming `Window` and `FirstShow`.
  - **A window cloaked for its first show writes one more entry at the step that uncloaks it**, naming `Window` and whether it was uncloaked, `Uncloaked`: false when the window closed first. So every cloak has a matching entry, and a cloaked window with none is one that never appeared.
  - **Single window and the question dialog write no entries of their own.** They pass their caller's logger on, and the entries above explain their choices.
- **A part of the platform's public interface, Modal dialog, opens a WPF dialog** under the same rule. The platform's question dialog and Updates' [What is new](updates.md#what-is-new-shows-each-newer-releases-notes) open through it instead of WPF's own ShowDialog. The file and folder pickers and the message boxes are drawn by Windows, not WPF, so they don't need it. The user decided this part:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  public static class ModalDialog
  {
      /// Shows the window as a modal dialog and returns when it closes. A window shown for the
      /// first time stays invisible on the screen until WPF has drawn it. Logs its choices at
      /// Debug through logger, the caller's own.
      /// Throws ArgumentNullException when logger is null, InvalidOperationException off the
      /// window's UI thread, and Win32Exception when Windows can't cloak the window.
      public static void Show(System.Windows.Window dialog, Serilog.ILogger logger);
  }
  ```
- **The app is aware of each screen's own scale**, declared in the composition root's app manifest, so windows stay sharp on a screen whose scale differs from the main one. WPF apps use one scale for every screen unless they declare this ([per-monitor DPI](https://github.com/microsoft/WPF-Samples/tree/main/PerMonitorDPI)). Not confirmed by a run: that a window opens centered on a screen whose scale differs from the main one, since WPF may place a window that isn't shown yet at the main screen's scale.
- **Its tests are the platform's integration tests**, each showing a plain test window on the real screen. They ask Windows whether the window is cloaked right after the call returns, and again once WPF has drawn it. Modal dialog's tests do the same with a plain dialog. No test checks the Debug entries a show writes, as [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) decides. The window modules' UX tests check that Show shows and activates their window, not where it opens or whether it's cloaked.

Windows Forms' `Screen` class, which finds the pointer's screen, was ruled out: it would load Windows Forms into the app for one lookup, and Windows' own functions give the same answer.

### A closed window is made again on the next Show

Task View and Configure close when the user closes them, and WPF can't show a closed window again ([Window.Show](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.show)). Both need the same rule, so it has one home in the platform. Proposed, each a decision to confirm:

- **A fourth part of the platform's public interface, Single window, keeps one window at a time.** The Task list and Configure each make one in their create part, with a function that makes their window. Their Show part calls its Show:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  /// At most one window at a time: made when first shown, and again after the user closes it.
  public sealed class SingleWindow
  {
      /// Makes no window yet. createWindow makes a new, hidden window each time it's called.
      /// logger is the caller's own, passed on to ShowOnPointerScreen. Create it on the UI thread.
      /// Throws ArgumentNullException when createWindow or logger is null.
      public SingleWindow(System.Func<System.Windows.Window> createWindow, Serilog.ILogger logger);

      /// With no window yet, or after the user closed the last one: makes one with createWindow,
      /// then opens it with WindowPlacement.ShowOnPointerScreen. Otherwise passes the window it has
      /// to ShowOnPointerScreen, which brings an open one forward.
      /// Throws InvalidOperationException off the thread that created this object, before making
      /// a window, and when createWindow returns null. Passes on createWindow's exceptions, keeping
      /// no window, and ShowOnPointerScreen's.
      public void Show();
  }
  ```

- **The Task editor doesn't use it.** Add is made when the app starts, so it opens at once, and closing it only hides it, as the [Task editor](task-editor.md#add-opens-at-once-with-the-cursor-in-the-title) proposes.
- **The modules use the class itself, not an interface**, as they use Show on the pointer's screen. It has one implementation, and no test needs a fake of it, so a port would add an interface for nothing ([patterns](../overview.md#each-pattern-serves-one-requirement)).
- **Its tests are the platform's UX tests**, each with a plain test window. The Task list's and Configure's own UX tests stay as they are, since what their Show does doesn't change.

### A saved place reopens a window where it was

The user asked that Task View remember its size and position between sessions, on this device only. Remembering a window's place is window code any module could need, beside [Single window](#a-closed-window-is-made-again-on-the-next-show), so it has one home in the platform, and the [Task list](task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description) only names its file. Proposed, each a decision to confirm:

- **A fifth part of the platform's public interface, Saved window placement, keeps one window's size and place in one file**, and Single window gains a way to use it. Without it, Single window works as before:

  ```csharp
  namespace Memoria.ToDo.Desktop.Platform;

  /// One window's size, place, and maximized state, kept in one file on this device between runs.
  public sealed class SavedWindowPlacement
  {
      /// Reads nothing yet. path is the file's full path. name is how the log calls it, such as
      /// "Task View's place". logger is the caller's own.
      /// Throws ArgumentNullException for a null argument, and ArgumentException when path isn't
      /// fully qualified or name is empty.
      public SavedWindowPlacement(IFileSystem files, string path, string name, Serilog.ILogger logger);
  }

  public sealed class SingleWindow
  {
      /// As the constructor above, and each window it makes opens at the saved place when that place
      /// is on a screen, otherwise as ShowOnPointerScreen places it. The window's place is saved each
      /// time it closes. Throws ArgumentNullException when an argument is null.
      public SingleWindow(System.Func<System.Windows.Window> createWindow, SavedWindowPlacement placement,
          Serilog.ILogger logger);
  }
  ```

- **The place is read each time Single window makes a window**, and only then. A window brought forward keeps where it is, as before.
- **A saved place is used only when it's on a screen now**, so a window never opens on a monitor that was unplugged, or out of reach. The user decided that a place counts as on a screen when at least half of the window, at the size it opens at, lies in one screen's work area. Otherwise the window opens as Show on the pointer's screen places it, at the size its module gives it.
- **The window opens at the saved size, but never smaller than its module's minimum, and never larger than its screen's work area.**
- **A window saved maximized reopens maximized, on the screen it was on**, and keeps its size before it was maximized, so restoring it brings that size back. A window closed while minimized saves the state it had before it was minimized.
- **It places the window before it's shown, while the window is still cloaked**, so it never shows at one place and jumps to another, and never shows a white frame, as [above](#windows-open-on-the-screen-with-the-mouse-pointer) says. It uses Windows' own saved-place functions, [GetWindowPlacement](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowplacement) and [SetWindowPlacement](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowplacement), which keep the size before maximizing.
- **The file is a small versioned JSON file in the caller's folder**, the user decided, such as `{"version":1,"left":120,"top":80,"width":1100,"height":720,"maximized":false}`. It's written through the platform's [shared file rules](../modules.md#stores-share-one-json-style-and-one-set-of-file-rules), so a file from a newer version counts as unreadable, and a later version can add a field. It holds the window's left, top, width, height, and whether it's maximized, in the screen pixels Windows gives.
- **A missing file means the window has no saved place yet.** A file that can't be read, has a newer version, or holds a place too small or out of range counts as missing, and the next close writes it again. Proposed, a decision to confirm: too small is a width or height of zero or less, since opening raises a smaller size to the window's minimum anyway, and out of range is a value that doesn't fit Windows' 32-bit pixel numbers.
- **Saving never stops a window from closing.** When the file can't be written, the window still closes, and its next open uses what the file held before.
- **It logs under its caller's logger**, as [Logging's table](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) lists for the platform: at Debug, the place it chose and why, and each place it saved; at Warning, a file it can't read or write, naming the file and the reason.
- **Its tests are the platform's unit tests for reading and choosing a place**, with the shared file system fake and screens given as plain rectangles, **and UX tests for placing a real window**, each with a plain test window.
- **Ruled out.** Counting a place as on a screen when only its title bar touches a screen's work area: a title bar showing a few pixels is hard to grab. Always using the saved place and letting Windows move it: Windows leaves a window that's mostly off the screens where it is. Storing Windows' own saved-place record whole as text: its layout is Windows', and it can't be checked field by field. One line of plain numbers, like the on-or-off setting file: no version, so a later field can't be added safely.

Not confirmed by a run:

- A place saved on a screen at one scale, such as 150%, reopening on a screen whose scale changed meanwhile.
- A window open when the user signs out of Windows saving its place, since Windows may end the app before the window closes.

### Window modules read keys through the platform

The Task list, the Task editor, and Configure read keys the same way, so that knowledge has one home: the platform, since [code shared by two modules moves to the platform](../modules.md#the-platform-serves-every-module-and-knows-none). The platform has three keyboard parts. Two were already in its public interface: `ModifierKey` says which modifier a key stands for and names modifiers for users, and `HeldModifierKeys` tracks the modifiers held down.

**The third, Event key, gives the key a key event is for**, as you chose. WPF reports a key pressed with Alt as `Key.System`, with the key itself in `SystemKey` ([KeyEventArgs.SystemKey](https://learn.microsoft.com/en-us/dotnet/api/system.windows.input.keyeventargs.systemkey)). The three modules use this part instead of each unwrapping it in a copy of its own:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

public static class EventKey
{
    /// The key a key event is for: SystemKey when WPF reports Key.System, for a key pressed
    /// with Alt; otherwise Key, unchanged.
    public static System.Windows.Input.Key Of(System.Windows.Input.KeyEventArgs e);
}
```

- **It unwraps only Alt.** A key an input method or a dead key handles stays as WPF reports it, so the Enter that confirms an input method's text isn't taken as the Task list's or the editor's Enter. Only Configure's shortcut field also unwraps those two itself, so a [shortcut](configure.md#public-interface) is always made of a real key.
- **What each key does stays in the design of the module that reads it**: the Task list's [keys](task-list.md#keys-and-the-mouse-reorder-resolve-and-delete) and [search box](task-list.md#search-narrows-the-list), the [Task editor's keys](task-editor.md#keys-save-close-and-move-between-fields), and [Configure's shortcut checks](configure.md#configure-explains-every-shortcut-it-cant-use).

Two other homes were ruled out: a method on `ModifierKey`, since its one job is saying which keys are modifiers; and one copy shared inside the Task list only, which would leave the same code in the Task editor and Configure.

**A fourth part closes a window when Esc reaches it unused**, since the user decided that Esc closes every window, and Task View and Configure would otherwise each close on Esc in a copy of their own. A control that uses Esc first, such as an open list or menu, marks the key handled, so the window stays open. Add doesn't need the part: its editor already [hides Add on Esc](task-editor.md#keys-save-close-and-move-between-fields) after closing an open list. What uses Esc first in Task View is the Task list's [steps](task-list.md#esc-goes-back-one-step-then-closes-task-view), and in Configure its [shortcut fields](configure.md#esc-and-the-close-window-shortcut-close-the-window). The user approved the part, which adds to the platform's public interface:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

public static class EscCloses
{
    /// Closes the window when an Esc key press, with no modifier key held, reaches it
    /// with no control having handled it.
    public static void Attach(System.Windows.Window window);
}
```

The [single window](#a-closed-window-is-made-again-on-the-next-show) could close on Esc instead, since Task View and Configure both use it, but its one job is where a window opens and what happens after it closes.

Proposed: the Windows key counts as a modifier, as it does for `ModifierKey`, so Win+Esc doesn't close the window. Windows uses Win+Esc to close Magnifier ([keyboard shortcuts in Windows](https://support.microsoft.com/en-us/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec)). This is a decision to confirm.

### The Close window shortcut closes any of the app's windows

The [Close window shortcut](configure.md#esc-and-the-close-window-shortcut-close-the-window) closes Add, Task View, and Configure the same way, so its key handling has one home: a platform part, Close window keys. The composition root makes one for the app and passes it to Configure, the Task editor, and the Task list:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// The keys that close whichever of the app's windows has the focus, whatever control in it has the focus.
/// The composition root makes one for the app. Use it on the UI thread.
public sealed class CloseWindowKeys
{
    /// No keys yet: no key closes a window until Set is called.
    public CloseWindowKeys();

    /// From now on, these keys close each attached window. Throws ArgumentException when key is Key.None
    /// or a modifier key, or modifiers holds anything but Ctrl, Alt, Shift, and Win.
    public void Set(System.Windows.Input.ModifierKeys modifiers, System.Windows.Input.Key key);

    /// From now on, pressing the current keys while window, or any control in it, has the focus sends
    /// window the user's close command, as its close button does, before any control sees the keys,
    /// and the keys go no further. Throws ArgumentNullException when window is null.
    public void Attach(System.Windows.Window window);
}
```

- **Closing sends the window's own close command**, so each window does what its close button does: Add hides and keeps its draft, as its [closing](task-editor.md#add-opens-at-once-with-the-cursor-in-the-title) already does, Task View and Contacts ask first about a changed edit, and Configure closes. The user decided this in step 15's slice (e), fixing Task View, whose changed edit the shortcut dropped without asking: a plain close is how the app ends, which [never asks](#leaving-a-changed-edit-asks-once).
- **It works before any control sees the keys**, unlike [Esc closes](#window-modules-read-keys-through-the-platform), which acts only on a plain Esc no control used. So the Close window shortcut closes a window even while a list or menu in it is open.
- **Configure alone decides the keys**: their default, rules, and storage are [Configure's](configure.md#a-new-shortcut-is-checked-at-once). The platform checks only that they're keys at all.
- **The modules use the class itself, not an interface**, as they use [Single window](#a-closed-window-is-made-again-on-the-next-show): it has one implementation and does no I/O, so tests use the real one.
- **Its tests are the platform's UX tests**, each with a plain test window holding a text box.

### The Save shortcut saves in any window that edits

The [Save shortcut](configure.md#the-save-shortcut-saves-an-edit-in-any-window) saves in Add, and in Task View's Edit Description and Edit Title, so its keys have one home: a platform part, Save keys, the user decided. The composition root makes one for the app and passes it to Configure, which sets it, and to the Task editor and the Task list, whose editors ask it whether a key press is the Save shortcut:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// The keys that save the task being edited, in whichever of the app's windows edits one.
/// The composition root makes one for the app. Use it on the UI thread.
public sealed class SaveKeys
{
    /// No keys yet: no key press is the Save shortcut until Set is called.
    public SaveKeys();

    /// From now on, these keys save. Throws ArgumentException when key is Key.None or a modifier key,
    /// or modifiers holds anything but Ctrl, Alt, Shift, and Win.
    public void Set(System.Windows.Input.ModifierKeys modifiers, System.Windows.Input.Key key);

    /// Whether key, pressed with exactly these modifier keys held, is the Save shortcut now.
    public bool Matches(System.Windows.Input.ModifierKeys modifiers, System.Windows.Input.Key key);

    /// The Save shortcut as the user reads it, such as "Ctrl+Enter"; empty until Set is called.
    public string Text { get; }
}

/// Writes a shortcut the way the app shows it to the user.
public static class ShortcutText
{
    /// The modifiers in the order Win, Ctrl, Alt, Shift, then the key, such as "Win+Alt+N"; Enter is written "Enter".
    public static string Of(System.Windows.Input.ModifierKeys modifiers, System.Windows.Input.Key key);
}
```

Proposed, each a decision to confirm:

- **The platform owns shortcut text.** `ShortcutText` is the one place that writes a shortcut for the user, so Configure's fields and messages, and a tooltip that names the Save shortcut, read the same. `SaveKeys` offers its text so a window, such as the Add window's Save button tooltip, reads it when it opens without asking Configure.
- **An editor asks it on each key press**, with the modifier keys it already tracks through [Held modifier keys](#window-modules-read-keys-through-the-platform), so a change applies to an edit already open, and the editor needs no event.
- **It checks keys as Close window keys does**, through one key check both share, so the rule that a shortcut is real keys has one home. Configure alone decides the keys' default and rules.
- **The modules use the class itself, not an interface**, as for Close window keys: it has one implementation and does no I/O, so tests use the real one. Its tests are unit tests.

### Start with Windows is a port the platform publishes

Configure's switch and the [MCP server's](mcp-server.md#each-tool-is-one-operation-the-user-can-do) tools both read and change whether the app starts at sign-in, so the port they use lives in the platform, which both may use. It keeps the members it had in Configure, and Configure keeps the [behavior](configure.md#start-with-windows-is-the-run-key-itself): the switch is the `Run` key itself. The composition root implements it once and passes the same object to both.

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// The Start with Windows setting, which is the current user's Run registry entry.
/// The composition root implements it.
public interface IStartWithWindows
{
    /// Whether the Run key holds the app's entry.
    bool IsOn();

    /// Writes or removes the entry. Throws InvalidOperationException when the app isn't
    /// installed, or Windows refused the write.
    void Set(bool on);
}
```

The user decided that the port moves from Configure to the platform, unchanged, since the MCP server can't use Configure, which uses it.

### The message box is a port the platform publishes

Add shows the message for a [save whose notices failed](task-editor.md#failure-modes) in a message box, since Add has already closed when the save returns. The user decided that the platform publishes the port and implements it, beside its internal error box, which already shows WPF's [message box](https://learn.microsoft.com/en-us/dotnet/api/system.windows.messagebox). The platform owns it, not the Task editor, by the [first-use rule](../../../AGENTS.md#core-rule-no-duplication): telling the user something in a box stands on its own, and any window may need it, so it costs nothing to share it now. The composition root makes the platform's implementation and passes it to each module that takes the port, so that module's tests use a [fake](../technology-stack.md#each-port-has-one-hand-written-fake-shared-by-every-test):

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// A box that tells the user something and waits until they close it.
public interface IMessageBox
{
    /// Shows the text with one OK button, and returns when the user closes the box.
    /// Throws ArgumentNullException for a null text.
    void Show(string text);
}

/// The Windows message box, through WPF's MessageBox. Making it shows nothing.
public sealed class WindowsMessageBox : IMessageBox
{
    public WindowsMessageBox();

    public void Show(string text);
}
```

Proposed, a decision to confirm: the box is titled with the [app's name](#the-platform-runs-the-app-and-the-composition-root-builds-it), as the error box is, and shows the Warning icon, not the Error icon, since what it reports, such as a change that was saved, isn't an error the user must act on. The implementation is a public class, as `WindowsThemeSetting` is, so the composition root can make it; it isn't tested, since it only calls WPF, and the modules' tests use the fake.

### An on-or-off setting file keeps one switch on this device

Updates' [Auto update](updates.md#auto-update-updates-each-night-once-no-window-is-open), the [MCP server's switch](mcp-server.md#a-switch-in-configure-turns-it-off-on-this-device), and [Keep awake](keep-awake.md) each keep their switch in a file through `OnOffSettingFile`. It moved from the desktop's platform to the shared platform, `Memoria.ToDo.Shared.Platform`, when the Android app's swipe direction became its next user. [Modules](../modules.md#an-on-or-off-setting-file-keeps-one-switch-on-this-device) holds its rules and declaration.

### The composition root names the MCP server's pipe and keeps its bridge current

The [MCP server](mcp-server.md#an-assistant-reaches-it-through-a-pipe-and-a-bridge-the-app-provides) needs a pipe name both the app and its bridge know, and a standalone bridge the assistant starts:

- **It gets the pipe's name and the one-instance signal's name** from [`Memoria.ToDo.Desktop.McpBridge`](../modules.md#the-desktop-apps-mcp-bridge-has-its-own-project) and passes the pipe's name to the server's create part. The bridge derives the same names with the same code.
- **It creates the server** with Tasks, its tag colors, tag order, and shared settings, Contacts, Sync, Updates' status, Start with Windows, the [Logs window's](logs.md) log source, the file system, the device folder, the pipe's name, the path of the bridge's copy (or, in a build-folder copy of the app, the bridge in its build folder), and the system's time. It passes the server's lifetime to Shell and its status to Configure.
- **It keeps the bridge's copy in the device folder current**: at each start of an installed copy of the app, and in Velopack's install and after-update steps. In Velopack's uninstall step, it ends any running bridges started from the copy or its renamed copies and deletes them, as the [MCP server's design](mcp-server.md#an-assistant-reaches-it-through-a-pipe-and-a-bridge-the-app-provides) says. The user decided this.
- **The bridge is a standalone NativeAOT program of its own**, in `Memoria.ToDo.Desktop.McpBridge`, which runs none of the app's startup. When the app's own program is started with `--mcp` by settings copied from an older version, it writes a message on its standard error telling the user to copy the new connection lines from Configure's Examples dialog and exits at once with code 1, right after Velopack's startup step.
- **The setup-action adapter also copies text**, for Configure's copy buttons, through the clipboard code that copies the public key.
- **Rules for the bridge**, which the bridge's tests check:
  - The bridge reads the one-instance signal without claiming it.
  - The pipe and signal names have no test override: tests that need the app's real names say so and require the real app not to run.
  - A failure message on standard error includes the cause.
  - The bridge ends with code 1 on every failure.
  - The bridge never starts the app. The user decided this, replacing the rule that started the installed starter, or its own program, with `--at-sign-in`.
  - The bridge's `Main` blocks on its one task, since it has no message pump; the rule above against `GetAwaiter().GetResult()` covers the WPF app only.
- **The setup actions' `CopyText` refuses a null or blank text**, as `CopyPublicKey` does, since `CopyPublicKey` now calls it.

### The composition root reloads the clone when a file in it changes

A file you edit by hand in the clone, such as the [mention templates file](../contacts.md#mention-templates-come-from-a-synced-file), shows in the app about half a second after you save it, not at the next sync. The user chose a watcher, so every window, the [MCP server](mcp-server.md), and the [local API](../local-api.md) see the edit. Android needs none: its clone sits in the app's private storage, where nothing else writes ([Configure](../android/configure.md#each-setting-has-one-owner)).

- **The app watches every file in the selected clone**, subfolders included, and moves the watch when Configure selects another folder. The watch moves before the stores read the new folder, so an edit saved while they read is seen. When a selection fails, the watch follows the folder the repository still holds, the old one or, when only a notice failed, the new one. With no folder, nothing is watched.
- **Any change except to `.git` or a file in it reloads the whole clone**, the user's choice: a file created, changed, deleted, or renamed, in any store's files. The [synced repository](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) reloads every part at once, so a narrower watch would save nothing. `.git` itself is left out too, since Windows reports it as changed whenever Git adds or removes a file directly in it.
- **The reload is the repository's `Update` with a change that does nothing.** So it runs under the lock, reloads every store, raises their notices after releasing the lock, and reports no local save. A hand edit starts no sync; it travels with the next one, as before. The one exception is a hand edit to a [data type file](#hand-edits-to-the-data-type-files-sync-after-30-quiet-seconds).
- **The reload waits until no change has come for 500 ms**, even when the timer's call comes late, so an editor's save or a checkout, which make many changes, reloads once. A file read halfway through a save is skipped, as any unreadable file is, and the save's last change reloads it again.
- **A reload for a folder no longer selected does nothing**, even when the selection changes just as the reload starts. Stopping the app cancels a waiting reload and stops the watch.
- **The app's own saves and Sync's merges also reload once.** That's accepted: Sync already reloads after each save, and telling the app's writes apart would need the file system to report them. On a clone of 500 tasks and 200 contacts, a reload took about 130 ms and allocated about 5 MB that the next collection frees. It holds the repository's lock all that time, so a save made meanwhile waits for it.
- **Each reload logs at Debug** why it ran, how many changes it saw, and the first changed path. Single changes aren't logged.

Proposed, each a decision to confirm:

- The 500 ms wait restarts with each change and has no upper limit, as Sync's [wait after a save](../sync.md#on-the-desktop-sync-runs-soon-after-a-change-and-every-30-minutes) does.
- The watcher's buffer is 64 KB, its [maximum](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher.internalbuffersize). When it overflows, as in a large checkout, the app reloads anyway.
- A watch that can't start logs a Warning, and the selection still succeeds. Any other watcher error logs a Warning, reloads once, and stops the watch until the next selection or start, so hand edits again wait for the next sync.
- A reload that fails logs an Error and isn't thrown; the next change tries again.
- A change to `.git` itself starts no reload, though in a [worktree](https://git-scm.com/docs/git-worktree) `.git` is a file. Windows can't tell the two apart, and that file only says where the worktree's Git data is.
- A selection that fails before the stores read the new folder watches the old folder again. An edit to the old folder while the selection ran waits for the next sync.
- The watcher lives in the composition root, behind a small internal interface its unit tests fake, not in the shared platform, since only the desktop needs it.

These were ruled out:

- **Re-reading when the "@" list opens, or when a window gets focus**: the MCP server and the local API would still wait for a sync, and focus would reload at every switch to the app.
- **Checking file times every 30 seconds**: up to 30 seconds late, and constant disk work.
- **Watching only Contacts' files, or only the templates file**: hand edits to task files and settings would still wait for a sync, and the repository can only reload everything.
- **A watcher in the shared platform, or in each store**: Android doesn't need one, and a store reloading on its own was [ruled out](../contacts.md#ruled-out).
- **Starting a sync after every hand edit**: not asked for, and Sync's own merges would start more passes. The user later asked for it for the [data type files](#hand-edits-to-the-data-type-files-sync-after-30-quiet-seconds) only.

### Hand edits to the data type files sync after 30 quiet seconds

The user chose a full sync, which commits and pushes, 30 seconds after the last hand edit to the [key-field data type files](../contacts.md#key-fields-choose-from-the-users-data-type-files) or the [mention templates file](../contacts.md#mention-templates-come-from-a-synced-file). Edits to other files still wait for the next sync, as [above](#the-composition-root-reloads-the-clone-when-a-file-in-it-changes). Only the desktop watches; Android keeps its existing sync behavior.

The user approved Contacts' path-identification API and Sync's automatic request API. The user also chose to preserve other sync triggers and the current skipped-file policy. The remaining operational details below are decisions to confirm:

- **The same watch serves both jobs.** The [reload's watch](#the-composition-root-reloads-the-clone-when-a-file-in-it-changes) passes each change to the 500 ms reload, as today, and to a second, separate 30-second wait in a small new component of the composition root. No second watcher, and no second sync schedule.
- **Contacts says which paths count**, through its [file-rule predicate](../contacts.md#public-interface), so filenames and their parent paths have one home. The app turns the watcher's `\` into `/` and asks Contacts. Other paths, including `.git`, start nothing.
- **Creating, changing, deleting, or renaming one of the files counts.** A rename counts when its old or its new name is one of the files, so renaming `pronouns.json` away counts as much as renaming a file to it. For that, the watcher reports a rename as two changes, its old path, then its new one. The reload doesn't mind the extra change, since it reloads everything.
- **Each such change restarts the 30-second wait.** At 30 quiet seconds, the app makes one [automatic sync request](../sync.md#automatic-requests-start-a-fresh-pass-without-the-local-save-delay), bound to the watched clone. There is no extra 5-second local-save delay. If a pass is running, the request queues a fresh follow-up rather than joining a pass that may already have read the files. The 30 seconds bounds the request, not completion of network I/O.
- **The 30 seconds says when the app asks for a sync, not that the file waits that long.** Any sync that runs first carries the edit, as it does for any hand edit today: after another save, at start, when Task View opens, every 30 minutes, on a retry, or when you press Sync. Holding the files back from those syncs would need Sync to leave paths out of its commit.
- **The wait ends with the folder.** Selecting another folder, a failed selection that moves the watch, or stopping the app cancels it, and a wait that ends late for a folder no longer selected does nothing.
- **When the watcher loses track, the app assumes a relevant file changed.** An overflow restarts the wait and reloads. A watcher error schedules one final delayed request before stopping the watch and logs the existing Warning. A watch that cannot start reports that hand edits will wait for normal sync; it reports no successful watch.
- **A change to a parent folder counts too.** Renaming or deleting a folder containing the files restarts the wait even if Windows reports no individual file event. Contacts' predicate recognizes those parent paths.
- **The app's own writes may start the wait too.** Ignoring every event during sync would lose genuine concurrent hand edits. A merge or template move may cause one redundant no-change pass; a pass that makes no writes must not restart the wait. Preparing an unselected clone produces no watcher request, because its watch starts only after preparation succeeds.
- **Failures use normal sync handling.** Offline failures retain the files, show the existing status, and use Sync's existing retries, not another retry loop. A request rejected because no repository or key is ready logs a Warning and leaves the changes for the next normal sync. Unexpected request failures are logged at Error at the owned callback boundary, not discarded or reported as success.
- **The log explains it**, as [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) requires. Information records the sync request, the folder, change count, and first path, not the file's contents. Debug records timer resets, cancellations, and obsolete-folder requests. Sync owns pass results and network-failure logs.
- **The change count counts only the changes that restarted the wait**, the recognized ones, not every change the watch reported. Proposed; a decision to confirm.
- **A path Contacts rejects, such as a rooted or dotted one, is logged at Error and starts nothing**; the reload still runs. Windows' watcher never reports such a path, and an exception can't escape the watcher's thread without ending the app. Proposed; a decision to confirm.

The change touches the desktop App's watcher and small debounce component ([WindowsFolderWatcher.cs](../../../src/Desktop/App/WindowsFolderWatcher.cs), [CloneReloads.cs](../../../src/Desktop/App/CloneReloads.cs), wired in [Program.cs](../../../src/Desktop/App/Program.cs)), Contacts' file rule, and Sync's request handling. The tests check these behaviors with fake time and completion signals, never sleeps:

| Behavior | Kind |
| --- | --- |
| Each recognized file requests sync at exactly 30 quiet seconds, not at 29.999 seconds; no extra local-save delay is added | Unit, App and Sync |
| Every change restarts the wait, and the 500 ms reload still runs on its own | Unit, App |
| Creating, deleting, renaming either way, and replacing or deleting a parent folder count; unrelated files and folders and `.git` don't | Unit, App |
| Selecting another folder, a failed selection, or stopping the app cancels the wait, and a late timer does nothing | Unit, App |
| An overflow restarts the wait; a watcher error starts it once | Unit, App |
| Information records an accepted request; not-ready and unexpected failures use Warning and Error respectively, without false success | Unit, App |
| Contacts' predicate recognizes only its data-type/template files and their ancestors, using its existing path rules | Unit, Contacts |
| An edit during an active pass queues a fresh follow-up; obsolete-clone requests are discarded; manual and periodic sync remain unchanged | Unit, Sync |
| App-originated events do not create an endless sync loop; invalid files retain the existing warning and raw-byte sync behavior | Unit, App and Sync |
| A rename reports both its old and its new path | Integration, App |

These were ruled out:

- **Committing without pushing**: the user chose a full sync.
- **Calling Sync now when the 30 seconds pass**: it can join a pass that already read the files and treats an automatic request as manual.
- **Reporting a local save after the 30 seconds**: Sync adds another 5 seconds, missing the requested delay.
- **Holding every other sync until the wait ends**: the user chose to preserve those triggers.
- **Blocking unreadable data-type files from all syncs**: the user chose the current skip-and-warn policy.
- **A second watcher, or the app's own sync timer**: two watches of one folder, and a second schedule beside Sync's.
- **A list of the three paths in the composition root**: a second home for Contacts' file layout.
- **Ignoring changes while a sync runs**: a hand edit saved during a sync would be lost until the next one.

## Split panes, search band, and drag parts serve every window that needs them

The user decided that Task View's split bar and search band move into the platform, so Task View and Contacts share one of each, and Task View works exactly as before. The user also confirmed the rest:

- **The group drag's parts move with them**, since Contacts' [group drag](contact-list.md#dragging-a-groups-heading-reorders-the-groups) is their second use: the distance a press must move before a drag starts, the drop line, scrolling near a list's edges during a drag, and the mouse behind them. The edge band and distance check they use stay inside the platform.
- **Each part keeps the look and numbers it has in Task View**: a 6-pixel bar that takes no focus, and the "Search:" label with its box in the status bar's shade. Each window passes its own column shares and minimum widths.
- **They're platform classes, not interfaces**, as the Close window keys are: each has one implementation, and a window's UX tests use the real ones. The mouse sits behind a small interface, so tests drive a drag with a fake pointer. Its one fake moves to the desktop's [fakes project](../technology-stack.md#each-port-has-one-hand-written-fake-shared-by-every-test).
- **The composition root gives each window module the mouse**, the user's choice, since only it chooses the implementation of an interface the platform publishes ([AGENTS.md](../../../AGENTS.md#code-design)). It makes one `MousePointer` and passes it to each window module's `Create`. The Task list's `Create` takes `IDragPointer pointer` as its last argument, after `saveKeys`, and so will the Contact list's. Two options were ruled out: one shared `MousePointer.Instance` that modules use directly, which breaks the wiring rule; and a mouse inside each module, which the Contact list would copy.
- **Setting the search band's text raises TextChanged**, the user's choice, as WPF's text box does, so each window has one path: Contacts empties its search by setting the text, and its handler filters again. Task View's handler writes the text back to its filter, which ignores an unchanged text. Raising it only for the user's changes was ruled out: a window that sets the text would need a second path, and the band a flag to tell the two apart.
- **Press drag reads Windows' drag distances itself**, the user's choice, so task rows, group headings, and Contacts' headings can't differ, and the rule has one home. Its tests use the test machine's distances. Having each caller pass the distances, as Task View did, was ruled out: the rule would sit in every caller.
- **Task View's Undo bar stays in the Task list**, under the band, since only Task View has one. Its message line moves to the platform when the Contact list is built, as [below](#the-message-line-and-store-failures-serve-every-window-that-shows-them) says.
- **Each part checks its arguments before it builds anything**, as the platform's other parts do: a null argument throws `ArgumentNullException`, and split panes reject a share that isn't a positive number, or a minimum width that's negative or not a number, with `ArgumentOutOfRangeException`.
- **Their tests move with them.** Tests of the moved parts move to the platform's tests; the Task list keeps the tests of its own rows, headings, and window, which show it works as before.
- **Split panes say where the user left the bar**, through `RightShare`, so Task View can [remember its split](task-list.md#task-view-remembers-where-the-split-was). It's the right side's share of the two shares, between 0 and 1: the constructor's shares until the user drags the bar, then the shares where it was dropped. Resizing the window, or a side held at its minimum width, doesn't change it, so it's the split the user chose, not the widths the window shows now. The split panes don't save it; the window that keeps it does. Decided by the session, a decision to confirm: a read-only property and no event, since Task View reads it once, when it closes.

The user confirmed these declarations, with the user's three choices above, except `RightShare`, which the session added. They moved from Task View's internal classes, and [`src/Desktop/Platform`](../../../src/Desktop/Platform/SplitPanes.cs) implements them. `MousePointer` doesn't check the drag data itself, since WPF rejects missing data first with the same error:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// Two sides beside each other, and a bar between them the user drags to move the split.
/// The bar takes no focus and is no keyboard stop.
public sealed class SplitPanes : System.Windows.Controls.Grid
{
    /// The sides share the width in the ratio leftShare to rightShare, each at least its minimum width.
    /// Throws ArgumentNullException for a null side, and ArgumentOutOfRangeException for a share that isn't
    /// a positive finite number, or a minimum width that's negative or not finite.
    public SplitPanes(System.Windows.UIElement left, double leftShare, double leftMinWidth,
        System.Windows.UIElement right, double rightShare, double rightMinWidth);

    /// The right side's share of the split the user set, between 0 and 1: rightShare / (leftShare + rightShare)
    /// until the user drags the bar, then where the bar was dropped. Resizing the window, or a side held at its
    /// minimum width, doesn't change it.
    public double RightShare { get; }
}

/// The "Search:" label and its box, named "Search" for screen readers, edge to edge in the status bar's shade.
public sealed class SearchBand : System.Windows.Controls.Border
{
    public SearchBand();

    /// The box's text. Throws ArgumentNullException when set to null.
    public string Text { get; set; }

    /// Raised whenever the box's text changes, by the user or through Text.
    public event System.EventHandler? TextChanged;

    /// Raised on Down (false) or Up (true) in the box with no modifier key held, to select the top or bottom row.
    /// The key goes no further.
    public event System.EventHandler<bool>? EdgeRowRequested;

    /// Moves focus to the box and selects its text.
    public void FocusText();
}

/// Tells a press from a drag: a drag starts once the pointer moves Windows' drag distance from the press,
/// across or down, with the left button held. A release before that is a click.
public sealed class PressDrag
{
    /// Reads Windows' drag distances, SystemParameters.MinimumHorizontalDragDistance and MinimumVerticalDragDistance.
    public PressDrag();

    /// Starts a gesture at the pointer's place.
    public void Press(System.Windows.Point at);

    /// True once per press, when a move with the left button held reaches the drag distance.
    public bool Move(System.Windows.Point now, bool leftButtonDown);

    /// Forgets the press, as the pointer left the element and its release goes unheard.
    public void Leave();

    /// Ends the gesture: true when no drag started, so it counts as a click.
    public bool Release();
}

/// The line that shows where a dragged item lands: thin, in the theme's accent color, with a small circle at its start,
/// drawn above the adorned element so it takes no room. The line's automation ID is "DropLine".
public sealed class DropLine : System.Windows.Documents.Adorner
{
    /// Throws ArgumentNullException for null.
    public DropLine(System.Windows.UIElement adorned);

    /// Shows the line with its middle at y, from x, width wide, in the adorned element's coordinates.
    public void Show(double x, double y, double width);

    /// Takes the line away.
    public void Hide();
}

/// Scrolls a viewer while a drag holds the pointer near its top or bottom edge. It stops when the pointer leaves
/// the edge, the viewer reaches its end, the drop lands, or the drag leaves or is canceled.
public static class AutoScroll
{
    /// Works for as long as the viewer lives. time paces the steps; scrolled gets the pointer's place in the viewer
    /// after each step. Throws ArgumentNullException for a null argument.
    public static void Attach(System.Windows.Controls.ScrollViewer viewer, System.TimeProvider time,
        System.Action<System.Windows.Point> scrolled);
}

/// The pointer's position, as a part that follows it sees it.
/// The composition root passes MousePointer; tests pass a fake.
public interface IPointerPosition
{
    /// The pointer's place in element's own coordinates.
    System.Windows.Point PositionIn(System.Windows.UIElement element);
}

/// The mouse, as a drag sees it.
public interface IDragPointer : IPointerPosition
{
    /// Whether the left button is down now.
    bool IsLeftButtonDown { get; }

    /// Runs a move drag of data from source, and returns when the drag ends.
    void StartDrag(System.Windows.DependencyObject source, System.Windows.IDataObject data);
}

/// The PC's mouse. Real-input integration tests check its connection to WPF.
public sealed class MousePointer : IDragPointer
{
    public MousePointer();
    public bool IsLeftButtonDown { get; }
    public System.Windows.Point PositionIn(System.Windows.UIElement element);
    public void StartDrag(System.Windows.DependencyObject source, System.Windows.IDataObject data);
}
```

## A hover card shows while the pointer rests on a part

The user asked that resting the mouse pointer on a mention show the contact's card, in the Task editor's chips and in the Formatted view's titles and descriptions. Those are two modules, so the user decided that when a card opens, where, and when it closes has one home: a platform part, Hover card, which the Task editor and the Formatted view use. It knows nothing of contacts or mentions: its user says which part of an element is under the pointer, and which card goes with it. The card itself is the [Contact list's](contact-list.md#a-contact-card-shows-a-mentioned-contacts-details). Proposed, each a decision to confirm:

- **A card opens once the pointer rests on a part for Windows' hover time**, [SystemParameters.MouseHoverTime](https://learn.microsoft.com/en-us/dotnet/api/system.windows.systemparameters.mousehovertime), 400 ms by default, as a tooltip does.
- **It opens under the part, lined up with its left edge**, in a popup, and, where it doesn't fit on the screen's work area, above the part or moved left, as the ["@" list](task-editor.md#typing-an-at-sign-mentions-a-contact) does.
- **It closes when the pointer is off both the part and the card**, as [below](#a-tall-card-scrolls-and-the-pointer-can-reach-it); **when a mouse button is pressed or the wheel turns anywhere but on the card; when a key other than a modifier is pressed**, which still does its own job; and **when the window is deactivated, moved, or hidden, or the element leaves the screen**. Ctrl, Shift, Alt, and Win don't close it, so Ctrl can change the card.
- **Cards show only while their window is active**, since a card's Ctrl needs the window to hear the keys.
- **At most one card shows in the app.** Resting on another part closes the first card and opens the next after the hover time.
- **An answer that comes after the pointer moved on shows nothing**, since a description's web view answers later than a title does.
- **It's a platform class, not an interface**, as the other platform parts are: one implementation, and UX tests use the real one.

The user decided that hover reads the pointer through `IPointerPosition`, declared [with the drag parts](#split-panes-search-band-and-drag-parts-serve-every-window-that-needs-them). The composition root passes its one `MousePointer` through each module that creates a hover card. UX tests pass the shared fake instead, under the [input test boundary](../technology-stack.md#unit-and-ux-tests-cannot-send-real-input).

Hover reads positions in the owner's coordinates. Entering and leaving the card use the card's own routed events, so crossing to its separate popup does not depend on a global mouse-position query. The rest time, placement, and activation rules stay unchanged. A null pointer is rejected before any event handler is attached.

The user decided that hover takes its caller's logger, last, under the [logging rules](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens). Debug entries record leaving the owner while a card shows (kept on the card, grace started, or existing grace kept), returning to the part or card before grace ends, and closing because grace expired. They include the owner's control type, the grace duration where relevant, and whether a rest wait was cancelled or remains pending. Moves, unchanged timer ticks, and owner leaves with no card shown are not logged. A null logger is rejected before any event handler is attached.

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// A card that shows by a part of an element while the pointer rests on that part, as a tooltip does.
public sealed class HoverCard
{
    /// Watches owner's pointer while owner is on screen. Once the pointer rests on one place for Windows' hover time,
    /// asks partAt for the part there, in owner's coordinates, and shows its card, if any, under the part.
    /// Throws ArgumentNullException for a null argument. Use it on the UI thread.
    public HoverCard(System.Windows.FrameworkElement owner,
        System.Func<System.Windows.Point, System.Threading.Tasks.Task<HoverPart?>> partAt,
        IPointerPosition pointer, Serilog.ILogger logger);
}

/// A part of an element, its box in the element's coordinates, and the card to show for it.
public sealed record HoverPart(System.Windows.Rect Box, System.Windows.FrameworkElement Card);
```

WPF's own tooltip, with the card as its content, was ruled out: chips and descriptions would still need their own hit tests and opening, a tooltip closes on its own after a few seconds, and it may close when Ctrl is pressed.

A test-only constructor was ruled out: it would leave module-level hover tests dependent on the real cursor. Feeding WPF's internal mouse reports through reflection was ruled out because it depends on private framework details instead of the pointer interface the app already needs.

### A tall card scrolls, and the pointer can reach it

With Ctrl held, a card can be taller than the screen, such as for a manager with many direct reports. The user decided:

- **A card is never taller than the work area of the screen it shows on**, the screen minus the taskbar, as for [windows](#windows-open-on-the-screen-with-the-mouse-pointer). Content taller than that scrolls inside the card.
- **The mouse wheel over the card scrolls it**, and doesn't close it. The wheel anywhere else still closes it.

So the pointer must be able to reach the card. Proposed, each a decision to confirm:

- **The pointer may cross from the part to the card.** Leaving the part starts a short grace, Windows' hover time again, so a user who slows the hover also gets longer to cross. The card closes when the grace ends with the pointer on neither the part nor the card.
  - **The user decided that leaving the whole owner follows this same grace**, even when no move outside the part arrived first. Entering the card or returning to the part cancels it; leaving the owner does not restart a grace already running. Previously, leaving the owner could close the card immediately. Keeping that immediate close was ruled out because the owner's leave and the popup's enter can arrive in either order.
- **The card stays open while the pointer is over it**, and leaving it starts the same grace. Coming back to the part or the card within the grace keeps it open.
- **A press on the card keeps it open**, so its scroll bar can be dragged. Nothing on the card acts on a click, and the card never takes the keyboard focus, so keys and Ctrl still reach the window.
- **The pointer on the card doesn't count as resting on the owner**, so it opens no other card.
- **A card as tall as the work area may cover its part**: the pointer is then on the card, so the card stays open.

The hover card owns all of this, the cap and the scrolling included, since it alone knows which screen the card shows on and where the pointer is. A card's maker, such as the [Contact list](contact-list.md#a-contact-card-shows-a-mentioned-contacts-details), sets no height of its own. The public declarations don't change.

Two other ways to reach the card were ruled out:

- **The wheel scrolls the card from wherever the pointer is**, with the card still closing when the pointer leaves the part: the pointer must stay on a small mention, and the list under the pointer couldn't scroll while a card shows.
- **No grace: the card opens touching its part, so the pointer crosses no gap**: a pointer moved slightly sideways, or a card moved left at the screen's edge, would still close it on the way.

### A switch in Configure makes cards open on a click

The user asked for a switch in Configure's [Behavior section](configure.md#the-behavior-section-holds-the-apps-switches), "Show @ mention tooltip on hover". On, the default, cards open exactly as the sections above say. Off, resting the pointer never opens a card: the pointer shows the hand over a part, and a click on the part opens the same card. Ctrl changes the card the same way in both, as the [Contact list](contact-list.md#a-contact-card-shows-a-mentioned-contacts-details) says. Every card opens through the hover card, so the switch holds for chips, titles, and descriptions at once.

The user decided:

- **The switch syncs across all devices**, as a setting in `settings.json` that [Tasks](../tasks.md#an-eighth-setting-says-whether-the-desktops-mention-cards-open-on-hover) keeps. The Android app keeps it without using it, since its cards open by a long press.
- **Each part that makes a hover card is passed the setting**, with no state shared through the platform.
- **Every open window uses a changed setting on its next mouse or keyboard interaction**, whether the change was made in Configure or arrived by sync. A stationary pointer does not trigger a change, and a card already showing stays until it closes by the rules above.

Decided by the session, each a decision to confirm:

- **Off, a click is a left-button press and release on the same current part.** Each press checks the part again, even without an earlier mouse move, so an edit or sync cannot leave the click using an old mention. The card opens when the release and the fresh lookup agree, with no hover wait, placed as above. The press still closes any card showing, so a second click on the part shows its card again.
- **The click keeps its own job.** In Task View it still selects the row, and in an editor it still places the cursor. The hover card only watches the press and release on their way down to the element; it never handles them. This holds on hover too, as the [Task list](task-list.md#resting-the-pointer-on-a-mention-shows-the-contacts-card) says.
- **Off, an open card closes by the same rules as on hover**: the pointer off both the part and the card once the grace ends, a press or the wheel elsewhere, a key other than a modifier, or the window deactivated, moved, or hidden.
- **Off, the hand shows as soon as the pointer is over a part**, over the element's own pointer, such as an editor's text cursor. The usual pointer shows elsewhere. Pointer moves make at most one lookup at a time and none while the pointer stays in the part it found; a press rechecks that part, so a description's lookups don't pile up or reuse stale content.
- **The hover card alone decides when a card opens and which pointer shows.** The title, the description, and the editors only pass the setting on, so the rule has one home.
- **While `settings.json` can't be read, cards keep the way they opened before**, or open on hover when the app started that way. With no clone selected, they open on hover, the setting's default. Configure's row says why, as [Configure](configure.md#the-behavior-section-holds-the-apps-switches) says.
- **Logging**: Configure logs each change the user makes at Information. The composition root logs at Debug each way of opening it starts using, and at Warning a setting it can't read. The hover card logs at Debug that a click opened a card.

The input reaches the hover card in every part. Titles and editor chips are WPF elements, whose presses and releases pass through their owner first. The description's browser is a [`WebView2CompositionControl`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.wpf.webview2compositioncontrol.onmousemove), which draws inside WPF and passes WPF's mouse events on to the browser, so the owner sees them first too; hover already relies on this for moves. To show the hand over the browser's own pointer, the hover card sets the owner's [`Cursor` with `ForceCursor`](https://learn.microsoft.com/en-us/dotnet/api/system.windows.frameworkelement.forcecursor), which WPF documents as overriding the cursors of the element's children. The [native-browser integration test](../../../tests/Desktop/Tests/App/ViewTasksWithRealWebViewTests.cs) checks the actual Windows hand pointer over a mention before clicking it.

The platform publishes one read-only interface for the setting, and `HoverCard`'s constructor takes it after `pointer`, before the logger:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// How hover cards open: while the pointer rests on their part, or when the part is clicked.
public interface IHoverCardMode
{
    /// True while cards open on hover; false while they open on a click. Never throws, and does no I/O,
    /// so a hover card can ask at every pointer move. Shows a change, local or synced, once its notice has run.
    bool OpensOnHover { get; }
}
```

The parts that make a hover card, and the create methods that pass it on, take `IHoverCardMode mode` after their pointer: `FormattedTitle` and `FormattedDescription`; the Task editor's `AddWindow.Create`, `TitleEditor`, and `DescriptionEditor`; the Task list's `ViewTasksWindow.Create`; and Updates' `AppUpdates.Create`, whose What is new shows a description. Configure's `Create` doesn't change: it reads and saves the setting through the `ISharedTaskSettings` it already takes.

The composition root implements the interface over Tasks' `ISharedTaskSettings`, beside its other implementations, since the platform can't name a module. It reads the setting once at start and again after each settings notice, and keeps the value for the hover cards. It never throws from the notice, so a setting it can't read doesn't make a saved change look unsaved.

Three other ways to pass the setting were ruled out:

- **Each part takes `ISharedTaskSettings` itself**: the platform can't name Tasks, and the Formatted view and Updates may not use it.
- **The interface raises a notice when the setting changes**: each hover card would subscribe, so rows that Task View drops would stay in memory, and a card asking at each move needs no notice.
- **One setting the composition root hands the platform once**: hidden shared state, which the user ruled out.
## The search band publishes its box for the alias list

The user decided that the [search band](#split-panes-search-band-and-drag-parts-serve-every-window-that-needs-them) publishes its box, so the Task list can attach the Task editor's ["@" list for aliases](task-editor.md#a-plain-text-box-can-offer-contacts-by-alias) to it, and that its Down and Up select the top or bottom row only when no handler before the band's, such as an open list, used the key. The band stays the one search box for every window.

- **With no list open, Down and Up select the top or bottom row, exactly as before.** The band still hears them as they tunnel down to the box, before the box's own handling, which would otherwise use them up.
- **An open list gets the first refusal**: the alias list hears Down and Up before the band, and the band acts only on a key the list left unhandled.

Proposed, a decision to confirm: the members' shape below.

```csharp
// On SearchBand:

    /// The search box itself, for a part that works on any text box. Its text is Text.
    public System.Windows.Controls.TextBox Box { get; }

    /// Raised on Down (false) or Up (true) in the box with no modifier key held, when no handler before the band's
    /// used the key, to select the top or bottom row. The key goes no further.
    public event System.EventHandler<bool>? EdgeRowRequested;
```

Two other ways were ruled out:

- **The band takes an optional helper through a small interface the platform defines**: an extension point for one caller.
- **Task View drops the band for a search box of its own**: Task View and Contacts would stop sharing the band the user moved into the platform.

## The message line and store failures serve every window that shows them

The Task list decided the look of Task View's message line, and the [Contact list](contact-list.md#messages-and-problems-show-at-the-top) shows one at its top too. Proposed, each a decision to confirm, made when the Contact list is built:

- **The message line moves into the platform**, since Contacts' line is its second use. It keeps Task View's look: text that wraps, in the theme's critical color, `SystemFillColorCriticalBrush`, and hidden while it has no text. Each window sets its own margins. Task View moves onto it with no change users notice, and its tests show that.
- **So do the messages for failures every store call can throw**, which Task View's list maps today. No clone gets "There is no repository folder yet. Open Configure and choose one."; a file error, a denied file, unreadable data, and a rejected argument get the failure's own message. Each window adds the failures only its store throws, such as Tasks' task that no longer exists.
- **The Task editor's line under its fields keeps its own look for now**, a fixed red that doesn't follow the theme. Moving it onto the platform's line is a later change users would notice.
- **They're platform classes, not interfaces**, as the other parts are, and their tests are unit tests, with one UX test of the line's look.

These declarations, built in step 15's slice (e) in [`MessageLine.cs`](../../../src/Desktop/Platform/MessageLine.cs) and `StoreFailures.cs`, which becomes `DesktopStoreFailures.cs` as decided below:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// A window's line for why the last action failed: wrapping text in the theme's critical color,
/// hidden while it has no text.
public sealed class MessageLine : System.Windows.Controls.TextBlock
{
    public MessageLine();

    /// Shows the text, or hides the line when it's null or empty.
    public void Show(string? text);
}

/// The desktop's words for failures any store call can throw.
public static class DesktopStoreFailures
{
    /// "There is no repository folder yet. Open Configure and choose one." for NoRepositoryFolderException;
    /// the shared platform's StoreFailures.MessageOf for any other failure.
    public static string? MessageOf(System.Exception failure);
}
```

The user decided on 2026-11-28 that running a store call, and the words both apps share, move to the shared platform's [store failures](../modules.md#both-apps-word-and-log-a-failed-store-call-the-same-way), so the phone's Add reaches them too. The desktop keeps only the words that send the user to Configure, since only the desktop lets the user choose the folder. Its `StoreFailures` became `DesktopStoreFailures` above, with `Run` and `NoticeFailed` moved to the shared platform, and the windows that called them call the shared ones, with no change users notice. The other options are in [Modules' Ruled out](../modules.md#ruled-out).

A window passes `DesktopStoreFailures.MessageOf` to the shared `StoreFailures.Run` when it has no failures of its own, or a function that tries its own first, then `DesktopStoreFailures.MessageOf`. Proposed, a decision to confirm: the desktop platform's project references the shared library's platform, `Memoria.ToDo.Shared.Platform`, for `NoRepositoryFolderException`; a platform may use another platform, and still names no module.

**A change saved before a notice failed reads as saved in every window.** The user decided that a store throws the platform's [`NoticeFailedException`](../modules.md#steps-that-must-all-run-throw-their-failures-together) when it saved a change and then a notice failed, and that every window shows one message for it: "Saved, but the app couldn't finish updating: " followed by the first failure's message. Its home is the shared platform's `StoreFailures.NoticeFailed`, where both apps' windows reach it. Proposed, each a decision to confirm:

- **`Run` treats `NoticeFailedException` as success**, reporting the message and returning true, so every window that runs its store calls through it does what it does after a save, and then shows why the app couldn't finish updating. A window that needs to show the message elsewhere, such as Task View for an edit's save, catches it before the editor's `Run` does.
- **The window that shows the message logs the failure once, at Error**, with the exception, as `Run` does for any failure it reports.
- **A window that catches it, reloads what it shows from the store**, since the failed notice may be the one that would have refreshed it.

### Leaving a changed edit asks once

Task View asks Save, Discard, or Cancel before it drops a changed edit, and never asks again while the question shows. The Contact list asks the same before it leaves a changed form, so the user decided the rule moves from the Task list into the platform, renamed for leaving rather than closing. Task View keeps its behavior, and its tests show that. Each window supplies its own prompt, usually through the [question dialog](../../../src/Desktop/Platform/QuestionDialog/QuestionDialog.cs). These declarations, built in step 15's slice (e):

```csharp
namespace Memoria.ToDo.Desktop.Platform;

public enum LeaveAnswer { Save, Discard, Cancel }

/// Asks the user what to do with a changed edit. Closing the prompt any other way answers Cancel.
public interface ILeavePrompt
{
    LeaveAnswer Ask();
}

/// The changed edit a window is leaving.
public interface ILeavingEdit
{
    bool HasChanges { get; }

    /// Saves the edit. False when it can't be saved; the window then shows why.
    bool Save();

    /// Drops the edit.
    void Discard();

    /// Puts the cursor back in the edit.
    void ReturnToEditor();
}

/// Whether a window may leave an edit: no edit, or one with no changes, leaves without asking; a changed
/// one asks and acts on the answer.
public sealed class LeaveDecision
{
    public LeaveDecision(ILeavePrompt prompt);

    /// True when the edit may be left. False on Cancel, a failed save, or while the prompt already shows.
    public bool MayLeave(ILeavingEdit? edit);
}
```

Only the user's own close command asks: the close button, Alt+F4, and the window menu's Close. The app ending, or Windows ending the session, closes without asking. Task View tells them apart today, and the Contacts window needs the same, so the user decided the rule moves from the Task list into the platform unchanged:

```csharp
namespace Memoria.ToDo.Desktop.Platform;

/// Tells the user's close command from the application ending.
public static class CloseCommandHook
{
    /// Calls userClose instead of closing when the user closes the window; a plain close from the app
    /// closes the window's owned windows first, answering Cancel, then the window. Call once the window has a handle.
    public static void Attach(System.Windows.Window window, System.Action userClose);
}
```

## Later designs answer what these files leave open

The platform's shared [question dialog](../../../src/Desktop/Platform/QuestionDialog/QuestionDialog.cs) asks modal questions for Task View, Contacts, and Configure. It follows the theme, centers on its owner, and shows ordered answer buttons. It opens through the [Modal dialog](#windows-open-on-the-screen-with-the-mouse-pointer), so it never shows a white frame first, and passes on the logger its caller gives it last. Enter picks the default answer; Esc and closing pick Cancel. Its text wraps at 420 device-independent pixels, proposed for confirmation.

The desktop design relies on rules that belong to the shared Tasks and Sync modules and to the technology stack, a later row of the [design backlog](../README.md#design-backlog). The table lists each, the desktop modules that need it, and the design that answers it:

| Needed | Used by | Answered by |
| --- | --- | --- |
| The rank that puts a new task first, and a task's rank after a move | Task editor, Task list | [Tasks](../tasks.md#rank-is-a-text-key-that-sorts-between-its-neighbors) |
| The tags in use, how often each is used, and how text becomes a tag | Task editor, Task list | [Tasks](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) |
| Each tag's color, and the 30 colors a tag can take | Task editor, Task list | [Tasks](../tasks.md#each-tags-color-is-kept-in-one-synced-file) and [Rendering](../rendering.md#thirty-tag-colors-stay-distinct-in-both-themes) |
| The order of the tag groups, and a group's new place after a move | Task list | [Tasks](../tasks.md#each-tags-place-orders-both-apps-tag-groups) |
| How search matches tasks | Task list | [Tasks](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) |
| The link format of a reference to another task | Task editor, Task list | [Tasks](../tasks.md#a-time-ordered-id-names-each-task-its-file-and-links-to-it) |
| The contacts, their relations, search, and saving, and the stored format of a mention | Contact list, Task editor, Task list | [Contacts](../contacts.md) |
| Where an image is saved, its path in the Markdown, its shrinking to 1 MB, and where an unsaved task's images wait | Task editor, Task list | [Tasks](../tasks.md#images-are-at-most-1-mb-and-live-beside-their-task) |
| Where a new task's draft waits, and when it's deleted | Task editor | [Tasks](../tasks.md#a-draft-waits-on-this-device-until-its-saved) |
| The allowed range of the deletion delay | Configure | [Tasks](../tasks.md#resolved-tasks-are-deleted-after-a-delay-every-device-shares) |
| What happens when another device changes a task that's being edited here | Task list | [Tasks](../tasks.md#two-versions-of-a-task-merge-field-by-field) |
| The repository address, the device's SSH key, and when a device counts as configured | Configure | [Sync through git](../sync.md#configure-keeps-the-selected-clone-or-makes-a-new-one) |
| When sync runs | Shell, Task list, Configure | [Sync through git](../sync.md#on-the-desktop-sync-runs-soon-after-a-change-and-every-30-minutes) |
| The kinds of sync error, telling "offline" from an error, and the last successful sync time | Shell, Configure | [Sync through git](../sync.md#failure-modes) |
| What uninstalling does with the clone and the device's key | Shell | [Sync through git](../sync.md#configure-keeps-the-selected-clone-or-makes-a-new-one) |
| The release step that publishes installers to GitHub Releases, and whether the app carries its own .NET runtime | Shell | Technology stack |

## Delivery backlog

The desktop app is built in steps, one row each, and each row links to the design sections it builds. Each row's status says whether it's built. Step 5 leaves two checks that no test can make yet to Sync's [validation backlog](../sync.md#implementation-and-focused-checks). You choose the remaining delivery order, recorded below the table. Status is **Next**, **Not scheduled**, or **Implemented**, which means every behavior the row lists is built and tested.

The table lists each step, what it builds, and its status:

| # | Step | Builds | Status |
| --- | --- | --- | --- |
| 1 | Desktop shell: the tray app and its windows, with no task saved | The [startup](#the-platform-runs-the-app-and-the-composition-root-builds-it); Shell's [tray icon and menu](shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions), without the shortcuts or the redirect to Configure; the [hidden Add window](task-editor.md#add-opens-at-once-with-the-cursor-in-the-title), without its fields; and the create and Show parts of the [Task editor](task-editor.md#public-interface), the [Task list](task-list.md#public-interface), and [Configure](configure.md#public-interface) | Implemented |
| 2 | Two shortcuts, start with Windows, one instance, and theme | Shell's [two shortcuts](shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions), with Configure opening when one can't register, and its [one instance and what each start shows](shell.md#only-one-instance-runs-and-a-start-by-hand-shows-task-view); the platform's [theme that every window follows](#the-platform-runs-the-app-and-the-composition-root-builds-it); Configure's [shortcut and Start with Windows settings](configure.md#each-setting-has-one-owner), with the shortcuts not saved yet, in [labeled sections](configure.md#the-window-shows-its-settings-in-labeled-sections), with its [shortcut check](configure.md#a-new-shortcut-is-checked-at-once), the shortcuts [released while a field has focus](configure.md#while-a-shortcut-field-has-focus-the-apps-shortcuts-are-released), a [message for every shortcut it can't use](configure.md#configure-explains-every-shortcut-it-cant-use), and the [`Run` key](configure.md#start-with-windows-is-the-run-key-itself) that installing writes and uninstalling removes; and the [Add window's size](task-editor.md#add-opens-at-once-with-the-cursor-in-the-title) | Implemented |
| 3 | Adding tasks | The platform's [theme part](#the-platform-runs-the-app-and-the-composition-root-builds-it), which tells modules whether windows are light or dark, built first; then the rest of the [Task editor](task-editor.md#behavior), on [Tasks](../tasks.md), the shared library's [platform](../modules.md#the-file-system-interface-reads-and-writes-whole-files), [Editing](../editing.md), and [Rendering's](../rendering.md#public-interface) styled spans and palette | Implemented |
| 4 | Viewing tasks | The [Formatted view](formatted-view.md#behavior), and the [Task list](task-list.md#behavior) except its Sync button and the sync when Task View opens | Implemented |
| 5 | Sync | [Sync through git](../sync.md); Shell's [sync status](shell.md#sync-stays-quiet-unless-something-is-wrong) and its redirect to Configure until the device is configured; Configure's [sync](configure.md#configure-shows-how-sync-is-doing), deletion delay, and saving and loading the [shortcuts](configure.md#each-setting-has-one-owner) in `settings.json`; the Task list's [Sync button and the sync when Task View opens](task-list.md#task-view-syncs-when-it-opens-and-on-its-sync-button). | Implemented |
| 6 | Install and updates | Shell's [installer](shell.md#velopack-installs-the-app-and-keeps-it-up-to-date), except removing the `Run` key, which comes with step 2; and the [release workflow](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases), with each release's notes from the [changelog](../version-tags.md#a-version-is-tagged-only-when-the-changelog-has-its-notes). Proposed: the update checks now come with step 10, since [Updates](updates.md) replaces the background download, and the release notes come with this step, so the first release already has them. This is a decision to confirm. | Implemented |
| 7 | Esc and switching windows | The platform's [Esc part](#window-modules-read-keys-through-the-platform); Esc in [Task View](task-list.md#esc-goes-back-one-step-then-closes-task-view) and [Configure](configure.md#esc-and-the-close-window-shortcut-close-the-window); Shell's [shortcut switching](shell.md#a-shortcut-switches-between-add-and-task-view), with the close parts of [Add](task-editor.md#public-interface) and [Task View](task-list.md#public-interface); and Task View's [prompt for a changed edit](task-list.md#closing-task-view-asks-before-it-drops-a-changed-edit) | Implemented |
| 8 | Colored tags | Each tag's color in [Tasks](../tasks.md#each-tags-color-is-kept-in-one-synced-file), and Sync carrying `tags.json`; Rendering's [30 tag colors](../rendering.md#thirty-tag-colors-stay-distinct-in-both-themes); the Task editor's [badges and + menu](task-editor.md#a-tasks-tags-are-pills-in-order-and-a-drag-reorders-them); and the Task list's [colored tags and tag changes without Edit](task-list.md#tags-show-as-colored-badges-and-change-without-edit) | Implemented |
| 9 | Text look and Task View by tag | Rendering's [text look](../rendering.md#headings-links-code-and-italic-text-have-one-look-in-each-theme) on the description page, in [titles](formatted-view.md#it-shows-what-rendering-decides-never-markdown), in the [editor](task-editor.md#the-editor-styles-markdown-in-place-with-no-preview), and on [Configure's section titles](configure.md#the-window-shows-its-settings-in-labeled-sections); the platform's [hand pointer on every button and theme follower](#the-platform-runs-the-app-and-the-composition-root-builds-it); and Task View's [tag groups beside the description](task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description), with [Edit Description](task-list.md#edit-description-turns-the-right-side-into-the-editor) | Implemented |
| 10 | Updates you agree to | [Updates](updates.md): the checks at start and at 3 AM, the [status bar](updates.md#add-and-task-view-show-an-update-in-a-shared-status-bar) in [Add](task-editor.md#add-opens-at-once-with-the-cursor-in-the-title) and [Task View](task-list.md#task-view-syncs-when-it-opens-and-on-its-sync-button), Configure's [Update card](configure.md#the-update-card-leads-the-application-section), What is new, Auto update, and the restart | Implemented |
| 11 | Task View refinements | Rendering's [heading colors](../rendering.md#headings-links-code-and-italic-text-have-one-look-in-each-theme), also on [Configure's card titles](configure.md#the-window-shows-its-settings-in-labeled-sections); the Task editor's [lowercase tags with no spaces](task-editor.md#a-tasks-tags-are-pills-in-order-and-a-drag-reorders-them); and Task View's [status bar](task-list.md#a-status-bar-holds-the-sync-button-and-the-version), [search box](task-list.md#search-narrows-the-list) with no tag filter, [collapsing groups](task-list.md#a-click-on-a-groups-tag-collapses-or-expands-it), [description-only edit](task-list.md#edit-description-turns-the-right-side-into-the-editor), [Edit Title](task-list.md#edit-title-edits-the-title-in-its-row), [resizable images](task-list.md#an-image-resizes-by-dragging-its-corner-in-the-edits-preview) in Edit Description's [Preview](task-list.md#edit-description-has-an-edit-tab-and-a-preview-tab), and [no focus rectangle on the split bar or the list](task-list.md#keys-and-the-mouse-reorder-resolve-and-delete); with the platform's [app version](#the-apps-version-has-one-home) and [Save keys](#the-save-shortcut-saves-in-any-window-that-edits), Configure's [Save shortcut](configure.md#the-save-shortcut-saves-an-edit-in-any-window), and Tasks' [Save shortcut setting](../tasks.md#one-versioned-file-holds-the-three-shared-settings). | Implemented |
| 12 | Configure's Application section and its shortcut | Configure's [Application section](configure.md#the-window-shows-its-settings-in-labeled-sections), with the [Update card](configure.md#the-update-card-leads-the-application-section) and the Shortcuts card; the [Configure shortcut](shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions) in Configure and Shell; and Tasks' [Configure shortcut setting](../tasks.md#one-versioned-file-holds-the-three-shared-settings). | Implemented |
| 13 | Group order and the drop line | Task View's [group drag, drop line, and scrolling during a drag](task-list.md#drag-and-drop-moves-tasks-and-groups-and-a-line-shows-where-they-land), with its groups in [the tags' order](task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description); Tasks' [tag order](../tasks.md#each-tags-place-orders-both-apps-tag-groups) in `tags.json` version 2, with its [capability](../tasks.md#tag-order-is-a-capability-of-its-own) and merge. Sync carries `tags.json` as before, with no change. The Android app's [tag order](../android/task-list.md#open-tasks-show-grouped-by-their-first-tag-with-one-task-open-at-a-time) follows the order when the Android app is built. | Implemented |
| 14 | One tag per task | Tasks' one-tag rule in `Add`, saving an edit, the merge, and kept drafts; the Task editor's tag pill and its [menu](task-editor.md#a-click-on-a-pill-opens-the-tag-menu), with the `TagEditor` interface the user decided; and the Task list's [tag changes without Edit](task-list.md#tags-show-as-colored-badges-and-change-without-edit), a [tag that joins an open edit's one save](task-list.md#tags-changed-during-an-edit-save-with-the-edit), and one group per task. Row 21 replaces the one-tag rule with several ordered tags. | Implemented |
| 15 | Contacts | Built in slices, in this order, each reviewed on its own: (a) the platform's [synced repository](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload), with Tasks, Sync, and App moved onto it and no change users notice; (b) the shared [Contacts](../contacts.md) module, with the platform's [contact address](../modules.md#a-contact-address-has-one-home), and Tasks' JSON style, version check, skip rule, and path check moved into the platform's [shared file rules](../modules.md#stores-share-one-json-style-and-one-set-of-file-rules) with no change users notice; (c) Sync [carrying contact files](../sync.md#sync-manages-contact-files-through-contacts-rules), with App's composition root creating the Contacts store; (d) the platform's [split panes, search band, and drag parts](#split-panes-search-band-and-drag-parts-serve-every-window-that-needs-them), with Task View moved onto them unchanged; (e) the [Contact list](contact-list.md), with Shell's and Configure's [Contacts shortcut](shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions) and tray item; (f) Rendering's [mentions](../rendering.md#a-mention-shows-on-a-colored-background) and Editing's [mention list](../editing.md#typing-an-at-sign-opens-the-mention-list); (g) the [Task editor's "@" list and chips](task-editor.md#typing-an-at-sign-mentions-a-contact), then Task View's [live mention text](task-list.md#mentions-show-each-contacts-current-details). The Android app's mentions come when the Android app is built. | Implemented |
| 16 | Tasks' notices after a change | Tasks raises its notices one by one after a change: `Changed`, then settings, tag colors, and tag order, then the [local save report](../tasks.md#sync-shares-the-repositorys-lock-never-a-network-wait). When a handler throws, the notices after it and the report are skipped, so Sync doesn't learn of the save. This step makes Tasks attempt every notice and the report, even when one fails, and throw the failures by the platform's [rule for steps that must all run](../modules.md#steps-that-must-all-run-throw-their-failures-together), as [Contacts](../contacts.md#failure-modes) does. Its design is in Tasks' [failure modes](../tasks.md#failure-modes). | Implemented |
| 17 | Application logs | [Serilog's logger](../logging.md#every-module-logs-through-serilogs-logger) in every module's create method, with every module logging its [operations and failures](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens), including each skipped file by path; the composition root's [log files](../logging.md#the-desktop-app-keeps-two-weeks-of-logs-at-most-30-mb) and [background writer](../logging.md#a-slow-disk-never-holds-up-the-app), with [secrets kept out](../logging.md#passwords-and-keys-never-reach-the-log); the platform's [logging of errors no module handles](../logging.md#errors-no-module-handles-are-logged-before-theyre-shown), after which the app [keeps running](#the-platform-runs-the-app-and-the-composition-root-builds-it) on a UI-thread error; and the [Logs window](logs.md) with Shell's Logs tray item. | Implemented |
| 18 | Contact cards and the "@" list at the cursor | The Task editor's ["@" list in a popup at the "@"](task-editor.md#typing-an-at-sign-mentions-a-contact), with its template header and "**Full Name** (_alias_)" rows, and its [alias list for a plain text box](task-editor.md#a-plain-text-box-can-offer-contacts-by-alias); Task View's [search by "@" alias](task-list.md#search-narrows-the-list); the Contact list's [contact card](contact-list.md#a-contact-card-shows-a-mentioned-contacts-details), with Contacts' `ContactOf`; the platform's [hover card](#a-hover-card-shows-while-the-pointer-rests-on-a-part) and search band box; Rendering's [mention numbers](../rendering.md#a-mention-shows-on-a-colored-background); and the cards on [chips](task-editor.md#resting-the-pointer-on-a-chip-shows-the-contacts-card), [titles and descriptions](task-list.md#resting-the-pointer-on-a-mention-shows-the-contacts-card), through the [Formatted view](formatted-view.md#a-mention-shows-a-card-its-user-makes). | Implemented |
| 19 | Local API | The [Local API](../local-api.md) module, the [contract](../local-api-contract.md) and both clients, Tasks' [direct task changes](../tasks.md#direct-task-changes-are-a-capability-of-their-own), Shell [starting and stopping it](shell.md#public-interface), the Api part's table in the [module map](../modules.md#module-map) with the architecture test's fourth part, and the release files. | Implemented |
| 20 | MCP server | After the [SDK proof](mcp-server.md#it-uses-the-official-c-sdk-which-a-proof-checked): the Logs module's [shared log filter](logs.md#one-filter-decides-which-entries-match), with the Logs window moved onto it, built first; the [MCP server](mcp-server.md) module, with its tools, pipe, switch, and logging, adding tasks and images through Tasks' [direct task changes](../tasks.md#direct-task-changes-are-a-capability-of-their-own), which row 19 builds first; the platform's [Start with Windows](#start-with-windows-is-a-port-the-platform-publishes), moved from Configure; Shell's [start and stop](shell.md#the-mcp-server-starts-once-the-clone-has-loaded) of the server; Configure's [AI assistants card](configure.md#the-ai-assistants-row-lets-assistants-in-and-examples-shows-how-to-connect-them) and its copy action; the composition root's [pipe name, bridge, and wiring](#the-composition-root-names-the-mcp-servers-pipe-and-keeps-its-bridge-current); and the user page, `docs/user/connect-an-ai-assistant.md`, with the README's link to it | Implemented |
| 21 | Several ordered tags per task | Tasks' [ordered tag list](../tasks.md#a-tasks-tags-are-an-ordered-list-and-the-first-one-groups-it), with its group tag, its [normalized tags](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) and `TagName.Normalize`, its limit of 15 tags in `Add`, saving an edit, and direct task changes, `tags.json` read by normalized tags, and the all-of tag filter in `Search`; the API contract's [tags fields](../local-api-contract.md#a-tasks-tags-travel-as-a-list-beside-the-older-one-tag-field), with the Node.js client regenerated; the Task editor's [ordered pills, their sizes, the drag that reorders them, Alt+Left and Alt+Right, the add pill turned off at 15, and the tag box rewritten by Tasks' rule](task-editor.md#a-tasks-tags-are-pills-in-order-and-a-drag-reorders-them); the Task list's [grouping by the first tag and its Undo words](task-list.md#tags-show-as-colored-badges-and-change-without-edit); the Local API's tags; and the MCP server's [tags input](mcp-server.md#adding-and-editing-never-touch-the-users-open-work). | Implemented |
| 22 | Settings, status bar, and Prevent screen saver | Updates' [Check for updates](updates.md#check-for-updates-runs-a-check-when-you-ask), the wider [gap before the update text](updates.md#add-and-task-view-show-an-update-in-a-shared-status-bar), and What is new's [scrolling notes and Update Now](updates.md#what-is-new-shows-each-newer-releases-notes); the [Keep awake](keep-awake.md) module with the composition root's power request and lock adapters, and Shell [starting and stopping it](shell.md#public-interface); Configure's [Check for updates button](configure.md#check-for-updates-checks-now-and-says-what-it-found), [Behavior section](configure.md#the-behavior-section-holds-the-apps-switches) with Prevent screen saver, and the [AI assistants row and Examples dialog](configure.md#the-ai-assistants-row-lets-assistants-in-and-examples-shows-how-to-connect-them); the MCP server's [GitHub Copilot connection lines](mcp-server.md#a-switch-in-configure-turns-it-off-on-this-device); the platform's [saved place](#a-saved-place-reopens-a-window-where-it-was), and Task View's [saved size and place](task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description) and [Prevent screen saver icon](task-list.md#a-status-bar-holds-the-sync-button-and-the-version); and the user page, `docs/user/connect-an-ai-assistant.md` | Implemented |

The remaining work follows this order:

1. Build the [Android app](../android/README.md), in the steps of its [delivery backlog](../android/README.md#delivery-backlog).

## Open questions

None.
