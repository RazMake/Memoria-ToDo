# Configure: where the Android app's settings live

Status: Decided

Configure is the Android app's settings screen. It sets up sync with the phone's own key, changes the deletion delay every device shares, holds the swipe direction, and shows how sync is doing, in [three sections, one open at a time](#the-screen-groups-its-settings-in-three-sections-one-open-at-a-time), with the repository's address entered on a [page of its own](#repository-setup-is-a-page-of-its-own).

## Behavior

### Each setting has one owner

Proposed: Configure holds the settings in the table below, plus sync status and Sync now. This is a decision to confirm. The table lists each setting, the module that owns it, where it's kept, and its default:

| Setting | Owner | Kept | Default |
| --- | --- | --- | --- |
| The repository's SSH address, the device name, the phone's SSH key, and the accepted host keys | Sync | On this phone | Proposed: the device name starts as the phone's name. The rest is set up as [Sync through git](../sync.md#configure-keeps-the-selected-clone-or-makes-a-new-one) says. |
| Days before a resolved task is deleted | Tasks | In the repository, shared by every device | One week, as [purpose and scope](../purpose.md#resolved-tasks-stay-for-a-week-then-are-deleted) decides |
| Which swipe resolves a task | Configure | On this phone | Swipe right, as the [Task list](task-list.md#swipes-resolve-and-delete-and-a-drag-moves-a-task) decides |

Configure changes the deletion delay and sets up sync as on the [desktop](../desktop/configure.md#each-setting-has-one-owner).

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **Step 4's Configure shows only the deletion delay and the swipe direction**; step 5 adds sync's setup and status. The delay is a days field with a Save button. It reads, checks, and saves through Tasks' [deletion delay setting](../tasks.md#both-apps-configure-screens-share-the-deletion-delay-fields-rules), which the desktop's Configure uses too, and shows that setting's message in [Configure's message line](#the-screen-groups-its-settings-in-three-sections-one-open-at-a-time).
- **The swipe direction is off by default, so swiping right resolves, and it applies to the next swipe in Task View.** It's kept in `device/swipe-left-resolves.txt`, and its messages call it "Swipe direction's file". When it can't be read, the phone uses the default; when it can't be saved, it keeps its last value. Either way the message shows. Behavior's [swipe control](#behavior-shows-each-swipe-sides-action-and-one-switch-swaps-them) shows and changes it.

Proposed, each a decision to confirm:

- The swipe direction is this phone's setting and never syncs.
- This phone's settings, the clone, and the trusted host keys live in the app's private storage, which Android removes when the app is uninstalled. Setup picks the clone's folder there itself, as below, so Configure has no folder field, unlike the [desktop](../desktop/configure.md#each-setting-has-one-owner). Android lets an app give libgit2 a file path only inside its own storage; folders the user picks elsewhere come as content addresses, not paths ([storage access framework](https://developer.android.com/training/data-storage/shared/documents-files)).
- Decided by the session, a decision to confirm: the first clone's folder is `clone` and this phone's own files, such as Add's [draft](task-editor.md#back-keeps-a-draft-on-this-phone), are in `device`, both in the app's files folder ([Context.getFilesDir](https://developer.android.com/reference/android/content/Context#getFilesDir())). From [delivery step 3](README.md#delivery-backlog), the phone keeps the tasks it adds in the clone's folder before sync exists, as the [composition root](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) says. So when Configure first sets up sync, the folder may already hold tasks. The user decided that setup carries them into the clone: in [delivery step 5](README.md#delivery-backlog), Configure clones into a new folder, copies in the tasks the clone doesn't have, syncs them, and then swaps the folders, so nothing the user added before sync is lost. [Setup carries the phone's tasks into the new clone](#setup-carries-the-phones-tasks-into-the-new-clone) says how.
- **The phone remembers its clone's folder as the desktop does.** You chose on November 28, 2026 that `device/repository-folder.txt` holds the selected folder's full path, in the desktop's [format](../desktop/configure.md#the-sync-settings-section-sets-the-devices-clone), through Sync's [saved selection](../sync.md#both-apps-use-four-helpers-sync-publishes). When the file is missing, the phone uses `clone`. Each setup clones into a new folder, named `clone-` and the setup's UTC time. The [composition root's startup order](platform.md#the-composition-root-builds-the-app-before-android-opens-a-screen) makes the selection before any screen opens, so Add never waits for Sync. Its cost: the clone's folder name changes with each setup.

**Decided by the user: Android's Auto Backup is off for the app.** Otherwise Android copies app data to the user's cloud backup by default ([Auto Backup](https://developer.android.com/identity/data/autobackup)), which would put every task there, and restore a clone without its key.

### The screen groups its settings in three sections, one open at a time

Configure shows its settings in three sections, so the page reads at a glance instead of as one long list. You asked for this on November 30, 2026, because the flat list of step 5 looked messy.

Decided by the user on November 30, 2026:

- **Three sections, in this order: Behavior, App Identity, and Sync settings.** Behavior holds the [swipe actions](#behavior-shows-each-swipe-sides-action-and-one-switch-swaps-them). App Identity holds the [device name and the key](#app-identity-shows-the-key-only-when-asked). Sync settings holds the [repository, the last sync, and Auto delete resolved tasks](#sync-settings-shows-the-repository-the-last-sync-and-the-deletion-delay).
- **One section is open at a time.** Tapping a closed section's heading opens it and closes the open one. Tapping the open section's heading does nothing, so no section closes on its own, as on the [desktop](../desktop/configure.md#the-window-shows-its-settings-in-labeled-sections).
- **Headings look different from the rest of the text**: larger, bold, and in another color.
- **Configure opens on the section with the phone's next step, read from its state.** Shell opens Configure for setup and from Task View's sync-failure line without saying why, and Configure's `Show` keeps taking no argument, so Shell doesn't choose. The table lists each state and the section it opens:

  | The phone when Configure opens | Open section |
  | --- | --- |
  | No key yet | App Identity |
  | A key, not configured yet | Sync settings |
  | Configured, and sync fails or is offline, as Sync's [`SyncStatusText.IsFailure`](../../../src/Shared/Sync/Status/SyncStatusText.cs) says, which Task View's line uses too | Sync settings |
  | Configured, and sync is fine | Behavior |

- **Every message shows in one line between the top bar and the sections**, whichever section is open. So a message is never hidden in a closed section, and a step that ends after the user opened another section still shows. Messages come from a step the user ran, such as Generate key or Sync now, and from settings Configure can't read when it opens. Sync's status details aren't messages: they stay in [Sync settings](#sync-settings-shows-the-repository-the-last-sync-and-the-deletion-delay). Its cost: a message, such as a deletion delay that isn't a number, shows away from its field.
- **The shared platform's [`AccordionState`](../modules.md#one-section-of-a-settings-screen-is-open-at-a-time) keeps exactly one section open**, the class the desktop's Configure uses, moved there for this second use. Configure opens the opening rule's section through its `Select`. A plain class in Configure holds the opening rule, so the module's unit tests check it without Android.

Proposed, each a decision to confirm:

- **Headings use Material's large title text look, bold, in the theme's primary color** ([type scale](https://m3.material.io/styles/typography/type-scale-tokens)), so they follow the light and dark themes. They show no arrow, as on the desktop, since a heading only opens.
- **Each heading is at least 48 dp tall, and TalkBack announces it as a heading**, through AndroidX, which supports that back to Android 8 ([accessible apps](https://developer.android.com/guide/topics/ui/accessibility/apps#large-controls)). TalkBack also says whether its section is open.
- **Rotating the phone keeps the open section.** Android recreates the screen on a rotation, so Configure keeps the open section in the screen's saved state ([saving UI state](https://developer.android.com/topic/libraries/architecture/saving-states)). Only a fresh open uses the opening rule.
- **Configure logs at Debug which section it opened and why**, naming the state it read, and the section a rotation kept. A tapped heading isn't logged: the user chose it, so nothing needs explaining ([Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens)).

### Behavior shows each swipe side's action, and one switch swaps them

Decided by the user on November 30, 2026: the swipe direction is one control, since choosing the side that deletes also makes the other side resolve. It shows what the left and the right swipe do, and a switch swaps them. The resolve side reopens a resolved task, and its icon says so. Task View already does this: the [Task list](task-list.md#swipes-resolve-and-delete-and-a-drag-moves-a-task) built it in [SwipeLook.cs](../../../src/Android/TaskList/SwipeLook.cs) and [TaskViewModel.cs](../../../src/Android/TaskList/TaskViewModel.cs), so Task View needs no change for it.

Proposed, each a decision to confirm:

- **The control is titled "Swipe actions", with one line for the two sides.** The left side shows a left arrow, its action's icon, and its name; the right side shows the same, mirrored. Delete shows a trash can. Resolve shows a check mark, with the reopen arrow and "Reopens resolved tasks" beneath it.
- **The switch is labeled "Swap sides"**, in place of "Swipe left to resolve". It's on when swiping left resolves, and off by default: delete on the left, resolve on the right.
- **Flipping it swaps both sides at once and saves at once**, through the [existing setting](#each-setting-has-one-owner): the same file and format, the same Information entry, and the same notice Shell passes to Task View. A save that fails leaves the sides and the switch as they were.
- **TalkBack reads the line as one sentence**, such as "Swipe left deletes. Swipe right resolves, or reopens a resolved task."

Decided by the user on November 30, 2026: **the control shows the Task list's trash can, check mark, and reopen arrow, which move to the [Android platform](platform.md#the-swipe-icons-live-in-the-android-platform)** so both modules use them. Configure draws them in the theme's text color; only Task View draws them on Rendering's red and blue, which Configure doesn't use.

### App Identity shows the key only when asked

Decided by the user on November 30, 2026: App Identity holds the device name and the key's buttons. The public key's text no longer shows on its own, since it takes much space; a Show key button shows it when the user wants it. The user also decided:

- **Generate key shows until the key exists; then Show key, Share, and Copy take its place**, so the section only offers what works now. A second Generate key would do nothing ([SyncSetup.cs](../../../src/Shared/Sync/Setup/SyncSetup.cs)), and the phone has no Forget key.
- **Show key shows the key's text below the buttons, selectable, and becomes Hide key.** Each fresh open starts with the key hidden, and a rotation keeps it shown or hidden, as the open section is kept.
- **Open key page lives on the [setup page](#repository-setup-is-a-page-of-its-own) only**, for the address typed there, since that's where the address is before setup.

Proposed, each a decision to confirm:

- **The device name keeps its field and Save button**, which work as before.
- **Share and Copy work as before**, through Android's share sheet and clipboard.

### Sync settings shows the repository, the last sync, and the deletion delay

Decided by the user on November 30, 2026: Sync settings shows the repository's address, or "No repository setup yet" when there's none, with a button that opens the [Repository setup page](#repository-setup-is-a-page-of-its-own). It shows the last sync time with a Sync now button, and Auto delete resolved tasks.

Proposed, each a decision to confirm:

- **The address is the one Sync's setup state gives**, [`ISyncSetupState.RepositoryAddress`](../../../src/Shared/Sync/Setup/ISyncSetupState.cs): the selected clone's origin. A folder that isn't a git repository has none ([NativeGitOperations.cs](../../../src/Shared/Sync/Git/NativeGitOperations.cs)), so before setup, when the phone uses `clone`, the line says "No repository setup yet".
- **The button reads "Set up" while there's no address, and "Change" once there is one.**
- **The last sync time and Sync now show only once the phone is configured**, by the [rule you chose](#step-5-sets-up-sync-in-one-guided-section) on November 28, 2026. Below them come the [status details](#configure-shows-how-sync-is-doing): changes waiting, why sync fails, and skipped files.
- **Try again shows here too while a first sync waits to be confirmed**, since leaving the setup page doesn't stop its step, and the user may come back to this page first.
- **Auto delete resolved tasks is the deletion delay**: a field labeled "Auto delete resolved tasks after (days)" and a Save button, with the [same rules](../tasks.md#both-apps-configure-screens-share-the-deletion-delay-fields-rules) as before.

### Repository setup is a page of its own

Decided by the user on November 30, 2026: the button in Sync settings opens another page, which holds the repository's address field. It tells the user to use the repository's SSH address, with an example. **After a setup started on the page succeeds, the page closes back to Configure's page**, which shows the address and the last sync, and Configure logs the closing at Debug. So after a first setup, Shell's handoff to Task View, below, happens at once.

Proposed, each a decision to confirm:

- **It's a second screen in Configure, a new activity**, which Configure's own page opens. It needs no new module and no public interface. Configure then has two screens, so its code and tests move into [screen folders](../test-selection.md#a-change-inside-screens-runs-only-those-screens-tests), `Configure/` and `RepositorySetup/`. The setup state both pages show stays at the module's top.
- **From top to bottom**: a line saying "Use your repository's SSH address, not its HTTPS one. For example: `git@github.com:owner/repository.git`."; the address field, filled with the current address when there is one; Open key page; and Set up. Below them come, when they apply, the custom host's fingerprint with Accept, the setup's message, and Try again. The example is today's refusal message's example, so it has one home in Configure, which both use.
- **The setup steps don't change.** Set up, Accept, and Try again run [step 5's setup](#step-5-sets-up-sync-in-one-guided-section) and [carry-in](#setup-carries-the-phones-tasks-into-the-new-clone) as before. While a step runs, every button that uses the setup waits, on both pages: the step buttons, Show key, Share, Copy, Set up or Change, and Open key page. So the user can't leave for the setup page in the middle of Sync now and lose its outcome. The deletion delay's Save and the Swap sides switch don't use the setup, so they don't wait.
- **Back leaves the page at any time, and a running step carries on**, by the existing rule that leaving the screen never cancels a setup step. Configure's page then shows the step's outcome: its message, and Try again when the first sync can't be confirmed.
- **Only the page in front listens to the setup.** Android starts the new page before it stops the old one, so stopping the page behind must not stop the page in front from listening. Configure's unit tests check this on the setup class.
- **Shell's handoff to Task View needs no change.** Shell opens Task View once the Configure it sent the user to is back in front after setup finishes ([ConfiguredHome.cs](../../../src/Android/Shell/ConfiguredHome.cs), [Shell](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background)). The setup page isn't that screen, so Task View opens when the user is back on Configure's page.

### UX tests follow each page's common paths

Each screen keeps at most [10 UX tests](../test-selection.md#each-screen-has-at-most-10-ux-tests). Unit tests of Configure's plain classes check every rule above, with its edge cases and errors. Proposed, a decision to confirm: Configure's page replaces its three UX tests with the first four paths below, and the setup page has two. The table lists each path and what its test checks on the way:

| Path | Screen | What the test checks on the way |
| --- | --- | --- |
| Opening a new phone and moving between sections | Configure | Three headings in order; the opening rule's section is open and the others closed; a tap opens another and closes it; a tap on the open heading changes nothing |
| Swapping the swipe sides | Configure | Delete on the left and Resolve with Reopen on the right; Swap sides swaps them, and the phone's swipe setting changes |
| Making and showing the key | Configure | Generate key makes the key without showing it; the key's buttons appear; Show key shows it and hiding it hides it |
| Checking sync on a configured phone | Configure | The address and Change; the last sync, the failure details, and Sync now; a new deletion delay saved |
| Setting up with an address | Repository setup | The SSH line and example; the typed address is cloned; the page's outcome after success |
| Accepting a custom host's key | Repository setup | The fingerprint and Accept show; Accept trusts that key; Set up then goes on |

### The key is made inside the Android Keystore and never leaves it

Decided by the user: Generate makes the phone's RSA 3072-bit key, the type [Sync through git](../sync.md#each-device-signs-in-with-its-own-rsa-key) decides, inside the Android Keystore, which never lets it out.

The Keystore keeps the key in the phone's trusted execution environment (TEE), the protected part of its main processor, when the phone has one. Android 7 and later require one on phones with a lock screen. StrongBox, the separate security chip some phones have, holds RSA keys of 2048 bits only ([Android Keystore](https://developer.android.com/privacy-and-security/keystore)).

You chose on November 29, 2026 to accept a key the Keystore keeps in software too, as on an emulator, since the private key never leaves the Keystore either way. After making the key, the app reads where the Keystore keeps it, in the TEE, StrongBox, or software, and logs that at Information. Rejected: refusing a key outside secure hardware, which would fail on an emulator that reports software, and the emulator's Keystore tests can't avoid that without a test-only switch.

You chose on November 28, 2026 that the app may use the key whenever it runs, with no unlock or confirmation, like the desktop's key, which any program the user runs can use. So background sync, from step 6, signs while the phone is locked. The key is RSA 3072 in the Keystore, for signing only, with SHA-256 and SHA-512 and PKCS#1 v1.5 padding, as [Sync](../sync.md#each-device-signs-in-with-its-own-rsa-key) needs, under one fixed alias. StrongBox isn't asked for. Its cost: anyone who can run the app on an unlocked phone can push to the repository.

You also chose that the key lives in `Memoria.ToDo.Android.SyncAdapters`, a new Android project in `src/Android/SyncAdapters/`, beside the committed [libgit2 files](../technology-stack.md#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed). It isn't a module, and Configure doesn't hold the key: [Modules](../modules.md#the-android-apps-adapters-for-sync-have-their-own-project) says what the project may use. Only the composition root and the Android test app use it. So its integration tests run on the emulator's Keystore in the [Linux job](../technology-stack.md#a-linux-job-runs-the-android-tests-on-an-emulator-before-each-release): the key is made, signs data its public key verifies, opens again, and is deleted, and Sync starts with libgit2 loaded.

Decided by the user: Configure gives the public key Share and Copy buttons, so the user can send it to the computer where they add it on the git host. Its text shows only when asked, as [App Identity](#app-identity-shows-the-key-only-when-asked) says.

The rest of the setup follows Sync's steps: the host key check, the clone, and the first sync.

### Configure shows how sync is doing

As on the [desktop](../desktop/configure.md#configure-shows-how-sync-is-doing), Configure shows the last successful sync time, the files sync skipped, and the error's details while sync fails, in [Sync settings](#sync-settings-shows-the-repository-the-last-sync-and-the-deletion-delay). Its Sync now button starts a sync at once.

### Step 5 sets up sync in one guided section

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm:

- **Setup runs in order**: the device name and Generate key in [App Identity](#app-identity-shows-the-key-only-when-asked), then the repository's address and Set up on the [Repository setup page](#repository-setup-is-a-page-of-its-own). Set up checks the host key, clones, [carries in the phone's tasks](#setup-carries-the-phones-tasks-into-the-new-clone), and runs the first sync. A custom host's key shows its fingerprint with Accept, as on the [desktop](../desktop/configure.md#git-access-accepts-a-custom-hosts-new-or-changed-key). Each step calls [Sync's setup](../sync.md#public-interface); Configure keeps no setup state of its own.
- **The device name starts as the name the user gave the phone**, Android's [`Settings.Global.DEVICE_NAME`](https://developer.android.com/reference/android/provider/Settings.Global#DEVICE_NAME), or the model name, [`Build.MODEL`](https://developer.android.com/reference/android/os/Build#MODEL), when that's blank. The composition root reads it and passes it to Sync as the default name.
- **Share and Copy run in Configure's own screen**, through Android's share sheet ([sending content](https://developer.android.com/training/sharing/send)) and clipboard. Configure's screen is an activity, so it needs no port for them. The host's add-key page opens in the browser, as on the desktop.
- **A first sync that fails leaves a Try again button**, which runs Sync now. The clone stays selected, as [Sync](../sync.md#public-interface) says, so setup isn't repeated.
- **The phone has no Forget key in step 5.** A new key needs a reinstall. The desktop's [Forget key](../desktop/configure.md#git-access-makes-copies-and-forgets-the-devices-key) can come later without changing what step 5 builds.
- **Configure shows the sync status only once the phone is configured**, so a phone halfway through setup shows the setup's own messages, not a pass's. You chose this on November 28, 2026, with Shell's [rule for passes before setup](shell.md#nothing-shows-the-passes-that-run-before-the-phone-is-configured).

### Setup carries the phone's tasks into the new clone

Setup's clone comes with the tasks the phone added before it, through Sync's [preparation step](../sync.md#a-new-clone-is-prepared-before-selection), which runs after the clone and before Sync selects it. You chose this on November 28, 2026. Configure passes Sync the step, which copies from the selected folder:

- **Each task file whose task the new clone lacks, with its images.** A sync commits every managed file that isn't committed, new ones included ([ManagedCommit.cs](../../../src/Shared/Sync/Git/ManagedCommit.cs)), so the copied tasks go out with the first sync.
- **Each task both folders hold, merged** with Tasks' [merge rules](../tasks.md#two-versions-of-a-task-merge-field-by-field) and no common basis, so the version edited later wins, with the images the clone lacks. You chose this on November 28, 2026, so a second setup keeps the phone's unsent edits.
- **`settings.json` and `tags.json`, merged** with Tasks' own [merge rules](../tasks.md#two-versions-of-a-task-merge-field-by-field), with no common basis, so neither side's settings or tags are dropped.

Setup then runs the first sync, and deletes the old folder only once that sync succeeds. Every setup does this, the first one and any later one, so nothing waiting to be sent is lost.

A task saved in the moment between the copy and the switch lands in the old folder. So just before deleting it, Configure carries the old folder in once more, through the synced repository's [locked update](../modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload). The same rules apply, so a task edited since in the clone keeps its later edit. The stores then reload with the late task, and the next sync sends it. After the switch, every save goes to the clone, so nothing can land in the old folder after this catch-up. You chose this on November 29, 2026. Rejected: running the copy and the switch under one lock, which changes the platform's and Sync's interfaces; keeping a changed old folder, which hides the late task; and accepting the loss.

The catch-up carries only the task files that are new or changed since the copy, with their images. At the copy, Configure remembers a hash of each task file it read, in memory, until the old folder is deleted. So a task deleted in the clone since the copy, by the first sync's [automatic deletion](../tasks.md#resolved-tasks-are-deleted-after-a-delay-every-device-shares) or by the user, stays deleted. A late edit of such a task still brings it back, as Tasks' rule that an edit wins over a deletion says. `settings.json` and `tags.json` are carried as before, since nothing in them is ever deleted. A task deleted in the old folder in the moment before the switch stays in the clone. You chose this on November 29, 2026. Rejected: a three-way catch-up with the copy as the basis, which keeps every task file's bytes in memory and has Configure delete tasks, which only Tasks does; and carrying everything again, which brings deleted tasks back.

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm:

- **The selected folder is the one Sync's setup state names.** When it names none, there's nothing to carry in.
- **The new folder's name is `clone-` and the UTC time to the millisecond**, `clone-yyyyMMddTHHmmssfffZ`, read from the `TimeProvider` Configure is given. If two setups pick the same name, such as after the clock went back, Sync refuses to clone into the folder, which isn't empty, and never touches it. Setup then fails, and Set up again picks a new name.
- **With no hashes from the copy, the catch-up carries every task file**, as when a later setup's copy failed partway and cleared them. It may bring back a task deleted in the clone, but it never drops one of the phone's edits.
- **The old folder is deleted after the first sync Configure sees succeed**, whether from Set up or Try again. When it can't be deleted, Configure logs a Warning and shows nothing, since a leftover folder only takes space.
- **A setup step is never cancelled by leaving the screen, and only one runs at a time.** Stopping the screen only stops Configure listening, so rotating or backgrounding doesn't abort a clone. A second request while one runs is ignored. A cancelled step shows "Cancelled.".
- **A first sync Configure can't confirm shows Try again and keeps the old folder.** That is when a pass was already running or the screen stopped during it.
- **An Open key page button** opens the host's add-key page in the browser, when Sync knows it for the address. It lives on the [Repository setup page](#repository-setup-is-a-page-of-its-own), beside the address.

### The phone syncs the `memoria-todo` branch, through Sync

Status: Implemented for [multi-app sync](../multi-app-sync.md#each-app-syncs-on-its-own-branch-in-the-same-repository): the branch and the contact file move in slice 2, and the Obsidian import setting in slice 3.

Configure's screens don't change: Sync moves the phone's clone and its contact files, as on the desktop.

- **The phone's passes and clones use `memoria-todo`**, and move a clone off the old branch, as [Sync through git](../sync.md#sync-uses-the-memoria-todo-branch-and-moves-a-clone-off-main-once) says. A new clone fetches only the branches the phone uses, so it never downloads the Obsidian plugin's vault.
- **Old contact files move to `.autocomplete/`** in the phone's passes too, as [Sync](../sync.md#legacy-contact-files-move-to-autocomplete-in-every-pass) says. The carry-in above copies task files and settings only, so it's unchanged.
- **The phone doesn't import from `memoria-obsidian`.** The Android composition root passes `importsSiblingBranch: false` to [Sync](../sync.md#public-interface). The phone gets the Obsidian plugin's contacts once a desktop imports them, because [the phone never fetches the Obsidian branch](../multi-app-sync.md#each-app-syncs-on-its-own-branch-in-the-same-repository), a decision to confirm.
- **The phone has no shared device folder and no one-click pairing**, since it runs one Memoria app. Its key stays in the Android Keystore.

## Public interface

The [sections and the setup page](#the-screen-groups-its-settings-in-three-sections-one-open-at-a-time) change nothing below: `Show` keeps taking no argument, and the setup page is internal to Configure. They use two parts that move to the platforms, as you chose on November 30, 2026: the shared platform's [`AccordionState`](../modules.md#one-section-of-a-settings-screen-is-open-at-a-time), and the Android platform's [swipe icons](platform.md#the-swipe-icons-live-in-the-android-platform).
Shell uses these parts:

- **Show Configure**: opens the settings screen.
- **This phone's settings**: the swipe direction, with a notice when it changes. Shell hands it to the Task list.

Decided by the session for [delivery step 5](README.md#delivery-backlog), a decision to confirm: Configure doesn't publish whether the phone is configured. Shell reads it from [Sync's setup](../sync.md#public-interface), which the [module map](../modules.md#module-map) lets it use, so the answer has one home.

For [delivery step 4](README.md#delivery-backlog), `Create` takes the shared settings and the switch's file, and publishes this phone's settings. Whether the phone is configured waits for step 5. The Task list can't use Configure, so the setting is a plain `bool` that Shell copies:

```csharp
namespace Memoria.ToDo.Android.Configure;

/// This phone's own settings, which never sync. Used, and its event raised, on the UI thread.
public interface IPhoneSettings
{
    /// Whether swiping left resolves a task and swiping right deletes it. False when it was never set
    /// or can't be read.
    bool ResolveSwipesLeft { get; }

    /// Raised after a setting changes.
    event System.EventHandler? Changed;
}

public static class ConfigureScreen
{
    /// Prepares Configure, and reads this phone's settings. Its Show asks screens to open Configure's
    /// activity, which changes the deletion delay through sharedSettings and the swipe direction in
    /// swipeLeftResolves. Throws ArgumentNullException when an argument is null.
    public static IConfigureScreen Create(
        Memoria.ToDo.Shared.Tasks.ISharedTaskSettings sharedSettings,
        Memoria.ToDo.Shared.Platform.OnOffSettingFile swipeLeftResolves,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}

public interface IConfigureScreen
{
    /// Opens Configure in front of the app's other screens.
    void Show();

    /// This phone's settings, as read when Configure was prepared and changed since.
    IPhoneSettings PhoneSettings { get; }
}
```

The composition root makes the switch's file in the phone's `device` folder, off when missing. You chose on November 28, 2026 to move the desktop's [`OnOffSettingFile`](../modules.md#an-on-or-off-setting-file-keeps-one-switch-on-this-device) to the shared platform and reuse it, rather than copy its storage logic. Configure's project gains a reference to Tasks', which the [module map](../modules.md#module-map) allows.

Decided for [delivery step 5](README.md#delivery-backlog), by your choices of November 28, 2026 on [carrying in the tasks](#setup-carries-the-phones-tasks-into-the-new-clone) and [remembering the clone's folder](#each-setting-has-one-owner): `Create` also takes Sync, Tasks' file rules, the file system, and the folder new clones go in, so setup can clone and carry in the phone's tasks. It replaces step 4's `Create`, which only the composition root calls. Configure's project gains a reference to Sync's, which the module map allows:

```csharp
namespace Memoria.ToDo.Android.Configure;

public static class ConfigureScreen
{
    /// Prepares Configure, and reads this phone's settings. Its Show asks screens to open Configure's
    /// activity, which sets up and shows sync through sync, changes the deletion delay through
    /// sharedSettings, and the swipe direction in swipeLeftResolves. Setup clones into a new folder inside
    /// clonesFolder, named from time, and carries in the selected folder's tasks through files and
    /// repositoryRules. Before deleting the old folder, it carries it in again through repository's update.
    /// Throws ArgumentNullException when an argument is null, and ArgumentException when clonesFolder
    /// isn't a full path.
    public static IConfigureScreen Create(
        Memoria.ToDo.Shared.Tasks.ISharedTaskSettings sharedSettings,
        Memoria.ToDo.Shared.Platform.OnOffSettingFile swipeLeftResolves,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        Memoria.ToDo.Shared.Platform.ISyncedRepository repository,
        Memoria.ToDo.Shared.Tasks.IRepositoryFileRules repositoryRules,
        Memoria.ToDo.Shared.Platform.IFileSystem files,
        System.TimeProvider time,
        string clonesFolder,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

You chose on November 29, 2026, after the step's review, that `Create` also takes the synced repository, for the [catch-up](#setup-carries-the-phones-tasks-into-the-new-clone) before the old folder is deleted, and a `TimeProvider`, for the new folder's name, as [Modules](../modules.md#the-platform-serves-every-module-and-knows-none) requires of every module.

The Keystore key lives in [Sync's Android adapters](#the-key-is-made-inside-the-android-keystore-and-never-leaves-it), not in Configure, so Configure reaches the key only through Sync's setup.

## Failure modes

- **The Keystore can't make the key**: Configure shows the error, and the phone stays unconfigured.
- **Setting up sync fails**, such as when the host rejects the key: Configure shows the error, as [Sync through git](../sync.md#failure-modes) lists, and the phone stays unconfigured until setup succeeds.
- **Carrying the tasks in fails**: Sync leaves the new clone unselected, as its [preparation step](../sync.md#a-new-clone-is-prepared-before-selection) says, so the phone keeps its old folder with every task in it. Configure shows the error. Decided by the session, a decision to confirm: the step then deletes the new `clone-<time>` folder, since Sync leaves undoing the step's changes to it, and logs a Warning when it can't. The folder is never selected, so a leftover only takes space.
- **The catch-up before deleting the old folder fails**: Configure keeps the old folder, logs the failure at Error, and shows it, so nothing waiting to be sent is deleted. Decided by the session, a decision to confirm. The kept folder may hold the only copy of a late task, and Try again runs the catch-up again.
- **The settings can't be read**: Configure says so. The app runs with the default settings, and leaves the stored settings as they are until the user saves.
- **A setup step ends after the user left the setup page**: the step isn't cancelled, and Configure's page shows its message, with Try again when the first sync can't be confirmed. Proposed, a decision to confirm.
- **Set up with no key yet**: Sync's setup refuses, and the setup page shows Sync's reason, as step 5 does today. Configure adds no check of its own. Proposed, a decision to confirm.

## Ruled out

Most of the settings Configure shows were chosen elsewhere, with their rejected options: the sync settings in [Sync through git](../sync.md#ruled-out), the deletion delay in [purpose and scope](../purpose.md#ruled-out), and the swipes in the [Task list](task-list.md#ruled-out).

- What setup does with tasks the phone added before sync:
  - **Setup refuses while the folder holds tasks**, and says so: the least work, but the phone's tasks would be stuck until a later step adds a way out.
  - **Setup replaces them, after a warning**: simple, but it deletes what the user wrote.
- Keeping the swipe direction:
  - **Android SharedPreferences**: PC unit tests can't reach it, and phone settings would use two kinds of store.
  - **A new versioned JSON file for one switch**: adds a stored format when the shared on-off file already serves it.
- How setup carries the phone's tasks into the clone:
  - **Configure copies the tasks after Sync selects the clone**: a queued sync could commit half the tasks, Task View would show the clone without them until the copy ends, and Configure can't reload the stores.
  - **Only tasks and images are copied, and the clone's `settings.json` and `tags.json` are kept**: a deletion delay, tag color, or tag place set on the phone before sync would be lost.
- How the phone remembers which folder holds its clone:
  - **The new clone is renamed to `clone` at the next start**: a start must finish a rename before anything opens, and a rename that fails halfway leaves two folders to sort out.
  - **Setup moves the old folder aside and clones into `clone`**: the preparation step must read the moved folder, and a failed clone must move it back, which adds failure states to every setup.
- Where the Keystore key lives:
  - **Configure holds it, and libgit2 stays in the composition root**: a screen module would hold a security adapter, and libgit2's packing would be checked only on a phone.
  - **The composition root holds both**: nothing would check the key or libgit2 until a hand check on a phone.
- When the Keystore lets the app use the key:
  - **Only while the phone is unlocked**, Android's [`setUnlockedDeviceRequired`](https://developer.android.com/reference/android/security/keystore/KeyGenParameterSpec.Builder#setUnlockedDeviceRequired(boolean)): background syncs would fail while the phone is locked, most of the time, and Android 8 phones don't get the protection.
  - **The user confirms each use** with a fingerprint or PIN: every sync would ask, and background sync couldn't run at all.
- Which section opens when Configure opens:
  - **Behavior, always**, as the desktop opens its first section: the simplest rule, but a new phone and a sync failure both land a tap away from what they need.
  - **Shell names the section when it opens Configure**: exact, but it adds an argument to Configure's public `Show` and teaches Shell which section holds what.
- Where a message shows while its section is closed:
  - **In its section, which opens itself**: messages sit beside their fields, but a section could open under the user's finger, which the rule that only a tap opens a section avoids.
  - **In its section, with a warning mark on the closed heading**: nothing moves, but the user must notice the mark and tap it.
- Where the one-open-section rule lives:
  - **Android's Configure keeps its own class**: nothing outside Configure changes, but the same rule would have two homes, which the [no-duplication rule](../../../AGENTS.md#core-rule-no-duplication) forbids.
- Where the swipe control's icons come from:
  - **Configure keeps its own copies of the Task list's icons**: each icon would have two homes, which the no-duplication rule forbids.
  - **The icons move, and Configure also uses Rendering, for red and blue**: the control would look exactly like a swipe, but the [module map](../modules.md#module-map) would gain a dependency for two colors.
  - **No icons, only each side's arrow and name**: no architecture change, but you asked for icons that say what each side does.
- Which key buttons show:
  - **All four always, some disabled**: Generate key once the key exists, the other three before. The layout never changes, but disabled buttons don't say why.
- How Show key shows the key:
  - **A dialog with the key's text and a Close button**: the section never grows, but it's one more screen to dismiss, and a dialog needs extra code to come back after a rotation.
- Where Open key page lives:
  - **On the setup page, and in App Identity once a repository is set up**: it helps add the key again later, but it's two buttons for one action.
  - **In App Identity only, for the address Sync holds**: it does nothing before setup, when the user needs it most.
- What the setup page does after a setup succeeds:
  - **It stays open and says setup succeeded**, until the user goes back: one more step ends every setup.

## Open questions

None.
