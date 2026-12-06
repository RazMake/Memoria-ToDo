# How the code is built, tested, and released

Status: Decided

The technology stack is the set of tools that lay out, build, test, and release both apps from this repository. Each choice has its own section under [Behavior](#behavior). The [Android release split](android-releases.md#verification) is built and has passed real publications.

## Behavior

[How the apps fit together](overview.md#every-part-targets-net-11) already decides the language, C#; .NET 11 for every part; and the main libraries. This page doesn't reopen them. It decides the rest: how the throwaway proofs run, how the code is laid out and named, where versions are pinned, the test tools, how the Android modules' tests build and where they run, the one command that builds and tests, how Visual Studio Code runs the desktop app, the architecture tests, whether the desktop app carries its own .NET runtime, the release step, the Android build of libgit2, and where the Android signing key is kept.

### Earlier designs set what the stack must serve

The table lists each need the stack must meet, and the page that sets it:

| Need | Set by |
| --- | --- |
| How tests are classified, and when each kind runs | [AGENTS.md tests](../../AGENTS.md#tests) |
| One project per module, its tests, and its public API files | [Modules](modules.md#a-module-is-one-capability-behind-a-small-interface) |
| Which modules a module may use | [Module map](modules.md#module-map) |
| Why Sync's git tests are integration tests | [Modules](modules.md#the-platform-serves-every-module-and-knows-none) |
| The desktop installer and its updates | [Desktop Shell](desktop/shell.md#velopack-installs-the-app-and-keeps-it-up-to-date), and [Updates](desktop/updates.md) for checking, showing, and installing a new version |
| The Android app's updates and their signing | [Android Shell](android/shell.md#updates-come-from-this-repositorys-github-releases) |
| The application binary interfaces (ABIs), or processor types, each Android package holds | [Android app](android/README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material) |
| The proof on a phone, which comes before other Android work | [Android app](android/README.md#a-proof-on-a-phone-comes-before-any-other-android-work) |

### This page resolves one risk and shares two

Of the [risks the later rows must resolve](overview.md#risks-the-later-rows-must-resolve), this page owns "We maintain libgit2's Android build", which [a script in this repository](#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed) resolves. It shares two:

- **Each ABI makes the Android package bigger.** The Android app picks the ABIs; this page builds one libgit2 for each.
- **The transport must read both Secure Shell (SSH) address forms.** Sync owns it; [Sync's test server](#syncs-integration-tests-run-an-ssh-server-inside-the-test-process) accepts both forms, so Sync's tests can cover them.

The other risks belong to the proofs, the Android app, and Sync, as the risk table says. This page only sets when the proofs run and where their code lives, [below](#the-throwaway-proofs-run-on-a-never-merged-branch-before-this-page-is-decided).

### The throwaway proofs run on a never-merged branch, before this page is Decided

Two throwaway proofs ran before this page was Decided, though the [design backlog](README.md#design-backlog) held back product code until then. The [proof on a phone](android/README.md#a-proof-on-a-phone-comes-before-any-other-android-work) tested LibGit2Sharp with a libgit2 we build with the Android Native Development Kit (NDK). The [Windows proof](overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport) tested our SSH transport on Windows. Both tested the riskiest parts of the design before the choices that depend on them, and both passed.

- **They ran after the choices they don't affect, and before the two they do.** [Where the Android modules' tests run](#each-android-module-builds-for-both-the-pc-and-android), and [how libgit2 is built for Android](#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed), waited for the proof on a phone. Had it failed, every [fallback](android/README.md#a-proof-on-a-phone-comes-before-any-other-android-work) would have dropped libgit2, so a libgit2 build decided first would have been wasted.
- **Proof code lives on a throwaway branch of this repository and is never merged**, so it never becomes product code. You create the branch and make its commits, since [only you commit](../../AGENTS.md#contributions).
- **Proof code skips AGENTS.md's [Code design](../../AGENTS.md#code-design) and [Tests](../../AGENTS.md#tests) rules, and [Contributions](../../AGENTS.md#contributions) principle 4.** Principle 4 delivers each change through the [process](../contributing/process.md): design, tests first, code, independent review, and a delivery report. A proof only shows whether something works, so none of that is worth its cost for code that's thrown away. Every other rule in [AGENTS.md](../../AGENTS.md) still applies, so AI never commits or pushes the branch.
- **What a proof shows is recorded in the design files it checks**, such as the [Android app](android/README.md) and [How the apps fit together](overview.md). That record is a design change, not a delivery report.
- **A later proof runs the same way.** The [MCP server's SDK proof](desktop/mcp-server.md#it-uses-the-official-c-sdk-which-a-proof-checked) is one, and it passed before that module was built.

### Code and tests sit in mirrored trees by part, in one solution

Each module's project and its tests sit in two matching trees at the repository root, `src/` and `tests/`, grouped by part. The parts are `Shared`, `Desktop`, and `Android`: the shared library, the desktop app, and the Android app, as [How the apps fit together](overview.md#two-apps-share-one-c-library) defines them. The [module map](modules.md#module-map) lists each part's modules.

- **Tests mirror code.** A module's project sits in `src/<Part>/<Module>/`, and its tests in a folder of the same name in [its part's test project](#each-part-keeps-its-tests-in-one-test-project), such as `src/Shared/Sync/` and `tests/Shared/Tests/Sync/`. Beside each part's `Tests/` folder, `tests/<Part>/Fakes/` holds the part's [shared fakes](#each-port-has-one-hand-written-fake-shared-by-every-test). `tests/Testing/` mirrors no `src/` folder: it holds the kind attributes, [our analyzer that checks them](#our-analyzer-fails-the-build-when-a-test-class-has-no-kind-attribute-or-two), and `Tests/`, the [test project](#each-part-keeps-its-tests-in-one-test-project) for these tools and the architecture tests. Proposed: `tests/Desktop/PlatformTestHost/` holds the small program that the [desktop platform's integration tests](desktop/README.md#the-platform-runs-the-app-and-the-composition-root-builds-it) start, and `tests/Testing/` also holds the [unit-run timing program](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue). This is a decision to confirm.
- **A project's name says its part.** Projects are named `Memoria.ToDo.<Part>.<Module>`, such as `Memoria.ToDo.Android.Shell`, because the desktop and Android apps have modules with the same names, such as Shell. A module name with spaces drops them, so the desktop Task editor's project is `Memoria.ToDo.Desktop.TaskEditor`.
- **Each part's [platform](modules.md#the-platform-serves-every-module-and-knows-none) is one project, `Memoria.ToDo.<Part>.Platform`, in `src/<Part>/Platform/`.**
- **Each app's composition root is one project, `Memoria.ToDo.<Part>.App`, in `src/<Part>/App/`.** It builds the app you install.
- **The Android app's [adapters for Sync](modules.md#the-android-apps-adapters-for-sync-have-their-own-project) are one project, `Memoria.ToDo.Android.SyncAdapters`, in `src/Android/SyncAdapters/`.**
- **The desktop app's [MCP bridge](modules.md#the-desktop-apps-mcp-bridge-has-its-own-project) is one project, `Memoria.ToDo.Desktop.McpBridge`, in `src/Desktop/McpBridge/`.**
- **A platform's or composition root's tests sit in `Platform/` or `App/` in its part's test project**, as a module's do, the adapters' tests in `SyncAdapters/`, and the MCP bridge's tests in `McpBridge/`.
- **One solution, `Memoria.ToDo.slnx` at the repository root, holds every project.** The `.slnx` format is the default since .NET 10 ([`dotnet new sln`](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/10.0/dotnet-new-sln-slnx-default)).

### Three files pin every version

Every .NET tool and package version lives in one of three files, so every machine and every release build use the same versions. The table lists each file and what it pins:

| File | Pins |
| --- | --- |
| `global.json` | The .NET software development kit (SDK) and the workload set; it also selects the test runner |
| `Directory.Packages.props` | Every NuGet package, through [Central Package Management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management), so project files name packages without versions |
| `.config/dotnet-tools.json` | .NET tools, such as Velopack's `vpk` and [XHarness](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) |

Pinning the workload set means Android workload updates arrive only when you change the pin ([workload sets](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-workload-sets)). These files are [review surface](../../AGENTS.md#contributions), so you see every version change.

Proposed: the Velopack package's version is read from `vpk`'s entry in `.config/dotnet-tools.json`, so it has one home. Velopack supports only a `vpk` and a Velopack package of the same version ([Velopack issue 644](https://github.com/velopack/velopack/issues/644)). `Directory.Packages.props` reads it as `Directory.Build.props` reads the [kinds' constants](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test), and a version it can't read fails the restore. This is a decision to confirm.

Not confirmed: that `vpk` runs on the pinned SDK. `vpk` 1.2.0 is built for .NET 8, 9, and 10 ([vpk on NuGet](https://www.nuget.org/packages/vpk/1.2.0)), so with only .NET 11 installed it must roll forward to a newer runtime, which a tool's entry in `.config/dotnet-tools.json` can allow.

`global.json` pins one SDK, and each PC installs it for the current user:

- **The SDK version lives in [global.json](../../global.json)**. Every part builds on SDK 11.0.100, the .NET 11 release, which replaced release candidate 3 before the Android app's first step, as you decided on November 26, 2026. `global.json` takes no prerelease SDK, and rolls forward only to a newer patch in the same feature band, `latestPatch`, so a PC with a newer patch installed uses it ([rollForward](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#rollforward)). Moving to a new feature band, or raising the lowest SDK every PC needs, is a change to this pin.
- **Each PC installs it beside its system SDK, which stays as it is.** Microsoft's `dotnet-install.ps1 -JSonFile global.json -InstallDir "$env:LOCALAPPDATA\Memoria-ToDo\dotnet"` installs the pinned version in a folder dedicated to this repository, with no administrator rights ([dotnet-install](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script)).
- **Each build session puts that folder first on `PATH` and in `DOTNET_ROOT`.** The script changes `PATH` only for its own session and never sets `DOTNET_ROOT`, which tells built programs where to find the .NET 11 runtime ([DOTNET_ROOT](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-environment-variables#dotnet_root-dotnet_rootx86-dotnet_root_x86-dotnet_root_x64)).
- **A session that skips that step gets an error that points to the README.** `global.json`'s `errorMessage` replaces .NET's "SDK not found" text with a pointer to the [README](../../README.md#what-you-need)'s setup steps ([errorMessage](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#errormessage)). Proposed, a decision to confirm. `global.json`'s `paths` can't find the SDK instead: it takes only absolute paths or paths relative to `global.json`, not the per-user folder ([paths](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#paths)).

`global.json`'s `workloadVersion` pins the workload set `11.0.100.1`, with Android 37.2.31. It's the newest set `dotnet workload search version` listed for the pinned SDK when the Android app's [first step](android/README.md#delivery-backlog) pinned it, on November 26, 2026 ([workload sets](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-workload-sets)). So the app starts on the supported release rather than the release candidate the [proof on a phone](android/README.md#a-proof-on-a-phone-comes-before-any-other-android-work) ran.

When workload resolution is enabled, builds require the pinned set; otherwise the resolver stops with MSB4242. Android jobs install that set through their selected workload. Desktop-only jobs use the shared setup action with workload resolution disabled, because they consume no workload SDK. The .NET SDK pin stays unchanged.

When the first code lands, the [README](../../README.md#what-you-need)'s list of what you need grows: the .NET 11 SDK, the Android workload, git for [Sync's integration tests](#syncs-integration-tests-run-an-ssh-server-inside-the-test-process), the step that installs a Java Development Kit (JDK) and the Android SDK, as [the workload set decides](#the-pinned-workload-set-decides-the-jdk-and-android-sdk), and an Android emulator for [final validation's Android tests](#each-android-module-builds-for-both-the-pc-and-android), which is optional: without [Windows Hypervisor Platform](#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on), only the cloud runs them. Only the [libgit2 script](#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed) needs the NDK and CMake. Proposed: each item joins the list with the first step that needs it, so the desktop's first steps add only the .NET 11 SDK, with the command that installs it, and [Visual Studio Code with the C# extension](#visual-studio-code-runs-the-desktop-app-with-f5-on-the-pinned-sdk). Git joins with Sync. The Android workload and the step that installs the JDK and Android SDK join with the Android app's first step, and the emulator with its second, the first to run tests on one. This is a decision to confirm.

### Visual Studio Code runs the desktop app with F5, on the pinned SDK

In Visual Studio Code, F5 builds the desktop app and starts it with the debugger, and Ctrl+F5 does the same without it ([default keys](https://code.visualstudio.com/docs/reference/default-keybindings)), as you asked. Both use the [pinned SDK](#three-files-pin-every-version), with no change to the system's `PATH`. Proposed, each a decision to confirm:

- **One launch configuration, in `.vscode/launch.json`, serves both keys.** It starts the composition root's program with the debugger from Microsoft's C# extension, `ms-dotnettools.csharp` ([C# debugging](https://code.visualstudio.com/docs/csharp/debugging)). It sets `DOTNET_ROOT` to the pinned folder, as every build session does.
- **The launch configuration names the program's path without the .NET target.** The composition root's project leaves its target out of its output folder, in every build configuration ([`AppendTargetFrameworkToOutputPath`](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#appendtargetframeworktooutputpath)). The path then stays the same when the target changes, and the target keeps its [one home](desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser). The project has one target, so no two builds share the folder.
- **Its build step, in `.vscode/tasks.json`, runs the `dotnet` in the pinned folder**, by its full path.
- **Its terminals start with the pinned folder first on `PATH` and in `DOTNET_ROOT`.** `.vscode/settings.json` sets both in `terminal.integrated.env.windows`, so `dotnet build` and `dotnet test` need no setup step there. Visual Studio Code applies it only in a trusted workspace ([Restricted Mode](https://code.visualstudio.com/docs/editing/workspaces/workspace-trust#_workspace-settings)), and only to terminals opened after the change ([terminal environment](https://code.visualstudio.com/docs/terminal/profiles#_configuring-profiles)). Not confirmed by a run.
- **`.vscode/extensions.json` recommends only the C# extension.** Building, running, and debugging don't need C# Dev Kit.
- **Code completion needs Visual Studio Code started with the pinned folder first on `PATH`.** The extension finds the SDK through `PATH`, and its setting for an SDK path can't name a folder through an environment variable ([vscode-csharp issue 6471](https://github.com/dotnet/vscode-csharp/issues/6471)). The [README](../../README.md#what-you-need) gives the command. Not confirmed by a run.

### Tests use xUnit.net v3

Every test uses [xUnit.net v3](https://xunit.net/), pinned in `Directory.Packages.props` like every package. It fits the [test rules](../../AGENTS.md#tests) in three ways:

- **It runs on Microsoft.Testing.Platform (MTP) by default.** Its MTP support is built in, so `dotnet test` runs it with the runner `global.json` selects ([xUnit.net on MTP](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)).
- **Custom trait attributes can mark a test's kind.** An attribute that implements `ITraitAttribute` marks a test method, a test class, or a whole assembly ([extensibility](https://github.com/xunit/xunit.net/blob/main/site/docs/getting-started/v3/extensibility.md), [custom traits in v3](https://github.com/xunit/xunit/discussions/3059)). [Attributes mark each test's kind](#attributes-mark-each-tests-kind) uses this.
- **Each test gets a new instance of its test class** ([shared context](https://xunit.net/docs/shared-context)), so a test's fields can't carry state into the next test, which serves "Isolate what tests change" in [AGENTS.md](../../AGENTS.md#test-design).

Not confirmed: running xUnit.net v3 on .NET 11's Android runtime, which the [Android tests on an emulator](#each-android-module-builds-for-both-the-pc-and-android) need.

### Each port has one hand-written fake, shared by every test

Tests check results with xUnit.net's own assertions, its `Assert` class, and replace each port with a hand-written fake. The ports are the secure key store, the file system, image shrinking, and .NET's TimeProvider as the clock ([patterns](overview.md#each-pattern-serves-one-requirement)), the desktop Formatted view's [web view and default browser](desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser), the desktop platform's [theme and theme setting](desktop/README.md#the-platform-runs-the-app-and-the-composition-root-builds-it) and [pointer position and drag pointer](desktop/README.md#split-panes-search-band-and-drag-parts-serve-every-window-that-needs-them), and the desktop [Shell's](desktop/shell.md#public-interface), [Configure's](desktop/configure.md#public-interface), [Task editor's](desktop/task-editor.md#public-interface), and [Updates'](desktop/updates.md#public-interface) ports. A fake behaves like the real thing, so tests check results, not calls, as [AGENTS.md](../../AGENTS.md#test-design) asks.

- **Each fake lives once, and every test that needs it shares it**, because shared test setup follows the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication). The same holds for the fake services a UX test uses.
- **A unit test waits for a fake's signal no longer than [`TestWait.ForSignal`](../../tests/Shared/Fakes/TestWait.cs)**, so a lost signal fails one test instead of hanging the run. A fake signals as soon as its in-memory work is done, so a passing test never waits long. [Every wait in a test has a bound](#every-wait-in-a-test-has-a-bound) says which bound every other wait uses.
- **Every fake sits in one project per part, `Memoria.ToDo.<Part>.Fakes`, in `tests/<Part>/Fakes/`.** It holds no tests that run, and test projects reference it for the fakes they need, so no test project references another.
- **Tests read what a module logs from one in-memory log sink**, in `Memoria.ToDo.Shared.Fakes`, with no package beyond Serilog, as [Logging](logging.md#tests-read-entries-from-one-in-memory-sink) decides.
- **A contract test sits beside its fake, as an abstract test class.** xUnit.net doesn't run an abstract class, so each test project that runs the contract derives one class from it and marks that class's kind. The [file system's contract](modules.md#the-file-system-interface-reads-and-writes-whole-files) runs this way on the fake and on the real implementation.

### Each part keeps its tests in one test project

Each part's tests share one test project, with each module's tests in a folder of their own, so the unit run starts few test applications. Starting one costs time whether or not it runs a test, and with one test project per module, starting them used up most of the unit run's [time limit](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue). You chose to restructure the tests first, then to raise the limit when the restructured run was still over it. Proposed, each a decision to confirm:

- **Three test projects exist today, and a fourth comes with the Android app.** The table lists each project, its folder, and what it tests:

  | Project | Folder | Tests |
  | --- | --- | --- |
  | `Memoria.ToDo.Shared.Tests` | `tests/Shared/Tests/` | The shared library's platform and modules |
  | `Memoria.ToDo.Desktop.Tests` | `tests/Desktop/Tests/` | The desktop platform, composition root, and modules |
  | `Memoria.ToDo.Android.Tests` | `tests/Android/Tests/` | The Android platform, composition root, modules, and [adapters for Sync](modules.md#the-android-apps-adapters-for-sync-have-their-own-project), built for [both the PC and Android](#each-android-module-builds-for-both-the-pc-and-android) |
  | `Memoria.ToDo.Testing.Tests` | `tests/Testing/Tests/` | [Our analyzer](#our-analyzer-fails-the-build-when-a-test-class-has-no-kind-attribute-or-two), the [unit-run timing program](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue), and the [architecture tests](#architecture-tests-check-the-module-map) |

- **Each module's tests sit in a folder named after the module**, such as `tests/Shared/Tests/Sync/`, so a change to one module's tests still touches one folder. The architecture tests sit in `tests/Testing/Tests/Architecture/`.
- **Test code keeps its namespace, which names what it tests**, such as `Memoria.ToDo.Shared.Sync.Tests`, so a [focused run](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test) can pick one module's tests by it. A screen's folder adds the screen's name, as [Test selection](test-selection.md#a-change-inside-screens-runs-only-those-screens-tests) proposes.
- **A part's `Tests/` folder sits beside its other test folders, such as `Fakes/`, never around them**, because a .NET project compiles every C# file under its folder ([default includes](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/overview#default-includes-and-excludes)).
- **The desktop test project builds for the composition root's Windows version, with Windows Presentation Foundation (WPF)**, because it holds the composition root's tests, as the [Formatted view](desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser) decides.
- **A module that lets tests use its internal classes names only its part's test project**, plus its part's Fakes project when a fake implements one of its internal interfaces. Every module's tests in that project can then see them, so [Modules](modules.md#a-module-is-one-capability-behind-a-small-interface) says which tests may use them.

These measurements, from November 13, 2026, shaped the choice:

- **The timed unit run took about 12.5 seconds on GitHub's 4-processor Windows runner**, against the 5-second limit, up from 6.2 seconds when [issue #1](https://github.com/RazMake/Memoria-ToDo/issues/1) opened on November 7. On a PC limited to 4 processors, it took about 10 seconds, and 13.7 with the JUnit reports the timed run adds. It's bound by processor time, so fewer processors make it slower.
- **Every unit run started 15 test applications, four of them with no unit test.** One that runs no test still costs about a third of a processor-second, and `dotnet test` adds about 0.7 seconds for each, measured by running them one at a time.
- **The tests cost most on the first test of each class**, which loads and compiles code the later ones reuse: about 2 seconds for each class of the analyzer's tests. The composition root's key store tests also make real RSA keys, about 2.3 seconds in all.

The [key-store unit tests](../../tests/Desktop/Tests/App/DeviceKeys/WindowsDeviceKeyStoreTests.cs) now reuse two test-only key pairs, importing a fresh RSA object each time. Generating after deletion uses a different key.

Three test applications alone were estimated to bring the timed run to about 6 to 8 seconds on GitHub's runner, still over the limit, so the slowest tests got cheaper too. After both changes, the timed run with its JUnit reports took about 4.2 seconds on the same PC limited to 4 processors, down from 13.7. On GitHub's runner, the timed run on November 14, 2026, took 5.2 seconds, still over the 5-second limit.

You then raised [the limit](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue). On November 14, 2026, a run on a PC limited to 4 processors took 4.1 to 4.3 seconds, but on GitHub's runner the cold-start cost lands on different tests from run to run, and no test was slow on its own. Turning off profile-guided optimization for every test project saved at most 0.2 seconds there, about the noise.

Proposed, a decision to confirm: the limit was raised again when the [hang limit](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds) went on every run. On a PC limited to 4 processors, the unit run, with the logging tests, took 8.3 to 8.5 seconds before the hang limit and 10.0 to 11.3 seconds after it, since the hang limit starts a watcher with each test application.

On November 25, 2026, a local comparison limited to 4 processors reproduced the hosted slowdown: 17.269 seconds with Debug builds, JUnit reports, and the dump watchers. Moving the window guard into the [WPF warm-up](#wpfs-first-uses-run-on-one-thread-before-any-desktop-test) gave 15.813 seconds; adding the [MCP tool-definition cache](desktop/mcp-server.md#each-tool-is-one-operation-the-user-can-do) gave 15.044 seconds. All unit tests passed, but the time limit in effect for that comparison was not met. You then chose to raise [the limit](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue). These single runs do not establish each change's saving independently of runner noise.

### Attributes mark each test's kind

Unit, UX, and integration tests share their part's test project, and an attribute on each test class marks its tests' kind. [AGENTS.md](../../AGENTS.md#tests) defines the three kinds, unit, UX, and integration, limits the unit suite's time, which [the workflow checks](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue), and says when each kind runs.

- **Every test class carries one of our own attributes, `[Unit]`, `[UX("<Screen>")]`, or `[Integration]`, so each test class holds tests of one kind.** Each is a custom xUnit.net trait attribute that gives every test in the class the trait `Category=Unit`, `Category=UX`, or `Category=Integration`; `[UX]` also names its screen and adds `Screen=<Screen>`, as [Test selection](test-selection.md#our-analyzer-counts-each-screens-ux-tests) says. One kind per class fits "Group tests by component and scenario" in [AGENTS.md](../../AGENTS.md#test-design).
- **The compiler catches a misspelled attribute, and one on a method.** The attributes are C# types that may mark only a class (`AttributeTargets.Class`).
- **A test class with no kind attribute, or two, can't build.** [Our analyzer](#our-analyzer-fails-the-build-when-a-test-class-has-no-kind-attribute-or-two) fails the build and names the class. Without it, a class with no kind would sit out every development run, since those select only `Category=Unit`, as [`dotnet test`'s filter](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test) says.
- **The attributes live in `Memoria.ToDo.Testing.Kinds`, in `tests/Testing/Kinds/`, which every test project references.** The analyzer is `Memoria.ToDo.Testing.Analyzers`, in `tests/Testing/Analyzers/`, and its tests sit in `tests/Testing/Tests/Analyzers/`, in `Memoria.ToDo.Testing.Tests`. Each of these projects' folders sits beside the others, because a .NET project compiles every C# file under its folder ([default includes](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/overview#default-includes-and-excludes)).
- **The kinds' strings live in one C# file of constants in that project, so none can be mistyped.** It holds the trait name, `Category`; the three kind names; and the attributes' full type names. It uses nothing else, so the attributes' project compiles it, and the analyzer's project compiles the same file through a linked `Compile` item. So the file must also compile in the analyzer's .NET Standard 2.0 project. No other code spells these strings: `Directory.Build.props` [reads the two its filter needs](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test) from this file.

### Our analyzer fails the build when a test class has no kind attribute, or two

An analyzer is a plug-in that the C# compiler, Roslyn, runs on the code it compiles. Ours checks each test class's [kind attribute](#attributes-mark-each-tests-kind), so a missing or doubled one fails the build, rather than waiting for a run of every test.

- **Every test project loads it through `Directory.Build.props`**, so no test project is left out.
- **It reports a compile error, naming the class, when a test class has no kind attribute or more than one.** A test class is a non-abstract class that declares or inherits at least one xUnit.net test method, which matches what xUnit.net runs: it skips abstract classes ([class filter](https://github.com/xunit/xunit/blob/main/src/xunit.v3.core/Framework/TestFrameworkDiscoverer.cs)) and finds inherited test methods ([method lookup](https://github.com/xunit/xunit/blob/main/src/xunit.v3.core/Configuration/RegisteredEngineConfig_reflection.cs)).
- **A test method is one marked `[Fact]`, `[Theory]`, or an attribute derived from them**, such as Xunit.StaFact's `[WpfFact]`. Both `[Theory]` ([source](https://github.com/xunit/xunit/blob/main/src/xunit.v3.core/TheoryAttribute_reflection.cs)) and `[WpfFact]` ([source](https://github.com/AArnott/Xunit.StaFact/blob/main/src/Xunit.StaFact/WindowsDesktop/WpfFactAttribute.cs)) derive from `[Fact]`.
- **`dotnet build` fails, and the editor shows the error as you type.** An analyzer error fails the build and is underlined in red in the editor ([severity levels](https://learn.microsoft.com/en-us/visualstudio/code-quality/use-roslyn-analyzers#severity-levels)), and Visual Studio checks code as you type ([code analysis](https://learn.microsoft.com/en-us/visualstudio/ide/find-and-fix-code-errors#use-code-analysis)). The check runs inside the compiler, so test projects that build for Android get it too.
- **The analyzer targets .NET Standard 2.0 and doesn't reference xUnit.net.** Microsoft asks analyzers to target .NET Standard 2.0, because one analyzer runs both in command-line builds on .NET and in Visual Studio on .NET Framework ([write an analyzer](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix#explore-the-analyzer-template)). It finds xUnit.net's attributes and ours by their full type names.
- **It adds one package, Microsoft.CodeAnalysis.CSharp, pinned in `Directory.Packages.props`.** The pin must not be newer than the compiler in the pinned SDK, or the one in your editor: an older compiler skips the analyzer, with warning CS9057, and the build passes without the check ([analyzer compatibility](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-messages/source-generator-errors#analyzer-and-source-generator-compatibility)). Each package version also names the oldest Visual Studio it runs in ([Roslyn version support](https://learn.microsoft.com/en-us/visualstudio/extensibility/roslyn-version-support)).
- **A pin that's too new fails the build.** `Directory.Build.props` makes warning CS9057 an error in test projects, so the check is never skipped silently.
- **Its own tests are unit tests, in `[Unit]` classes, and use only Microsoft.CodeAnalysis.CSharp.** Each test compiles a code snippet in memory, against the assemblies already loaded in the test process, so it reads no files, and checks the errors the analyzer reports. The test classes share one xUnit collection, so they run one after another and pay Roslyn's start-up cost once instead of all at the same time. A run measured that at about 1.4 CPU-seconds less. Compiling once, referencing fewer assemblies, or turning off concurrent analysis saved nothing measurable.

Proposed, each a decision to confirm:

- **Its two errors are `MTD0001`, for no kind attribute, and `MTD0002`, for more than one**, each shown on the class's name. The same analyzer also [counts each screen's UX tests](test-selection.md#our-analyzer-counts-each-screens-ux-tests), with its own errors.
- **A kind on a base class counts for the classes derived from it**, as xUnit.net gives them its trait ([attribute lookup](https://github.com/xunit/xunit/blob/main/src/xunit.v3.common/Extensions/ReflectionExtensions_reflection.cs)). A different kind added on top makes two; the same kind repeated counts once. A nested class doesn't take its outer class's kind.
- **The analyzer's project turns off warning RS2008**, which asks for release-tracking files meant for analyzers published as packages.

### Unit and UX tests cannot send real input

The user decided that the compiler enforces the boundary between simulated input and real Windows input. A locally passing screen test must not hide a dependency on the machine-wide cursor.

- **Unit and UX tests drive input in-process, through the shared fakes and routed-event helpers.** Hover and drag share the platform's [pointer interface](desktop/README.md#a-hover-card-shows-while-the-pointer-rests-on-a-part) and one fake. A helper sets its position before raising the event; it never moves the Windows cursor.
- **A `[RealInput]` marker identifies native-input methods, constructors, or helper classes.** It lives with the test-kind attributes. The analyzer rejects their use outside another marked helper or an integration test, including calls from nested helpers and method-group references. A unit or UX class cannot opt out by marking itself as real input.
  Property and event uses also check the accessors they invoke. Reads, writes, and subscriptions cannot hide a marked getter, setter, add, or remove method; an unmarked opposite accessor remains usable.
- **Native input imports must carry the marker too.** The analyzer recognizes cursor movement, mouse and keyboard injection, and foreground activation imports, including imports whose C# name differs from their native entry point. Wrapping an import in an unmarked helper is an error, not a way around the rule.
  The build attaches this check to both `.Tests` and shared `.Fakes` projects, so moving a helper into the fakes project cannot hide its input imports. Fakes remain libraries, without test-runner configuration.
- **No test checks that a real pointer move reaches WPF.** The user accepted this gap on 2026-11-27. The one integration test that checked it opened a real hover card with native pointer moves. It failed now and then in Run All tests: Windows accepted the move and placed the cursor, but the test window never received it, and diagnostics never found why. The test was removed, along with its move helper and those diagnostics. The [hover card](desktop/README.md#a-hover-card-shows-while-the-pointer-rests-on-a-part) is still tested through the shared fake pointer; nothing checks that Windows delivers a real move to WPF. Real clicks and key presses keep their integration tests.
- **A screen check that must park the real cursor is an integration test**, not an exception to the UX rule. Screen tests still use the [screen collection and desktop prerequisites](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator).

Review-only enforcement was ruled out because it would allow the same dependency to return unnoticed. Keeping the real-move test was ruled out because it kept failing the full run with no cause found, and a failing test may be neither retried until it passes nor skipped. Running it only locally was ruled out because the full run must include every test. Keeping its move helper and diagnostics without it was ruled out because nothing else used them, and their own tests sent the same real moves.

### Platform test workflows keep only the test reports when tests fail

`platform-tests.mjs` adds `--report-xunit-junit --results-directory test-results/pc --results-directory-layout per-module` to each .NET test command, as the [unit timing](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue) already does. On failure, each PC job uploads only `test-results/**/*.junit.xml`, never the hang dumps that folder also gets, screenshots, or other files. Android's [device job](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) keeps its own reports and bounded logs. Each failure message is in the job's log too, so it survives a failed upload.

Proposed, a decision to confirm: the reports are kept 7 days, in an artifact named `full-test-reports` for desktop or `android-pc-reports` for Android, with the run attempt, and a failure with no reports, such as a build failure, only warns.

### A real click the window never sees released reports what it saw

Tests that click a page with the real mouse share one helper, which reports what it saw when the window doesn't see the button's release in time. The user approved this on 2026-11-25, after [run 45688909919](https://github.com/RazMake/Memoria-ToDo/actions/runs/45688909919) timed out waiting for that release in `WpfDescriptionWebViewKeyHandOffTests`, before the test sent any key. The same test passed locally. The report only describes; it names no cause, and it changes nothing a passing click does.

Not confirmed: why the window didn't see the release.

- **One helper sends every complete click.** The description web view's [key hand-off tests](../../tests/Desktop/Tests/App/WpfDescriptionWebViewKeyHandOffTests.cs) and Task View's [Esc test](../../tests/Desktop/Tests/App/ViewTasksEscWithRealWebViewTests.cs) each bring the window to the front, press and release the left button at a point in an element, and wait for the window's `PreviewMouseLeftButtonUp`. Both use the helper instead. The [image resize tests'](../../tests/Desktop/Tests/App/WpfDescriptionWebViewImageResizeTests.cs) held button isn't a complete click, so it stays as it is.
- **Input and the wait don't change.** The window comes to the front the same way, the press goes to the same pixel, and the release always follows the press, even when the press fails. Success is still the window's preview release event. The wait keeps each caller's bound, with no retry, no extra wait, and no new refusal.
- **A timeout reports three things in the failure message, as plain text.** The failure stays a `TimeoutException`, with the original timeout as its inner exception.
  - **Where the click aimed**: the element's type and size, the point in it, that point on screen and the pixel sent, the element's rectangle on screen, whether the element's window is the window brought to the front, and whether that window is active.
  - **Window and capture state**, taken just after the press and at the timeout: the cursor, the window at the click's point, the foreground window with its thread and whether it's the test's, the target window's thread, the test's thread, WPF's capture, the test thread's Windows capture, and what [`GetGUIThreadInfo`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getguithreadinfo) reports for the test's thread and the foreground thread. The [mouse sender](../../tests/Desktop/Tests/Platform/NativeInput/MouseInput.cs) returns the pixel it sent, so the report reuses its rounding instead of copying it. Only at the timeout does it also read the input still waiting in the test thread's queue, once, since reading it ([`GetQueueStatus`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getqueuestatus)) also resets which messages the thread counts as new.
  - **What each input stage saw**: whether the press and the release were sent; the left-button-down, left-button-up, and move messages the test thread fetched; and the button-down, button-up, and capture changes WPF routed through the window. Each stage keeps its count, its first and last time from the press, and its latest point, window match, or element type.
- **The report has a fixed size and records nothing private.** Each stage keeps a count and its latest details, never a list, however long the wait. A hook on the test's own thread sees only that thread's mouse messages. It records no window titles or text, no keys, no screenshots, and no page content.
- **Cleanup always runs and never hides the failure.** The hook and handlers are removed whether the click passes or fails. Cleanup failures are thrown after the click's own failure, by the platform's [`FailureList`](modules.md#steps-that-must-all-run-throw-their-failures-together). When both the press and the release fail, both are thrown, the press first.

Proposed, each a decision to confirm:

- **The diagnostics never stop a click.** A reading Windows refuses shows as unavailable. When Windows refuses the hook, the report says the fetched messages are unavailable, and the click goes on.
- **A defect in the helper's own recording fails the test**, after cleanup and behind the click's own failure.
- **Only the release wait's timeout gets the report.** A failed press or release keeps the error Windows gave it, and a window that won't come to the front keeps its existing failure.
- **The helper lives with the App tests**, the only tests that click today, and moves to the platform's tests when a platform test needs it.

Ruled out: a retry or a longer wait, which would hide the failure; refusing a click whose point hits another window, which would change what passes; and a hook on the whole desktop, or screenshots, which would record other programs.

### Plain `dotnet test` runs only unit tests, and final validation runs every kind of test

`Directory.Build.props` at the repository root sets one default filter for every test project: xUnit.net's `--filter-trait "Category=Unit"` ([xUnit.net on MTP](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)). It's passed through `TestingPlatformCommandLineArguments`, the property `dotnet test` forwards to each test application in Microsoft.Testing.Platform mode, and a property given with `-p:` can change it ([`dotnet test`](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test)).

- **Plain `dotnet test` at the repository root builds everything except the Android app, and runs only unit tests.** The solution [leaves the Android app out](#the-solution-doesnt-build-the-android-app-until-a-fixed-net-sdk-ships) for now. `dotnet test --project <path>` runs one test project's unit tests, as a focused batch. Adding `--filter-namespace "<namespace>*"` narrows it to one module's, such as `--filter-namespace "Memoria.ToDo.Shared.Sync.Tests*"` for Sync's. `--filter-class "<full class name>"` and `--filter-method "<full method name>"` narrow it further, to the tests a change covers, as [Run timing](../../AGENTS.md#run-timing) asks; each can repeat to select several. xUnit.net runs only the tests that pass each kind of filter it's given, so the unit filter still applies ([simple filters](https://github.com/xunit/xunit/blob/main/src/xunit.v3.runner.common/Filtering/XunitSimpleFilters.cs)). A run confirmed it: Sync's namespace ran its unit tests and none of its integration tests.
- **Every run of UX or integration tests sets one property, `-p:MemoriaAllTestKinds=true`.** It drops the unit filter. The [hang dump](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds) is on in every run, with or without it, so no command can leave the hang dump out. This section is the commands' one home. The table lists each run, and its command from the repository root:

  | Run | Command |
  | --- | --- |
  | A red run of new integration tests, and each group of the closing failure proof | `dotnet test --project <test project> -p:MemoriaAllTestKinds=true --filter-method "<full method name>"`, narrowed with the filters above |
  | Final validation: every kind of test, for the modules a session changed and the modules that depend on them | `dotnet test --project <test project> -p:MemoriaAllTestKinds=true --filter-namespace "<namespace>*"`, one command per test project with one namespace filter per selected module, as [Test selection](test-selection.md#a-script-turns-the-changed-files-into-the-commands-to-run) picks them |
  | Final validation when the changed-file rules select every test | `dotnet test -p:MemoriaAllTestKinds=true` |

  That last command is the one command that builds the code and runs every PC test, which the [design backlog](README.md#design-backlog) asks for. Until a fixed SDK ships, it builds everything except the Android app, as [below](#the-solution-doesnt-build-the-android-app-until-a-fixed-net-sdk-ships) says. No workflow uses it as a release gate.

  The [platform split](android-releases.md#two-platform-test-workflows-replace-run-all-tests) gives each app's test workflow its own selection, which `node .agents/platform-tests.mjs --platform desktop|android` runs, as [Test selection](test-selection.md#the-full-suite-runs-only-in-the-cloud) says. PC selections keep MTP and the bounds above. Native device commands use the isolated [DeviceRunners runner](#devicerunners-runs-the-android-test-app), not MTP.
- **Proposed: setting `TestingPlatformCommandLineArguments` yourself fails the build of a test project**, with an error that names `MemoriaAllTestKinds`. A property given with `-p:` replaces every value `Directory.Build.props` sets ([global properties](https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-properties#global-properties)), so emptying it, as runs of every test did before, would also drop the hang dump. This is a decision to confirm.
- **A run in which no test ran fails.** With the .NET 11 SDK, a test project that matches no tests exits with code 8, but `dotnet test` counts that as success when it adds up the results, so one empty test project doesn't fail the run. A run where no project ran any test exits with code 8, a failure ([whole-run minimums](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp#whole-run-and-per-module-minimums)). So a focused run that selects no unit test, such as one for the [architecture tests](#architecture-tests-check-the-module-map), fails during development; those tests run with every other test. For the same reason, every push fails the [workflow](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) until the first unit test exists, which you accepted.
- **The filter's trait name and unit kind name come from the [kinds' constants file](#attributes-mark-each-tests-kind)**, so `Directory.Build.props` keeps no copy of them. It reads the file with `System.IO.File::ReadAllText` and picks out the two names with a regular expression, both allowed in MSBuild property functions ([static property functions](https://learn.microsoft.com/en-us/visualstudio/msbuild/property-functions#static-property-functions)). If the file's layout changes so the match fails, the filter matches nothing, and plain `dotnet test` fails with exit code 8.

Not confirmed by a run: this default with xUnit.net v3 and the MTP runner `global.json` selects, and reading the two names from the constants file.

### A skipped test fails the run

[Never skip a test](../../AGENTS.md#test-design) is checked on every run, not only by review. `tests/xunit.runner.json` sets xUnit.net's `failSkips` to `true`, which turns each skipped test into a failed one ([xunit.runner.json](https://xunit.net/docs/config-xunit-runner-json)). `Directory.Build.props` copies that one file into every test project's output, so no project keeps its own copy, and the setting holds for focused runs, the full run, and the [workflow](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) alike.

- **Explicit tests aren't covered.** xUnit.net reports a test marked `Explicit` as not run, not skipped, and the file has no setting for it, so only the rule and review catch one.

### Each Android module builds for both the PC and Android

Each Android module's one project builds twice, for the PC and for Android, so its view models and rules get unit tests on the PC. Code that calls Android builds only for Android. A test project for the PC can't reference a project built only for Android ([target frameworks](https://learn.microsoft.com/en-us/dotnet/standard/frameworks)), so without the PC build, no Android module would have unit tests during development.

- **Each file in an Android module is either shared or Android-only.** A shared file builds for both. An Android-only file calls Android, so it builds only for Android.
- **One project per module stays**, as [Modules](modules.md#a-module-is-one-capability-behind-a-small-interface) decides, at the cost of two builds per project.
- **The [Android test project](#each-part-keeps-its-tests-in-one-test-project) builds for both too.** Its PC build holds the Android modules' unit tests, which run during development and on each push. Its Android build is one test app holding the UX tests of the Android screens and the integration tests of the few Android-only parts.
- **The [native title tests](../../tests/Android/Tests/TaskEditor/MarkdownTextTitleTouchTests.Android.cs) are integration tests**, as you chose on December 1, 2026. They check the title helper against Android's text selection, layout, and touch handling without opening a screen. A Unit label would exclude them from both default runs: the PC build leaves out Android-only files, and the device run selects UX and integration tests.
- **The test host infrastructure was brought forward from Android's [second step](android/README.md#delivery-backlog).** The test project defaults to PC; `MemoriaAndroidTestTarget=pc` narrows referenced Android modules too, and `MemoriaAndroidTestTarget=android` selects the native host before Android-only source exclusions. Plain `dotnet test` retains its PC behavior.
- **The test app runs on an emulator only at the session's end and in Android's cloud gate**: on your PC in the closing failure proof, and at final validation when it selects an Android module, as [Run timing](../../AGENTS.md#run-timing) says, but only when your PC [can run the emulator](#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on); and in the [Linux job](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release), which runs on each push to `main` and which Android releases call or reuse.

The [approved DeviceRunners host](#devicerunners-runs-the-android-test-app) supplies xUnit.net v3's device runner.

Not confirmed by a run: a test project that builds for both while plain `dotnet test` runs only its PC build, a Windows device run, or final validation's generated device commands.

### The solution doesn't build the Android app until a fixed .NET SDK ships

`Memoria.ToDo.slnx` keeps the Android app's project but doesn't build it, to work around a bug in the .NET SDK. You decided this on November 26, 2026. Plain `dotnet test`, the full suite, `dotnet build` at the repository root, and Visual Studio's Build Solution all skip the app. Only a build of its own project, `src/Android/App/Memoria.ToDo.Android.App.csproj`, builds it.

- **The bug: SDK 11.0.100's `dotnet test` asks every Android app in a solution for a device**, even an app that holds no tests. With no phone or emulator attached, the whole run fails before any test runs, with "No devices are available for this project" ([dotnet/sdk#57120](https://github.com/dotnet/sdk/issues/57120)). Runs on November 26, 2026, confirmed it, and confirmed that a solution that doesn't build the app runs its tests. `dotnet test --project`, which focused runs and final validation use, isn't affected.
- **`build.yml` builds the app in a step of its own**, by its project. Android Publish also builds that project explicitly. Desktop's test workflow never builds it.
- **It ends when `global.json` moves to an SDK with the fix.** The fix, [dotnet/sdk#57151](https://github.com/dotnet/sdk/pull/57151), asks only test apps for a device. It merged for SDK 11.0.1xx on November 18, 2026, but 11.0.100, the latest SDK on November 26, doesn't have it. Then the solution builds the app again, and the two workflow steps go.
- **The fix still asks a test app for a device.** The Android test app of the [second step](android/README.md#delivery-backlog) is one, so that step decides how plain `dotnet test` runs beside it.

Ruled out: one test command per test project in place of the solution's, which keeps the app in the root build but changes both workflows, the [affected-tests script](test-selection.md#a-script-turns-the-changed-files-into-the-commands-to-run), and its tests; and holding the Android app's first step until a fixed SDK ships, which has no release date.

### WPF screens get UX tests on the PC, and Android screens on an emulator

A UX test builds one screen inside the test process, with fake services, and never starts the app ([AGENTS.md](../../AGENTS.md#test-design)). The table lists each part of the user interface, where its UX tests run, and what runs them:

| Part of the user interface | Where its UX tests run | What runs them |
| --- | --- | --- |
| A Windows Presentation Foundation (WPF) screen of the desktop app | On the PC, in the [desktop test project](#each-part-keeps-its-tests-in-one-test-project) | [Xunit.StaFact](https://github.com/AArnott/Xunit.StaFact)'s `[WpfFact]`, which runs a test on a single-threaded apartment (STA) thread with a dispatcher, as WPF needs. Its 4.x versions support xUnit.net v3 4.x. Not confirmed: .NET 11. |
| The WebView2 web view in the desktop's Task View | Nowhere: WebView2 runs its own browser processes outside the test process ([process model](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/process-model)) | A UX test of Task View passes a fake web view through the [Formatted view's interface](desktop/formatted-view.md#public-interface); only integration tests check the real one |
| A .NET for Android screen | On an emulator, in the Android test app, at the session's end and in Android's release gate, since Android views need Android's runtime | [DeviceRunners](#devicerunners-runs-the-android-test-app), with the verified paths in its [hosted proof](#devicerunners-proof-passed-on-hosted-linux) |

- **Desktop test classes that use the screen run one at a time.** They are every UX class, plus each integration class that shows a window, starts a process that does, registers a hot key, or sends input. Each one carries `[Collection(ScreenTests.Collection)]`, defined in `tests/Desktop/Tests/ScreenTests.cs`, and xUnit.net runs one collection's classes one after another ([parallelism](https://xunit.net/docs/running-tests-in-parallel)). Side by side in one process, one class's window takes the activation, keyboard focus, or pointer from another's: a measured run failed 145 of 1,099 desktop tests. Unit classes stay out of the collection, so the timed unit run keeps its parallelism. This is a decision to confirm.
- **A test outside the screen collection fails when it shows a window or starts the platform test program.** The user decided this after a class without the attribute started the [platform test program](#code-and-tests-sit-in-mirrored-trees-by-part-in-one-solution) beside screen tests in a hosted run, most likely making their windows lose activation and the pointer. Without a check, the next such class fails other classes' tests now and then, never its own. The user also decided that such a window closes at once and fails its own test when that test ends, while the run goes on. The rest is proposed, each a decision to confirm:
  - **One check, beside the collection's name in `ScreenTests`, reads the running test's collection from xUnit.net's [`TestContext.Current`](https://api.xunit.net/v3/4.0.3/Xunit.TestContext.html).** It lets through the screen collection's code: its tests, and its classes' fixtures, which run in the collection's one-at-a-time order. It refuses everything else, including code that runs in no test collection, with a message that names the test class and the attribute it needs. The [in-test desktop check](#screen-tests-fail-at-once-when-windows-cant-give-them-the-desktop) will use the same check to know a screen test.
  - **Two places call it, and each fails only the test that used the screen.** The platform test program's launcher calls it in the test's own code, before it starts the program, so a refusal throws there, runs nothing, and fails that test. A WPF class handler, registered once by the [WPF warm-up](#wpfs-first-uses-run-on-one-thread-before-any-desktop-test), calls it for every window the test process shows, whichever code shows it. WPF reports a window's load from its dispatcher, outside the test's code, where an exception ends the whole test process under `[WpfFact]`, as [the tray icon's test](../../tests/Desktop/Tests/App/TrayIconTests.cs) notes. So the handler throws nothing: it hides and closes the refused window at once, then records the refusal. Hiding first keeps the window off the screen when its own code cancels the close. An exception from the window's own closing code is recorded with the refusal, not thrown. A hook after every test, an xUnit.net [`BeforeAfterTestAttribute`](https://github.com/xunit/xunit/blob/main/src/xunit.v3.core/Attributes/BeforeAfterTestAttribute.cs) on the test assembly, then fails the test with the check's message.
  - **A refusal belongs to the test whose unique ID `TestContext.Current` gives when the window loads.** The hook after a test takes only the refusals recorded under that test's ID.
  - **A window that loads with no test running, or after its test's hook ran, is still closed, and fails the run at its end.** It can come from a fixture, from a test class's cleanup, which xUnit.net runs after the hook ([issue 3528](https://github.com/xunit/xunit/issues/3528)), or from a dispatcher that outlives its test. An [assembly fixture](https://xunit.net/docs/shared-context#assembly-fixture)'s cleanup throws every refusal no hook took, naming each test class it knows. So no refusal is lost, and no other test fails for it. A local run on 2026-11-24 confirmed that the test platform counts a failed assembly cleanup as a failed run: with the hook turned off, the refusal failed the run at its end, with exit code 2.
  - **A window is caught as soon as WPF reports it, which may be after it shows.** The test that showed it fails every time, so the missing attribute shows on the first run, not as another class's rare failure. The test may first fail on its own, when it uses the closed window; the hook's message still names the cause.
  - **Unit tests pay almost nothing.** The handler is registered once per run, the hook after each test is one lookup by the test's ID, and the check runs only when a window loads or the program starts.
  - **The check gets unit tests, outside the collection.** They call the launcher as a test outside the collection would. They give the handler and the hook a window and a record of their own, since a real window loading in a unit test would count against that test. Every screen test that passes shows the check lets the collection through.

  `TestContext.Current` reaches the thread that [`[WpfFact]`](https://github.com/AArnott/Xunit.StaFact) starts, as the check's window test shows by naming its class there. xUnit.net keeps it in an `AsyncLocal` ([source](https://github.com/xunit/xunit/blob/main/src/xunit.v3.core/TestContext.cs)), which .NET carries to a thread started with `Thread.Start`. It also reaches the dispatcher callback in which WPF reports a load, since WPF runs each queued callback in the execution context of the code that queued it ([source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/DispatcherOperation.cs)), here the window's own test. A local run on 2026-11-24 confirmed it, and that the hook after a test runs under `[WpfFact]`: a UX class run without the attribute failed its own test with the check's message, while the other class in the run passed.
- **A UX test that measures a layout at a set window size lifts the screen's limit first**, with `ScreenSizeLimit.Lift` in `tests/Desktop/Fakes/`, then sets the size it measures. Windows keeps a window no larger than the screen, and WPF then replaces the window's asked-for size with the cut one. The workflow's runner has a smaller screen than a developer's PC, likely 1024 by 768: the run of November 17, 2026 cut Task View from 1,100 to about 1,036 pixels wide, and two layout tests that passed locally failed there. Decision to confirm.
- **Hover UX tests use the shared fake pointer and simulated input**, under the [input test boundary](#unit-and-ux-tests-cannot-send-real-input). Real mouse input belongs only to integration tests.
- **If no runner can host our Android views, Android screens get no UX tests.** Their view models still get unit tests on the PC, since [each Android module builds for both](#each-android-module-builds-for-both-the-pc-and-android), and emulator tests check the screens as integration tests. The hand-written code that updates Android views from view models ([Model-View-ViewModel](overview.md#each-pattern-serves-one-requirement)) then gets few checks.
- **In Android UX tests, the Task list's web view is replaced** as the [Android Task list](android/task-list.md#one-web-view-starts-the-first-time-a-task-expands) says.

### WPF's first uses run on one thread before any desktop test

Before any desktop test runs, one thread runs the class constructors of every type in WPF and in each themed library the tests load. Parallel tests then can't deadlock while WPF sets itself up. You decided this on 2026-11-25, after a final validation run hung, and its hang dump showed a dozen unit tests, old and new, each stuck building its first control of some type.

The cause is WPF bug [dotnet/wpf#6609](https://github.com/dotnet/wpf/issues/6609), open since 2022:
1. One thread reads WPF's theme while holding WPF's locks.
2. It needs a class, such as `ContentPresenter`, whose class constructor another thread is running.
3. That constructor waits for the same locks.

.NET breaks a deadlock only when every thread in it waits for a class constructor, so this one never ends. The issue's workaround is to run those class constructors before the threads start. The app has one UI thread, so only the tests can hit the bug: unit classes run in parallel, and each `[WpfFact]` test runs on its own STA thread.

- **An [assembly fixture](https://xunit.net/docs/shared-context#assembly-fixture) of the desktop test project runs the warm-up.** xUnit.net creates it once, before any test in the assembly runs, so every desktop run gets it: unit-only runs, runs of every kind, and runs narrowed to one method. Its constructor starts one STA thread and waits for it to finish.
- **A rule chooses what it warms up, not a list of types.** It takes every non-generic type in:
  - WPF's four assemblies, each found from one of its types: `WindowsBase`, `PresentationCore`, `PresentationFramework`, and `System.Xaml`;
  - every assembly the desktop test project references, directly or through the app's projects, that carries WPF's `ThemeInfo` attribute. Today that's AvalonEdit's.

  A themed library added later joins by itself. The app's own controls stay out: the app has no XAML, so WPF never needs their classes while it reads a theme. The walk doesn't follow .NET's or Windows desktop's own assemblies, which it recognizes by their signing keys. Some of their references are optional and not installed, such as `System.ServiceProcess.ServiceController`, and their only themes are WPF's own. A themed library signed with one of those keys would be missed. Decision to confirm.
- **It opens and loads no window**, so the [check that keeps other tests off the screen](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator) never fires. Running a window type's class constructor shows nothing.
- **It registers the [check's](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator) window handler last, on the same STA thread, by running the class constructor of ScreenCollectionGuard after WPF's types.** That is the handler's only registration, so it exists before any test runs, whatever order xUnit.net creates its fixtures in, and a failure to register fails the run like any class constructor that throws. It was a module initializer, which also ran in the hang-dump watcher's process, where it started WPF for nothing.
- **A class constructor that throws fails the run at once.** Every desktop test fails with the type's name and the exception, and nothing is swallowed. A type whose class constructor can't run outside an app would go on a short list of exclusions beside the warm-up, each with its reason. None is needed today: on 2026-11-25, every class constructor in WPF and AvalonEdit ran without failing.
- **The wait has a bound of 30 seconds**, as [every wait in a test](#every-wait-in-a-test-has-a-bound) has. A warm-up that runs out fails the run and names the type in progress. Decision to confirm.
- **The code sits in `tests/Desktop/Tests/`**: the fixture, and the warm-up it calls. No other test project uses WPF, so none changes.
- **The warm-up's tests are unit tests.** They give it types of their own, whose class constructors record that they ran and on which thread. They check that:
  - it runs each one on a single STA thread, and skips a generic type without stopping;
  - it names a type whose class constructor throws, or runs past the bound;
  - its rule finds WPF's four assemblies and AvalonEdit's, and leaves out assemblies without the `ThemeInfo` attribute.

  The [warm-up](../../tests/Desktop/Tests/ClassConstructorWarmUp.cs) takes a `TimeProvider` for its deadline. Its timeout test advances a fake clock; the fixture passes `TimeProvider.System`, keeping the real bound above. A timed wait also enforces that bound if a clock callback can't run.

  No test can show the deadlock is gone: each class constructor runs only once per process, and the WPF issue took thousands of starts to reproduce. You decided not to measure the hang rate with repeated runs, and to rely on the issue's explanation and the usual final validation.
- **It adds about 1.5 seconds to the desktop test application's start**, measured once on 2026-11-25, with finding the assemblies included. You accepted that cost. The four test projects run side by side, and Desktop isn't the slowest of them: in the push workflow's unit run before this change, Shared took 16.0 seconds and Desktop 13.6. So the [timed unit run](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue) shouldn't grow. The real addition is likely smaller, since the tests would run many of these class constructors anyway.

### Screen tests fail at once when Windows can't give them the desktop

Desktop screen tests need a Windows desktop that's unlocked, connected, and taking input: their windows must get activation, keyboard focus, and the pointer, and some send real key presses. Without one, each test waits out its own bounds, up to a minute each, one test after another, so the run looks hung.

The user decided that the check runs before each screen test, so it also catches a desktop that locks during the run, as happened when one test hung after the session had been idle 26 minutes. The user also decided that a usable desktop means the three Windows checks in the table below, which are fast and open no window. The rest is proposed, each a decision to confirm. This is not implemented:

- **A desktop check runs before each test in the [screen collection](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator), and only there.** An xUnit.net hook on the test assembly runs it, and does nothing for other tests, so unit tests, and integration tests outside that collection, still run without a desktop. It costs a few Windows calls per test. It knows a screen test by the same reading of the test's collection that [keeps other tests off the screen](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator) uses. The check opens no window; it asks Windows three things, in this order:

  | Check | Fails when | What it asks Windows |
  | --- | --- | --- |
  | The session is connected | The Remote Desktop session is disconnected | The session's connect state, from [`WTSQuerySessionInformation`](https://learn.microsoft.com/en-us/windows/win32/api/wtsapi32/nf-wtsapi32-wtsquerysessioninformationw), is `WTSActive` |
  | This session's desktop takes the input | The PC is locked, a secure prompt such as an administrator prompt shows, or the process has no interactive desktop | [`OpenInputDesktop`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-openinputdesktop) opens the desktop that gets input, and it's named `Default` |
  | Windows gives the pointer's position | The pointer is hidden, as in the 2026-11-14 run in [Failure modes](#failure-modes) | `GetCursorPos` succeeds |

- **A failed check fails the test before the test's own code runs**, with one message that names the first failed check and the fix: unlock the PC, or reconnect the Remote Desktop session and keep its window open, then run the tests again.
- **A failed check never skips the test.** [A skipped test fails the run](#a-skipped-test-fails-the-run) anyway, and a failure carries the message.
- **A Windows call that fails in a way the check doesn't expect fails the test too**, with the system's error. The check never calls a desktop it couldn't read usable.
- **The check's rules get unit tests, with a fake of what Windows reports.** They sit in the desktop test project, outside the screen collection, and read no real Windows state. The code that asks Windows is a thin layer that every screen test runs, so it has no test of its own.
- **The check works the same on the workflow's runner.** If GitHub's Windows runner has no usable desktop, which [isn't confirmed](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases), each screen test of a Run Desktop tests run fails at once with the check's message, and no release can be published.
- **A minimized Remote Desktop window isn't detected.** Windows then stops drawing the remote desktop, so tests can't use its windows, but the session still counts as connected ([TestComplete's note](https://support.smartbear.com/testcomplete/docs/testing-with/running/via-rdp/in-minimized-window.html)). Keep the window open, or set `RemoteDesktop_SuppressWhenMinimized` to 2 on the PC you connect from, as that note says.

Likely, but not confirmed by a run: a locked PC fails the second check as well as the third. The 2026-11-14 run confirms only the third.

### Agents check the desktop before they start screen tests

An agent runs `node .agents/desktop-check.mjs` before any run with screen tests, as [Run timing](../../AGENTS.md#run-timing) asks, so a locked or disconnected PC stops the session with a message at once, instead of a run that fails slowly or looks hung. It makes the same three checks, in the same order, as [the in-test check's table](#screen-tests-fail-at-once-when-windows-cant-give-them-the-desktop), and works before that check exists.

- **It prints one line and exits with one of three codes.** 0: the desktop can run screen tests. 1: it can't, and the line names the first failed check and its fix, as the in-test check's message does. 2: the check itself failed, such as an argument given, no Windows PowerShell, or a Windows call failing in a way the check doesn't expect, and the line says what failed. It takes no arguments.
- **It asks Windows through Windows PowerShell**, `powershell.exe -NoProfile -NonInteractive`, which compiles a small C# class with `Add-Type` and prints what Windows reported. Node can't call those Windows functions itself. The script, not PowerShell, decides which check failed, so that rule gets unit tests with made-up reports.
- **The question to Windows has a 30-second bound.** Compiling the class takes a few seconds; one that takes longer exits with code 2.
- **On a system other than Windows, it exits with code 1**, since screen tests run only on Windows.
- **Its tests sit beside it, in `desktop-check.test.mjs`.** Unit tests feed the decision made-up reports, one per check and outcome. One integration test asks the real Windows and checks that the report is well formed; it can't expect a usable desktop, since that depends on the PC.
- **It can't see a minimized Remote Desktop window**, for the reason the in-test check's section gives.
- **Before the check, the agent prints the steps below**, so you can keep the desktop usable without keeping a Remote Desktop or Windows App window open and in front.

#### Keep the desktop usable without a Remote Desktop window

When you reach the PC through Remote Desktop or Windows App, move your session to the PC's own console before screen tests run. The desktop then stays unlocked and drawn after the connection closes.

1. In the remote session, open PowerShell with **Run as administrator**. Without it, `tscon` fails with error 5, "Access is denied".
2. Run `tscon $((Get-Process -Id $PID).SessionId) /dest:console`. Your connection closes; close the app.
3. Check from a terminal that still reaches the PC: `node .agents/desktop-check.mjs` prints that the desktop is usable.

Reconnecting through Remote Desktop moves the desktop back into its window, so repeat the steps after each visit. A screen-lock policy can still lock the idle PC. This needs a console, so it doesn't work on a Cloud PC or Azure Virtual Desktop; there, keep the window open, or set the registry value [the in-test check's section](#screen-tests-fail-at-once-when-windows-cant-give-them-the-desktop) names.

Confirmed by a run on 2026-11-16: after these steps, the session showed as the active console session and the check passed all three checks. An earlier run, at night with the Remote Desktop session connected, failed the pointer check with "access denied", as the 2026-11-14 test run did.

### Every wait in a test has a bound

A wait that never ends stops the whole run, since screen tests run one at a time. So a test gives each wait a bound: the longest it waits before the test fails. A bound only bounds a failure; a passing test never waits it out, as [Synchronize, never sleep](../../AGENTS.md#test-design) asks.

The user decided that every wait that can block gets a bound: each wait in screen tests, integration tests, and their helpers, and each unit-test wait on a fake's signal or on another thread. Unit tests that await app code running on their own thread over fakes stay as they are, since that code can't wait on anything that doesn't finish. The rest is proposed, each a decision to confirm. This is not implemented. A wait that's missed anyway is stopped by the [hang dump](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds). The table lists what a test can wait on, and the bound each wait uses:

| What the test waits on | Its bound |
| --- | --- |
| A shared fake's signal, or app code that finishes when its fakes do, even on another thread, such as the tray app stopping | [`TestWait.ForSignal`](../../tests/Shared/Fakes/TestWait.cs), as [the fakes' section](#each-port-has-one-hand-written-fake-shared-by-every-test) says |
| Real work: a window loading, focus, a key press, the WebView2 browser, a process, a Windows hook, or git over SSH | The limit of the test helper that runs that work, such as the WebView2 harness. A wait with no such helper sets its own. |
| Work that finishes on the test's own thread, such as a pass of its dispatcher | None |

- **A wait that reaches its bound fails the test**, never lets it carry on as if the work finished.
- **The two helpers that run the real WebView2 browser share one limit**, [`RealViewTasks`](../../tests/Desktop/Tests/App/RealViewTasks.cs) and [`DescriptionWebViewHarness`](../../tests/Desktop/Tests/App/DescriptionWebViewHarness.cs). Both bound the same browser starting and loading pages, but each keeps its own limit today.
- **Sync's integration helper, [`SyncWorld`](../../tests/Shared/Tests/Sync/Integration/SyncWorld.cs), owns the bound for git over SSH**, and its start, connect, and clone helpers apply it. Each Sync integration test class keeps its own 60-second copy today; they use the helper's instead.
- **These bounds change only test code, so no new test checks them.** The reviewer checks each wait against the table.

### A hang dump stops a test application that hangs despite its bounds

Every test run ends a test application in which no test has finished for 2 minutes, so a hung test fails the run instead of leaving it waiting with no end. You decided this after test windows hung on screen and runs waited forever. It uses Microsoft's hang dump extension, the package `Microsoft.Testing.Extensions.HangDump`, which you approved ([crash and hang dumps](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-crash-hang-dumps)).

The user decided that unit runs get the hang dump too, with the same 2 minutes, and that an agent never waits on a run past its bound, as the last bullet says. Until then, only runs that set the [one property](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test) got it, so unit runs had no bound: on 2026-11-19, a focused unit run in a closing failure proof hung for over 5 minutes, until the session noticed and stopped it.

- **It's on in every run of every test project**: focused unit runs, plain `dotnet test`, runs with `--no-build`, red runs, the closing failure proof, the full run, and both workflow runs. `Directory.Build.props` puts the hang dump options into the default arguments every test project gets, so no command can leave them out, and `-p:MemoriaAllTestKinds=true` drops only the unit filter.
- **One bound serves every kind.** A unit test finishes in well under a second, so 2 minutes with no test finishing is a hang in any run. A screen or integration test's own waits are at most about a minute, as [their bounds](#every-wait-in-a-test-has-a-bound) say, so 2 minutes also fits the slowest normal one.
- **The extension runs the tests in a child process it watches** ([`AddHangDumpProvider` registers a test host controller](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-crash-hang-dumps)), so each test application starts one more process. Not confirmed by a run: how much that adds to the [timed unit run](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue). The change is measured before and after, with the timed run's command; a run that the cost pushes over the limit comes to you.
- **The 2 minutes count from the last test that finished in the same test application, not from each test's start.** The extension resets its timer whenever any test finishes; its options call the timeout "the duration of no activity" ([HangDumpActivityIndicator](https://github.com/microsoft/testfx/blob/main/src/Platform/Microsoft.Testing.Extensions.HangDump/HangDumpActivityIndicator.cs)). So it isn't a limit on each test: tests running beside a hung one keep resetting it. Screen tests run one at a time, so the ones queued behind a hung test never start; once the other classes finish, the 2 minutes run out.
- **When the 2 minutes run out, it saves a memory dump of the test application, then ends it.** Every test of that test project still running or not yet run fails with it, so the run fails. The test application tells the extension which tests were running and for how long ([source](https://github.com/microsoft/testfx/blob/main/src/Platform/Microsoft.Testing.Extensions.HangDump/HangDumpActivityIndicator.cs)). Not confirmed by a run: that `dotnet test` shows their names. The dump goes into a `TestResults` folder, which git ignores.
- **A passing test never comes near 2 minutes**, since each of its waits has a much shorter [bound](#every-wait-in-a-test-has-a-bound). The value has one home, beside the property in `Directory.Build.props`.
- **The hang log names the hung test.** Beside the dump, the extension writes `<test project>_<process ID>_hang.log` into a `TestResults` folder, the repository's in that run, with each test still running and how long it ran. Confirmed by a run on 2026-11-19 with the pinned xUnit.net v3 and .NET 11 SDK: a run's hang log named the one Sync test still running.
- **An agent never waits on a run past its bound.** It waits for a run no longer than the run's usual length plus the 2 minutes. A run still going then is a hang its own change or break caused: the agent stops the run, names the hung test from the hang log, and reports it. It never waits longer, reruns the same code hoping it finishes, or raises the bound. [Run timing](../../AGENTS.md#run-timing) points here.

### A crash dump saves a test application that crashes

Every test run saves a memory dump of a test application that crashes, so the crash can be explained and reported. You decided this on 2026-11-25, after a final validation run's desktop test application crashed and left no dump. The crash came after every test that ran had passed. It was an access violation, 0xC0000005, inside the .NET runtime's `coreclr.dll`. The dump uses Microsoft's crash dump extension, the package `Microsoft.Testing.Extensions.CrashDump`, which you approved. It comes from the same family as the hang dump ([crash and hang dumps](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-crash-hang-dumps)).

- **Its `--crashdump` option sits beside the hang dump's** in the default arguments that `Directory.Build.props` gives every test project. So every run of every test project gets it, as [the hang dump's section](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds) says. It pins the same version as the hang dump's package, since both come from one release of Microsoft's test platform.
- **It saves a full dump**, the extension's default type, into a `TestResults` folder, which git ignores. Beside the dump it writes a sequence file that lists the tests that started and ended, so the tests running at the crash show without opening the dump.
- **It watches the tests from the child process the hang dump already starts.** Not confirmed by a run: that it adds no second process.
- **Not confirmed by a run: that it saves a dump when the runtime itself crashes**, as on 2026-11-25, and not only after an unhandled exception.

### Tests that start the real browser leave no window on screen

A test that starts the real WebView2 browser never leaves a browser window on your screen, even when the test or its cleanup fails. Both helpers that run the real browser, [`RealViewTasks`](../../tests/Desktop/Tests/App/RealViewTasks.cs) and [`DescriptionWebViewHarness`](../../tests/Desktop/Tests/App/DescriptionWebViewHarness.cs), end it through one shared teardown, [`WebViewTeardown`](../../tests/Desktop/Tests/App/WebViewTeardown.cs):

- **Web views go first, then their windows, and each step runs even when an earlier one throws.** A window closed before its web view is disposed can leave the browser's own blank window on screen, and a window left open by a failed disposal stays there too.
- **Then it waits, with a bound, for the browser to exit, without blocking the UI thread**, which WebView2's teardown needs. A browser still running after the bound is killed with its whole process tree, and the test fails, leaving its folders in place.
- **`DescriptionWebViewHarness` cancels every new window the browser asks for**, after the app's own handling and whatever that did, so a test never opens a browser window of its own.

### Architecture tests check the module map

Tests that check every project, rather than one module, sit in `tests/Testing/Tests/Architecture/`, in [`Memoria.ToDo.Testing.Tests`](#each-part-keeps-its-tests-in-one-test-project), since they belong to no part. They're integration tests, marked `[Integration]`, because they read files, which is real I/O. So they run at final validation when a session changes a project file or the module map, as [Test selection](test-selection.md#each-changed-path-selects-tests-by-one-rule) says, and in each platform test workflow, which runs the architecture tests [relevant to its platform](test-selection.md#the-full-suite-runs-only-in-the-cloud).

- **One test compares each project's references with the [module map](modules.md#module-map).** It checks that there are no cycles, no references between the apps, and no module named by the platform. It reads the "May use" columns of the map's tables in `modules.md`, so the map keeps one home, and matches each name there to a project by the [naming rules above](#code-and-tests-sit-in-mirrored-trees-by-part-in-one-solution). Projects outside the map, the platforms, the composition roots, and the Android app's [adapters for Sync](modules.md#the-android-apps-adapters-for-sync-have-their-own-project), it knows by name.
- **A change to the tables' format fails that test, which then needs a fix.** Code reads a Markdown table, so a new column or a renamed heading breaks it.
- **Another test checks that only the desktop composition root references the packages that must stay out of modules**: Velopack and the tray icon's package, and, proposed as a decision to confirm, the four Serilog packages that write and read log files, as [Logging](logging.md#five-serilog-packages-do-the-work) says.
- **The same test checks that only the [MCP server](desktop/mcp-server.md#it-uses-the-official-c-sdk-which-a-proof-checked) module references `ModelContextProtocol.Core`**, the official MCP C# SDK, which the user chose and a proof checked, so no other module or the composition root speaks MCP.
- **During development, the reviewer checks references**, as [its instructions](../../.agents/subagents/reviewer.md) say.

### Sync's integration tests run an SSH server inside the test process

Sync's [setup](sync.md#public-interface) takes an SSH address, and test-only switches are [not allowed](../../AGENTS.md#test-design), so Sync's integration tests need an SSH server that runs git. Each test starts its own server inside the test process, built on Microsoft's [dev tunnels SSH library](https://github.com/microsoft/dev-tunnels-ssh/blob/main/src/cs/Ssh/README.md), a .NET SSH client and server.

- **The test runs git for the server.** The library runs no commands itself, so the test answers each command request by starting `git-upload-pack` or `git-receive-pack` from the installed git, on a bare repository the test owns.
- **Stopping a test's server waits for every git it started to exit, so the test can delete its bare repository.** On Windows, a running git keeps its repository's folder from being deleted; a CI run failed this way. The user decided:
  - Once stopping begins, the server starts no new git, even for a command a test held until then.
  - The server never kills git, since a killed `git-receive-pack` can leave ref lock files behind. It ends git by closing git's input and output.
  - The wait is bounded. A git that doesn't end fails the test with the server's timeline of each command, instead of hanging the run.
  - An error the server hits while serving a command fails the test when the server stops, instead of going unnoticed.
  - A server that fails to stop is reported before a device that fails to stop, and neither hides the scenario's own failure.

  Proposed as decisions to confirm:
  - Every device is stopped, even when the server or another device fails to stop. All their failures are reported together, the server's first, and the scratch folder is left in place for inspection.
  - Each device's stop has the same bound as the server's.
  - A test can't clean up its world itself. A shared runner cleans it up after the scenario, since C#'s own cleanup lets a cleanup failure replace the scenario's failure.
- **No install, administrator rights, or network is needed, except git.** Every machine that runs these tests needs git installed.
- **The server accepts both SSH address forms**, as the [risk table](overview.md#risks-the-later-rows-must-resolve) needs.
- **The tests sit in Sync's folder of the [shared test project](#each-part-keeps-its-tests-in-one-test-project), marked `[Integration]`**, as [kind attributes](#attributes-mark-each-tests-kind) mark every test.
- **Sync's unit tests cover reading both address forms, and its integration tests use the URL form with their own server's port.** The URL form can name a port.
- **Each test of the scp-style form binds a loopback address of its own, `127.0.0.N`, on port 22**, so such tests can run side by side. That form can't name a port, so it always reaches port 22 ([git URLs](https://github.com/git/git/blob/master/Documentation/urls.adoc)). Windows doesn't reserve ports below 1024 for administrators; this rests on one probe, in which a normal user bound `127.0.0.2:22` on your PC on November 6, 2026. Not confirmed on other machines, or on one whose own SSH server listens on port 22.
- **Git's version isn't pinned.** The [README](../../README.md#what-you-need) lists git as a prerequisite, as [above](#three-files-pin-every-version) says, and the workflow uses the git its Windows runner image includes ([Windows Server 2025 image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md)). The tests use only `git-upload-pack` and `git-receive-pack`. Likely, but not confirmed: their wire protocol stays compatible across git versions, since the client asks for protocol version 2 and must ignore capabilities it doesn't know ([protocol v2](https://git-scm.com/docs/gitprotocol-v2)).
- **The [Windows proof](overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport) ran on this server first, and found two gaps.** Sync's transport avoids both:
  - When a client offers an RSA key with a SHA-1 signature, the server throws and drops the connection, instead of refusing the offer. Sync never offers SHA-1, as [Sync](sync.md#each-device-signs-in-with-its-own-rsa-key) proposes.
  - When the client closes a channel, the server doesn't close it back, as SSH requires ([RFC 4254](https://www.rfc-editor.org/rfc/rfc4254#section-5.3), [SshChannel](https://github.com/microsoft/dev-tunnels-ssh/blob/main/src/cs/Ssh/SshChannel.cs)). The transport lets the server end each command first, as the [proof found](overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport).

The library ran on .NET 11 RC 3 in the Windows proof. Its latest package, 3.12.42 from August 24, 2026, is built for .NET Standard 2.1 and .NET Framework 4.8 ([NuGet](https://www.nuget.org/packages/Microsoft.DevTunnels.Ssh)).

### The local API adds a part, its packages, Node.js, and two release files

The user decided these with the [Local API](local-api.md) design:

- **A fourth part, `Api`, sits in `src/Api/` and `tests/Api/`**, under the naming rules [above](#code-and-tests-sit-in-mirrored-trees-by-part-in-one-solution): `Memoria.ToDo.Api.Contract` in `src/Api/Contract/`, and `Memoria.ToDo.Api.Client` in `src/Api/Client/`, whose package ID is `Memoria.ToDo.Client`. The Node.js client, `@memoria-todo/client`, sits in `src/Api/NodeClient/`, outside the solution.
- **Four packages join `Directory.Packages.props`**: `Grpc.AspNetCore`, for the desktop's server; `Grpc.Net.Client` and `Google.Protobuf`, for the .NET client and the contract; and `Grpc.Tools`, which generates C# from the `.proto` files at build and ships in no package ([gRPC services with C#](https://learn.microsoft.com/en-us/aspnet/core/grpc/basics)). The Local API module also references ASP.NET Core's shared framework, which the [self-contained app](#the-desktop-app-carries-its-own-net-runtime) then carries.
- **The contract generates both the server and client code, and its `.proto` files, not a PublicAPI file, list its public interface.** The contract project runs Grpc.Tools once, so the server and the .NET client share one generated home. It references `Google.Protobuf` and `Grpc.Net.Client`, which brings the `Grpc.Core.Api` the generated code needs. The public API analyzer's two files stay empty, and its two warnings for undeclared symbols are off in that project, since the generated code isn't hand-written. This is a decision to confirm.
- **Node.js gets its own pins.** The Node.js client's `package.json` pins `@grpc/grpc-js` and `@grpc/proto-loader`, and TypeScript for its build, and its committed `package-lock.json` pins every package below them; installs use `npm ci`. Its `engines` field names the lowest Node.js version, 22, which the workflow's runner image includes ([Windows Server 2025 image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md)). The [README](../../README.md#what-you-need) then lists Node.js, since the Local API's integration tests run the Node.js client.
- **A fifth test project, `Memoria.ToDo.Api.Tests`, in `tests/Api/Tests/`**, holds the .NET client's unit tests. It adds one test application to the unit run's [time limit](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue); its cost is measured when it's built.
- **The Node.js client's tests run with Node.js's own test runner** ([node:test](https://nodejs.org/api/test.html)), in `tests/Api/NodeClient/`, on each push and in Run Desktop tests. Unit tests use service definitions built in memory; loading the contract's `.proto` files from disk and the built package's wiring are integration tests. Each top-level `describe` names its kind, as the [`.agents` scripts' tests](../../AGENTS.md#checking-the-agents-scripts) do. Every run first builds the package, then bounds each test at 2 minutes, as the [hang dump](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds) bounds .NET tests. From the repository root:

  | Run | Commands |
  | --- | --- |
  | Build, before any run | `npm ci` then `npm run build`, in `src/Api/NodeClient/` |
  | Unit tests | `node --test --test-timeout=120000 --test-name-pattern="\(unit\)" "tests/Api/NodeClient/*.test.mjs"` |
  | Every kind | `node --test --test-timeout=120000 "tests/Api/NodeClient/*.test.mjs"` |

  The 2-minute bound is decided by the session, to confirm.
- **Each release also holds the .NET client's `.nupkg` and the Node.js client's `.tgz`**, packed with `dotnet pack` and `npm pack` and given the tag's version, as the [Publish job](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) gives it to the app. They're attached to the draft before it's published. No package feed gets them.

### The desktop app carries its own .NET runtime

The desktop app is self-contained: it carries the .NET runtime it runs on, so installing it needs no runtime install and no administrator rights, as the [desktop Shell](desktop/shell.md#velopack-installs-the-app-and-keeps-it-up-to-date)'s per-user install requires.

- **A .NET security fix reaches users only in a release of ours**, since a self-contained app's runtime is upgraded only by releasing a new version of the app ([self-contained apps](https://learn.microsoft.com/en-us/dotnet/core/deploying/#publish-as-self-contained)).
- **The [MCP bridge](desktop/mcp-server.md#an-assistant-reaches-it-through-a-pipe-and-a-bridge-the-app-provides) compiles to one native executable (`memoria-todo-mcp-bridge.exe`) with NativeAOT** when the desktop app is published, and is placed in the app's publish output so no separate release workflow step is needed. Ordinary builds and test runs use its normal managed build so they don't wait for native compilation. Publishing the desktop app requires Visual Studio's C++ build tools, which GitHub's `windows-2025` runners include.
- Likely, but not confirmed: the runtime mostly costs size on the first install. Velopack's later updates are delta packages, binary patches of the files that changed ([delta updates](https://docs.velopack.io/packaging/deltas)), so a runtime that didn't change adds little to them.

### Three GitHub Actions workflows check pushes, run every test, and publish releases

The [platform workflow table](android-releases.md#two-platform-test-workflows-replace-run-all-tests) owns names and triggers. Desktop and Android have separate tests and releases. All workflows use the [pinned versions](#three-files-pin-every-version). Their files in `.github/workflows/` remain [review surface](../../AGENTS.md#contributions).

- **Each push builds the code and runs the unit tests**, in `build.yml`, with plain `dotnet test`, and builds the Android app [in a step of its own](#the-solution-doesnt-build-the-android-app-until-a-fixed-net-sdk-ships). [The next section](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue) says which unit runs it times.
- **Each platform test workflow runs every kind without publishing anything**, for that platform's [shipped-code selection](test-selection.md#the-full-suite-runs-only-in-the-cloud). Local evidence alone does not verify hosted behavior.
- **Today's Test then Tag and Release, in `release.yml`, publishes only a commit whose desktop gate passed.** It [plans, tests, tags, then publishes](releasing.md#a-release-run-plans-tests-tags-then-publishes), reusing a passed exact-commit run. Its Publish job checks out the tag and publishes the desktop installer, Velopack's update files, and the Local API clients. Velopack downloads the last desktop release, packs the new one, and uploads it ([GitHub Actions](https://docs.velopack.io/distributing/github-actions)). Android gets its own [Publish job](android-releases.md#the-android-pipeline-plans-tests-tags-then-publishes); it never joins desktop assets.
- **A failed test or build publishes nothing**, as [Fail fast](../../AGENTS.md#code-design) asks.
- **The tag is the version's only home.** The APK's [version code](https://developer.android.com/studio/publish/versioning) is computed from it.

Proposed, each a decision to confirm:

- **A tag such as `v1.2.3` gives the version 1.2.3** to the desktop app's files and its Velopack package. A version tag is `v` followed by three numbers, `<major>.<minor>.<patch>`, with no leading zeros, as [Semantic Versioning](https://semver.org/#spec-item-2) requires. The [version tag script](version-tags.md#the-script-holds-the-version-tag-rule-and-the-release-run-asks-it) holds this rule in code, and the Publish job asks it for the version of the tag it checked out.
- **Only a commit on the default branch is released.** The release run's Plan and Tag jobs give the tested commit to the version tag script, which [refuses one](version-tags.md#on-github-the-script-tags-the-commit-its-given) that isn't on the default branch, as git's [`merge-base --is-ancestor`](https://git-scm.com/docs/git-merge-base#Documentation/git-merge-base.txt---is-ancestor) checks. Velopack updates every installed copy, so a tag on an unmerged branch would otherwise reach every user.
- **[Android releases](android-releases.md#the-android-pipeline-plans-tests-tags-then-publishes) owns readiness.** Stable releases are the default; its prerelease input allows signed test APKs without offering them to installed phones. This is decided by the user.
- **The app's name lives only in the `Product` property of `Directory.Build.props`**, which the build writes into every assembly, where the desktop platform's [App name](desktop/README.md#the-platform-runs-the-app-and-the-composition-root-builds-it) reads it. The Publish job reads it with `dotnet msbuild <project> -getProperty:Product` ([evaluate properties](https://learn.microsoft.com/en-us/visualstudio/msbuild/evaluate-items-and-properties)) for the installer and the release, and fails when it's empty.
- **The release is published only when every file is attached, named with the app's name and its version**, such as `<name> 1.2.3`. The Publish job uploads to a draft, which no user and no installed app sees, and publishes it as its last step, so a failed upload leaves no release that's missing a file ([`vpk upload github`](https://docs.velopack.io/reference/cli/content/vpk-windows) leaves a draft unless told to publish). It holds the installer and Velopack's update files, packed under the app's [installer ID](desktop/shell.md#velopack-installs-the-app-and-keeps-it-up-to-date), but not Velopack's portable zip, since a zipped folder was [ruled out](desktop/shell.md#ruled-out). It carries its version's notes from the [changelog](../contributing/changelog.md), which the desktop app's [What is new](desktop/updates.md#what-is-new-shows-each-newer-releases-notes) shows; the job takes them from the [version tag script](version-tags.md#a-version-is-tagged-only-when-the-changelog-has-its-notes) before building, and fails without them. Not confirmed: that Velopack also shows them as the GitHub release's description.
- **The desktop app is built for x64 processors only.** Windows on Arm runs it through emulation ([emulation on Arm](https://learn.microsoft.com/en-us/windows/arm/apps-on-arm-x86-emulation)).
- **Each job's token gets only the permissions its job needs.** The timed job writes issues, the release run's Plan job also reads Actions results (`actions: read`), which listing a commit's runs needs, and only its Tag and Publish jobs write the repository's contents, which a tag and a release need ([`GITHUB_TOKEN`](https://docs.github.com/en/actions/tutorials/authenticate-with-github_token)).
- **Every job names its runner image exactly**, so a new image arrives only when you change the name ([runner images](https://github.com/actions/runner-images)). PC builds and APK signing use `windows-2025`; the Android emulator uses `ubuntu-24.04`.
- **The workflow uses only GitHub's own actions, each pinned to its major version.** GitHub already runs the jobs, so its actions add no one new to trust.
- **The Publish job gives its token to Velopack's download of the last release**, so GitHub's lower limit for requests without a token doesn't fail it ([rate limits](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api)).

Not confirmed: that a GitHub-hosted Windows runner can show a tray icon and a message box, which the desktop's integration tests need. Reports disagree on whether its session has a desktop ([FlaUI on GitHub Actions](https://www.chrismalpass.net/posts/flaui-github-actions-cicd/), [The Green Report](https://www.thegreenreport.blog/articles/integrating-flaui-tests-into-a-cicd-pipeline-with-github-actions/integrating-flaui-tests-into-a-cicd-pipeline-with-github-actions.html)). If it can't, every Run Desktop tests run and every desktop release run's Tests job fails, so no desktop release can be published, until this page picks another place for those tests. Android's gate runs no desktop screen tests.

### The workflow times the unit run, and a slow run opens one issue

The [push workflow](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases), `build.yml`, times a push's unit run, not counting the build, against the time limit [AGENTS.md](../../AGENTS.md#test-design) sets for the unit suite. Only that workflow acts on the limit: it alone opens, updates, and closes the issue below.

- **A unit run on a PC prints its duration, and nothing else.** It doesn't fail on the limit, doesn't send work back, and doesn't open or update an issue. Plain `dotnet test` already prints the duration: its run summary ends with a `duration:` line, which counts from the end of the build to the end of the run ([the summary](https://github.com/dotnet/sdk/blob/main/src/Cli/dotnet/Commands/Test/MTP/Terminal/TerminalTestReporter.cs), [where the count starts](https://github.com/dotnet/sdk/blob/main/src/Cli/dotnet/Commands/Test/MTP/MicrosoftTestingPlatformTestCommand.cs)).
- **The limit is one value in [the workflow file](../../.github/workflows/build.yml), `UNIT_RUN_LIMIT_SECONDS`, its only home.** You change it there. Other pages link to this section rather than repeat the number.
- **A unit run over the limit opens a GitHub issue that lists each test's time, slowest first.** The push itself stays green.
- **Only one such issue is open at a time.** When the issue already exists, the workflow adds a note to it instead of opening another. The note holds the run's duration and, like the issue, each test's time, slowest first.
- **The workflow closes the issue when a timed run is under the limit**, so raising the limit also closes it.
- **The workflow needs permission to write issues**, which its `permissions` key grants to the token GitHub gives each run ([`GITHUB_TOKEN`](https://docs.github.com/en/actions/tutorials/authenticate-with-github_token)).
- **Only pushes to the default branch are timed, one run at a time.** Pushes to the proof branch and other branches never open a timing issue. The timing job runs in a GitHub Actions [concurrency group](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency), so each run waits for the one before it to finish, and two runs can't each open an issue. When several runs wait, GitHub keeps only the newest, so the latest push is always timed.

Proposed, each a decision to confirm:

- **Each test's time comes from the JUnit reports xUnit.net writes**, one per test project ([xUnit.net on MTP](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)), and the run's duration from the `duration:` line. The timed run adds xUnit.net's JUnit report option and one results folder to plain `dotnet test`. Neither changes which tests run. The option is `--report-xunit-junit` in the pinned xUnit.net v3 4.0.2, as [the workflow](../../.github/workflows/build.yml) uses it, not the `--report-junit` its documentation names. The unit job hands the reports and its console output to the timing job.
- **A small C# program, `Memoria.ToDo.Testing.UnitRunTiming`, decides what to do and writes the text**: open the issue, add a note, close it, or nothing. The workflow passes it the run's files, the limit, and whether the issue is open, then makes the GitHub calls, so the program does no network I/O. It lives in `tests/Testing/UnitRunTiming/`, beside the kind attributes, and its tests in `tests/Testing/Tests/UnitRunTiming/`, in [`Memoria.ToDo.Testing.Tests`](#each-part-keeps-its-tests-in-one-test-project). [Its command line](#the-timing-program-reads-the-runs-files-and-prints-one-word) is below.
- **The workflow finds the one issue by a label of its own**, so editing the issue's title doesn't break it. The label and the issue's title are constants in the workflow file, and the program writes only the text. The workflow creates the label when it first opens the issue.
- **A failed unit run isn't timed.** The push is already red, and the times would describe a run that stopped early.

The workflow's timed runs confirm the `duration:` line with the pinned .NET 11 SDK, and the test times in xUnit.net's JUnit reports: [issue #1](https://github.com/RazMake/Memoria-ToDo/issues/1) lists both.

Likely, but not confirmed: hosted runners' timings vary from run to run, so noise alone can open an issue, which is one reason the limit is easy to change.

Starting each test project's test application takes much of the limit, as [the measurements](#each-part-keeps-its-tests-in-one-test-project) show, so each part keeps its tests in one test project.

#### The timing program reads the run's files and prints one word

The workflow runs the [timing program](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue) after a passing unit run. The program prints its decision as one word and writes the issue's text to a file, so the workflow parses nothing. Proposed, each a decision to confirm.

The program takes the five arguments the table lists, each required once:

| Argument | What it gives |
| --- | --- |
| `--reports <folder>` | The unit run's results folder. The program reads every `*.junit.xml` file in it and its subfolders. |
| `--test-output <file>` | The unit run's saved console output, which holds the `duration:` line. Terminal color codes in it are ignored. |
| `--limit-seconds <number>` | The time limit, a positive number with `.` for decimals, such as `5` or `2.5` |
| `--issue-open <true or false>` | Whether the timing issue is open now |
| `--text-file <file>` | Where the program writes the issue's text, in Markdown |

The next table lists what the program decides in each case. A run is over the limit only when its duration is greater than the limit:

| The run is | The issue is | It prints | It writes to the text file |
| --- | --- | --- | --- |
| Over the limit | Not open | `open` | The issue's text: the run's duration, the limit, and each test's time |
| Over the limit | Open | `note` | A note with the same content |
| At or under the limit | Open | `close` | One line with the run's duration and the limit, for the closing comment |
| At or under the limit | Not open | `none` | Nothing, and it doesn't create the file |

- **Each test's time is a row of a Markdown table**, with columns for its class, its name, and its time in whole milliseconds. Rows go slowest first, and tests with the same time go by class, then name. Every test case in the reports is listed. The text gives the limit in seconds, such as `2.5 s`.
- **A text longer than GitHub's limit of 65,536 characters for an issue or a comment keeps the slowest tests that fit**, and ends by saying how many were left out ([body limit](https://github.com/orgs/community/discussions/41331)).
- **Exit code 0 means the program decided**, whatever it printed. **Exit code 1 means the input is invalid**: the program prints one line naming the problem to the error output, prints nothing else, and writes no file, so the workflow step fails before any GitHub call. Any other non-zero code is a crash, which also fails the step.
- **The program checks every input before it writes anything.** Input is invalid in these cases:
  - **Arguments**: one is missing, repeated, or unknown; the limit isn't a positive number; `--issue-open` is neither `true` nor `false`; or the text file's folder doesn't exist.
  - **Reports**: the folder doesn't exist or holds no report, a report isn't JUnit XML, or a test case has no time in seconds. A report with no test cases is valid, since a test project may have no unit tests.
  - **Console output**: it doesn't have exactly one `duration:` line, or the duration isn't in the [summary's format](https://github.com/dotnet/sdk/blob/main/src/Cli/dotnet/Commands/Test/MTP/Terminal/TerminalTestReporter.cs) with hour, minute, second, and millisecond parts, such as `312ms`, `4s 312ms`, or `1m 05s 012ms`. A run of a day or more is rejected.
- **Its unit tests give the deciding code text, not files**, so they do no I/O. A few integration tests run the program on files, to check its arguments, the printed word, the text file, and the exit codes.

Not confirmed: whether the `duration:` label is translated when the runner's language isn't English. If it is, the program fails with exit code 1 and names the missing line.

### A Linux job runs the Android tests on an emulator before each release

From Android's second [delivery step](android/README.md#delivery-backlog), its own [test workflow](android-releases.md#two-platform-test-workflows-replace-run-all-tests) has a Linux emulator job. It runs the Android test app's native UX and integration tests. Only the Android release requires this job; desktop releases never call or wait for it.

- **The job runs on Linux because GitHub states the emulator's hardware acceleration only for its Linux runners** ([GitHub-hosted runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)). Likely, but not confirmed: its Windows runners can't run the emulator, because they lack nested virtualization; an issue about it is open ([runner-images issue 9343](https://github.com/actions/runner-images/issues/9343)).
- **The workflow installs the emulator's host libraries before running it.** It installs `libpulse0` from Ubuntu's package servers: the emulator loads PulseAudio's client library even with `-no-audio`. A package installation failure stops the job. The workflow owns these system packages; the [emulator script](#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on) owns the Android SDK tools. Decided by the session, a decision to confirm.
- **[DeviceRunners](#devicerunners-runs-the-android-test-app) installs and runs the host and collects its TRX results.** Production configuration follows the verified setup in the [proof record](#devicerunners-proof-passed-on-hosted-linux), with bounded boot, test execution, and diagnostics.
- **A failed test, skipped test, empty selection, missing report, or emulator startup fails Android's gate.** Reports and bounded device diagnostics are retained before the job stops its own emulator. A zero exit code alone is insufficient.

**You chose on November 30, 2026 to check the real app's startup too**, not only the test host's screens. Within the emulator command, before running the test host, `android-device-tests.mjs` builds and installs the Android app from the [release metadata's](../../.agents/release-platforms.json) Android root, using the emulator's ABI. It clears only that app's data on the emulator it owns, then resolves and opens the installed launcher. A completed launch, a running app process, and an app screen in front are required; a crash or a failed command fails the gate. This covers the [composition root](android/platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen), which the test host never runs. Attached-phone runs do not install or clear the real app. It checks startup before setup, not completing setup or restoring an existing clone.

Decided by the session, a decision to confirm: each startup command uses the runner's existing test hang bound; building and installing use its existing build bound, so build time never consumes the time allowed for a launch or a test. The script's unit tests cover successful startup and failed launches with fake commands; the real emulator run is the integration check, deferred locally under the [emulator availability rule](#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on).

The workflow uses the shared platform run check; it does not inspect desktop results.

### The startup check waits until the app's own screen is in front

The [startup check](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) passes only once a screen of the app, other than Shell's see-through entry screen, is the screen in front, as Android's event log reports. Only then does it check the app's process and the screen in front, once each. Decided by the session on December 5, 2026, each a decision to confirm, after [run 47549287248](https://github.com/RazMake/Memoria-ToDo/actions/runs/47549287248/job/145765013603) failed this way.

**One look right after the launch can come too early.** The launcher is Shell's [entry screen](android/shell.md#four-ways-lead-into-the-app), which opens where the app leads, then closes. `am start -W` returns once that entry screen is drawn, not once the screen it opens is ready. The failed run's saved Logcat shows the order:

| Time | What the Logcat shows |
| --- | --- |
| 17:48:33.490 | Android displayed the entry screen, which ended the launch command |
| 17:48:33.492 | Shell logged that opening the app leads to Configure |
| 17:48:33.611 | Android started Configure's screen |
| 17:48:33.674 | The check's one `dumpsys activity activities` ran |

The snapshot ran during the handoff to Configure. The saved Logcat shows no crash, but did not retain the activity dump, so it cannot confirm which resumed fields that snapshot contained.

- **It waits on Android's own signal.** After the launch and the process check, one `logcat` on the emulator reads the app process's event log and keeps only `wm_on_top_resumed_gained_called` entries. Android writes one each time a screen becomes the one in front, naming the screen ([event tags](https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/app/EventLogTags.logtags), [where `Activity` writes it](https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/app/Activity.java)). Logcat exits at the first entry that names a screen other than the entry screen. It reads the log from its start before following it, so an entry written before it started still counts ([logcat's `--pid`, `-e`, and `-m`](https://android.googlesource.com/platform/system/logging/+/refs/heads/main/logcat/logcat.cpp)).
- **The wait has the test hang bound**, as each startup command already does. Nothing sleeps, polls, or retries.
- **Then it checks once more.** The app still has exactly the one process it watched, so a crash or a restart fails. And the system-wide `ResumedActivity:` line of `dumpsys activity activities` names a screen of the app other than the entry screen ([where Android prints it](https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/services/core/java/com/android/server/wm/ActivityTaskManagerService.java)). It no longer reads `topResumedActivity=`, which Android prints for each task, or `mResumedActivity:`, which current Android doesn't print.
- **A failure says what Android saw.** Every failure after the launch names its step, and adds the app's latest screen events from the event log and the `ResumedActivity:` line, each read once with the same bound. A diagnostic read that fails is noted beside the failure and never replaces it. The emulator script's saved Logcat stays as it is.
- **It checks that a screen opens, not which one**, so where the app leads stays [Shell's](android/shell.md#four-ways-lead-into-the-app). It relies only on the launcher being the entry screen that closes. Attached-phone runs stay unchanged, since they don't run the startup check.
- **A crash before any screen opens fails when the hang bound runs out**, not at once. The failure then shows no screen event, and the saved Logcat holds the crash.

The script's unit tests give these steps made-up command output. The event tag and Logcat's message filtering are also present in the [Android 16 event tags](https://android.googlesource.com/platform/frameworks/base/+/refs/heads/android16-release/core/java/android/app/EventLogTags.logtags) and [Logcat source](https://android.googlesource.com/platform/system/logging/+/refs/heads/android16-release/logcat/logcat.cpp). Not confirmed until the next Linux job: the full startup sequence on the pinned emulator image.

### DeviceRunners runs the Android test app

You approved [DeviceRunners](https://mattleibow.github.io/DeviceRunners/articles/using-dotnet-test.html) and its MAUI test-host dependencies for Android delivery step 2. This does not make the production Android app a MAUI app. PC tests retain Microsoft.Testing.Platform (MTP); only device commands use a separate VSTest configuration derived from the SDK pin. The root `global.json` stays in MTP mode.

Dependencies are pinned through the existing version files, and the host generates its Java launcher name from its application ID. The [proof record](#devicerunners-proof-passed-on-hosted-linux) holds the original verified setup. `node .agents/android-device-tests.mjs --project tests/Android/Tests/Memoria.ToDo.Android.Tests.csproj` builds and runs with an isolated VSTest configuration. Add `--namespace` for an affected selection, `--device` or `DEVICE` for a device, `--emulator` for the [local emulator](#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on), and `--results-directory` for a new report folder. The command retains the test hang bound, rejects skipped, empty, interrupted, or incomplete TRX results, and stops only its selected test host.

**The device run bounds silence, not its total length, with the [test hang bound](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds).** Decided by the session on December 3, 2026, a decision to confirm, after [run 47192548368](https://github.com/RazMake/Memoria-ToDo/actions/runs/47192548368) failed after 81 of its 104 tests passed and none failed. DeviceRunners waits 30 seconds for more test data by default (`DeviceRunnersDataTimeout` in its pinned package's props), as long as the test helpers' own waits. It closed the connection exactly 30 seconds after the last result and called the run a crash, though Logcat showed the test process still running shortly before the cutoff and no crash. The evidence does not identify which test was waiting or why.

- **The script gives DeviceRunners the hang bound as its wait for more test data.** It reads the one value in `Directory.Build.props` that it already reads, giving the helpers' shorter waits and cleanup time to report a failure. This does not guarantee that every failure can report: an unbounded wait or a stalled connection still ends the run after the hang bound with no data.
- **The hang bound is not a limit on the whole device command.** That command also builds and installs the test host and runs every selected test, so a total limit tightens as tests are added and can end the run before DeviceRunners saves its report and Logcat. The command keeps only the scripts' shared ceiling for long commands. Each [startup check](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) command keeps the hang bound.
- **Its tests check the command, not a device.** The script's tests check that the device run gets the hang bound as its data wait, on the emulator and on an attached device, and no short commandwide limit. The next Linux job must confirm the device run. The reason it stopped sending results remains unknown; this change fixes the premature cutoff, not a proven native-screen defect.

Ruled out for this runner:

- **A custom xUnit.net v3 instrumentation runner started by XHarness:** avoids MAUI but adds runner code to maintain.
- **No native UX tests:** checks only view models, not Android screen behavior.

### A local emulator runs the device tests only when Windows Hypervisor Platform is on

Your PC runs the Android test app on an emulator only when it can. The emulator needs Windows Hypervisor Platform, an optional Windows feature, when Hyper-V is on ([emulator acceleration](https://developer.android.com/studio/run/emulator-acceleration)). You decided on November 28, 2026: when the feature is on, the session's end runs the device tests on a local emulator; when it's off, the session runs none, and the [Linux job](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) checks them after you push to `main`. No session starts a cloud run itself. On the PC this was decided on, Hyper-V is on and the feature is off, so it runs none.

You also decided that one check says whether the machine can run the emulator, and two scripts ask it: [Test selection's](test-selection.md#a-script-turns-the-changed-files-into-the-commands-to-run) script prints the device commands only when it can, and `android-device-tests.mjs --emulator` refuses when it can't, as a second guard. And you decided the emulator's system image is pinned, but not the emulator program. The details are proposed, each a decision to confirm:

- **One script, `.agents/android-emulator.mjs`, owns the emulator**, for your PC and the Linux job alike. It checks whether the machine can run the emulator: on Windows, that Windows Hypervisor Platform is on; on Linux, that `/dev/kvm` can be used. Then it installs the emulator and the pinned system image into the [workload's Android SDK](#the-pinned-workload-set-decides-the-jdk-and-android-sdk), creates the emulator's device in a private home, boots it without a window with the Linux job's settings and time bounds, runs a command against it, saves a bounded Logcat, and stops it. The Linux job's own install, create, boot, and stop steps move into the script, so each rule has [one home](../../AGENTS.md#core-rule-no-duplication). On your PC its folders are under `%LOCALAPPDATA%\Memoria-ToDo`, like the pinned SDK.
- **The script pins the system image, `system-images;android-36;google_apis;x86_64`**, the one the Linux job uses today, so a local run and the cloud run test the same Android. The emulator program is the latest that `sdkmanager` offers, and each run logs its version, so a run that changed with it can be explained.
- **`android-device-tests.mjs` takes `--emulator`** to run its tests on that emulator, booted and stopped within the one command, so no emulator outlives a session. Without the feature, `--emulator` refuses at once, before building, and names the feature and how to turn it on. With the feature on, an emulator that can't boot or isn't accelerated fails the run, as a failed test does: it never quietly runs nothing. `--emulator` with a device named by `--device` or `DEVICE` is refused, since the two name different devices.
- **Tests run only on the emulator the script started.** Decided by the session, a decision to confirm: the script refuses to start when another emulator already holds its port, which `adb devices` lists as `emulator-5554`, and names it; and it fails at once when its emulator's process exits before booting, rather than waiting out the boot bound. It first stops the boot command still waiting, so the run ends right away.
- **The check reads the feature without administrator rights**, through Windows' optional-feature records, so it works in any session. A state it can't read, or doesn't know, fails the script that asked, naming the problem, rather than answering that the emulator can't run. Test selection's script asks only when it selected device tests, so a session without them never depends on the check.
- **[Test selection's](test-selection.md#a-script-turns-the-changed-files-into-the-commands-to-run) script decides whether the session runs them.** It asks the same check, and prints the device commands, with `--emulator`, only when the emulator can run. Otherwise it prints no device command, but a line naming the device tests it left to the Linux job, and why. So the agents follow the printed commands and never judge the hardware themselves.
- **Its tests are mostly unit tests.** They give the check made-up readings of the feature and `/dev/kvm`, and check the decision, the refusal, and its message. One integration test runs the real check and sees a well-formed answer, installing nothing. Only the Linux job boots an emulator.

Not confirmed: whether the emulator boots headless with hardware acceleration on a Windows PC with Hyper-V and Windows Hypervisor Platform on. No PC here can check it, so the first PC with the feature on checks it at its first session's end.

### DeviceRunners proof passed on hosted Linux

[Run 46090139476](https://github.com/RazMake/Memoria-ToDo/actions/runs/46090139476) passed on `ubuntu-24.04` with an accelerated Android API 36 x64 emulator. The [never-merged proof](https://github.com/RazMake/Memoria-ToDo/tree/cd4cd87f42be7112ed74d91068f11f8bce303c91/proofs/DeviceRunners) uses SDK 11.0.100, DeviceRunners 0.1.0-preview.12, MAUI controls 11.0.10 with DeviceRunners' compatibility package 10.0.20, and the repository's xUnit.net v3 packages at 4.0.2. The native Configure activity ran inside the test host; the production app was not launched.

| Check | Observed result |
| --- | --- |
| `Category=UX` selects the native Configure screen test | Its toolbar had the expected title and a nonzero width and height; one test passed, none skipped, exit 0 |
| An intentional assertion failure reaches the caller | One test failed for that assertion, none skipped, exit 1, with its failure in the TRX report |
| A final selection runs the screen test and the Android-process check | Two tests passed, none failed or skipped, exit 0 |

The [proof workflow](https://github.com/RazMake/Memoria-ToDo/blob/cd4cd87f42be7112ed74d91068f11f8bce303c91/.github/workflows/devicerunners-proof.yml) saves the reports, summary, and Logcat. Its intentional failure produces an error annotation even though the workflow passes: the driver requires that failure before its final passing run.

The proof needed these setup choices:

- **VSTest mode for the device command.** DeviceRunners' published targets replace `VSTest` and mark the host as not being an MTP application. The driver generates a separate VSTest configuration from the repository's SDK pin; the repository's MTP selection stays unchanged.
- **One private home for both AVD tools.** The emulator must find the descriptor that `avdmanager` creates. Startup has a bound, and Logcat collection has its own bound so an unavailable device cannot prevent saving the emulator log.
- **Android properties before selecting source files.** The source's Windows path checks select PC builds on Linux. The proof applies its Android properties to each referenced module before the source build properties can exclude Android-only files. It leaves production projects unchanged.
- **The launcher name DeviceRunners expects.** Its CLI defaults to `<package>.MainActivity`. The host generates that name from its application ID rather than repeating the ID in code.

**Confirmed by production runs:** [DeviceRunners adoption](#devicerunners-runs-the-android-test-app), with isolated VSTest device commands and MTP for PC tests. [Android run 46362844566](https://github.com/RazMake/Memoria-ToDo/actions/runs/46362844566) passed the PC tests and all 82 device tests for commit `50af60a`, with none failed or skipped. This production run covers the dual-targeted test project and its native screen tests; the original proof does not. Neither checks every Android screen, a Windows device run, or the affected-test script's final-validation device commands. The later startup fix and real-app startup check still need their own hosted run. The proof branch is never merged.

### The pinned workload set decides the JDK and Android SDK

The Android build needs a JDK and Android SDK packages, such as a platform and build tools, and none of the [three version files](#three-files-pin-every-version) names them. The pinned workload set decides both, so no fourth version file is needed.

- **The workload names every version it installs.** Android workload 37.2.31, in the pinned set, names Microsoft's OpenJDK 21.0.8, the android-37.0 platform, build tools 37.0.0, platform tools 37.0.1, and the SDK's command-line tools 21.0, in its `Xamarin.Installer.Common.props`. A new workload set brings the versions it needs.
- **Each PC or workflow job that builds Android runs the workload's `InstallAndroidDependencies` target.** It installs those packages and the JDK into the folders `AndroidSdkDirectory` and `JavaSdkDirectory` name, outside the repository, and skips what's already there ([install dependencies](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies)). On November 26, 2026, it installed all of them into empty folders, about 770 MB, and an Android app then built. The independent desktop gate and publisher must not require Android toolchain setup.
- **`AcceptAndroidSDKLicenses=True` accepts Google's Android SDK license** for the packages the target installs. The target stops without it. The [README](../../README.md#what-you-need)'s command says so, so you accept the license by running it, and the workflows pass it too.
- **[The dependency installer](../../.agents/android-dependencies.mjs) retries interrupted downloads, not the build or publication.** Local setup and every workflow that installs these dependencies use this script. It reads the Android project from [the release platform settings](../../.agents/release-platforms.json); optional `--sdk` and `--jdk` arguments select private folders. Invalid arguments fail before installation. It streams the installer's output and retries only a failed attempt with an installer error naming both `HttpIOException` and `ResponseEnded`, as the interrupted JDK download in [this release run](https://github.com/RazMake/Memoria-ToDo/actions/runs/46483568370/job/142077614136) did. There are at most three attempts, with waits of 5 and then 15 seconds. Each attempt and retry decision is logged. Other failures stop at once; exhausted retries keep the last installer's failure code, and a process that cannot start or is terminated fails explicitly.

Proposed, a decision to confirm:

- **The folders default to `%LOCALAPPDATA%\Memoria-ToDo\android-sdk` and `%LOCALAPPDATA%\Memoria-ToDo\jdk`**, beside the [pinned SDK](#three-files-pin-every-version)'s folder. `Directory.Build.props` sets them only when the build isn't given other folders. Each workflow job installs into the same folders, not into the runner's preinstalled Android SDK and JDK, whose versions the runner image picks.

### A script in this repository builds libgit2 for Android, and its binaries are committed

The Android app ships libgit2 built from the commit LibGit2Sharp pins, so both apps run the same libgit2. A script in this repository builds it, one file per ABI, only when that commit changes. The files it builds are committed with a note of the commit and the NDK that built them, so normal builds, on a PC or in the [workflow](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases), need no NDK or CMake.

- **The commit is LibGit2Sharp's.** LibGit2Sharp's own binaries come from one pinned libgit2 commit, built with CMake into a file named after that commit, the name LibGit2Sharp loads ([build script](https://github.com/libgit2/libgit2sharp.nativebinaries/blob/master/build.libgit2.sh)). LibGit2Sharp 0.32.0, the latest on November 5, 2026, carries libgit2 1.8.6 ([releases](https://github.com/libgit2/libgit2sharp/releases)), which it loads on Android as `libgit2-5853918.so`.
- **The script runs when a LibGit2Sharp update in `Directory.Packages.props` changes that commit**, and the same change commits the new files and note. So a libgit2 fix waits for a LibGit2Sharp release that carries it: libgit2 1.9.7 shipped August 13, 2026 ([libgit2 releases](https://github.com/libgit2/libgit2/releases)).
- **It builds for arm64-v8a and x86_64 with NDK r28 or later**, which aligns libraries to the 16 KB memory pages newer phones use ([page sizes](https://developer.android.com/guide/practices/page-sizes)). The released APK holds arm64-v8a, and debug builds add x86_64 for the emulator, as the [Android app](android/README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material) proposes.
- **It leaves out libgit2's own SSH and HTTPS, and with them OpenSSL and libssh2.** libgit2 tries our registered transport first ([transport.c](https://github.com/libgit2/libgit2/blob/v1.8.6/src/libgit2/transport.c)).
- **The script, its files, and the note live in `src/Android/SyncAdapters/libgit2/`**, in the project of the Android app's [adapters for Sync](modules.md#the-android-apps-adapters-for-sync-have-their-own-project), as you chose on November 28, 2026. The APK the composition root builds packs them. Proposed, a decision to confirm: the script is `build-libgit2.ps1`, and it starts from the proof's, `proofs/Android/build-libgit2.ps1` on the [proof branch](#the-throwaway-proofs-run-on-a-never-merged-branch-before-this-page-is-decided).
- **Proposed: the Android app's build fails, naming the script, `src/Android/SyncAdapters/libgit2/build-libgit2.ps1`, when no committed file has the name the pinned LibGit2Sharp loads.** So a LibGit2Sharp update that moves libgit2 can't build until the script runs. This is a decision to confirm.
- **Nothing libgit2-related goes to this repository's Releases**, which the apps read for updates.

The proof built libgit2 this way with NDK r30, the latest then ([changelog](https://github.com/android/ndk/wiki/Changelog-r30)), in about 40 seconds per ABI on a cloud dev box, and the [proof on a phone](android/README.md#a-proof-on-a-phone-comes-before-any-other-android-work) showed the result works. The script keeps the three settings the proof found the build needs:

- **`-Dinline=__inline__` in the C flags.** libgit2 builds as C90, and NDK r30's kernel headers use `static inline`, which C90 lacks.
- **SONAME left on.** libgit2 applies the file name LibGit2Sharp loads, `libgit2-5853918.so`, only when SONAME is on.
- **Stripping with `llvm-strip`.** The NDK compiles with debug information, so each file is about 8.3 MB before and 1.6 MB after.

The proof also left out the files of LibGit2Sharp.NativeBinaries, the package that holds LibGit2Sharp's own libgit2 builds, because Android would otherwise pick its Linux build.

Decided by the session for [delivery step 5](android/README.md#delivery-backlog), each a decision to confirm:

- **The Android build leaves out only the package's native files and keeps its build settings**, with `ExcludeAssets="native;runtime"`, not the proof's `all`. The package's settings name the libgit2 file LibGit2Sharp loads, `$(libgit2_filename)`, so the build check reads the name from there and never repeats it.
- **The build lists each committed file for its ABI** as an `AndroidNativeLibrary` item, as the proof did, for both ABIs in every configuration. .NET Android packs native libraries only for the build's runtime identifiers, so the app's release builds pack only arm64-v8a, and debug builds both. The libgit2 commit the script builds is read from the package's `libgit2_hash`, so it has no second home.
- **One MSBuild file beside the libgit2 files holds these settings, the build check, and the packing**, and both the Android app and the [Android test app](#each-part-keeps-its-tests-in-one-test-project) import it, since each builds its own APK and the package's assets flow to each. So the settings have one home.
- **libgit2's license sits beside the files.** libgit2 is under GPL version 2 with a linking exception, which allows shipping it in an app under another license ([COPYING](https://github.com/libgit2/libgit2/blob/v1.8.6/COPYING)), so its license text ships with it.

Not confirmed: that two runs of the script with the same commit and NDK build identical files. A reviewer can check a committed file only by rebuilding it and comparing.

### The APK signing key lives in a GitHub Actions secret, backed up offline

Every update must be signed with the same key ([app signing](https://developer.android.com/studio/publish/app-signing)), so losing it ends updates. The key store lives in a GitHub Actions secret, so only [Android Publish](android-releases.md#the-android-pipeline-plans-tests-tags-then-publishes) can sign the APK. Desktop publishing and test jobs receive no Android signing secrets. You keep an offline backup of the key store and its passwords outside GitHub.

- **Only the job that publishes a version tag uses the signing secrets.** A workflow reads a secret only where it names it ([secrets](https://docs.github.com/en/actions/concepts/security/secrets)), and only you commit workflows, as [Contributions](../../AGENTS.md#contributions) says.
- **The key never enters the repository.** Development builds and the proofs use the SDK's debug key, whose APKs can't update a released app.

The release key store is PKCS12, stored as base64 in `ANDROID_KEYSTORE_BASE64`. Its passwords are separate secrets, `ANDROID_KEYSTORE_PASSWORD` and `ANDROID_KEY_PASSWORD`; the key alias is repository variable `ANDROID_KEY_ALIAS`. Only Android Publish reads them. Never paste their values into a conversation or commit them. Keep the original signing key for every update, with an offline backup.

The build reads passwords from environment variables, not command text or logs ([publish from the command line](https://learn.microsoft.com/en-us/dotnet/maui/android/deployment/publish-cli)). Publish validates the signature and removes its temporary key file even on failure. No signing secrets are required for unit tests or the debug-signed device host.

### The Android tag determines the APK's version code

The [Android tag](version-tags.md#each-app-has-its-own-tags-and-notes) supplies its display version and `versionCode`. The code is `major * 1000000 + minor * 1000 + patch`. Minor and patch must each be at most 999; major must be at most 2,099. The Android release's Plan job refuses a version outside these bounds before tests or tagging. Desktop versions have no such limits.

This produces increasing codes for increasing Android versions, below Google Play's 2,100,000,000 limit ([Android versioning](https://developer.android.com/studio/publish/versioning)). Retries of the same tag retain the same code. Publish gets the build properties from `android-apk.mjs --build-properties <tag>`, stamps the assembly and APK, and verifies the packaged values before upload. The tag is the only version source, not a workflow run number or tag count.

## Public interface

None. No module uses the build tools.

## Failure modes

- **The Android signing key is lost**: no later Android package (APK) installs over the app, and Android's installer says so ([Android Shell](android/shell.md#failure-modes)). [Where the key lives](#the-apk-signing-key-lives-in-a-github-actions-secret-backed-up-offline) says how it's kept and backed up.
- **A project uses a module the map doesn't allow**: during development, the reviewer sees it in the project file ([Modules](modules.md#failure-modes)); when every test runs, an [architecture test](#architecture-tests-check-the-module-map) fails.
- **A test class has no kind attribute, or two**: the build fails with [our analyzer's](#our-analyzer-fails-the-build-when-a-test-class-has-no-kind-attribute-or-two) error, which names the class, and the editor underlines it as you type.
- **The pinned Microsoft.CodeAnalysis.CSharp is newer than a compiler that builds the tests**: that compiler skips our analyzer with warning CS9057, which `Directory.Build.props` [makes an error](#our-analyzer-fails-the-build-when-a-test-class-has-no-kind-attribute-or-two), so the build fails.
- **The constants file's layout changes, so `Directory.Build.props` can't read the two names its filter needs**: the filter matches nothing, and plain `dotnet test` fails with exit code 8, as [the filter's section](#plain-dotnet-test-runs-only-unit-tests-and-final-validation-runs-every-kind-of-test) says.
- **A desktop test class that uses the screen isn't in the [screen collection](#wpf-screens-get-ux-tests-on-the-pc-and-android-screens-on-an-emulator)**: when it shows a window or starts the platform test program, its own test fails, with a message that names the class and the attribute to add, as that section proposes: at once for the program, and when the test ends for a window, which closes as it loads. A class that only registers a hot key or sends input isn't caught: its tests, or another class's, fail now and then at final validation, often with a window that lost focus or hid. Running the desktop tests with `--parallel none` passes them, which points to the missing attribute.
- **A run with screen tests starts with no unlocked, connected Windows desktop**, such as a locked PC or a disconnected Remote Desktop session: dozens of desktop screen tests fail with `Win32Exception: Access is denied` from `PointerScreen.Current`, since Windows hides the pointer then. A run on 2026-11-14 failed 45 that way. [The agents' desktop check](#agents-check-the-desktop-before-they-start-screen-tests) catches this before a run starts. Proposed, a decision to confirm: [the in-test desktop check](#screen-tests-fail-at-once-when-windows-cant-give-them-the-desktop) also fails each screen test at once, with a message that names the cause, when the desktop is lost mid-run. The code is right, so nothing gets fixed: the session stops and asks you to unlock the desktop or reconnect, then runs the same commands again.
- **The Remote Desktop window is minimized during a run with screen tests**: they wait out their bounds, then fail with lost focus or missing input, since the check [can't detect it](#screen-tests-fail-at-once-when-windows-cant-give-them-the-desktop). The session asks you to keep the window open, or to set the registry value that section names, then runs the same commands again.
- **A real click's release isn't seen in time**: the failure message reports [where the click aimed, the window and capture state, and what each input stage saw](#a-real-click-the-window-never-sees-released-reports-what-it-saw). It describes what happened, not the cause; nothing retries or skips the test.
- **A test waits on something that never finishes, despite [its bounds](#every-wait-in-a-test-has-a-bound)**: after 2 minutes in which no test in its test application finishes, the [hang dump](#a-hang-dump-stops-a-test-application-that-hangs-despite-its-bounds) saves a memory dump and ends the test application, so its unfinished tests fail and the run fails, and its hang log names the hung test. It's a code defect: find the wait the bounds missed, and fix it test first.
- **Two desktop tests build their first control of a type at the same time, and the type is outside the warm-up's rule**: the run hangs. The hang dump shows many tests stuck in class constructors and in WPF's theme reading, such as `SystemResources` and `Baml2006Reader`. Widen the [warm-up's](#wpfs-first-uses-run-on-one-thread-before-any-desktop-test) rule, test first.
- **A test application crashes**, as the .NET runtime did on 2026-11-25: the run fails. The [crash dump](#a-crash-dump-saves-a-test-application-that-crashes) and its sequence file show where it crashed and which tests were running. A crash inside the runtime doesn't prove the runtime is at fault: our code or a library can corrupt memory, for example through native calls, and the runtime trips over it later. The session reports the crash with the dump's path and what the dump shows, and calls the cause unknown until the dump explains it. You decide whether to file an issue with dotnet/runtime.
- **An Android device test stops sending results**: after the [hang bound](#devicerunners-runs-the-android-test-app) with no data, DeviceRunners closes the connection and says the app "appears to have crashed", even when it is still running. The report holds only the results received, and the job keeps the Logcat. Check the logs for a crash, an unfinished test or a connection failure; completion order alone does not identify a stuck test. Find the cause before changing a native screen.
- **The real app's startup check fails**: the job log names the step, with the app's latest screen events and the screen Android had in front, as [the startup wait](#the-startup-check-waits-until-the-apps-own-screen-is-in-front) says. No screen event means no app screen came in front before the hang bound: look for a crash or a stuck Shell in the saved Logcat. Fix the cause; never add a wait or a retry.
- **A timed unit run takes longer than the limit**: the push stays green, and the workflow opens [one issue](#the-workflow-times-the-unit-run-and-a-slow-run-opens-one-issue), or adds a note to it when it's already open.
- **The timing program rejects its input**, such as a missing report: the timing job fails and names the problem, and the issue stays as it was, as [its command line](#the-timing-program-reads-the-runs-files-and-prints-one-word) proposes.
- **A platform test run's tests or build fail, including Android's [Linux job](#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) or its emulator**: the run on GitHub shows the failure. That platform's release of the commit runs its tests again in its Tests job; the other platform's release is unaffected.
- **A release run's tests, tag, or build fail**: nothing is published, or only a tag is left; [Release a version](releasing.md#a-failed-release-run-leaves-a-tag-only-once-tag-passed) says what each failure leaves and what you do.
- **An Android dependency download ends early**: [the dependency installer](#the-pinned-workload-set-decides-the-jdk-and-android-sdk) makes its bounded retries. If it still fails, local setup or the workflow stops before its Android build. Run local setup again, or re-run the workflow's failed jobs; release runs follow the release failure instructions above.
- **A release's upload fails partway**: the release stays a draft that users and installed apps don't see, beside the tag. Delete the draft on GitHub, then re-run the release run's failed jobs, as [Release a version](releasing.md#a-failed-release-run-leaves-a-tag-only-once-tag-passed) says.
- **A version tag is pushed another way, such as with `git tag`**: no workflow starts, and nothing is published. [Clear](version-tags.md#clearing-deletes-one-version-tag-here-and-on-origin) it.
- **A LibGit2Sharp update moves to another libgit2 commit, but the Android files aren't rebuilt**: the Android app's build fails and names the [libgit2 script](#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed), as that section proposes.

## Ruled out

The options below were considered and rejected, grouped by the decision they belong to.

- Which Android dependency failures are retried:
  - **Any HTTP I/O failure, or broader network failures such as DNS errors**: the observed failure only supports detecting an interrupted response; broader rules could repeat permanent failures.
  - **The whole publishing job**: it also signs and uploads the APK, which are not download operations.
- When the throwaway proofs run, and where their code lives:
  - **No exception for the proofs, with libgit2's Android build decided only as far as the proof needs and revisited later**: "Decided" would hold an open question, which the [process](../contributing/process.md#changing-the-design) doesn't allow.
  - **No exception for the proofs, with every choice decided first**: if the proof on a phone fails, the libgit2 build and Android test choices are wasted, and the riskiest check waits for every tool choice.
  - **A separate scratch repository for proof code**: you preferred a branch of this repository that's never merged.
- Which AGENTS.md rules proof code follows:
  - **Every rule**: module rules and tests first would slow down code that's thrown away.
  - **Only no-duplication and fail-fast from the code and test rules**: keeping single rules from a waived section is harder to follow and check than waiving whole sections.
  - **Keep Contributions principle 4 in full**: tests first and independent review would slow down code that's thrown away, as the waived Tests rules already accept.
  - **Waive only tests first and independent review, keeping the design step and the delivery report**: what a proof shows already goes into the design files it checks, so a design step and a report add little for code that's thrown away.
- How the code is laid out and named:
  - **One folder per module, holding its project and its tests side by side**: tests would sit beside shipping code, and paths would be deeper.
  - **One solution per part: shared library, desktop, and Android**: three solutions to keep in step.
  - **The desktop platform's test program inside the desktop test project's folder**: the test project would compile the program's files too ([default includes](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/overview#default-includes-and-excludes)).
- Where each tool and package version lives:
  - **Pinning everything except the workload set**: Android workload updates would arrive by themselves, so two machines could build different packages from one commit.
  - **Versions in each project file**: one version would live in many files, which breaks the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication).
  - **`vpk` and the Velopack package each pinned on its own, with a check that they match**: one version in two files, which the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) forbids even with a check.
  - **No `vpk` entry, with the workflow running `vpk` at the Velopack package's version** ([`dotnet tool exec`](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-exec)): it reverses the decided tool pin, and `vpk` would run only in the workflow.
- How Visual Studio Code finds the pinned SDK:
  - **The C# extension's SDK path setting in the repository's settings**: it can't name a folder through an environment variable, and each PC's folder has the user's name in it.
  - **The pinned folder on the user's `PATH` for good**: it changes the system SDK every other project uses, which the [pinned SDK](#three-files-pin-every-version) avoids.
- How F5 finds the desktop app's program:
  - **The `dotnet` launch type, which builds and starts a project by its path**: it needs C# Dev Kit ([debugger settings](https://code.visualstudio.com/docs/csharp/debugger-settings)), which the [extension recommendation](#visual-studio-code-runs-the-desktop-app-with-f5-on-the-pinned-sdk) leaves out.
  - **The .NET target written into the launch path**: the target would live in two files, which the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication) forbids.
  - **A script that asks MSBuild for the program's path and writes it into the launch configuration**: a new tool and a generated copy, for one path.
  - **Leaving the target out only for Debug builds**: one more condition, to keep a Release folder that nothing reads, since the release run's [Publish job](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) publishes the app to a folder of its own.
- Which test framework the tests use:
  - **MSTest**: it also runs on MTP and makes a new instance of the test class for each test ([MSTest lifecycle](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-mstest-writing-tests-lifecycle)); you preferred xUnit.net v3.
  - **NUnit**: by default, one instance of a test class serves all its tests, so fields carry state between them unless the class or assembly opts out ([FixtureLifeCycle](https://docs.nunit.org/articles/nunit/writing-tests/attributes/fixturelifecycle.html)). It runs on MTP only once its NUnit runner is turned on ([NUnit and MTP](https://docs.nunit.org/articles/vs-test-adapter/NUnit-And-Microsoft-Test-Platform.html)).
- Which assertion and test-double libraries the tests use:
  - **Shouldly, for clearer failure messages**: one more dependency, only to make failures easier to read.
  - **A mocking library, such as [NSubstitute](https://github.com/nsubstitute/NSubstitute)**: it invites asserting calls and call order, which [AGENTS.md](../../AGENTS.md#test-design) allows only when a requirement promises the call.
  - **FluentAssertions 8**: it needs a paid license for commercial use ([Xceed's FAQ](https://xceed.com/fluent-assertions-faq/)).
- How unit, UX, and integration tests stay apart:
  - **Separate unit and integration test projects**: you preferred one test project for every kind, with attributes marking each test's kind, and each project adds a test application that every unit run starts.
  - **A test with no kind attribute is a unit test**: a forgotten `[UX]` or `[Integration]` would run a test that does real I/O with the unit tests, and the time check would flag only a slow one.
  - **xUnit.net's built-in `[Trait("Category", "...")]`**: a misspelled kind silently puts the test in no group.
  - **A kind attribute on a class or a method, with the method's replacing the class's**: xUnit.net adds a method's traits to its class's rather than replacing them, so our attribute code would have to do the replacing.
  - **A kind attribute on each test method only**: every test would repeat its attribute.
- How tests are grouped into test projects:
  - **One test project per module**: every unit run started 15 test applications, which used up most of the 5-second limit, as [the measurements](#each-part-keeps-its-tests-in-one-test-project) show.
  - **One test project per module, leaving out modules with no unit tests**: it saves only 4 of the 15 test applications, and fewer as checks move from UX tests to unit tests.
  - **One test project for every test that runs on the PC**: it saves only two test applications. A focused run of the shared library's tests would build the whole desktop app first, and Sync's internal classes would be open to the desktop's tests too. Android still needs its own test project for its Android build.
  - **The composition root's tests in a desktop test project of their own, so the modules' tests build for an older Windows version**: one more test application in every unit run, for no gain the tests need.
  - **The architecture tests in a test project of their own**: it starts in every unit run with no unit test to run.
  - **Each part's test project in `tests/<Part>/`, around its `Fakes/` folder**: the project would compile the fakes too, unless rules in its project file left them out.
  - **New test namespaces that follow the new folders, such as `Memoria.ToDo.Shared.Tests.Sync`**: every test file would change, and the tests would check nothing new.
  - **Keeping the 5-second limit, with ReadyToRun-compiled test assemblies or fewer test projects**: build changes or a big restructuring, for an uncertain gain.
  - **Runtime settings, such as turning off .NET's profile-guided optimization with `DOTNET_TieredPGO=0`**: it saved about 3% of the run, far from enough.
- How the unit suite's time limit is checked:
  - **Fail the unit run with `--timeout` set to the limit**: a busy machine can fail on time alone, and a stopped run reports no results for the tests it didn't finish.
  - **Leave it to review, with nothing measured**: nothing would check the limit.
  - **Local runs that fail or open an issue on the limit**: only the workflow acts on the limit, so the issue has one source.
  - **The limit in a GitHub repository variable**: it isn't in the repository, and the workflow fails when it's unset.
  - **You close the issue by hand**: the workflow closes it when a timed run is under the limit, so raising the limit also closes it.
  - **A new issue for each slow push**: when the issue already exists, the workflow adds a note to it instead, with the run's duration and each test's time, slowest first.
  - **A note with only the run's duration**: you would see each test's time only from the push that opened the issue, though the slowest test can change between pushes.
  - **The timing logic written into the workflow file, in PowerShell**: it gets no unit tests, so only a push to GitHub checks it.
  - **A Node.js script with Node's own tests**: its tests would sit outside `dotnet test`, so final validation would need one more command.
  - **Finding the issue by its title**: editing the title would make the workflow open a second issue.
- Which tests `dotnet test` runs:
  - **A C# script, `build.cs`, run with `dotnet run build.cs`, for final validation and later releases**: a script to maintain, when one `-p:` property already adds the other kinds.
  - **A PowerShell 7 script**: it adds PowerShell 7 to what you need, for the same few commands.
  - **Plain `dotnet test` runs every test, and development always passes the unit filter**: a plain run during development would run UX and integration tests, which [Run timing](../../AGENTS.md#run-timing) allows only at session end.
  - **Pass `--ignore-exit-code 8`, so a run in which no test ran passes** ([MTP options](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-cli-options#platform-options)): a broken filter that matches nothing, such as one with a misspelled kind, would pass silently.
- What stops a test that hangs despite its bounds:
  - **The hang dump on the full run only, after 10 minutes**: red runs and the closing failure proof could still wait forever, and a hang would take five times as long to stop.
  - **The test platform's built-in `--timeout`**: it stops the whole run after a fixed time, which must exceed the slowest normal full run, and doesn't say which test hung ([command-line options](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-cli-options)).
  - **No backstop**: a wait the bounds missed would still hang the run.
  - **xUnit.net's per-test `Timeout`**: every test would need it, and it fails the test but leaves the stuck code running; its analyzer rule [xUnit1069](https://xunit.net/xunit.analyzers/rules/xUnit1069) asks each test to pass its cancellation token on. Its `longRunningTestSeconds` only reports a slow test.
  - **Each run's command adds the hang dump options itself**: one value in many commands, and a command that forgot them would wait forever again.
  - **The hang dump on UX and integration runs only**: a unit run had no bound, and one hung for over 5 minutes on 2026-11-19.
  - **A shorter bound for unit runs, such as 1 minute**: a second value to keep, to stop a rare hang one minute sooner.
  - **`--timeout` on unit runs only, with the hang dump kept for the other kinds**: it adds no process to the timed unit run, but it doesn't name the hung test, and a slow machine can fail on time alone.
- How the Android device run is bounded:
  - **DeviceRunners' default 30-second wait for more data**: it equals the test helpers' own waits, so it cuts off a test before its own failure reaches the report.
  - **A new, longer number for that wait**: a second hang bound to keep in step with the first.
  - **The hang bound as a limit on the whole device command**: it counts building, installing, and every test, so normal runs would hit it as tests are added, and lose their report.
  - **Retrying the run**: it hides a stuck test instead of explaining it.
- How the startup check knows the app's screen is in front:
  - **Repeating the `dumpsys` look until a screen shows**: polling, which the [test rules](../../AGENTS.md#test-design) forbid, with a guessed interval.
  - **A fixed pause before the one look**: a sleep that's too short on a slow runner and wasted on a fast one.
  - **Retrying the startup check**: it hides a real startup failure.
  - **Making the entry screen close only after its destination is in front**: a product change for a test, and `am start -W` would still wait only for the entry screen.
  - **Also ending the wait at once on Android's crash events**: a faster failure, but it matches the system's crash entries by process ID in the same filter, and a crash already fails at the bound.
- How parallel desktop tests avoid WPF's first-use deadlock:
  - **A hand list of types to warm up**, such as `ContentPresenter` and the types in the hang dump: cheapest, but each new control can bring the hang back, and it would show only as a rare 2-minute hang.
  - **Applying each control's template on one thread, without a window**: slower, since it reads every theme style, and it needs a list of controls or code that builds them. Running the class constructors already removes what the deadlock needs: a class constructor still running.
  - **Running the WPF unit classes one at a time, in one collection**: screen tests still run beside them, so the race stays. About 50 classes would lose their parallelism, against the timed unit run, and a class left out would need its own guard.
  - **A cap on parallel threads in `xunit.runner.json`**: it only lowers the chance, and the file is shared, so every test project would slow down.
  - **A module initializer instead of an assembly fixture**: it also runs when tests are only listed, and a failure there is a confusing `TypeInitializationException` for the whole assembly.
  - **Waiting for WPF's fix**: the issue has been open since 2022, with no release planned.
- How a test application that crashes is caught:
  - **Windows Error Reporting's local dumps on one PC**: a registry setting outside the repository, so other PCs and the workflow's runner would keep no dump.
  - **Only recording the crash as left open**: without a dump, nobody can find its cause or report it.
- When the in-test desktop check runs, and what it checks:
  - **Once, before the first screen test, from a fixture of the screen collection**: simplest, but a desktop that locks during the run goes back to slow failures.
  - **A fixture of the whole test assembly**: it would fail unit tests on a PC without a desktop.
  - **The three checks, plus a test window that must take focus within a short bound**: closer to what the tests need, but slower, it can steal focus from you, and it isn't confirmed to detect a minimized Remote Desktop window either.
- How a test outside the screen collection is stopped from using the screen:
  - **An analyzer rule that a class showing a window or starting the platform test program carries the collection attribute**: every helper would need a marker, and some helpers decide at run time whether to show a window, such as the Formatted view's description screen.
  - **A check after each test outside the collection for a visible window of the test process**: screen tests run beside it, so their windows would fail the wrong test, and a window closed before the test ends goes unseen.
  - **Throwing from the window's load handler**: WPF raises it from its dispatcher, outside the test's code, so the exception ends the test process, and the run loses every other test's result.
- Which waits in a test get a bound:
  - **Every await in every test**: it also covers a unit test's code that hangs by mistake, but takes hundreds of edits, mostly in Sync's unit tests, for waits that can't block.
- Which tools run a UX test of one screen:
  - **WPF tests that start their own STA thread and dispatcher, instead of Xunit.StaFact**: we'd write and maintain that thread code, to save one dependency.
- How Android modules build for their tests:
  - **Android modules build only for Android, and all their tests run on an emulator at final validation**: no unit tests during development for four modules.
  - **Each Android module splits into a logic project and an Android project**: it breaks [one project per module](modules.md#a-module-is-one-capability-behind-a-small-interface), an architecture change.
- How the architecture test knows the module map:
  - **The map in a data file, with a script that writes the tables in `modules.md`, as [generate.mjs](../../.agents/generate.mjs) writes agent files**: a generator and a staleness check to maintain, when the test can read the tables.
  - **The test lists the allowed references itself**: a second home for the map, which breaks the [no-duplication rule](../../AGENTS.md#core-rule-no-duplication), and a map change that skips the test goes unnoticed.
- How a test class with no kind attribute, or two, is found:
  - **An architecture test that reads every built test project**: it catches a missing or doubled attribute only when every test runs, at final validation and in the platform test workflows, not when you build.
  - **A tool that reads each built test project after it builds**: the editor shows nothing, and the Android test project builds for Android, which adds moving parts.
  - **Kind-specific test attributes, such as `[UnitFact]`, with Microsoft's [BannedApiAnalyzers](https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md) banning plain `[Fact]` and `[Theory]`**: the kind would move from the class to each method, reversing the [decision to mark each class](#attributes-mark-each-tests-kind), and every test attribute, `[WpfFact]` included, would need a version for each kind.
  - **The tester lists them with two `dotnet test --list-tests` runs at final validation**: nothing fails on its own, and how the filters behave in those listings wasn't confirmed.
  - **No check, leaving it to the reviewer**: a missing attribute is easy to miss.
- Which classes the analyzer checks:
  - **Only classes that declare a test method**: a derived class that only inherits its tests would go unchecked.
- How `Directory.Build.props` gets the trait name and the unit kind name:
  - **It keeps its own copy, with an exception in AGENTS.md for values a tool can't read**: the [core rule](../../AGENTS.md#core-rule-no-duplication) would gain an exception.
  - **It writes the constants file before each compile**: this reverses the one checked-in C# file, and the constants don't exist until the first build, so a fresh clone shows errors in the editor.
- What the analyzer's tests build on:
  - **Microsoft's analyzer-testing packages, such as Microsoft.CodeAnalysis.CSharp.Analyzer.Testing**: by default they download reference assemblies from NuGet during a test ([ReferenceAssemblies](https://github.com/dotnet/roslyn/blob/main/src/RoslynSdk/Microsoft.CodeAnalysis.Testing/Microsoft.CodeAnalysis.Analyzer.Testing/ReferenceAssemblies.cs)), which is real I/O. Avoiding that means supplying the references ourselves, as we do without them, so they'd add packages for little.
- Where the kind attributes and the analyzer live:
  - **A part's Fakes project**: test projects in every part use the attributes, and each Fakes project has another job, holding one part's fakes.
  - **One project, `Memoria.ToDo.Testing`, in `tests/Testing/`**: the analyzer's project and the testing test project can't sit in folders inside it, since it would compile their files too, so `tests/` would gain folders that mirror nothing, instead of one.
- Where Sync's integration tests find an SSH git server:
  - **A real OpenSSH server on the machine, such as Windows' optional one**: it needs administrator rights and machine state that tests share, and GitHub's hosted runners run service containers, such as an SSH server, only on Ubuntu ([service containers](https://docs.github.com/en/actions/tutorials/use-containerized-services/use-docker-service-containers)).
  - **Real hosts, with a test repository and a stored key**: tests would share one repository, need a secret on every machine, and fail offline.
- Whether git's version is pinned for Sync's integration tests:
  - **Pin git's version**: every PC and the workflow would install one git version, with a version file and an install step to maintain, for a protocol that likely doesn't change.
- Whether the desktop app carries its own .NET runtime:
  - **Framework-dependent, with Velopack installing the .NET Desktop Runtime first** ([bootstrapping](https://docs.velopack.io/packaging/bootstrapping)): the .NET installer installs system-wide ([install on Windows](https://learn.microsoft.com/en-us/dotnet/core/install/windows)), so it likely needs administrator rights, which the per-user install avoids.
- Where builds and releases run:
  - **A release command on your PC, with your GitHub token**: releases would depend on one PC, and nothing would check pushes.
  - **The workflow checks pushes, and releases are made on your PC**: two paths would build the same apps.
- What a desktop release holds, and which tags make one:
  - **Prerelease tags, such as `v1.2.3-beta.1`**: nothing installs or tests a prerelease yet.
  - **A tag on any commit**: a commit nobody merged would reach every installed copy through updates.
  - **A draft release you publish by hand**: one more step for each version, after every test has passed.
  - **Velopack's portable zip as well**: a second way to install, which users would have to choose between.
  - **An Arm64 build as well**: a second package to build and test, while emulation already runs the x64 one.
  - **One token with every permission for the whole workflow**: a step that only builds could change the repository.
- Whether the workflow file is review surface:
  - **Leave the review-surface list unchanged**: a change to the time limit or to how the workflow uses the signing secrets would show only in a commit diff.
- Which tests the workflow runs:
  - **Every test kind on each branch push, in `build.yml`**: each branch push would wait for UX and integration tests, which already run at final validation and in the platform test workflows, which each release run calls or reuses.
- Where Android UX tests and tests on a device run before a release:
  - **You run them on your PC, with an emulator, before you release**: nothing checks that they ran, and releases again depend on your PC, which the [workflow](#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases) was chosen to avoid.
  - **A self-hosted runner on your PC runs them as a job of the release workflow**: your PC must be on for each release. GitHub recommends self-hosted runners only for private repositories, since a pull request from a fork can run code on the machine, and this repository is public ([self-hosted runners](https://docs.github.com/en/actions/how-tos/manage-runners/self-hosted-runners/add-runners)).
- How the JDK and Android SDK versions are chosen:
  - **Nothing pinned, with each PC and runner using what it has**: two machines could build different packages from one commit, which [pinning the workload set](#three-files-pin-every-version) prevents.
  - **A `.java-version` file pinning the JDK's major version**: the pinned workload already names the JDK it installs.
  - **The runner's preinstalled Android SDK and JDK**: the runner image would pick their versions, not the pinned workload.
- How libgit2 is built for Android, and where its binaries live:
  - **Every full build compiles libgit2, cached until the pinned commit changes**: every machine, the release workflow included, needs the NDK and CMake, and first builds are slow.
  - **A separate repository publishes it as a NuGet package**: a second repository to keep, and GitHub Packages needs a token even for public packages ([NuGet registry](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry)).
- Where the APK signing key is kept:
  - **Only on your PC, with an offline backup**: the release workflow couldn't sign the APK, so releases would move to your PC, which is ruled out above.
  - **A cloud key vault the workflow reads**: it needs a cloud subscription for a personal app.
- Which SDK and workload set the Android app starts on:
  - **The release candidate's workload set, `11.0.100-rc.3.26524.4`, on the release-candidate SDK**: the app would start on a release candidate, and the move to the release would come later anyway.
  - **The Android workload with no pinned set**: every PC and runner could get a different workload, against the [three pinned files](#three-files-pin-every-version).
- Whether the Android app's first step runs anything on an emulator:
  - **The first step waits for an emulator and a test runner**, so its screens get UX tests at once: nothing Android would be built until both work.
  - **The first step builds only projects and view models, with no screen**: nothing would open on a phone.
- When the Linux job and the APK in releases start:
  - **Both with the first step**: releases would carry an app with empty screens, and the Linux job would have no tests to run.
  - **Both with the seventh step**: the Android UX tests would run only on your PC until then, and a problem with the hosted emulator would show only just before the first APK.
- Which script stops a session from running device tests on a PC that can't run the emulator:
  - **Only `android-device-tests.mjs`, whose exit code the agents read**: simpler, but its refusal would look like a skipped run.
  - **A separate check the agents run first**, as they run the desktop check: each session's agent would judge the hardware again.
- How the local emulator is pinned:
  - **The emulator program's archive too, by version and checksum, downloaded directly**: fully reproducible, but you'd update the pin by hand, and the download would bypass `sdkmanager`.

## Open questions

None. The Android test host and independent pipelines remain to be implemented.
