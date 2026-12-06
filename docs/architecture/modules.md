# How code is split into modules

Status: Decided

Code is split into modules, one per capability, so a change or a mistake stays inside one module. This page owns the module rules and the module map; the [code design rules](../../AGENTS.md#code-design) cover the components inside a module.

## Behavior

Every module follows the rules below, and the [module map](#module-map) lists the modules. Each module's own design file decides what the module does.

### A module is one capability behind a small interface

- **One module, one design file.** A module does one thing a user would name, in one place: the shared library or one app. Its design file, under `docs/architecture/`, is its spec. When both apps need the same capability, each app has its own module of that name, with its own project and its own design file in that app's folder, `docs/architecture/desktop/` or `docs/architecture/android/`.
- **One C# project per module, in one folder** named after it, holds its code. Its tests live in a folder of the same name in its part's [test project](technology-stack.md#each-part-keeps-its-tests-in-one-test-project).
- **A small public interface.** Other code uses the module only through its public interface. Everything else in the module is `internal`, which the compiler hides from other projects.
- **A module's own tests may also use its internal classes that hold its logic**, such as a screen's view model or Sync's git-free rules, so unit tests can check that logic without a screen or real git. No other module's code or tests use them. The compiler can't stop that, since every module's tests in a part share one test project, so the reviewer checks it.
- **Two files list the public interface.** The [public API analyzer](https://github.com/dotnet/roslyn-analyzers/blob/main/src/PublicApiAnalyzers/PublicApiAnalyzers.Help.md) keeps `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` in each project, listing every public declaration, and the build fails when they're out of date. A reviewer reads only the diff of those files to see every public-interface change.
- **It owns its data.** Its stored data, messages, and screen state are its own. Other modules reach them only through its public interface.
- **It keeps its failures.** A module reports its own failures, and the rest of the application keeps working.

### The platform serves every module and knows none

- **The platform is the code outside module projects and the composition root**: what every module shares, such as startup, settings, and storage access. It never names a module. The shared library's platform holds the [file system interface](#the-file-system-interface-reads-and-writes-whole-files), the [synced repository](#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload), the [JSON style and file rules](#stores-share-one-json-style-and-one-set-of-file-rules) every store follows, the [exception for a skipped file](#a-call-that-needs-a-skipped-file-throws-one-type), the [exception for a saved change whose notices failed](#steps-that-must-all-run-throw-their-failures-together), the [store failures](#both-apps-word-and-log-a-failed-store-call-the-same-way) both apps' windows run their store calls through, the [contact address](#a-contact-address-has-one-home), the [color markers](#a-colors-markers-have-one-home), the [on-or-off setting file](#an-on-or-off-setting-file-keeps-one-switch-on-this-device), the [Undo bar's pending action](#one-pending-undo-waits-10-seconds-at-a-time), the [one open section of a settings screen](#one-section-of-a-settings-screen-is-open-at-a-time), and the [release rule](android-releases.md#public-interface) both apps' update checks follow, and each app's platform holds its startup. The platform holds no log interface: every module and platform project depends on the [Serilog](https://serilog.net) package and logs through its `ILogger`, as [Logging](logging.md#every-module-logs-through-serilogs-logger) decides. The shared library's platform is one project, `Memoria.ToDo.Shared.Platform`, in `src/Shared/Platform/`.
- **Every module takes the time from .NET's [TimeProvider](https://learn.microsoft.com/en-us/dotnet/api/system.timeprovider)**, which gives the time and timers, and the composition root passes the system's. The shared library has no clock interface of its own. The one exception is the time on a log entry, which Serilog stamps, as [Logging](logging.md#every-module-logs-through-serilogs-logger) says.
- **Every project outside the modules marks its public interface as modules do.** The platform's projects, and each app's projects outside its modules, such as the one with its composition root, keep everything else `internal` and list their public interface in the two public API files.
- **Code shared by two modules moves to the platform**, as the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) requires. Code shared only inside one module stays in that module.
- **Only the composition root names modules.** Each app has one. It creates each module's parts and connects them, and it chooses the implementation of every interface a module or the platform publishes, as [AGENTS.md](../../AGENTS.md#code-design) says. A module wires its own `internal` code itself, as Sync does with its git code.
- **Each app's own implementations of shared interfaces live beside its composition root**, such as its image shrinking for Tasks, because they name a module's interface. The one exception is the Android app's [adapters for Sync](#the-android-apps-adapters-for-sync-have-their-own-project).
- **The git code both apps share lives inside Sync**, the only module that uses git. Sync's project references LibGit2Sharp and SSH.NET, which [How the apps fit together](overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport) picks, and keeps its git code `internal`. Sync's unit tests check its git-free rules and its worker through its internal classes, with a fake of its internal git interface; tests that run real git are integration tests. How two versions of a task merge belongs to Tasks, which doesn't touch git, so those rules keep unit tests.

### The Android app's adapters for Sync have their own project

The Android app's Keystore key and its libgit2 files sit in one project, `Memoria.ToDo.Android.SyncAdapters`, in `src/Android/SyncAdapters/`, not beside its composition root, so the Android test app can check them on an emulator. You chose this on November 28, 2026, as [Configure](android/configure.md#the-key-is-made-inside-the-android-keystore-and-never-leaves-it) records.

- **It isn't a module**, so the [module map](#module-map) has no row for it. It has no screen and no capability of its own: it implements Sync's key store on Android's Keystore, and carries the [libgit2 files](technology-stack.md#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed).
- **It may use Sync and the platforms**, through their public interfaces.
- **Only the Android composition root and the Android test app use it.** No module may.
- Decided by the session, each a decision to confirm:
  - **It builds only for Android**, like the composition root, since all its code calls Android. So the [Android test project](technology-stack.md#each-part-keeps-its-tests-in-one-test-project) references it only in its Android build, and its tests are integration tests on an emulator.
  - **The [architecture tests](technology-stack.md#architecture-tests-check-the-module-map) know it by its name**, as they know each platform and composition root, and check its references by the rules above.

### The desktop app's MCP bridge has its own project

The desktop app's [MCP bridge](desktop/mcp-server.md#an-assistant-reaches-it-through-a-pipe-and-a-bridge-the-app-provides) and the code that derives the MCP pipe name and the one-instance signal name from the app's name sit in one project, `Memoria.ToDo.Desktop.McpBridge`, in `src/Desktop/McpBridge/`, so it compiles as a standalone NativeAOT executable outside Velopack's install folder while sharing those names with the desktop composition root. The user decided this.

- **It isn't a module**, so the [module map](#module-map) has no row for it. It has no screen and no capability of its own for other modules to use.
- **It references no other project.** It reads the app's name from its own build's `Product` property, as the desktop platform's `AppName` does.
- **Only the desktop composition root and the desktop test project use it.** No module may.
- **The [architecture tests](technology-stack.md#architecture-tests-check-the-module-map) know it by its name**, as they know each platform, composition root, and `Memoria.ToDo.Android.SyncAdapters`, and check that it references no other project.

### The file system interface reads and writes whole files

Modules reach files on the device only through the shared platform's file system interface, so their tests run on a fake with no real I/O. It works on whole files by full path, and names no module and no folder of its own.

- **A write replaces the whole file, or leaves the old one whole.** It writes a temporary file beside the target, then replaces the target with it, so a crash or a full disk never leaves half a task file.
- **Each call fails with the system's exception**, such as an `IOException`, and never returns a fallback. Only a missing file or folder is quietly fine: reading a missing file, or a file in a missing folder, fails with `FileNotFoundException`, but deleting a missing file or folder, or listing a missing folder, does nothing. A path of the wrong kind, such as listing a file or deleting a folder as a file, fails with an `IOException`, and so does any access failure.
- **Both apps implement it with the shared platform's `LocalFileSystem`**, as the user decided for [Android delivery step 3](android/README.md#delivery-backlog). Every call but the containment check is plain .NET file code that works the same on Windows and Android: the write through a temporary file, and the mapping of each failure. Only the containment check differs, since each system resolves its own aliases: Windows its junctions and short names, Android its links, such as `/data/data/<app>` pointing to `/data/user/0/<app>`. So `LocalFileSystem` asks a small `IDirectoryIdentity` interface for that check. The desktop's composition root passes its Windows check, from `src/Desktop/App/`. The Android platform publishes a create method that returns the Android file system with its own check, so the Android test app, which can't reference the composition root, runs the contract on it.
- **One fake, `FakeFileSystem`, keeps files in memory.** It sits in `Memoria.ToDo.Shared.Fakes`, in `tests/Shared/Fakes/`, as the [technology stack](technology-stack.md#each-port-has-one-hand-written-fake-shared-by-every-test) places fakes.
- **One contract test keeps the fake honest.** Its checks are written once, as an abstract test class beside the fake. The shared platform's tests run them on the fake as unit tests, and the desktop composition root's tests, in `tests/Desktop/Tests/App/`, run them on the Windows implementation as integration tests. So the fake can't drift from the real thing. From [delivery step 3](android/README.md#delivery-backlog), the Android test app runs them on the Android implementation too, as integration tests in an Android-only file, so they run only on an emulator.

The shared platform and the Android platform publish these declarations for it:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// How one system tells whether a folder is another or lies inside it, resolving its own aliases.
/// Each app implements it beside its composition root, or in its platform when its tests need it.
public interface IDirectoryIdentity
{
    /// The containment check of IFileSystem.IsSameOrDescendantDirectory, with the same arguments,
    /// results, and failures.
    bool IsSameOrDescendant(string directory, string ancestor);
}

/// Files on this device through .NET's file calls, following IFileSystem's rules.
public sealed class LocalFileSystem : IFileSystem
{
    /// Throws ArgumentNullException when directories is null.
    public LocalFileSystem(IDirectoryIdentity directories);
}
```

```csharp
namespace Memoria.ToDo.Android.Platform;

public static class AndroidFileSystem
{
    /// The file system of this Android device, with Android's containment check.
    public static Memoria.ToDo.Shared.Platform.IFileSystem Create();
}
```

Approved: the [filesystem source contract](../../src/Shared/Platform/IFileSystem.cs) also provides the physical
directory-containment check. Each app resolves its filesystem's aliases; modules never use platform-native APIs
or substitute textual paths for physical containment. The source defines equality, missing suffixes, and failures.
Sync calls this I/O operation only on its owned worker, before effects; creation remains I/O-free.

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// Files on this device, by full path. Each app implements it beside its composition root.
/// Each method fails with the system's exception, such as IOException, and never returns a fallback.
public interface IFileSystem
{
    /// Whether a file exists at path.
    bool FileExists(string path);

    /// The whole file. Throws FileNotFoundException when there's none.
    byte[] ReadFile(string path);

    /// Replaces the whole file, or creates it and its folders. A failure leaves the old file whole.
    void WriteFile(string path, ReadOnlySpan<byte> content);

    /// The full paths of the files directly in folder, in no set order; none when the folder doesn't exist.
    /// Throws IOException when folder is a file.
    IReadOnlyList<string> ListFiles(string folder);

    /// The full paths of the folders directly in folder, in no set order; none when the folder doesn't exist.
    /// Throws IOException when folder is a file.
    IReadOnlyList<string> ListFolders(string folder);

    /// Moves a file, creating the target's folders. Throws IOException when the target exists.
    void MoveFile(string sourcePath, string targetPath);

    /// Deletes a file. Does nothing when there's none; throws IOException when path is a folder.
    void DeleteFile(string path);

    /// Deletes a folder and everything in it. Does nothing when there's none; throws IOException when path is a file.
    void DeleteFolder(string path);
}
```

The user decided that the interface also lists a folder's folders, `ListFolders`, so the desktop's [example writer](desktop/configure.md#cloning-an-empty-repository-adds-examples-on-the-desktop-only) can find any file in the image and contact trees, whose files sit in subfolders. It follows `ListFiles`' rules. The in-memory fake keeps no folders of its own, so it lists a folder that holds a file at any depth, and never an empty one; a real empty folder holds no file either, so no caller can tell them apart by their files.

### The synced repository gives every store one clone, one lock, and one reload

Tasks and [Contacts](contacts.md#contacts-is-a-shared-module-of-its-own) both keep files in the same clone, and Sync updates both. So the shared platform, not Tasks, owns what they share: the selected folder, the lock that runs one change at a time, the reload after a sync, the list of skipped files, and the notice that a local change needs a sync. Each store is a part of the repository; neither knows the other, and Sync knows the repository, not how each store loads.

- **Selecting a folder loads every part, in the order they were added**, under the lock, then raises each part's notices after releasing it. With no folder, each part is empty.
- **A selection changes all or nothing**, the user's choice, since every part's files live in the one clone and change through the one sync, as Tasks' do today. Each part first reads the folder without using it; only when every part read does each make what it read current. A part that fails to read doesn't stop the others from reading; the selection then changes nothing, keeping the old folder, every part as it was, and no notices, and fails with every failure.
- **A store runs each read and write under the lock**, and after a write that Sync should carry, reports a local save, outside the lock.
- **A change that raises notices never runs inside another lock call**, the user's choice: it takes the lock through `LockedChange`, which fails before running when the thread already holds the lock. Otherwise the change would save, then fail to report it, and its notices would run under the lock.
- **Making what a part read current never fails**, the user's choice, so a selection can't change one part and not another. Everything that can fail runs in the read.
- **Every reloaded part raises its notices, even when another part's notices throw.** The failures are kept, after the selection's or update's own.
- **Sync's update keeps today's rules**: it checks the folder is still the selected one before running, runs the update under the lock, reloads every part even when the update fails, raises no local-save notice, and raises the parts' notices after releasing the lock. A failed update and a failed reload are kept together.
- **The desktop reloads a hand edit through the same update**, with a change that does nothing, when a [file in the clone changes](desktop/README.md#the-composition-root-reloads-the-clone-when-a-file-in-it-changes). So the platform gains no reload of its own. The separate [data-type edit trigger](desktop/README.md#hand-edits-to-the-data-type-files-sync-after-30-quiet-seconds) uses Sync's automatic request, not a local-save notice.
- **The skipped files are every part's**, in the order the parts were added, so Sync's status lists Tasks' and Contacts' problems alike.
- **The composition root creates one repository**, gives it to each store and to Sync, and selects the folder through it.

The user confirmed these declarations, and that `ISkippedRepositoryFile` and `NoRepositoryFolderException` move from Tasks into the platform with the same members. Their summaries stop naming tasks and Sync, since the platform names no module:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// One store's files in the clone, as the repository loads them.
public interface IRepositoryPart
{
    /// Reads the folder's files, or nothing for null, without using them, and returns the call that
    /// makes what it read current, or empties the part for null. Both run under the lock and raise
    /// no notice. A failed read leaves the part as it was. The returned call never throws.
    Action Load(string? folder);

    /// Raises the part's change notices. Runs after the lock is released.
    void Loaded();

    /// The files the latest Load skipped.
    IReadOnlyList<ISkippedRepositoryFile> SkippedFiles { get; }
}

/// What a store uses.
public interface IRepositoryAccess
{
    /// The selected folder, or null.
    string? Folder { get; }

    /// Adds a part. Throws InvalidOperationException after the first Select, even one that failed,
    /// and ArgumentException when the part was already added.
    void Add(IRepositoryPart part);

    /// Runs the call under the lock with the selected folder, which may be null. Reentrant on one thread.
    T Locked<T>(Func<string?, T> call);
    void Locked(Action<string?> call);

    /// Runs a change that raises notices under the lock with the selected folder.
    /// Throws InvalidOperationException, before running, when the thread already holds the lock.
    T LockedChange<T>(Func<string?, T> call);
    void LockedChange(Action<string?> call);

    /// Raises LocalSaved on the calling thread, after a change Sync should carry.
    /// Throws InvalidOperationException when called under the lock.
    void ReportLocalSave();
}

/// What Sync uses.
public interface ISyncedRepository
{
    string? Folder { get; }

    /// Throws InvalidOperationException, before update runs, when expectedFolder isn't selected
    /// or when called under the lock.
    /// Reloads every part under the lock, also when update fails, then raises the notices of each part
    /// that reloaded; a part that failed keeps its state and raises none. One failure is thrown as it is;
    /// several make an AggregateException: the update's first, then each part's reload in the order they
    /// were added, then each part's notices in the same order.
    void Update(string expectedFolder, Action update);

    /// Every part's skipped files, in the order the parts were added.
    IReadOnlyList<ISkippedRepositoryFile> SkippedFiles { get; }

    /// Raised after a store's local change, outside the lock.
    event EventHandler? LocalSaved;
}

public sealed class SyncedRepository : IRepositoryAccess, ISyncedRepository
{
    /// Loads every part with the folder, or empties them for null, then raises their notices.
    /// Throws, before loading: ArgumentException for a blank folder; InvalidOperationException under the lock.
    /// Throws the part's exception, or AggregateException when several fail. When the reads succeed,
    /// every part raises its notices; failed notices are thrown the same way, in the order parts were added.
    public void Select(string? folder);
}
```

### Steps that must all run throw their failures together

The synced repository raises every part's notices even when one throws, and [Contacts](contacts.md#failure-modes) and [Tasks](tasks.md#failure-modes) raise their notices and report a local save even when one of them throws. They then throw by one rule, so the user decided it lives in the platform, in one small type they all use:

- **Each step is attempted**, even when an earlier one failed.
- **One failure is thrown as it is**, keeping its stack trace, so a caller catching its type still catches it.
- **Several make an `AggregateException`**, in the order they happened.

These three rules hold for a reload, a Select, and a store's own steps. They don't hold for **a store's notices after a change it saved**: the change's notices, such as `Changed`, and the local save report. There, a caller that catches a write's failure type, such as `IOException`, would read a notice's failure of that type as "not saved", though the change is saved. So the user decided:

- **When only notices failed after a saved change**, the store throws one `NoticeFailedException` holding every failure, even a single one, in the order they happened. Every step is still attempted. A caller catches this one type and knows the change is saved.
- **The typed form, `NoticeFailedException<T>`, adds what was saved**, so a caller with no screen, such as the MCP server or the Local API, can return the saved item and its ID. Tasks throws `NoticeFailedException<TaskItem>`, and Contacts `NoticeFailedException<Contact>`. Windows catch the base type.
- **A reload keeps the rules above**: no caller saved anything, so the [synced repository](#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) throws its parts' notice failures as before, and a store's notices after a reload never throw `NoticeFailedException`.

Proposed, each a decision to confirm:

- **A store whose own step failed partway, and then notices failed too, throws an `AggregateException` as before**, its own failure first, such as Tasks' delete whose images couldn't be removed, or Contacts' [partial renumber](contacts.md#groups-keep-the-order-of-their-positions). The change is then only partly done, which windows already say for an `AggregateException`. `NoticeFailedException` means only: the change was fully saved.
- **`NoticeFailedException` derives from `Exception`, not from `AggregateException`**, so no existing catch of an `AggregateException` takes it by mistake.
- **Its message is "A notice failed after the change was saved: "** followed by the first failure's message. The words a screen shows have their home in the shared platform's [store failures](#both-apps-word-and-log-a-failed-store-call-the-same-way).
- **`Saved` is null when the change saves no item**: Tasks' settings, tag colors, tag order, and delete; Contacts' delete, group move, and template move.
- **Both types and the new `FailureList` member live in the platform**, beside `FailureList`, in `src/Shared/Platform/`.
- **`ToString()` holds every failure in full, in order**, as `AggregateException`'s does. The log writes an exception through its text, and `Exception`'s own `ToString()` renders only `InnerException`, the first failure, so the later ones would be lost.

The user decided this declaration:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// Collects the failures of steps that must all run, then throws them together.
public sealed class FailureList
{
    /// Runs the step, and keeps its exception instead of throwing it.
    public void Attempt(Action step);

    /// Keeps a failure caught elsewhere. Throws ArgumentNullException for null.
    public void Add(Exception failure);

    /// Does nothing when no failure was kept. Throws the one failure as it is, keeping its stack trace,
    /// or an AggregateException with every failure, in the order they were kept.
    public void ThrowIfAny();

    /// For a store's notices after a change it saved. Does nothing when no failure was kept. Otherwise throws
    /// NoticeFailedException<T> with saved and every failure, in the order they were kept, even when there is one.
    public void ThrowIfAnyAfterSave<T>(T? saved) where T : class;
}

/// A store saved a change, and then one or more of its notices, or its local save report, failed.
/// The change stays saved.
public class NoticeFailedException : Exception
{
    /// Throws ArgumentNullException for null failures, and ArgumentException when failures is empty
    /// or holds null. InnerException is the first failure.
    public NoticeFailedException(IReadOnlyList<Exception> failures);

    /// Every failure, in the order they happened. Never empty.
    public IReadOnlyList<Exception> InnerExceptions { get; }

    /// This exception's text, then every failure's full text, its stack trace included, in order,
    /// as AggregateException's ToString does.
    public override string ToString();
}

/// NoticeFailedException with what the change saved.
public sealed class NoticeFailedException<T> : NoticeFailedException where T : class
{
    /// Throws as the base constructor does.
    public NoticeFailedException(T? saved, IReadOnlyList<Exception> failures);

    /// The item as saved, or null when the change saves no item.
    public T? Saved { get; }
}
```

The `ThrowIfAnyAfterSave` member is proposed, a decision to confirm. The two exception types are the user's decision; their members are proposed, a decision to confirm.

### Both apps word and log a failed store call the same way

The phone's Add [handles failures as the desktop does](android/task-editor.md#failure-modes), so the user decided on 2026-11-28 that the way a window runs a store call and words its failures moves from the desktop platform into the shared platform, where both apps reach it. The desktop's behavior doesn't change. The words for a failed task save and an unreadable draft move to [Tasks](tasks.md#both-apps-add-show-the-same-words-for-a-failed-save-and-an-unreadable-draft), since the platform can't name Tasks' exceptions.

- **`Run` runs a store call and reports what it threw.** A failure the caller's `messageOf` words is logged at Error and reported, and the call counts as failed. A `NoticeFailedException` means the change was saved: it's logged at Error, reported with `NoticeFailed`'s words, and the call counts as done. Any other failure passes on, unlogged, since whoever ends it logs it.
- **No shared words for a missing repository folder.** Only the desktop lets the user choose a folder, so it adds its own words, checked first, as its [store failures](desktop/README.md#the-message-line-and-store-failures-serve-every-window-that-shows-them) say. The phone's clone is always there, as its [composition root](android/platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) makes sure, so there a `NoRepositoryFolderException` passes on like any failure nobody expects.

The user decided this declaration, in `src/Shared/Platform/`:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// The words for failures any store call can throw, and a way to run a call that reports them.
public static class StoreFailures
{
    /// The failure's own message for IOException, UnauthorizedAccessException, InvalidDataException,
    /// and ArgumentException; null for any other failure, NoRepositoryFolderException included.
    public static string? MessageOf(Exception failure);

    /// "Saved, but the app couldn't finish updating: " followed by the message of the first failure inside
    /// failure. Throws ArgumentNullException for a null failure.
    public static string NoticeFailed(NoticeFailedException failure);

    /// "The change may be only partly saved: " followed by the message of the first failure inside failure,
    /// or by failure's own message when it holds none. Throws ArgumentNullException for a null failure.
    public static string Incomplete(AggregateException failure);

    /// Runs the call and returns true. When it throws a failure messageOf gives a message for, logs the failure
    /// at Error, passes the message to report and returns false. When it throws NoticeFailedException, logs it
    /// at Error, passes NoticeFailed's message to report and returns true, without asking messageOf. Any other
    /// failure passes on, unlogged. Throws ArgumentNullException for a null argument.
    public static bool Run(Action call, Func<Exception, string?> messageOf, Action<string> report, Serilog.ILogger logger);
}
```

### Stores share one JSON style and one set of file rules

Tasks and [Contacts](contacts.md#contacts-is-a-shared-module-of-its-own) write their files the same way and skip the same bad files, so those rules live in the shared platform, and each store uses them. The user decided to move them out of Tasks, with Tasks moved onto them and no change in its behavior:

- **One JSON style.** Every file Tasks and Contacts write in the clone uses two-space indents, `\n` line breaks, characters outside ASCII as they are, UTF-8 with no byte-order mark, and no line break at the end. So one change shows as a few changed lines in git. The user decided the rule covers only the stores' files: other files on the device, such as Sync's [known-hosts file](sync.md#device-metadata-has-one-owner-and-never-travels-in-task-commits) and the [Windows key file](sync.md#the-windows-key-file-is-encrypted-and-only-the-users-account-unlocks-it), keep their own format. The user decided Tasks' [draft](tasks.md#a-draft-waits-on-this-device-until-its-saved), a store file kept on the device, uses the style too. Bytes that aren't valid JSON make a file unreadable.
- **One version rule.** A versioned file's `version` is a whole number from 1. A newer app reads every older version. A version newer than the app reads makes the file unreadable, and it needs a newer app. A missing version, or any other value, makes it unreadable.
- **One skip rule.** A store skips a file that's there but can't be read: its parse fails, or reading it fails with an I/O or access error. It leaves the file unchanged and lists it in its skipped files, with the failure's message and whether it needs a newer app. A missing file isn't skipped; each store decides what a missing file means.
- **One relative-path rule.** A path relative to the clone uses `/`, is never rooted, and has no `.` or `..` part. Each store's file rules reject any other path with `ArgumentException`, before looking at any bytes.

Two implementation choices follow from the first bullet. .NET's built-in relaxed JSON encoder writes emoji and other characters beyond the Basic Multilingual Plane as `\u` escapes, so the platform uses its own small encoder to keep them as they are, which needs `AllowUnsafeBlocks` in the platform project. And parsing checks that the bytes are valid UTF-8 first, because .NET's parser accepts some invalid bytes inside strings. Decisions to confirm.

Proposed, a decision to confirm: **parsing also rejects text that doesn't decode**, with `InvalidDataException`, as it rejects bytes that aren't JSON. A string value or a property name, at any depth, whose escapes make invalid text, such as a lone surrogate `"\uD800"`, makes the file unreadable; an escaped surrogate pair, such as `"\uD83D\uDE00"`, is valid. .NET's parser accepts such a file, and reading the string later throws `InvalidOperationException`, which the skip rule above doesn't cover, so one bad file would stop a whole load. Every store reads through `JsonFile.Parse`, so this one check makes Tasks and Contacts skip and report such a file, and their merges reject such a side as unreadable.

The user confirmed these declarations, and the platform implements them:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// The JSON style of every store file the apps write, and the rules for reading one.
public static class JsonFile
{
    /// The bytes of the one JSON value write writes: two-space indents, "\n" line breaks, characters outside
    /// ASCII as they are, UTF-8 with no byte-order mark, and no line break at the end.
    /// Throws InvalidOperationException when write writes no value, or leaves it unfinished.
    public static byte[] Write(Action<Utf8JsonWriter> write);

    /// The parsed JSON value, of any kind. Throws InvalidDataException when bytes aren't valid JSON,
    /// or a string value or property name in it doesn't decode to valid text.
    public static JsonDocument Parse(byte[] bytes);

    /// The object's "version": a whole number from 1 to newest. Throws InvalidDataException when file isn't
    /// an object, or its version is missing, not a whole number, or below 1; and when the version is above
    /// newest, which SkippedFile.Of then reports as needing a newer app.
    public static int RequireVersion(JsonElement file, int newest);
}

/// What reading one file found. Failure is set when the file is there but can't be read.
public sealed record FileLoad<T>(T Value, bool Present, InvalidDataException? Failure)
{
    /// Reads and parses the file, and never throws for a bad file. A missing file gives absent, not Present.
    /// A failure SkippedFile.Skips gives absent, Present, and the Failure: parse's InvalidDataException as it is,
    /// or an InvalidDataException with the same message around any other. Other exceptions pass through.
    public static FileLoad<T> Read(IFileSystem files, string path, Func<byte[], T> parse, T absent);

    /// The value. Throws InvalidDataException around Failure when the file can't be read.
    public T Require();
}

/// How a store skips a file it can't read: it leaves the file unchanged and reports it.
public static class SkippedFile
{
    /// Whether a failure to read or parse a file that's there means the store skips the file:
    /// InvalidDataException, IOException, or UnauthorizedAccessException.
    public static bool Skips(Exception failure);

    /// The report for the skipped file at relativePath: the failure's message as the reason, and RequiresUpdate
    /// true when the failure is JsonFile.RequireVersion finding a version above newest.
    public static ISkippedRepositoryFile Of(string relativePath, Exception failure);
}

/// A path relative to the clone, as Git names it.
public static class RepositoryPath
{
    /// The path's parts, split at '/'. Throws ArgumentNullException for null, and ArgumentException when the
    /// path is rooted, such as "/a", "\a", "C:/a", or anything this system counts as rooted, or has a "." or ".." part.
    public static IReadOnlyList<string> Split(string relativePath);
}
```

### A call that needs a skipped file throws one type

Tasks and Contacts each refuse some calls when a file the call needs was skipped at the latest load. The user decided that the store that owns the file decides this and says so with a typed exception, so a caller such as the [local API](local-api-contract.md#each-failure-maps-to-one-grpc-status) never matches file paths or messages. Both stores need the same type, so it lives in the platform:

- **It names the skipped file** with the report the store's skipped files list, so its path and reason match the sync status.
- **It's thrown before anything is written**, so the call changes nothing.
- **It's an `InvalidOperationException`**, so a caller that already catches that type keeps working.

Proposed, a decision to confirm: this declaration.

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// A call needs a store file that was skipped at the latest load, so it changed nothing.
/// The message names the file's relative path and the reason it was skipped.
public sealed class SkippedFileException : InvalidOperationException
{
    /// Throws ArgumentNullException for null.
    public SkippedFileException(ISkippedRepositoryFile file);

    /// The skipped file, as the store's skipped files list it.
    public ISkippedRepositoryFile File { get; }
}
```

### A contact address has one home

A mention's link address names a contact by its alias, as `contact:<alias>`, since the user decided on December 3, 2026 that the alias is a contact's [one identity](contacts.md#a-required-alias-names-each-contact-and-never-changes). [Contacts](contacts.md#a-mention-is-a-link-that-names-its-contact-and-its-template) makes and reads it, and [Rendering](rendering.md#a-mention-shows-on-a-colored-background) recognizes it, so its format lives in the shared platform. The format itself doesn't change. Proposed, a decision to confirm: the parameter and the reader are renamed for the alias, as below; the user confirmed the earlier declaration, `Of(string id)` and `IdOf`:

```csharp
namespace Memoria.ToDo.Shared.Platform;

public static class ContactAddress
{
    /// "contact:" followed by the alias. Throws ArgumentException for an empty alias.
    public static string Of(string alias);

    /// The alias in a contact address, or null when the address isn't one.
    public static string? AliasOf(string address);
}
```

### A color's markers have one home

Colored text is a color's name after a colon, and its text in parentheses, such as `:red(urgent)`. [Rendering](rendering.md#raw-html-shows-as-text-and-redtext-colors-text) reads it, and Editing's [color command](editing.md#formatting-commands-wrap-the-selection) writes it, so the characters that mark it live in the shared platform. The user decided this on December 4, 2026, as the second use of the form. Rendering keeps the rules for reading it, such as which names count and how parentheses balance; this class holds only the characters, and builds an opening marker.

The older form, `:red[urgent]`, is still read and never written, so its two characters are here too, for Rendering's reader and for the color command, which recognizes it. Decided by the session, a decision to confirm: this shape. It's a pure class: no I/O, no state, and no logging.

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// The characters that mark colored text: a colon, a color's name, then its text in parentheses, as in
/// ":red(urgent)". The older bracket form, ":red[urgent]", is still read, and never written.
public static class ColorMarkers
{
    public const char Colon = ':';
    public const char Open = '(';
    public const char Close = ')';
    public const char OldOpen = '[';
    public const char OldClose = ']';

    /// Whether c may be part of a color's name: a lowercase ASCII letter, a to z.
    public static bool IsNameCharacter(char c);

    /// The marker that opens a color: ":" + name + "(". Throws ArgumentNullException for a null name, and
    /// ArgumentException when name is empty or holds a character IsNameCharacter refuses.
    public static string OpenFor(string name);
}
```

The other homes considered are in [Rendering's Ruled out](rendering.md#ruled-out).

### An on-or-off setting file keeps one switch on this device

Decided: Updates' [Auto update](desktop/updates.md#auto-update-updates-each-night-once-no-window-is-open), the [MCP server's switch](desktop/mcp-server.md#a-switch-in-configure-turns-it-off-on-this-device), [Keep awake](desktop/keep-awake.md), and the Android app's [swipe direction](android/configure.md#each-setting-has-one-owner) keep their value by one rule, so the rule lives in the shared platform, in one class they all use, as the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) requires. You chose on November 28, 2026 to move it there from the desktop's platform, with its behavior unchanged, for the Android app's second use. Each caller keeps its own file name, its default, and the name its messages use; the class knows neither module nor folder.

- **The file holds `on` or `off`** as UTF-8 text, with no byte-order mark and no line break. Reading ignores whitespace around the word.
- **A missing file gives the caller's default**, with no failure.
- **A file that can't be read, or holds anything else, counts as off.** Read returns the reason, which starts with the caller's name for the file, and logs it at Warning through the caller's logger. So a damaged file never turns a switch on.
- **Write replaces the whole file** through the [file system interface](#the-file-system-interface-reads-and-writes-whole-files), and fails with its exception, keeping the old file. The class logs no write; each module logs its switch turned on or off, as [Logging](logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) lists.
- **Making it checks its arguments and does no I/O.**
- **It's a platform class, not an interface**, as the other parts are: one implementation, and tests run it on the shared `FakeFileSystem`, so its tests are unit tests. Each caller's tests keep checking its own file name and default.

Proposed, a decision to confirm: this shape, with `path` the full path the caller builds from the device folder. Only its namespace changed in the move:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// One switch kept in a file on this device as "on" or "off".
public sealed class OnOffSettingFile
{
    /// path is the file's full path. whenMissing is the value when there's no file. name names the file
    /// in failures and log entries, such as "Auto update's file". Does no I/O.
    /// Throws ArgumentNullException for a null argument, and ArgumentException when path isn't fully
    /// qualified or name is empty.
    public OnOffSettingFile(IFileSystem files, string path, bool whenMissing, string name, Serilog.ILogger logger);

    /// The saved value, and a null Failure. whenMissing when there's no file. Off, with Failure saying why,
    /// when the file can't be read (IOException or UnauthorizedAccessException) or holds something other
    /// than on or off; logs that at Warning. Other exceptions pass through.
    public (bool On, string? Failure) Read();

    /// Saves the value. Fails with the file system's exception, keeping the old file.
    public void Write(bool on);
}
```

Three options were ruled out:

- **Each module keeps its own copy**: the same rule in several places, which the no-duplication rule forbids.
- **Each module's class stays, and only the parsing moves to the platform**: the read, its failure text, and its log entry would still be written twice.
- **The Android app keeps its swipe direction in Android's SharedPreferences**, as [Configure](android/configure.md#ruled-out) says.

### One pending Undo waits 10 seconds at a time

Both apps' Task Views show an Undo bar after a delete or a discarded edit: the [desktop's](desktop/task-list.md#keys-and-the-mouse-reorder-resolve-and-delete) and [Android's](android/task-list.md#swipes-resolve-and-delete-and-a-drag-moves-a-task). What's pending, and when it finishes, is one rule, so the class that keeps it lives in the shared platform. You chose on November 28, 2026 to move it there from the desktop's Task list, with its behavior unchanged.

- **One thing is pending at a time.** Starting a new one finishes the earlier one first, for good.
- **It finishes on its own after 10 seconds**, or when its caller finishes it, such as when Task View closes. Undo brings it back instead.
- **It knows which task it's about**, so a caller can finish it only when it's about a given task, and leave any other pending.
- **Its timer fires on any thread**, so it finishes through the `post` its caller gives, which runs the action on the screen's thread. A timer from a replaced or finished one does nothing.
- **It logs nothing itself**: each caller logs what it starts, finishes, and undoes.

Proposed, a decision to confirm: this declaration, moved unchanged from the desktop's internal class:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// The one thing the Undo bar can undo at a time.
public sealed class PendingUndo : System.IDisposable
{
    /// time times the 10 seconds; post runs an action on the screen's thread; changed is called after
    /// each change, so the bar shows or hides.
    public PendingUndo(System.TimeProvider time, System.Action<System.Action> post, System.Action changed);

    /// Whether something can be undone now, so the bar shows.
    public bool IsPending { get; }

    /// What the bar says is undoable.
    public string Label { get; }

    /// The task the pending one is about, or null when none is pending.
    public string? TaskId { get; }

    /// Finishes the pending one, then makes this one, about the task taskId, the pending one.
    /// commit finishes it for good; undo brings it back.
    public void Start(string label, string taskId, System.Action commit, System.Action undo);

    /// Brings the pending one back. Does nothing when none is pending.
    public void Undo();

    /// Finishes the pending one for good when it's about taskId; leaves any other one pending.
    public void CommitIfFor(string taskId);

    /// Finishes the pending one for good. Does nothing when none is pending.
    public void Commit();

    /// Stops the timer and drops the pending one without finishing it.
    public void Dispose();
}
```

### One section of a settings screen is open at a time

Both apps' Configure screens show their settings in sections, one open at a time: the [desktop's](desktop/configure.md#the-window-shows-its-settings-in-labeled-sections) and [Android's](android/configure.md#the-screen-groups-its-settings-in-three-sections-one-open-at-a-time). That rule lives in one class in the shared platform. You chose on November 30, 2026 to move it there from the desktop's Configure, with its behavior and tests unchanged, for the Android app's second use.

- **Exactly one section is always open**, the first at first.
- **Selecting the open section changes nothing**, and no section can be closed on its own. Selecting another opens it and closes the open one.
- **It logs nothing itself**: each Configure logs the section it opens and why.

Proposed, a decision to confirm: this declaration, moved unchanged from the desktop's internal class:

```csharp
namespace Memoria.ToDo.Shared.Platform;

/// Which of a fixed number of sections is open: exactly one always is, the first at first. Selecting the
/// open one changes nothing, and no section can be closed on its own.
public sealed class AccordionState
{
    /// Throws ArgumentOutOfRangeException when count is less than 1.
    public AccordionState(int count);

    /// The index of the open section.
    public int Open { get; }

    /// Opens the section and closes the open one. Returns false, changing nothing, when it's the open one.
    /// Throws ArgumentOutOfRangeException for an index outside the sections.
    public bool Select(int index);
}
```

One option was ruled out: **Android's Configure keeps its own class**, which gives the rule two homes, as [Configure](android/configure.md#ruled-out) says.

### Modules depend only on what the map allows

- **A module uses the platform and the modules the [map](#module-map) lists for it**, only through their public interfaces. A module in one app never uses a module in the other app.
- **Dependencies never form a cycle.**
- **Core rules own the interfaces they need.** Code for I/O, frameworks, and external services implements those interfaces; core rules never depend on it. This holds inside one module too: Sync's rules reach git only through an `internal` interface Sync owns, and only Sync's git code uses LibGit2Sharp and SSH.NET.

### What a change may touch

Who decides a change depends on what it touches:

| A change touches | Kind | Who decides |
| --- | --- | --- |
| One module's private code and its tests | Implementation | The agents; the reviewer checks it |
| The composition root, or the implementations of shared interfaces beside it | Implementation | The agents; the reviewer checks it |
| The platform, any module's public interface, or the module map | Architecture | You, through [Changing the design](../contributing/process.md#changing-the-design) |

### Module map

The four tables below list each part's modules, their design files, and the modules each may use. Adding, removing, or changing a row is an architecture change. An [architecture test](technology-stack.md#architecture-tests-check-the-module-map) reads the "May use" columns, so a change to the tables' format needs a change to that test. Each module's design file comes from its row in the [design backlog](README.md#design-backlog).

The shared library has five modules:

| Module | What it does | Design file | May use |
| --- | --- | --- | --- |
| Tasks | Task files and their format, the in-memory list, every task operation, tags and search, task links, how two versions of a task merge, images and their shrinking, this device's draft of a new task, [shared settings](../../src/Shared/Tasks/ISharedTaskSettings.cs), and [each tag's color](tasks.md#each-tags-color-is-kept-in-one-synced-file) and [place in the tags' order](tasks.md#each-tags-place-orders-both-apps-tag-groups) | [Tasks](tasks.md) | None |
| Contacts | Contact files, their data types and mention templates, relations, search, saving, the group order, how two versions merge, mentions' stored form and live text, the "@" lists' choices, and search words that name a contact | [Contacts](contacts.md) | Rendering |
| Sync | Commit, fetch, merge, and push in the background through its own git code on LibGit2Sharp and SSH.NET, the device's repository settings, SSH key, and known host keys, and the [helpers both apps use](sync.md#both-apps-use-four-helpers-sync-publishes) for the saved clone, the status words, and a screen's sync requests | [Sync through git](sync.md) | Tasks, Contacts |
| Editing | Formatting, snippet, and list commands on plain text and a selection, and the snippet picker's and mention list's rules | [Editing](editing.md) | Rendering |
| Rendering | Markdown to an HTML page for the web view and to styled text for titles and the editor, the color palette, the 30 tag colors and each tag's default color, the text look of headings, links, mentions, code, and italic text, and which links may open in the browser | [Rendering](rendering.md) | None |

The desktop app has ten modules of its own:

| Module | What it does | Design file | May use |
| --- | --- | --- | --- |
| Shell | The tray icon and its menu, the four global shortcuts, one running instance, what each start shows, starting and stopping Updates, the Local API, the MCP server, and Keep awake, and sync status | [Shell](desktop/shell.md) | Task editor, Task list, Contact list, Configure, Sync, Updates, Logs, Local API, MCP server, Keep awake |
| Task editor | The Add window, and the title editor, description editor, tag control, and tag badges Task View uses, with the "@" list and mention chips, and the "@" list for a plain text box that Task View's search box uses | [Task editor](desktop/task-editor.md) | Tasks, Contacts, Editing, Rendering, Updates, Contact list, Formatted view |
| Task list | Task View: open tasks grouped by tag, in groups the user orders by dragging and that collapse, with a line showing where a drag lands, beside the selected task's description, edited there, with colored tags that change without Edit, titles edited in place, mentions with their contacts' current details, search, resolving, deleting, resolved tasks, its saved size, place, and split, and the Sync button, the Prevent screen saver icon, and the version in the status bar | [Task list](desktop/task-list.md) | Tasks, Contacts, Rendering, Task editor, Formatted view, Sync, Updates, Contact list, Keep awake |
| Contact list | The Contacts window: contacts grouped by file, in groups the user orders by dragging, beside the selected contact's details, with search, editing, adding, and deleting; and the contact card a mention shows | [Contact list](desktop/contact-list.md) | Contacts, Rendering |
| Configure | The four global shortcuts, the deletion delay, and whether mention cards open on hover, which every device shares; the Close window and Save shortcuts; starting with Windows; Prevent screen saver; AI assistant access and its connection examples; Sync's settings and status; and [empty-clone examples](desktop/configure.md#cloning-an-empty-repository-adds-examples-on-the-desktop-only) | [Configure](desktop/configure.md) | Tasks, Rendering, Sync, Updates, MCP server, Keep awake |
| Formatted view | A task's title and description as a reader sees them, with no Markdown characters, and opening their web links in the default browser | [Formatted view](desktop/formatted-view.md) | Rendering |
| Updates | Checking for a new version, on its schedule and when the user asks, the status bar Add and Task View share, the update card's state, What is new, Auto update, and restarting the app into the new version | [Updates](desktop/updates.md) | Formatted view |
| Logs | The Logs window: the app's log entries, newest first, with filters by time, severity, and component, and a quick search; and the one log filter the window and the MCP server share | [Logs](desktop/logs.md) | None |
| MCP server | Lets an AI assistant on this PC do the user's task, contact, sync, and settings operations through the Model Context Protocol while the app runs, over a named pipe only this user can reach | [MCP server](desktop/mcp-server.md) | Tasks, Contacts, Sync, Updates, Logs |
| Local API | The gRPC server on a named pipe that lets your own programs on this PC reach tasks, contacts, sync, and shared settings | [Local API](local-api.md) | Tasks, Contacts, Sync, Rendering, Contract |
| Keep awake | Prevent screen saver: keeping the screen on while the app runs and the setting is on, pausing while the PC is locked, and the state the status bar shows | [Keep awake](desktop/keep-awake.md) | None |

Proposed, each a decision to confirm:

- Shell may use Sync, so the tray shows sync status without going through Configure.
- The Task list may use Sync, for its Sync button and the sync when Task View opens.

The user decided that [Contacts](contacts.md) is a shared module of its own, that the desktop has a Contacts window with a fourth global shortcut, and that the Android Task editor and Task list mention contacts too. Proposed, a decision to confirm: the desktop module keeps the name Contact list, beside the shared Contacts, as the Task list sits beside Tasks; it uses Contacts, and Rendering only for the contact card's heading color, as below, since its split panes, search band, and drag come from the desktop platform.

The user decided that the [Logs window](desktop/logs.md) is a desktop module of its own, which uses no module, and that Shell may use it, for its tray item. The user also decided that its [log filter](desktop/logs.md#one-filter-decides-which-entries-match) is public, so the MCP server, which may already use Logs, filters the log by the same rules.

The user decided that the [MCP server](desktop/mcp-server.md) is a desktop module of its own, which Shell starts and stops, and which uses the modules whose operations it offers. The user also decided that Configure may use it, for the AI assistant access switch; and Start with Windows moves from Configure to the [desktop platform](desktop/README.md#start-with-windows-is-a-port-the-platform-publishes), so the MCP server uses it without using Configure. The MCP server uses no window module, so no loop forms.

The user decided that the Task editor and the Task list may use the Contact list, for the [contact card](desktop/contact-list.md#a-contact-card-shows-a-mentioned-contacts-details) a mention shows while the pointer rests on it. The Contact list uses no desktop module, so no loop forms. The other homes considered are in the [Contact list's Ruled out](desktop/contact-list.md#ruled-out).

The user decided that the Task editor may use the Formatted view, only for its [mention chip](desktop/formatted-view.md#public-interface), so the "@" list and the editor show a mention's Markdown as a title does. The Formatted view uses only Rendering, so no loop forms. The other homes considered are in the [Task editor's Ruled out](desktop/task-editor.md#ruled-out).

The user decided that the contact card's heading shows in Rendering's heading color. Proposed, a decision to confirm: so the Contact list may use Rendering, for its text look. Rendering uses no module, so no loop forms.

The user decided that Contacts may use Rendering, so the [mention rules both apps share](contacts.md#both-apps-share-their-mention-rules-through-contacts) live with the data they're about, as the [Android Task editor](android/task-editor.md#both-apps-share-the-mention-rules-through-contacts-and-rendering) says. Rendering uses no module, so no loop forms; Sync, which uses Contacts, then builds with Rendering too.

The user decided on December 4, 2026 that Editing may use Rendering, only for [`ColorText.Escaped`](rendering.md#public-interface), so the color command escapes exactly the parentheses Rendering's reader counts. Rendering uses no module, so no loop forms. The other homes considered are in [Editing's Ruled out](editing.md#ruled-out).

The user decided the [Local API](local-api.md#the-contract-and-clients-form-a-part-of-their-own) module: Shell may use it, only to start and stop it, and it may use Rendering for the tag color names. Its project, `Memoria.ToDo.Desktop.LocalAPI`, is named from its row by the naming rules.

The user decided that [Keep awake](desktop/keep-awake.md) is a desktop module of its own, which uses no module. Shell may use it, only to start and stop it; Configure may use it, for the Prevent screen saver setting; and the Task list may use it, for the status bar's icon. Its project, `Memoria.ToDo.Desktop.KeepAwake`, is named from its row by the naming rules. It uses no window module, so no loop forms. Until the project exists, the architecture test finds no project for the row, which it allows.

The user also decided a fourth part, **Api**, beside the shared library and the two apps. Its contract, `Memoria.ToDo.Api.Contract`, uses no module; its .NET client, `Memoria.ToDo.Api.Client`, may use only the contract; and the Local API may use the contract too. No other app module may use either. The Node.js client sits in the part too, outside the .NET build and the map.

The Api part has two modules:

| Module | What it does | Design file | May use |
| --- | --- | --- | --- |
| Contract | The `.proto` files of the local API's version 1, and the C# generated from them | [What programs can call](local-api-contract.md) | None |
| Client | The .NET client, `MemoriaClient.Connect`, which hides the pipe | [Local API](local-api.md#the-contract-and-clients-form-a-part-of-their-own) | Contract |

The Android app has four modules with the same names as the desktop app's first four, separate from them:

| Module | What it does | Design file | May use |
| --- | --- | --- | --- |
| Shell | Where the app icon, the app shortcut, and the home-screen widget lead; sync when the app opens and in the background; updates; and the theme | [Shell](android/shell.md) | Task editor, Task list, Configure, Sync |
| Task editor | The full-screen Add screen with its toolbar and tag chips, the "@" list and mention chips, which also edits a task from Task View, and the "@" list for a plain text field that Task View's search box uses | [Task editor](android/task-editor.md) | Tasks, Contacts, Editing, Rendering |
| Task list | Task View: open tasks grouped by their first tag in the tags' order, in groups that collapse, each on a card, expanded in place, with swipes that show their action, reordering within a group, search, resolved tasks, selectable text, mentions with their contacts' current details and a card on a long press, the floating Add button, and the top tasks the widget shows | [Task list](android/task-list.md) | Tasks, Contacts, Rendering, Task editor, Sync |
| Configure | The phone's key and repository, the shared deletion delay, the swipe direction, and Sync's status | [Configure](android/configure.md) | Tasks, Sync |

The Android app's [adapters for Sync](#the-android-apps-adapters-for-sync-have-their-own-project) have a project of their own, but aren't a module, so they have no row.

Proposed, each a decision to confirm:

- On Android, Shell may use Sync, for the sync when the app opens and the background sync.
- On Android, the Task list may use Sync, for its sync status line.

## Public interface

None. This page sets rules and the module map, not a module; each module's design file states its own public interface. The shared platform's declarations are [above](#the-platform-serves-every-module-and-knows-none).

## Failure modes

- **A public declaration missing from the public API files**: the build fails and names the declaration.
- **A dependency the map doesn't allow**: it needs a new project reference, so the reviewer agent finds it when checking containment, and you see it in the project file, which is part of the [review surface](../../AGENTS.md#contributions).

## Ruled out

The options below were considered and rejected, grouped by the decision they belong to.

- How a module marks its public interface:
  - **Module folders inside three projects, with a `Public` folder checked by architecture tests** such as [NetArchTest](https://github.com/BenMorris/NetArchTest): `internal` can't separate modules inside one project, so the boundary would hold only where the tests cover it.
- The first modules:
  - **A finer split**, with Images and Shared settings as modules of their own, and adding a task apart from editing one: more interfaces and projects, though images and the delay change with task files anyway.
  - **A coarser split**, with one shared Core module and one screens module per app: a change to sync and a change to editing commands would touch the same module, so a mistake could spread across capabilities.
  - **One module per screen capability, with one project in each app**: one design file would describe two platforms' screens, which change for different reasons.
- Where the git code both apps share lives:
  - **Its own project beside Sync, which each app's composition root creates and hands to Sync through a git interface Sync publishes**: one more project, a git interface in Sync's public interface to review, and a new kind of project in these rules.
  - **A general git interface and its implementation in the shared platform**: only Sync uses git, and code used by one module stays in that module. Sync would use an interface it doesn't own, and every git change, even a private one, would become a platform change, which is architecture.
- Who chooses the code inside a module:
  - **The composition root chooses every concrete implementation, with an exception in AGENTS.md for each module that picks its own, recorded on this page**: AGENTS.md, which loads into every session, would grow with each exception. Limiting the rule to published interfaces needs no list.
- Where the file system interface and the time come from:
  - **Tasks publishes the file system interface, and the shared library gets a platform project only when a second module reads files**: that second module would move the interface out of Tasks' public interface.
  - **A clock interface of ours, such as one Tasks publishes beside the file system interface**: it would repeat TimeProvider, and one app would get the time two ways.
- How the file system interface reads and writes:
  - **Streams instead of whole files**: the fake gets harder to write, and a caller could leave a file half written.
  - **The [System.IO.Abstractions](https://github.com/TestableIO/System.IO.Abstractions) package**: a new dependency with a far larger surface than the seven calls Tasks needs.
- How the desktop's example writer finds files in subfolders:
  - **A narrower `HasAnyFile(folder)`**: it can't name the file it found, which the writer's Debug entry needs.
  - **An App-only port over `System.IO`**: the writer's unit tests would need a second fake that agrees with `FakeFileSystem`, and two interfaces would describe the same files.
- Where the file system code both apps run lives:
  - **Each app compiles one shared source file**, included by path in both apps' projects: no public types change, but the file belongs to no project, so its tests, its public API checks, and [Test selection's](test-selection.md#each-changed-path-selects-tests-by-one-rule) rules would follow it only through the link.
  - **The Android app writes its own**: every rule of the interface would have two homes, which the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) forbids.
- What a selection leaves when one part fails to read:
  - **Switch anyway, and empty the failed part**: the selected folder would change while the desktop puts the old saved path back, so Configure would show one folder and the next start load another.
  - **Undo by loading the old folder again**: it reads twice, and a failed undo leaves parts on different folders.
- Where Contacts gets Tasks' JSON style and file rules:
  - **Move only the JSON writer settings, and let Contacts write its own skip and path checks**: a few dozen lines that could drift from Tasks'.
  - **Move nothing, and let Contacts copy the settings**: a style change would need two edits, which the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) forbids.
- How a caller tells a saved change whose notices failed from one that wasn't saved:
  - **Always an `AggregateException`, even for one failure**: it changes the rule for reloads too, and an `AggregateException` from a failed undo means nothing was saved, so callers still couldn't tell.
  - **Callers ask the store again after any failure**, as the Task list's tag Undo did: every caller would copy the "did it land?" check, a direct add's new ID is unknown to its caller, and a sync landing between makes the answer wrong.
  - **Notices never throw to the caller, and the store only logs them**: a failure would be swallowed, against [Fail fast](../../AGENTS.md#code-design).
  - **A type in each store, Tasks' and Contacts' own**: the same rule would live in two places.
- Where both apps' store failures and their words live:
  - **Everything in the shared platform**: the platform can't name Tasks' `TaskNotFoundException` and `ImageTooLargeException`.
  - **A new shared module for failure words**: a new row in the map and a new project for about 60 lines.
- How the phone avoids the desktop's "Open Configure" words:
  - **`MessageOf` takes the missing-folder message as an argument**: an option only one app fills in.
  - **One neutral missing-folder message on both apps**: the phone would tell the user about a folder it never lets them choose.
- What happens to the desktop's own types:
  - **The desktop keeps `StoreFailures` and `SaveFailureText` as thin wrappers over the shared code**: fewer edits, but two public names for one thing.

## Open questions

None.
