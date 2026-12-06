# Multi-app sync

Status: Decided

Memoria-ToDo can sync independently through its own git repository, or share one repository and one desktop device identity with the Memoria plugin for Obsidian. This page records the planned shared multi-app contract and summarizes the Memoria-ToDo changes (Desktop and Android); each change's details live in the module page its [planned work](#planned-memoria-todo-work) item links. The Obsidian plugin's own plan lives in `Memoria-Obsidian` at `docs/architecture/git-sync.md`, which follows this page's contract. The user approved this design on 5 December 2026. Items 2 to 5 of the [planned work](#planned-memoria-todo-work) are implemented. Four points differ from the first draft and change the contract: the [merge base rule](#the-merge-base-is-the-commit-a-trailer-names-found-through-every-parent), [phones never fetching the sibling branch](#each-app-syncs-on-its-own-branch-in-the-same-repository), the [rule for writing a shared file](#both-apps-share-one-device-folder-and-ssh-key-on-desktop), and [which side wins a field both apps changed](#shared-autocomplete-files-sync-two-way-across-branches-without-ping-pong). The last is a decision to confirm.

## Behavior

### Each app syncs on its own branch in the same repository

When both apps share a remote git repository, each app owns one branch named after itself so histories, local folders, and merge rules never collide.

```text
Git remote (for example git@github.com:user/memoria.git)
├── branch: memoria-todo
│   ├── tasks/<task-id>.json
│   ├── images/<task-id>/<file>
│   ├── settings.json
│   ├── tags.json
│   └── .autocomplete/
│       ├── contacts/<group>.json, me.json
│       ├── dataTypes/{careerPaths,pronouns,mentionTemplates}.json
│       └── expandTemplates/          (reserved for future / commands)
│
└── branch: memoria-obsidian        (owned by Memoria-Obsidian)
    └── .autocomplete/              (same shared structure)
```

