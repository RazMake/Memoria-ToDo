# Multi-app sync

Status: Drafting

Memoria-ToDo can sync independently through its own git repository, or share one repository and one desktop device identity with the Memoria plugin for Obsidian. This page records the planned shared multi-app contract and the Memoria-ToDo changes (Desktop and Android); the Obsidian plugin's own plan lives in `Memoria-Obsidian` at `docs/architecture/git-sync.md`. Everything below is proposed and not implemented yet.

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
- **Mobile stays lightweight.** Android (and future iOS) Memoria-ToDo syncs `memoria-todo` and only reads `.autocomplete/` trees from `origin/memoria-obsidian` when present; it never checks out Obsidian notes or attachments.
- **Existing Memoria-ToDo repositories migrate automatically.** On first sync after upgrading:
  1. If `origin/memoria-todo` does not exist and `origin/main` exists, Memoria-ToDo creates `memoria-todo` from `origin/main` (preserving full history) and switches to it.
  2. If legacy `autocomplete/contacts/` exists and `.autocomplete/` does not, Memoria-ToDo moves `autocomplete/contacts/dataTypes/*` to `.autocomplete/dataTypes/` and remaining contact JSON files to `.autocomplete/contacts/` in one commit.
- **Future expand templates are preserved.** `.autocomplete/expandTemplates/` is part of the shared layout; Memoria-ToDo preserves it untouched until expand templates are designed.

### Both apps share one device folder and SSH key on desktop

On desktop machines, both apps read and write one shared device folder so the user registers a single SSH key per machine and pairs a second app in one click.

