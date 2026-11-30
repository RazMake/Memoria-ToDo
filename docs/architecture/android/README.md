# How the Android app is built

The Android app is a .NET for Android app for adding a task in seconds on the phone and seeing the same task list as on the desktop. This page lists its four modules, the proof on a phone that came before any other Android work, the Android versions and libraries it uses, what it needs from later designs, and the steps that build it.

## Four modules make up the Android app

Each module is a project of its own, separate from the desktop module of the same name, and the [module map](../modules.md#module-map) says which modules each may use. The table lists them in the order a user meets them:

| Module | What its design file decides |
| --- | --- |
| [Shell](shell.md) | Where each way into the app leads: the app icon, the app shortcut, and the home-screen widget. Also background sync, updates, and the theme. |
| [Task editor](task-editor.md) | The full-screen Add screen: its fields, toolbar, tag chips, and draft. Task View edits a task with the same screen. |
| [Task list](task-list.md) | Task View: the list in rank order, expanding in place, swipes, reordering, the tag filter, search, resolved tasks, and the floating Add button |
| [Configure](configure.md) | The settings screen: the phone's key, the shared deletion delay, the swipe direction, and sync setup and status |

The [platform and composition root](platform.md) hold what the screens share and build the app when it starts.

The shared modules serve the phone as they serve the desktop: [Editing](../editing.md) holds the formatting and snippet commands, [Rendering](../rendering.md) turns Markdown into HTML and styled text, [Tasks](../tasks.md) holds the task files, [Contacts](../contacts.md) holds the contacts that tasks mention, and [Sync through git](../sync.md) keeps devices the same. The phone has no Contacts screen for now. Where an Android screen works like its desktop counterpart, its design file links the [desktop design](../desktop/README.md) instead of repeating it.

## A proof on a phone comes before any other Android work

The first Android build step is a throwaway proof on a phone, and it blocks all other Android work. It runs the design that [How the apps fit together](../overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport) decides, on .NET for Android: LibGit2Sharp, with libgit2 built with the Android Native Development Kit (NDK), and our SSH transport on SSH.NET. The proof:

1. Clones a repository, commits, and pushes over SSH.
2. Signs in with an RSA 3072-bit key held in the [Android Keystore](https://developer.android.com/privacy-and-security/keystore), which never lets the key out.
3. Measures how soon the Add screen accepts typing, against the [Task editor's targets](task-editor.md#add-opens-full-screen-with-the-keyboard-up).

The proof also checks what the [risks](../overview.md#risks-the-later-rows-must-resolve) ask of it, such as both forms of SSH address and the size of the Android package (APK).

The proof passed on November 6, 2026, on a Google Pixel 10 Pro with Android 17 (API level 37), and before that on an emulator with Android 16 (API level 36) on x86_64. Both runs used .NET 11 RC 3 and LibGit2Sharp 0.32.0. They showed:

- **LibGit2Sharp loads our libgit2 by name.** The app never sets `GlobalSettings.NativeLibraryPath`, and .NET found `libgit2-5853918.so` in 9 ms on the phone.
- **The app runs on CoreCLR.** The APK holds `libcoreclr.so` and no Mono runtime, and the running app mapped `libcoreclr.so`.
- **SSH.NET signs with a Keystore key the app can't read.** On the phone, the key lives in its trusted execution environment (TEE), as [Configure](configure.md#the-key-is-made-inside-the-android-keystore-and-never-leaves-it) decides. Creating it took 280 ms, and each signature 10 to 66 ms. The key offers only `rsa-sha2-512` and `rsa-sha2-256`, and each sign-in signed once.
- **Both address forms work against GitHub**, as on Windows. Two clones pushed and fetched in both directions, and the transport refused a host key that isn't on its list. On the phone, each step took 1.3 to 2.1 seconds, 0.7 to 1.2 seconds of it to connect.
- **The Add screen meets its cold-start target, and its warm-start target depends on what counts as accepting typing.** The [Task editor](task-editor.md#add-opens-full-screen-with-the-keyboard-up) records the timings. Only the phone's count, since the emulator draws its screens in software.
- **The release APK is 22.1 MB with arm64-v8a only.** It's 23.3 MB with x86_64 only, and 39.1 MB with both. libgit2 takes 0.7 MB of each ABI's share. The largest parts are the .NET assemblies (10.8 MB), the AndroidX and Material code (4.4 MB), and the .NET runtime (4.3 MB).
- **Android copies the native libraries out of the APK when it installs the app**, because the build marks the APK that way. On the phone they take another 21.9 MB, so the installed app takes about 44 MB.

If the proof fails, these fallbacks are tried in order:

1. Current JGit with Apache MINA SSHD.
2. JGit 5.13 with MINA SSHD, which the [WebIDE](https://github.com/h465855hgg/WebIDE/blob/main/gradle/libs.versions.toml) Android app uses.
3. [go-git](https://github.com/go-git/go-git) through [gomobile](https://pkg.go.dev/golang.org/x/mobile/cmd/gomobile), which adds the Go toolchain to the build.

Each fallback changes how the Android app reaches git, so [How the apps fit together](../overview.md) records it when it's taken. The [technology stack](../technology-stack.md#the-throwaway-proofs-run-on-a-never-merged-branch-before-this-page-is-decided) says when the proof runs, where its code lives, and where its results are recorded.

## The app runs on Android 8.0 and later, with AndroidX and Material

Proposed, each a decision to confirm:

- **The app needs Android 8.0 (API level 26) or later.** .NET 11 needs Android 7.0 (API level 24) ([minimum Android API level](https://learn.microsoft.com/en-us/dotnet/core/compatibility/maui/11/android-minimum-api-level)). Android 8.0 made installing apps a permission of each app ([Android 8.0 changes](https://developer.android.com/about/versions/oreo/android-8.0-changes)), so the user allows only this app to install its [updates](shell.md#updates-come-from-this-repositorys-github-releases).
- **The released APK holds only 64-bit ARM code (arm64-v8a).** Debug builds add x86_64 for the emulator. Each application binary interface (ABI) needs its own libgit2 build and makes the APK bigger, as the [risks](../overview.md#risks-the-later-rows-must-resolve) say. Phones with only 32-bit ARM can't install the app.

The screens use AndroidX and Material Components through Microsoft's .NET bindings, all new dependencies. The table lists each package, its latest stable version, and what uses it:

| Package | Version | Used for |
| --- | --- | --- |
| [Xamarin.Google.Android.Material](https://www.nuget.org/packages/Xamarin.Google.Android.Material/1.14.0.6) | 1.14.0.6 | The floating Add button, chips, the Undo bar, the top app bar, and the theme |
| [Xamarin.AndroidX.RecyclerView](https://www.nuget.org/packages/Xamarin.AndroidX.RecyclerView/1.4.0.6) | 1.4.0.6 | The task list, its swipes, and drag to reorder |
| [Xamarin.AndroidX.Work.Runtime](https://www.nuget.org/packages/Xamarin.AndroidX.Work.Runtime/2.12.0) | 2.12.0 | Background sync |
| [Xamarin.AndroidX.SwipeRefreshLayout](https://www.nuget.org/packages/Xamarin.AndroidX.SwipeRefreshLayout/1.2.0.3) | 1.2.0.3 | [Pulling the task list down](task-list.md#pulling-the-list-down-starts-a-sync) to sync |

## Later designs answer what these files leave open

The Android design relies on the [technology stack](../technology-stack.md), a later row of the [design backlog](../README.md#design-backlog), now decided. The table lists each need, the modules that need it, and the section that answers it:

| Needed | Used by | Answered by |
| --- | --- | --- |
| The app's independent pipeline that publishes its APK to GitHub Releases | Shell | [Android releases](../android-releases.md) |
| The build of libgit2 with the NDK for each ABI, and where it lives | Sync, on Android | [Technology stack](../technology-stack.md#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed), which resolves the [risk](../overview.md#risks-the-later-rows-must-resolve) |
| Where the key that signs each APK is kept. Android's update model needs every update signed with the same key ([app signing](https://developer.android.com/studio/publish/app-signing)). | Shell | [Technology stack](../technology-stack.md#the-apk-signing-key-lives-in-a-github-actions-secret-backed-up-offline) |
| How a task's [mention of a contact](../contacts.md#a-mention-is-a-link-that-names-its-contact-and-its-template) shows, and the phone's "@" list. The user decided the phone gets the full "@" list and the chips, as the desktop does. | Task list, Task editor | [Task editor](task-editor.md#typing-an-at-sign-mentions-a-contact) and [Task list](task-list.md#mentions-show-each-contacts-current-details) |

Everything else the Android screens need from Tasks and Sync is in the [desktop app's table](../desktop/README.md#later-designs-answer-what-these-files-leave-open), already answered.

## Delivery backlog

The Android app is built in steps, one row each, in the table's order. Each row links to the design sections it builds, and each ships something you can open on a phone. Status is **Next**, **Not scheduled**, or **Implemented**, which means every behavior the row lists is built and tested. The [open questions](#open-questions) name the steps they block. Every part moved to the .NET 11 release's SDK before step 1, as the [technology stack](../technology-stack.md#three-files-pin-every-version) says.

The table lists each step, what it builds, and its status:

| # | Step | Builds | Status |
| --- | --- | --- | --- |
| 1 | Projects and three empty screens | The Android part's projects, with the pinned [workload set](../technology-stack.md#three-files-pin-every-version) and [what each project builds for](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root); the [composition root](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen), with its logger and the [theme](shell.md#the-app-follows-the-system-theme); the platform's [screen services](platform.md#public-interface); Shell's [opening the app](shell.md#public-interface) into Task View, without the redirect to Configure; and the Show parts of the [Task editor](task-editor.md#public-interface), the [Task list](task-list.md#public-interface), and [Configure](configure.md#public-interface), each with an empty screen that keeps clear of the [system bars](platform.md#each-screen-keeps-clear-of-the-system-bars); Auto Backup off, as [Configure](configure.md#each-setting-has-one-owner) proposes. Unit tests run on the PC only. | Implemented |
| 2 | Tests on an emulator | The approved [DeviceRunners host](../technology-stack.md#devicerunners-runs-the-android-test-app); the test project's [Android build](../technology-stack.md#each-android-module-builds-for-both-the-pc-and-android), with UX tests of step 1's screens; [Test selection's](../test-selection.md) commands and emulator line for it; and Android's own [Linux test job](../technology-stack.md#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) | Next |
| 3 | Adding tasks | The [Task editor's](task-editor.md#behavior) Add screen, except mentions and Edit, on [Tasks](../tasks.md), [Editing](../editing.md), and [Rendering](../rendering.md#titles-and-the-editor-get-styled-spans-not-html), in the clone's [fixed folder](configure.md#each-setting-has-one-owner); the Android file system, whose shared contract tests run in the test app; and Shell's [app shortcut](shell.md#four-ways-lead-into-the-app), checked against Add's [start targets](task-editor.md#add-opens-full-screen-with-the-keyboard-up); and the [local emulator](../technology-stack.md#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on) that runs the device tests on a PC that can run it | Next |
| 4 | Viewing tasks | The [Task list's](task-list.md#behavior) Task View, except pulling down, sync status, banners, and mentions; [Edit](task-editor.md#edit-opens-the-same-screen-for-a-task-in-task-view); and Configure's [deletion delay and swipe direction](configure.md#each-setting-has-one-owner) | Next |
| 5 | Sync | Sync on the phone: the [libgit2 script and files](../technology-stack.md#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed), the [Keystore key](configure.md#the-key-is-made-inside-the-android-keystore-and-never-leaves-it) in the [Android project of Sync's adapters](../modules.md#the-android-apps-adapters-for-sync-have-their-own-project), Configure's [setup and status](configure.md#configure-shows-how-sync-is-doing), Sync's [shared helpers](../sync.md#both-apps-use-four-helpers-sync-publishes), Shell's [opening the app](shell.md#four-ways-lead-into-the-app) into Configure until the phone is configured, and the [syncs while the app is open](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background); the Task list's [pulling down](task-list.md#pulling-the-list-down-starts-a-sync) and [status line](task-list.md#task-view-shows-sync-status-and-banners) | Next |
| 6 | Background sync | Shell's [background work](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background) through WorkManager | Next |
| 7 | Releases and updates | The [independent Android pipeline](../android-releases.md), its signed APK with the [version code](../technology-stack.md#the-android-tag-determines-the-apks-version-code) and [signing key](../technology-stack.md#the-apk-signing-key-lives-in-a-github-actions-secret-backed-up-offline); platform-filtered update discovery for both apps and desktop migration guidance; Shell's [update check](shell.md#updates-come-from-this-repositorys-github-releases), with the Task list's [banner](task-list.md#task-view-shows-sync-status-and-banners) | Next |
| 8 | Mentions | The [mention rules both apps share](task-editor.md#both-apps-share-the-mention-rules-through-contacts-and-rendering), moved to Contacts and Rendering, with the desktop switched to them; the Task editor's ["@" list and chips](task-editor.md#typing-an-at-sign-mentions-a-contact) and its [list for a plain text field](task-editor.md#a-plain-text-field-can-offer-contacts-by-alias); and the Task list's [mentions](task-list.md#mentions-show-each-contacts-current-details) and its search box's ["@" list and contact search](task-list.md#tags-and-search-narrow-the-list) | Next |
| 9 | Widget | Shell's [home-screen widget](shell.md#the-widget-shows-the-top-tasks-and-an-add-button), with the Task list's top open tasks | Next |

Steps 2, 3, and 4 are built, and the [Linux test job](../technology-stack.md#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release) passes on the code that holds them: Android workflow run 46223288531 passed the PC tests and all 51 device tests for commit 0333515. They stay Next until two checks that need a device are done:

- **Failure proofs for five native UX tests.** Each test has been seen to pass, but not yet to fail: opening a saved task in the editor, keeping search after Task View is recreated, tapping a title link, editing without a Clear command, and the swipe direction setting. Each needs a device run with a temporary break in the app. The user chose to leave these for later and start step 5, since this PC can't run the [local emulator](../technology-stack.md#a-local-emulator-runs-the-device-tests-only-when-windows-hypervisor-platform-is-on): Windows Hypervisor Platform is off.
- **Step 3's hand check on a phone.** It times Add from the app shortcut against its [start targets](task-editor.md#add-opens-full-screen-with-the-keyboard-up). The user will install a release build on the phone over USB and run it then.

Step 5 is built too, as [the Android changelog](../../../CHANGELOG.Android.md) lists, so it's Next like steps 2 to 4, rather than Not scheduled. It becomes Implemented once its device tests pass in the Linux job and its new tests are proved able to fail.

Steps 6 to 9 are built too, as the changelog lists, so they're Next. Their PC tests pass and are proved able to fail. Each becomes Implemented once its device tests pass in the Linux job, and its UX tests are proved able to fail there. Step 7 also needs its first real release: the signing secrets set, the [release workflow](../android-releases.md) run, and an update installed on a phone.

Proposed, a decision to confirm:

- **Adding and viewing come before sync**, as on the desktop. Until step 5, the phone keeps its tasks in its own clone folder, and nothing leaves it.

Decided by the session, a decision to confirm: **steps 6 to 9 are built now, ahead of the checks that keep steps 2 to 5 Next**, rather than waiting for them in the table's order. They need only what those steps' code already gives, and those checks wait for a device either way. Each of steps 6 to 9 still becomes Implemented only once its own device tests pass in the Linux job.

Step 7 also adds the [internet permission](shell.md#updates-come-from-this-repositorys-github-releases) a release build lacks today, as the user decided.

The [technology stack](../technology-stack.md#each-android-module-builds-for-both-the-pc-and-android) says why step 1 runs nothing on an emulator, and [when the Linux job and the APK start](../technology-stack.md#three-github-actions-workflows-check-pushes-run-every-test-and-publish-releases).

## Ruled out

The options below were considered and rejected, grouped by decision.

- Fallbacks if the proof fails:
  - **libgit2 with libssh2**: a second C SSH stack we would maintain.
- Screens:
  - **Android's built-in widgets only**: offered, and not chosen. Android has no chips, floating button, or Undo bar of its own, so the app would draw them itself.

## Open questions

None.

The [DeviceRunners host](../technology-stack.md#devicerunners-runs-the-android-test-app) and [independent release pipeline](../android-releases.md) are decided; their implementation remains in steps 2 and 7.