- **Standalone use still works.** Running only Memoria-ToDo creates only `memoria-todo`, holding its own `.autocomplete/` copy.
- **Mobile stays lightweight.** Android (and future iOS) Memoria-ToDo syncs only `memoria-todo` and never fetches `memoria-obsidian`. Both apps reach git through LibGit2Sharp ([How the apps fit together](overview.md#both-apps-reach-git-through-libgit2sharp-and-one-ssh-transport)), and libgit2 has no partial clone or file filter ([libgit2 issue 5564](https://github.com/libgit2/libgit2/issues/5564), open since June 2020), so fetching the Obsidian branch would download every vault note and attachment. The phone gets the Obsidian plugin's `.autocomplete/` edits once a desktop running Memoria-ToDo imports them into `memoria-todo`, and its own edits reach the plugin the same way. Limit: a user with the Obsidian plugin and the phone, but no desktop Memoria-ToDo, gets no exchange between them. This is a decision to confirm.
- **Existing Memoria-ToDo repositories migrate automatically.** On first sync after upgrading:
  1. If `origin/memoria-todo` does not exist and `origin/main` exists, Memoria-ToDo creates `memoria-todo` from `origin/main` (preserving full history) and switches to it. [Sync through git](sync.md#sync-uses-the-memoria-todo-branch-and-moves-a-clone-off-main-once) says how, including two devices moving at once and devices that still run an older app.
  2. Memoria-ToDo moves the legacy contact files from `autocomplete/contacts/` to `.autocomplete/contacts/` and `.autocomplete/dataTypes/` in every pass, not once, since an older device can keep writing the old folder. [Sync through git](sync.md#legacy-contact-files-move-to-autocomplete-in-every-pass) says how; only the files Contacts knows move.
- **Future expand templates are preserved.** `.autocomplete/expandTemplates/` is part of the shared layout; Memoria-ToDo preserves it untouched until expand templates are designed.

### Both apps share one device folder and SSH key on desktop

On desktop machines, both apps read and write one shared device folder so the user registers a single SSH key per machine and pairs a second app in one click.

- **Windows path:** `%LocalAppData%\Memoria\`
- **macOS path (future):** `~/Library/Application Support/Memoria/`
- **Existing Windows migration:** At every start, Memoria-ToDo moves each shared file it still finds in `%LocalAppData%\Memoria-ToDo\` into `%LocalAppData%\Memoria\`, so a start that stopped halfway finishes the move, and registers its repository in `repositories.json`, as the [desktop app](desktop/README.md#both-apps-share-one-device-folder-on-this-pc) says.

The shared device folder holds four files:

| File | What it stores |
| --- | --- |
| `device-key.json` | Version 1 envelope (same format as [WindowsDeviceKeyStore.cs](../../src/Desktop/App/DeviceKeys/WindowsDeviceKeyStore.cs)): AES-256-CBC encrypted PKCS#8 RSA-3072 private key plus OS-protected passphrase (Windows DPAPI `CurrentUser`, future macOS Keychain). The [envelope's details](#the-key-envelope-is-fully-specified-for-the-second-app) follow the table. |
| `known-hosts.json` | Trusted custom SSH host keys (same schema as [Sync through git](sync.md)), paired with shared embedded pins for common hosts. |
| `device-name.txt` | Device name used in git commit signatures and Obsidian conflict filenames. |
| `repositories.json` | Atomic-written registry mapping each configured SSH remote URL to the local apps linked to it. |

Example `repositories.json`:

```json
{
  "version": 1,
  "repositories": [
    {
      "remoteUrl": "git@github.com:user/memoria.git",
      "apps": {
        "memoria-todo": { "localPath": "C:\\Users\\<user>\\Memoria-ToDo" },
        "memoria-obsidian": { "vaults": [{ "vaultPath": "C:\\Users\\<user>\\Vault" }] }
      }
    }
  ]
}
```

Two apps may write `known-hosts.json` and `repositories.json` at the same moment. Each app reads the file just before writing, keeps every entry it doesn't own, and replaces the whole file through a temporary file, so a reader never sees half a file ([IFileSystem.cs](../../src/Shared/Platform/IFileSystem.cs)). Two writes within the same few milliseconds can still lose one change. Each app writes only at setup, when the user accepts a host key, or once when migrating, and a lost entry comes back at that app's next setup. This is a decision to confirm.

### The key envelope is fully specified for the second app

Another app, such as the Obsidian plugin in Node.js, can open `device-key.json` only if it reads the envelope exactly as Memoria-ToDo writes it ([WindowsDeviceKeyStore.cs](../../src/Desktop/App/DeviceKeys/WindowsDeviceKeyStore.cs), [WindowsUserProtection.cs](../../src/Desktop/App/DeviceKeys/WindowsUserProtection.cs)). [Sync through git](sync.md#the-windows-key-file-is-encrypted-and-only-the-users-account-unlocks-it) records the envelope; the points below add what a second app also needs:

- **The JSON names are `version`, `encryptedPrivateKey`, and `protectedPassphrase`**, in that spelling. Readers ignore other fields.
- **`protectedPassphrase` is a DPAPI blob for the current Windows user, with no extra entropy and no description to check.** Any program the same user runs can unprotect it with `CryptUnprotectData`; nothing ties it to Memoria-ToDo.
- **The passphrase is 32 random bytes, used as the PKCS#8 password byte for byte**, not as text. The PBKDF2 key derivation gets those bytes unchanged ([.NET's byte-password export](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.asymmetricalgorithm.exportencryptedpkcs8privatekey)). A reader that turns the password into text first, such as UTF-8, derives a different key.
- **`encryptedPrivateKey` is a DER `EncryptedPrivateKeyInfo`** (PKCS#8), which names its own cipher, key derivation, salt, and iteration count. Readers take those from the file, not from this page.
- **Electron's `safeStorage` can't open it.** It protects its own key with DPAPI and encrypts with that key ([safeStorage](https://www.electronjs.org/docs/latest/api/safe-storage)), so it never unprotects a blob another program made. A Node.js app needs a binding to `CryptUnprotectData`, such as [@primno/dpapi](https://github.com/primno/dpapi).
- **A second app never replaces an existing key file**, even one it can't open, and makes a new one only where none exists, without replacing one that appears meanwhile.

### Memoria-ToDo onboarding supports 1-click pairing

| Scenario | What happens in Memoria-ToDo |
| --- | --- |
| **Standalone setup (no existing Memoria repo on this PC)** | Generates `device-key.json` in `%LocalAppData%\Memoria\` if missing, shows the public key to register on the git host, connects to the supplied SSH remote on `memoria-todo`, and registers the repo in `repositories.json`. |
| **Obsidian already set up → install Memoria-ToDo Desktop** | Configure detects the existing entry in `%LocalAppData%\Memoria\repositories.json` and offers **Use existing Memoria repository** in its Configure menu, beside **Clone a repo** and **Use existing repo clone**. One click reuses the shared SSH key and trusted host, sets up the local ToDo clone on `memoria-todo`, imports `.autocomplete/` from `origin/memoria-obsidian` if present, and syncs. |
| **Android** | Keeps Android Keystore SSH setup and targets `memoria-todo`, migrating from `main` when needed. It never fetches `origin/memoria-obsidian`; the plugin's `.autocomplete/` edits reach it once a desktop imports them, as [Mobile stays lightweight](#each-app-syncs-on-its-own-branch-in-the-same-repository) says. |

[Desktop Configure](desktop/configure.md#use-existing-memoria-repository-pairs-this-app-in-one-click) says what the pairing shows when the list names several repositories, or one that can't be reached.

### Shared `.autocomplete/` files sync two-way across branches without ping-pong

Both apps pull `.autocomplete/contacts/`, `.autocomplete/dataTypes/`, and (when implemented) `.autocomplete/expandTemplates/` from the sibling branch when that branch exists on `origin`.

Because `memoria-todo` and `memoria-obsidian` are orphan relative to each other, git has no ordinary branch merge base between them. Instead, each commit that imports `.autocomplete/` changes from the sibling branch records a commit trailer:

```text
Memoria-Synced-Peer: <sibling-branch> <sibling-commit-sha>
```

During a sync pass on branch `A` with sibling branch `B`:

1. Commit local changes on `A`, fetch `origin/<A>`, merge, and push `A` as normal.
2. Check whether `origin/<B>` exists on the remote. If not, stop.
3. Fetch `origin/<B>` and pick the base for `.autocomplete/`, as the [base rule](#the-merge-base-is-the-commit-a-trailer-names-found-through-every-parent) below says.
4. Compare the `.autocomplete/` subtree SHA of `origin/<B>` to `base`:
   - If equal, the sibling branch has no new `.autocomplete/` changes since `base` — skip without creating a commit.
   - If different, run structured field-level 3-way merge from `base` using the [Contacts](contacts.md) merge rules, commit on `A` with trailer `Memoria-Synced-Peer: <B> <B_tip>`, and push `A`. The commit is made even when the merge changes no file, so the next base moves forward.
   - **The `memoria-obsidian` side is the merge's remote in both apps**, so it wins a field both apps changed, and its order comes first. Memoria-ToDo passes the sibling as remote; the Obsidian plugin passes its own branch as remote. If each app let the other's side win, two imports that run at once would swap the two values, and could keep swapping them. This is a decision to confirm.

This propagates deletions cleanly in both directions, merges concurrent edits to different fields, avoids extra metadata files in the working tree, and creates no commit when the sibling has nothing new since the base. [Sync through git](sync.md#autocomplete-files-cross-between-the-two-apps-branches) holds Memoria-ToDo's side of the steps.

### The merge base is the commit a trailer names, found through every parent

This rule is part of the contract, and a decision to confirm. Below, `A` is the branch that imports and `B` its sibling.

1. **Find each side's newest trailer through every parent.** Walk each branch's history through all its parents, stopping each path at its first `Memoria-Synced-Peer` trailer for the other branch. Of the commits those trailers name, the newest, which all the others come before, is that side's trailer. "A's trailer" names `B@<b>`, and "B's trailer" names `A@<a>`.
2. **The base is the tree of the commit a trailer names, never of the commit that carries it.** Use `A@<a>` when `B` has a trailer and either `A` has none, or `A@<a>` is the commit carrying A's trailer or comes after it. Otherwise use `B@<b>`; with no trailer on either side, use an empty tree. When several commits on `A` carry trailers naming that same `B@<b>`, as when two desktops imported the same Obsidian commit and then merged, each of them counts as carrying A's trailer: `A@<a>` qualifies when it is, or comes after, any of them. This is a decision to confirm.

The first draft could lose edits in three ways, which this rule fixes:

- **The trailer's commit is the wrong tree.** The commit on `B` that carries B's trailer also holds `B`'s own edits that `A` hasn't seen. Example: Obsidian adds contact Zoe, then imports ToDo's state in the same commit. With that commit's tree as the base, Zoe is in the base and the remote but not local, so the merge reads her as a local deletion, deletes her, and the next import deletes her in Obsidian too.
- **"Strict descendant" drops the equal case.** When B's trailer names the very commit that carries A's trailer, falling back to `B@<b>` loses `A`'s own edits at that import. Example: a field is 1 on both sides; ToDo's user sets 3, and ToDo's next import commit, `A1`, carries it. Obsidian imports `A1`, then ToDo's user sets 4. With base `B@<b>` the field reads 1, local 4, remote 3: both changed, the remote wins, and 4 is lost. With base `A1` it reads 3, so local 4 wins.
- **First-parent history misses another device's import.** Memoria-ToDo's merges put the local side first and the remote second ([DomainMerge.cs](../../src/Shared/Sync/Git/DomainMerge.cs)), so when device 1 imports and pushes, device 2 merges that import as a second parent. Example: Obsidian sets a phone number to 7; device 1 imports it; on device 2 the user sets 8. Device 2's first-parent walk finds an older base with 6: local 8, remote 7, so 7 wins and the user's 8 is lost. The Obsidian plugin's history can have the same shape.

Cost: the first import walks the sibling's whole history, which on `memoria-obsidian` holds every vault edit.

### Planned Memoria-ToDo work

Each item ships on its own, in this order, and names the one page that owns its design:

1. **Design updates:** Update [Sync through git](sync.md), [Contacts](contacts.md), [Desktop Configure](desktop/configure.md), and [Android Configure](android/configure.md) with module details and interfaces.
2. **Shared device folder (`Desktop`):** Read and write `%LocalAppData%\Memoria\` (`device-key.json`, `known-hosts.json`, `device-name.txt`, `repositories.json`) with automatic migration from `%LocalAppData%\Memoria-ToDo\`. Owner: the [desktop app's composition root](desktop/README.md#both-apps-share-one-device-folder-on-this-pc).
3. **Branch and `.autocomplete/` migration (`Shared/Sync`, `Shared/Contacts`, `Desktop`, `Android`):** Target `memoria-todo` (auto-creating from `origin/main` when needed) and migrate `autocomplete/contacts/` to `.autocomplete/contacts/` and `.autocomplete/dataTypes/`. Owner: [Sync through git](sync.md#sync-uses-the-memoria-todo-branch-and-moves-a-clone-off-main-once), with [Contacts' new layout](contacts.md#the-shared-autocomplete-folder-holds-the-contact-files).
4. **Cross-branch `.autocomplete/` sync (`Shared/Sync`):** Fetch `origin/memoria-obsidian` when present and run the causal-base 3-way merge with the `Memoria-Synced-Peer` trailer. Owner: [Sync through git](sync.md#autocomplete-files-cross-between-the-two-apps-branches).
5. **1-click pairing (`Desktop/Configure`):** Surface existing repos from `repositories.json` when unconfigured or changing repository. Owner: [Desktop Configure](desktop/configure.md#use-existing-memoria-repository-pairs-this-app-in-one-click).

## Public interface

Cross-app contract shared with `Memoria-Obsidian` (`docs/architecture/git-sync.md` in that repository):

- **Shared device directory:** `%LocalAppData%\Memoria\` (Windows) / `~/Library/Application Support/Memoria/` (macOS) containing `device-key.json`, `known-hosts.json`, `device-name.txt`, and `repositories.json`.
- **Git branch names:** `memoria-todo` and `memoria-obsidian`.
- **Shared repository paths:** `.autocomplete/contacts/`, `.autocomplete/dataTypes/`, and `.autocomplete/expandTemplates/`.
- **Cross-branch sync commit trailer:** `Memoria-Synced-Peer: <branch> <commit-sha>`, in the commit message's last paragraph, with the branch's exact name and the commit's full 40-character lowercase id; a line in any other form isn't a trailer, and when one message has several for the same branch, the last counts. The exact form is a decision to confirm.
- **Cross-branch merge base:** the [base rule](#the-merge-base-is-the-commit-a-trailer-names-found-through-every-parent): the tree of the commit a trailer names, with trailers found through every parent, and an import that commits its trailer even when no file changes.
- **Shared device file writes:** read just before writing, keep every entry the app doesn't own, and replace the whole file atomically, as the [shared folder](#both-apps-share-one-device-folder-and-ssh-key-on-desktop) says.
- **Cross-branch winner:** the `memoria-obsidian` side is the remote of every cross-branch merge, in both apps, as the [steps](#shared-autocomplete-files-sync-two-way-across-branches-without-ping-pong) say.

Module-level interfaces inside `Memoria-ToDo` live in [Sync through git](sync.md#autocomplete-files-cross-between-the-two-apps-branches), [Contacts](contacts.md#the-shared-autocomplete-folder-holds-the-contact-files), and [Desktop Configure](desktop/configure.md#use-existing-memoria-repository-pairs-this-app-in-one-click).

## Failure modes

- **Unreadable or corrupted `device-key.json`:** Report the error and never silently replace an existing device key.
- **Untrusted or changed SSH host key:** Stop with host-key verification failure; prompt to trust new custom host keys and save them in shared `known-hosts.json`.
- **Partial or failed migration from `%LocalAppData%\Memoria-ToDo\`:** Fail fast without deleting original files until target writes succeed.
- **Offline, push rejected, or invalid contact JSON during cross-branch merge:** Handled by the existing [Sync through git](sync.md) backoff/retry rules and [Contacts](contacts.md#failure-modes) skip-and-report rules.

The module pages list their own failures: the [desktop app](desktop/README.md#both-apps-share-one-device-folder-on-this-pc) for the device folder, [Sync through git](sync.md#failure-modes) for branches and the cross-branch merge, and [Desktop Configure](desktop/configure.md#failure-modes) for pairing.

## Ruled out

- **Subfolders on a single shared branch (`main`):** Forces Android/iOS Memoria-ToDo to fetch the Obsidian vault, requires moving existing vaults, and creates `.git` lock and `DomainMerge` contention.
- **Separate SSH keys per app on the same machine:** Forces the user to register a second SSH key on the git host when installing the second app, breaking 1-click pairing.
- **Keeping `autocomplete/contacts/` on `memoria-todo` with path translation:** Unifying `.autocomplete/{contacts,dataTypes,expandTemplates}` gives one schema across both apps and hides the folder from Obsidian's file explorer.
- **Implementing `Memoria-Obsidian` sync first, against a fresh test repository:** Existing live Memoria-ToDo repositories would meet the Obsidian plugin before they move to `memoria-todo` and `.autocomplete/`. Memoria-ToDo's branch, `.autocomplete/`, and shared device folder changes ship first instead.
- **Proposed, the merge base:**
  - **The named commit's tree, with first-parent history**: a simpler walk, but a device can still lose an edit after another device of the same app imports, since that import lands as a second parent.
  - **The first draft's rule**: the tree of the commit carrying the trailer, a strict-descendant test, and first-parent history. It loses edits in the three ways the [base rule](#the-merge-base-is-the-commit-a-trailer-names-found-through-every-parent) lists.
- **Proposed, how the phone gets the Obsidian plugin's `.autocomplete/` files:**
  - **The phone fetches `memoria-obsidian` in full**: each phone would download and keep the whole vault, attachments included. LibGit2Sharp's shallow fetch, added in 0.31 ([CHANGES.md](https://github.com/libgit2/libgit2sharp/blob/master/CHANGES.md)) and pinned at 0.32.0 ([Directory.Packages.props](../../Directory.Packages.props)), still downloads every file at the branch's tip, and drops the history the trailers live in.
  - **A third shared branch that holds only `.autocomplete/`**, such as `memoria-autocomplete`: every device would stay small, but it adds a branch to the contract and a three-way exchange to design.
- **Proposed, which side wins a field both apps changed:**
  - **Each app lets the sibling win**, as each app's ordinary "the remote wins": two imports that run at once swap the values, and can keep swapping them.
  - **The `memoria-todo` side wins in both apps**: works as well, but changes Memoria-ToDo's approved import, which passes the sibling as remote.
- **Proposed, how two apps write the same shared file:**
  - **A lock file, such as `repositories.json.lock`, created only when absent**: no lost change, but a crash leaves the lock behind, and both apps would need the same stale-lock rule.
  - **A named Windows mutex**: no stale lock, but the Node.js plugin needs native code for it, and macOS needs another rule.

## Open questions

None.