- **Windows path:** `%LocalAppData%\Memoria\`
- **macOS path (future):** `~/Library/Application Support/Memoria/`
- **Existing Windows migration:** On first start after upgrading, if `%LocalAppData%\Memoria\` does not exist and `%LocalAppData%\Memoria-ToDo\` does, Memoria-ToDo moves the shared files into `%LocalAppData%\Memoria\` and registers its existing repository in `repositories.json`.

The shared device folder holds four files:

| File | What it stores |
| --- | --- |
| `device-key.json` | Version 1 envelope (same format as [WindowsDeviceKeyStore.cs](../../src/Desktop/App/DeviceKeys/WindowsDeviceKeyStore.cs)): AES-256-CBC encrypted PKCS#8 RSA-3072 private key plus OS-protected passphrase (Windows DPAPI `CurrentUser`, future macOS Keychain). |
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

### Memoria-ToDo onboarding supports 1-click pairing

| Scenario | What happens in Memoria-ToDo |
| --- | --- |
| **Standalone setup (no existing Memoria repo on this PC)** | Generates `device-key.json` in `%LocalAppData%\Memoria\` if missing, shows the public key to register on the git host, connects to the supplied SSH remote on `memoria-todo`, and registers the repo in `repositories.json`. |
| **Obsidian already set up → install Memoria-ToDo Desktop** | Configure detects the existing entry in `%LocalAppData%\Memoria\repositories.json` and offers **Use existing Memoria repository** alongside **Use a different repository**. One click reuses the shared SSH key and trusted host, sets up the local ToDo clone on `memoria-todo`, imports `.autocomplete/` from `origin/memoria-obsidian` if present, and syncs. |
| **Android** | Keeps Android Keystore SSH setup; targets `memoria-todo` (migrating from `main` when needed) and pulls `.autocomplete/` updates from `origin/memoria-obsidian` when present. |

### Shared `.autocomplete/` files sync two-way across branches without ping-pong

Both apps pull `.autocomplete/contacts/`, `.autocomplete/dataTypes/`, and (when implemented) `.autocomplete/expandTemplates/` from the sibling branch when that branch exists on `origin`.

Because `memoria-todo` and `memoria-obsidian` are orphan relative to each other, git has no ordinary branch merge base between them. Instead, each commit that imports `.autocomplete/` changes from the sibling branch records a commit trailer:

```text
Memoria-Synced-Peer: <sibling-branch> <sibling-commit-sha>
```

During a sync pass on branch `A` with sibling branch `B`:

1. Commit local changes on `A`, fetch `origin/<A>`, merge, and push `A` as normal.
2. Check whether `origin/<B>` exists on the remote. If not, stop.
3. Fetch `origin/<B>` and find the causal base for `.autocomplete/`:
   - `lastAImportedB`: latest `Memoria-Synced-Peer: <B> <sha>` on `A`'s first-parent history.
   - `lastBImportedA`: latest `Memoria-Synced-Peer: <A> <sha>` on `B`'s first-parent history.
   - Use `lastBImportedA`'s `.autocomplete/` tree if that commit is a strict descendant of `lastAImportedB`'s commit on `A` (or `lastAImportedB` does not exist); otherwise use `lastAImportedB`'s `.autocomplete/` tree; otherwise use an empty tree.
4. Compare the `.autocomplete/` subtree SHA of `origin/<B>` to `base`:
   - If equal, the sibling branch has no new `.autocomplete/` changes since `base` — skip without creating a commit.
   - If different, run structured field-level 3-way merge (`base`, `local A`, `remote B`) using the [Contacts](contacts.md) merge rules, commit on `A` with trailer `Memoria-Synced-Peer: <B> <B_tip>`, and push `A`.

This propagates deletions cleanly in both directions, merges concurrent edits to different fields, avoids extra metadata files in the working tree, and produces zero noise commits when nothing changed.

### Planned Memoria-ToDo work

1. **Design updates:** Update [Sync through git](sync.md), [Contacts](contacts.md), [Desktop Configure](desktop/configure.md), and [Android Configure](android/configure.md) with module details and interfaces.
2. **Shared device folder (`Desktop`):** Read and write `%LocalAppData%\Memoria\` (`device-key.json`, `known-hosts.json`, `device-name.txt`, `repositories.json`) with automatic migration from `%LocalAppData%\Memoria-ToDo\`.
3. **Branch and `.autocomplete/` migration (`Shared/Sync`, `Shared/Contacts`, `Desktop`, `Android`):** Target `memoria-todo` (auto-creating from `origin/main` when needed) and migrate `autocomplete/contacts/` to `.autocomplete/contacts/` and `.autocomplete/dataTypes/`.
4. **Cross-branch `.autocomplete/` sync (`Shared/Sync`):** Fetch `origin/memoria-obsidian` when present and run the causal-base 3-way merge with the `Memoria-Synced-Peer` trailer.
5. **1-click pairing (`Desktop/Configure`):** Surface existing repos from `repositories.json` when unconfigured or changing repository.

## Public interface

Cross-app contract shared with `Memoria-Obsidian` (`docs/architecture/git-sync.md` in that repository):

- **Shared device directory:** `%LocalAppData%\Memoria\` (Windows) / `~/Library/Application Support/Memoria/` (macOS) containing `device-key.json`, `known-hosts.json`, `device-name.txt`, and `repositories.json`.
- **Git branch names:** `memoria-todo` and `memoria-obsidian`.
- **Shared repository paths:** `.autocomplete/contacts/`, `.autocomplete/dataTypes/`, and `.autocomplete/expandTemplates/`.
- **Cross-branch sync commit trailer:** `Memoria-Synced-Peer: <branch> <commit-sha>`.

Module-level interfaces inside `Memoria-ToDo` will be recorded in [Sync through git](sync.md), [Contacts](contacts.md), and [Desktop Configure](desktop/configure.md) during design.

## Failure modes

- **Unreadable or corrupted `device-key.json`:** Report the error and never silently replace an existing device key.
- **Untrusted or changed SSH host key:** Stop with host-key verification failure; prompt to trust new custom host keys and save them in shared `known-hosts.json`.
- **Partial or failed migration from `%LocalAppData%\Memoria-ToDo\`:** Fail fast without deleting original files until target writes succeed.
- **Offline, push rejected, or invalid contact JSON during cross-branch merge:** Handled by the existing [Sync through git](sync.md) backoff/retry rules and [Contacts](contacts.md#failure-modes) skip-and-report rules.

## Ruled out

- **Subfolders on a single shared branch (`main`):** Forces Android/iOS Memoria-ToDo to fetch the Obsidian vault, requires moving existing vaults, and creates `.git` lock and `DomainMerge` contention.
- **Separate SSH keys per app on the same machine:** Forces the user to register a second SSH key on the git host when installing the second app, breaking 1-click pairing.
- **Keeping `autocomplete/contacts/` on `memoria-todo` with path translation:** Unifying `.autocomplete/{contacts,dataTypes,expandTemplates}` gives one schema across both apps and hides the folder from Obsidian's file explorer.

## Open questions

1. **Implementation starting order:**
   - **Recommended:** Implement Memoria-ToDo's branch, `.autocomplete/`, and shared device folder updates first so existing live ToDo repositories transition cleanly before Obsidian connects to them.
   - **Alternative:** Implement `Memoria-Obsidian` sync first against a fresh test repository before migrating `Memoria-ToDo`.
