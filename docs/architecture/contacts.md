# Contacts: contact files, relations, search, merge, and mentions

Status: Decided

Contacts keeps the people the user works with, in files in the synced repository, so every device has the same list. Each contact is known by its alias, which never changes. A task mentions a contact by a link that shows the contact's current details each time it's displayed. This page decides the files, how contacts relate, how they're searched, saved, and merged, and how a mention is stored and shown. The desktop [Contact list](desktop/contact-list.md) is the window that shows and edits them.

## Behavior

### Contacts is a shared module of its own

The user decided that contacts are a module of their own, `Memoria.ToDo.Shared.Contacts` in `src/Shared/Contacts/`, not a part of Tasks. It uses no other module. It owns the contact files, their reading, writing, and merge rules, search, relations, the mention format, the mention templates, and the data types key fields choose from.

It shares the clone with Tasks through the shared platform's [synced repository](modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload): the same selected folder, the same lock, the same reload after a sync, or on the desktop [after a file in the clone changes](desktop/README.md#the-composition-root-reloads-the-clone-when-a-file-in-it-changes), and the same list of skipped files. So neither store knows the other, and a sync updates both under one lock. It also writes and skips files by the platform's [JSON style and file rules](modules.md#stores-share-one-json-style-and-one-set-of-file-rules), as Tasks does.

These modules use it:

| Module | What it uses |
| --- | --- |
| [Sync](sync.md#sync-manages-contact-files-through-contacts-rules) | Which files are contact files, and how two versions of one merge |
| Desktop [Contact list](desktop/contact-list.md) | Everything: groups, details, search, saving, adding, deleting, and moving groups; and the contact a mention names, for the [contact card](desktop/contact-list.md#a-contact-card-shows-a-mentioned-contacts-details) |
| Desktop [Task editor](desktop/task-editor.md#typing-an-at-sign-mentions-a-contact) and [Android Task editor](android/task-editor.md#typing-an-at-sign-mentions-a-contact) | Search, the templates, the mention to insert, and moving the used template first, for the "@" list; and the live text, for the mention chips |
| Desktop [Task list](desktop/task-list.md#mentions-show-each-contacts-current-details) and [Android Task list](android/task-list.md#mentions-show-each-contacts-current-details) | The live text of each mention they show, and the editors' contacts; and, proposed on the desktop, the contact a search word such as `@anap` names |
| Each app's composition root | Creating the store |

### The clone keeps contacts in group files under `.autocomplete/contacts/`

| Path | What it holds |
| --- | --- |
| `.autocomplete/contacts/<group>.json` | One group of contacts: `{ "version": 1, "position": 1000, "members": [ ... ] }` |
| `.autocomplete/contacts/me.json` | The user's own contact: `{ "version": 1, "position": 100, "details": { ... } }` |
| `.autocomplete/dataTypes/careerPaths.json`, `pronouns.json` | One [data type](#key-fields-choose-from-the-users-data-type-files): the entries a key field chooses from, `{ "version": 1, "pronouns": [ ... ] }` with the list named after the file |
| `.autocomplete/dataTypes/mentionTemplates.json` | The [mention templates](#mention-templates-come-from-a-synced-file): `{ "version": 1, "templates": [ ... ] }` |

- **Every `.json` file directly in `.autocomplete/contacts/` is a group**, named by its file name without `.json`. Files in its subfolders aren't groups. `me.json` is the user's own group, named "me", with one contact.
- **The user decided a group's name is its file name exactly, case included.** On a file system that tells case apart, `team.json` and `Team.json` load as two groups, though their headings may look alike. Every call that names a group, such as Save, Delete, and MoveGroup, finds only the group with exactly that name. Only the [team check](#team-groups-show-more-fields) and the check for the user's own group ignore case. The user decided `Me.json` is the user's own group too, named "Me". Proposed, a decision to confirm: when more than one file is the user's own group, such as `me.json` and `Me.json`, each is skipped and reported as another file that differs only in case, so the user has no own contact until one is renamed.
- **Group files, data type files, and the templates file hold a required `version`, starting at 1**, the user's choice, as task files do. The user decided on December 3, 2026 that making the alias the identity keeps every contact file at version 1, since the app [reads only aliases](#the-app-reads-only-aliases-and-converts-nothing) and has no older format to tell apart. A file with a newer version is skipped, left unchanged, and reported as needing a newer app. A file with no version, or one that isn't a whole number from 1 up, is skipped. The platform's [version rule](modules.md#stores-share-one-json-style-and-one-set-of-file-rules) checks it.
- **The clone has contacts when at least one group file exists**, the user's choice: the desktop app [offers Contacts](desktop/shell.md#four-global-shortcuts-and-the-tray-menu-open-the-apps-four-functions) only then. Proposed, a decision to confirm: a group file that's skipped still counts, so the window can say why it's skipped; data type and templates files alone don't count. Contacts checks again whenever it loads, and raises Changed when the answer changes.
- **A contact is a JSON object of text fields.** The table lists the known fields, in the order the app writes them. The For column marks the [team fields](#team-groups-show-more-fields), which the Contact list shows only in team groups:

  | Field | Holds | Required | For |
  | --- | --- | --- | --- |
  | `alias` | The contact's one identity: a short name, such as a sign-in name, that [never changes](#a-required-alias-names-each-contact-and-never-changes) | Yes | Every contact |
  | `employeeId` | Text: the contact's employee ID, an [ordinary field](#a-required-alias-names-each-contact-and-never-changes) | No | Every contact |
  | `fullName` | The name shown everywhere | Yes | Every contact |
  | `firstName` | Text | No | Every contact |
  | `nickname` | Text: the name the user calls the contact by. A missing one [falls back to the first name](#a-nickname-falls-back-to-the-first-name) | No | Every contact |
  | `title` | Text | No | Every contact |
  | `location`, `levelId`, `workingType` | Text | No | Team |
  | `pronounsKey`, `careerPathKey` | The `id` of an entry in a [data type file](#key-fields-choose-from-the-users-data-type-files) | No | Every contact |
  | `reportsTo` | The manager's alias, as [below](#reportsto-names-the-manager) | No | Every contact |
  | `dayStartTime` | A time of day, written `HH:mm`, such as `09:30`. The user decided an hour of one digit, such as `9:30`, reads too. | No | Team |
  | `levelStartDate`, `teamMemberSince`, `exitDate` | A date, `yyyy-MM-dd` | No | Team |

- **The user decided every field is allowed in every group**, including the user's own, team fields too.
- **`position` is a whole number** that orders the groups, as [below](#groups-keep-the-order-of-their-positions).
- **Every text value is one line.** Empty values count as missing.
- **The user decided `alias` is required, and that a file with a contact that has none is skipped and reported, never changed**, even when that contact has an old `id` or an `employeeId`. Proposed, each a decision to confirm:
  - `fullName` is required, and `position` is required in each group file.
  - A file that breaks any rule on this page, such as a missing `fullName`, a date that isn't `yyyy-MM-dd`, or one alias twice in the same file, is skipped and reported, never changed, and its contacts don't load. The rest load.

The user confirmed how the app writes a group file, so a saved file's diff shows only what changed:

- **In the platform's [JSON style](modules.md#stores-share-one-json-style-and-one-set-of-file-rules)**, with the group's members sorted by `fullName`, then `alias`, ignoring case.
- **Empty fields are left out, and fields Contacts doesn't know are kept as they are**, in a contact or at a file's top.
- **Fields come in one fixed order**, the user's choice. At a file's top: `version`, `position`, then `members` or `details`, then unknown fields, with `version` first as in `settings.json` and `tags.json`. In a contact: the table's order, `alias` first and `employeeId` second as the user decided, then unknown fields in the order the file had them. So the first save of a hand-written file may reorder its fields once.

### The shared `.autocomplete/` folder holds the contact files

Status: Implemented, slice 2 of [multi-app sync](multi-app-sync.md#each-app-syncs-on-its-own-branch-in-the-same-repository), so the Obsidian plugin reads the same files. Before it, the contact files lived under `autocomplete/contacts/`:

| Old path | Current path |
| --- | --- |
| `autocomplete/contacts/<group>.json`, `me.json` | `.autocomplete/contacts/<group>.json`, `me.json` |
| `autocomplete/contacts/dataTypes/careerPaths.json`, `pronouns.json` | `.autocomplete/dataTypes/careerPaths.json`, `pronouns.json` |
| `autocomplete/contacts/dataTypes/mentionTemplates.json` | `.autocomplete/dataTypes/mentionTemplates.json` |

- **The files' contents, rules, and merges didn't change.**
- **Contacts keeps the one home for the layout**, [ContactLayout](../../src/Shared/Contacts/Files/ContactLayout.cs). The other code that names the folder reads it from there, or from `FolderName`.
- **Contacts maps each old file to its current path**, through `CurrentPathOf` in its [file rules](#public-interface). It maps only the files above: the group files, and the data type and templates files Contacts knows. Every other path, an unknown file in the old `dataTypes/` folder included, maps to nothing and stays where it is. Multi-app sync's plan moved the whole old `dataTypes/` folder; this keeps files the app never wrote out of the shared folder.
- **`.autocomplete/expandTemplates/` isn't a contact file.** Contacts doesn't hold it, so Sync leaves it as the remote has it.
- **[Sync moves the old files](sync.md#legacy-contact-files-move-to-autocomplete-in-every-pass)** and merges with them; Contacts never moves a file itself.

### Team groups show more fields

The user decided there are two kinds of contacts: team contacts, and everyone else. Team contacts have more fields: the ones the [field table](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts) marks Team.

- **A group is a team group by its file name**: `team.json` and `ex-team.json`, the groups `team` and `ex-team`. Every other group, `me` included, isn't.
- **Team fields are allowed everywhere**, the user's choice. Contacts loads, keeps, saves, searches, and merges them in any group alike. Only the [Contact list's details](desktop/contact-list.md#the-details-show-every-field-and-edit-in-place) show them for team groups alone.
- **Contacts tells screens a group's kind**, through `ContactGroup.IsTeam`, so the team groups' names have one home.
- **Contacts tells screens the fields too**, through its public `ContactFields`, the user's choice: each field's name, its kind, whether it's a team field, its value as the file writes it, its label, and whether it's common. So the field table has one home, labels included; the user decided on November 30, 2026 that labels move here, so [both apps' contact cards](#both-apps-show-a-contacts-details-through-one-rule) say the same.

The user decided the team check ignores case, so `Team.json` and `EX-TEAM.json` are team groups too, though group names otherwise [compare exactly](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts).

### A required alias names each contact, and never changes

The user decided on December 3, 2026 that a contact's alias is its one identity, in both apps. Everything that names a contact names it by alias: a mention's address, `reportsTo`, a search word such as `@anap`, Save, Delete, and the MCP server's and the local API's calls.

The user decided:

- **Every contact has an alias.** A contact saved without one is refused, and a file with a contact that has none is [skipped and reported](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts), so the user adds the alias by hand.
- **An alias never changes once saved.** The [Contact list](desktop/contact-list.md#add-and-delete-change-the-contacts) lets the user type it only when adding a contact. A contact with another alias is another contact.
- **`employeeId` is an ordinary field.** It's optional, it can be edited, and it holds one line of any text, like `title`. It isn't unique, never finds a contact, never appears in a mention's address, and never makes a [shared name](#a-name-two-contacts-share-points-to-nobody). [Search](#search-matches-every-typed-word-in-any-field) reads it as it reads any field.
- **The alias comes first and `employeeId` second**, in the file, the [field table](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts), and the screens that list fields.

Proposed, each a decision to confirm, kept from the earlier design:

- **Aliases compare ignoring case.** `RazvanP` and `razvanp` are the same alias.
- **An alias holds only ASCII letters, digits, `-`, `_`, and `.`**, so a mention's address needs no escaping. So `é` isn't allowed. A file with any other alias is skipped and reported. The `.json` of a group file and the `contact:` of an address compare exactly, not ignoring case.
- **A field that is `null` or not text makes the file unreadable**, rather than counting as missing.
- **A save through a change that returns a contact with another alias is refused** with an `ArgumentException`, before writing, since the change can't rename the contact it was given.

### A nickname falls back to the first name

The user decided that every contact may have a `nickname`, the name the user calls them by, and that asking for a contact's nickname anywhere gives the nickname, or the first name when the nickname is missing. This section is that rule's one home; search, templates, and screens link here.

- **The field is optional.** A file without it loads as before, and the contact's stored nickname is null in the code. An empty value counts as missing, as for [every field](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts).
- **The nickname shown is the nickname, else the first name**, the user's choice. With neither, the contact has no nickname, and a [template](#mention-templates-come-from-a-synced-file) that asks for one shows the full name.
- **The user decided `Contact.Nickname` itself gives the nickname, else the first name**, so a caller can't get the rule wrong. The record keeps the stored value apart, as [Public interface](#public-interface) declares.
- **The file keeps only what the user wrote.** Saving never writes the first name into a missing nickname: `ContactField.TextOf` gives the stored value, as for every field, and the Contact list's form reads and saves through it.
- **A nickname isn't a name in the alias sense.** Two contacts may share one, and it may hold spaces and any character, on one line. It's never checked against aliases, and it never makes a [shared name](#a-name-two-contacts-share-points-to-nobody).
- **It's a field for every contact, not a team field**, as the user's request says "all contacts". Proposed, a decision to confirm: it's written right after `firstName`, as the [field table](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts) shows, keeping the names together.

Older app versions keep a `nickname` they don't know, as they keep [every unknown field](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts), and merge it field by field. They don't search it, and they skip a templates file that names `{nickname}`, as [Failure modes](#failure-modes) says.

### A name two contacts share points to nobody

The user decided that when two contacts share an alias in two files, both still load, the shared alias is reported, and it resolves to nobody: a `reportsTo` that names it finds no manager, and a mention of it shows its stored text. Each contact still shows and can be edited and searched. The Contact list and Sync's status list the shared aliases, so the user can fix the files.

Proposed, a decision to confirm: one alias twice in the same file makes that file unreadable, since the [merge](#sync-merges-contact-files-contact-by-contact-and-field-by-field) matches contacts in a file by alias.

### `reportsTo` names the manager

A contact's `reportsTo` holds its manager's alias, and finds the contact with that alias. An alias no contact holds, or a shared one, finds nobody, and the value shows as written. A contact's direct reports are the contacts whose `reportsTo` finds it, sorted by `fullName`.

### Search matches every typed word in any field

The user decided that search, in the Contacts window and in the "@" list alike, matches a contact when every word typed appears, ignoring case, somewhere in its known fields. Empty search text matches everyone. One search serves both, so they always agree. The user decided a time is searched as `HH:mm`, such as `09:30`, as the app writes it, even when the file holds `9:30`.

The user decided the [nickname](#a-nickname-falls-back-to-the-first-name) is searched too, wherever the app finds contacts by typed text: the Contacts window, and the "@" lists of the Task editors and of Task View's search box. Search matches the stored nickname, as for every field. A contact without one is still found by its first name, which is searched anyway, so the fallback changes no result.

Proposed, each a decision to confirm:

- A date is searched as `yyyy-MM-dd`, as the file holds it.
- The text is split on whitespace, and each word is matched as a substring. A key field is searched by its stored key, not its entry's name.
- The group name and unknown fields aren't searched.

Decided by the session, each a decision to confirm, after the user reported that "@min" didn't show a contact whose first name is Min among the seven "@" choices:

- **Matches come best first, then by `fullName`, then `alias`, ignoring case.** Which contacts match doesn't change; only their order does. Each typed word gets one of three ranks, and a contact takes the worst rank among its words:
  1. **The word starts a name**: the start of `fullName` or of any word in it, or of `firstName`, the stored `nickname`, or `alias`.
  2. **The word appears inside a name**: anywhere else in one of those fields.
  3. **The word appears only in another field**, such as `reportsTo`, `location`, or `employeeId`, which is an [ordinary field](#a-required-alias-names-each-contact-and-never-changes). Proposed, a decision to confirm.
- **Empty search text lists everyone by `fullName`, then `alias`**, as before, since every contact ranks the same.
- So for "min", contacts whose first name or last name is Min come first, then one whose alias is `aleeming`, then the people whose `reportsTo` is `aleeming`.
- **Every caller gets this order**, since it's the one search: the "@" lists, which show its first seven, the MCP server's `search_contacts`, and the Local API's contact search. The Contacts window shows its matches in their groups, by full name, so its order doesn't change.

### Saving, adding, and deleting change one group file

- **Saving a contact writes only its group's file**, then announces the change. A contact whose alias the group doesn't hold yet is added to it.
- **Save checks the contact first and writes nothing invalid**: a missing alias or full name, an alias with other characters, a multi-line value, a bad date or time, an alias another contact holds, or a key its data type doesn't list. An alias the saved contact already shared, or a key it already held, stays allowed, so the user can still fix its other fields.
- **A caller that changes only some fields saves through a change**, so the other fields keep their latest value, even when a sync or a window saves the contact meanwhile. Proposed, each a decision to confirm:
  - Contacts hands the change the group's current contact with that alias, ignoring case, or nothing when the group holds none. It then saves the contact the change returns, exactly as Save does, all under the [repository's lock](modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload). So no reload or other save lands between the read and the write.
  - The returned contact gets Save's checks, and must keep the alias it was asked for, as [above](#a-required-alias-names-each-contact-and-never-changes). So the user's own contact still can't get a new alias, and a new contact in "me" is still refused.
  - A failing change writes nothing, and its exception reaches the caller. A change that returns no contact is refused the same way, with an `ArgumentException`.
  - The [MCP server's `save_contact`](desktop/mcp-server.md#each-tool-is-one-operation-the-user-can-do) uses it.
- **The user's own contact can be saved but never added or deleted**, and its alias never changes, as no contact's does.
- **Deleting a contact removes it from its group's file.** An emptied group file stays, as a group with no members.
- **After a delete**, a `reportsTo` that named the contact shows its name as written, and a mention of it shows its stored text.
- **A group file that was skipped can't be saved into**, so the app never overwrites a file it couldn't read.

### Groups keep the order of their positions

- **Groups show in ascending `position`**, with ties sorted by group name, ignoring case. The user's own group takes part like any other. The user decided names that differ only in case then sort exactly, by ordinal comparison, so `Team` comes before `team` on every device.
- **The user decided a group's heading is its file name with each hyphen-separated word capitalized**, hyphens kept: `ex-team.json` shows "Ex-Team", and `team.json` "Team". So the heading has one home in Contacts.
- **The user decided that dragging a group's heading reorders the groups**, and the app rewrites the positions.

Proposed, each a decision to confirm:

- **A move writes only the moved group's file when it can.** The moved group takes the whole number halfway between its new neighbors' positions, rounded down; at the top, the first position minus 1000; at the bottom, the last plus 1000.
- **When no whole number lies strictly between the neighbors**, such as two groups with equal positions, every loaded group is renumbered 1000, 2000, 3000, and so on, in the new order, and every file whose position changed is written.
- **A move to where the group already is writes nothing and raises nothing.**
- **A position that would leave the range of a whole number (`int`) renumbers every group**, as above.
- **A renumber that fails partway publishes what it wrote**: Contacts raises Changed and reports the local save when at least one file was written, then throws the failure.
- **Two devices that reorder at once merge each file's position on its own**, with the remote winning, so the result may be an order neither device chose. This is an accepted risk: the user drags again.

### Key fields choose from the user's data type files

The user decided that a key field's choices come from synced files the user writes by hand, with no editor for now, and the user already made them, now in `.autocomplete/dataTypes/`. Each file a key field reads, listed below, is one data type; the folder also holds the [templates file](#mention-templates-come-from-a-synced-file), which isn't. A data type file is an object with a `version` and one list named after the file without `.json`, such as `{ "version": 1, "careerPaths": [ ... ] }`; the user chose this shape. The list holds objects, each with a unique `id` and any other properties that describe it, such as a career path's `name` and `short`, or a pronoun's `subject` and `object`. A key field stores an entry's `id`.

Today two fields are key fields: `careerPathKey` chooses from `careerPaths.json`, and `pronounsKey` from `pronouns.json`. `levelId` and `workingType` have no data type file, so they're plain text. On the desktop, [hand edits to these files and the templates file trigger sync](desktop/README.md#hand-edits-to-the-data-type-files-sync-after-30-quiet-seconds).

The user decided that **a missing data type file is reported only when the clone [has contacts](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts)**, so users who don't keep contacts see no problem in Sync's status. A data type file that's there but can't be read is always reported.

Proposed, each a decision to confirm:

- **Contacts lists which field reads which file**, rather than deriving the file name from the field's, since no one rule fits both: `careerPathKey` to `careerPaths` adds an "s", and `pronounsKey` to `pronouns` doesn't. A new key field needs a code change anyway, so the form knows it.
- **An entry shows as its `name`, or its `id` when it has none**, so pronouns show "he/him" and career paths "Software Engineer".
- **An entry's properties are text, or lists of text such as `alternatives`.** Contacts reads every text property, so a [mention template](#mention-templates-come-from-a-synced-file) can show any of them, and keeps the rest as they are.
- **Entry IDs are unique ignoring case, and a stored key finds its entry ignoring case.** With no clone, `DataTypes` is empty and `MentionTemplates` is the default list. A missing data type file is reported with the reason "The file is missing."
- **A key field takes only an entry from its file**, so every stored key finds its entry. The user adds a new choice to the file first.
- **A contact's key that its file doesn't list is kept and shown as written**, and Save keeps it until the user picks an entry. It's never dropped or changed.
- **A data type file can't be read when its version is missing or invalid, its list is missing or isn't a list of objects, it has any other top-level property, or it has an entry with no `id`, a repeated `id`, or a property of another kind.** Another top-level property is refused rather than ignored, since a merge writes only the version and the list and would drop it. Missing or unreadable, it's listed in the skipped files as above, and its field takes no new choice: the form shows the stored key as written and says which file is wrong, as the [Contact list](desktop/contact-list.md#the-details-show-every-field-and-edit-in-place) decides. Contacts that use it still load.

### A mention is a link that names its contact and its template

The user decided that a mention is a Markdown link that also names a display template, which says which of the contact's fields show, such as `{fullName} ({title})` or `{firstName}`. Its text is rebuilt from the contact's current fields each time it shows; the text stored in the link is shown only when the contact is unknown, such as after a delete.

The user confirmed that **a mention is stored as `[text](contact:<alias> "<template>")`**, with the address from the platform's [contact address](modules.md#a-contact-address-has-one-home). The template sits in the link's title, a standard Markdown part, so any Markdown reader still sees a link with its text. The user decided on December 3, 2026 that a mention stores the contact's alias, which [never changes](#a-required-alias-names-each-contact-and-never-changes). The user's mentions saved before then were [converted once, outside the app](#the-app-reads-only-aliases-and-converts-nothing).

Proposed, each a decision to confirm:

- **The mention keeps the template's text itself, not its name or place in the list**, so editing, reordering, or removing templates never changes an existing mention.
- **A mention's text is Markdown, and every screen shows it formatted.** The user asked that a template's Markdown show as styling wherever a mention shows, so `{fullName} (_{alias}_)` shows "Ana Pop (*anap*)" with the alias in italic and no `_` visible.
  - `TextOf` answers Markdown that fits in a link's text: the template's own text as written, and each value with a backslash before every ASCII punctuation character, so the value shows exactly as written. The user chose this. The full-name fallback is escaped the same way.
  - So only the template styles a mention: a full name written `Ana *QA*` shows its stars, and an alias `ana_pop` is stored as `ana\_pop`. A value inside a template's code span, such as `` `{alias}` ``, shows its backslashes, since Markdown keeps them there; the user accepted this.
- **The stored text** is `TextOf`'s Markdown as it is, with no second escape. In the title, `"` and `\` take a backslash. Proposed, a decision to confirm. A mention stored before this change holds its text with only `[`, `]`, and `\` escaped, so a Markdown character in it shows as styling when its stored text shows.
- **A mention shows on a soft accent background**, one per theme, as the user decided and [Rendering](rendering.md#a-mention-shows-on-a-colored-background) owns.
- **Clicking a mention does nothing.**
- **Task search matches a mention's stored text**, since Tasks searches the task as saved. Task View's search box also finds every mention of one contact from a word such as `@anap`, as the user decided for the [Task list](desktop/task-list.md#search-narrows-the-list), through the mention's address; Tasks' own search doesn't change. Proposed, a decision to confirm: the word finds its contact through `Find`. The user decided `Find` doesn't look up nicknames, since they may repeat and hold spaces; the box's "@" list finds a contact by nickname through [search](#search-matches-every-typed-word-in-any-field) instead.

### Mention templates come from a synced file

The user decided that the templates are a list in a synced file the user writes by hand, with no editor for now, and that Tab in the "@" list cycles through them. The user then asked that the "@" list start on the template used last, on every device that syncs.

- **The file is `.autocomplete/dataTypes/mentionTemplates.json`**, the user's choice: `{ "version": 1, "templates": ["{fullName}", "{fullName} ({careerPath.short})", "{firstName}"] }`. Its order is the order Tab cycles them in. It isn't a [data type](#key-fields-choose-from-the-users-data-type-files): no key field chooses from it.
- **A hand edit syncs on its own on the desktop**, as the [desktop app](desktop/README.md#hand-edits-to-the-data-type-files-sync-after-30-quiet-seconds) decides.
- **With no file, the list is `["{fullName}"]`**, and nothing is reported. The user decided an empty file, of zero bytes, counts as no file.
- **A template shows a time as `HH:mm`**, as [search](#search-matches-every-typed-word-in-any-field) does, the user's choice. Proposed, a decision to confirm: a date shows as `yyyy-MM-dd`.
- **`{nickname}` shows the [nickname, else the first name](#a-nickname-falls-back-to-the-first-name)**, the user's choice, so `{nickname}` shows "Cami" for a contact with that nickname, and "Ana" for one with only `firstName: "Ana"`. It's the one placeholder that doesn't show its field's stored value. `{firstName}` still shows only the first name.
- **Choosing a contact in a Task editor's "@" list moves the template it used to the top of the file**, the user's choice, keeping the others in their order. So the next "@" list starts on it, on every device the file syncs to, and Tab goes through the others in their new order. `MoveTemplateFirst` does it, and Sync carries the file as it carries any change.

Proposed, each a decision to confirm:

- **A placeholder is a known field's name in braces**, such as `{title}`. `{{` and `}}` write a literal brace.
- **A placeholder can also reach a key field's entry**, as `{<field without Key>.<property>}`: `{careerPath.short}` shows "EM" for `careerPathKey: "em"`, so `{fullName} ({careerPath.short})` shows "Razvan Popov (EM)", and `{pronouns.subject}` shows "he". The property is any text property of the entry, since entries differ.
- **A templates file that lists no template is unreadable**, the same as one with an invalid template; only a file of zero bytes means the default.
- **A template is invalid when it's empty, names an unknown field or key field, or has an unmatched brace.** A file with an invalid template, or that can't be read, is skipped and reported, and the default list is used.
- **A template's own text is Markdown**, which shows as styling wherever the mention shows, such as `{fullName} (_{alias}_)` or `**{nickname}**`. The user chose that it may hold every inline style: bold, italic, strikethrough, code, colors such as `:red({alias})` or the older `:red[{alias}]`, and backslash escapes. A mention is a link, and Markdown allows only inline styles in a link's text, so it holds no headings, lists, or other blocks, and no link or image.
- **A template is also invalid when its unescaped brackets don't pair, when it holds `](` or `![`, when it ends with a backslash, when a backslash sits right before a placeholder, or when it holds a line break**, the user's choice. `](` or `![` would start a link or an image, an ending backslash would swallow the link's closing `]`, a backslash before a placeholder would cancel the escape on the value's first character, so `\{alias}` would show an alias `_ana_` in italic, and no chip can show a line break. A backslash that is itself escaped, as in `\\{alias}`, is a literal backslash and is allowed. Its file is skipped, as for any invalid template.
- **Three rare leftovers each change only one mention's look**, and the user accepted them:
  - a bracketed word that matches a link definition elsewhere in the same description, such as `[EM]` beside `[EM]: https://…`, becomes a link;
  - a web address in the template's own text, such as `<https://example.org>` or `www.example.org`, becomes a link inside the mention; a value's can't, since its `.`, `/`, and `:` are escaped;
  - a backtick in a value inside the template's code span, such as `` `{alias}` ``, ends the code span early, since Markdown keeps a code span's backslashes.
- **When the contact lacks any value the template names, the mention shows the contact's full name**: a missing field, a key its data type doesn't list, or an entry without the property. `{nickname}` lacks its value only when both the nickname and the first name are missing. So a mention never shows half a text such as "Ana ()".
- **Moving a template first writes nothing when there's nothing to move**: the template is already first, the file is missing or empty so the list is the default, or the latest load skipped the file. So the app never creates the file, and never touches one that Sync's status reports.
- **Moving re-reads the file under the repository's lock**, so a hand edit saved since the latest load is kept, with the move applied to it, and the list then holds the file as written. When the file no longer lists the template, or is now missing or empty, nothing is written. The user decided that the list still becomes the file as read whenever the re-read succeeds and nothing is written, or the default for a missing or empty file, so a move never leaves an old list, even on Android, where nothing [watches the clone](desktop/README.md#the-composition-root-reloads-the-clone-when-a-file-in-it-changes). Changed is then raised only when the list differs, and no local save is reported. The file is written in the platform's JSON style: this app's `version`, then `templates`, then any other top-level fields as the file had them. So the first move turns a hand-written file into the app's layout once, keeping every template.
- **Only the Task editors move a template, when the user chooses a contact.** The [MCP server](desktop/mcp-server.md) and the [local API](local-api.md) never do, so an assistant's or a script's mention never changes the template the user starts on.

### A mention's text is rebuilt from the contact each time it shows

Each screen that shows a mention, in a title, a description, or an editor, asks Contacts for its live text, from the address and template the link holds. Contacts answers nothing when:

- the address isn't a contact's, or names an alias no contact or more than one contact holds;
- the stored template is invalid.

The user decided that an address resolves by alias only. Proposed, a decision to confirm: Contacts also raises Changed after every reload, even one that changed nothing.

The screen then shows the stored text, with the mention look. Screens show the new text when contacts change.

### Both apps share their mention rules through Contacts

The user decided, on the [Android Task editor's](android/task-editor.md#both-apps-share-the-mention-rules-through-contacts-and-rendering) question, that each mention rule both apps need moves to the shared module that owns its data, and that Contacts may use [Rendering](rendering.md#public-interface), which finds the mentions in Markdown. Rendering uses no module, so no loop forms. Contacts publishes the rules below, for [Android delivery step 8](android/README.md#delivery-backlog), as [declared below](#public-interface). The desktop switches to them from its own copies, with its behavior unchanged:

- **A row of the "@" list**: the contact's full name and its alias, shown as "Full Name (alias)".
- **A mention's live text**, or its stored text when Contacts [has none](#a-mentions-text-is-rebuilt-from-the-contact-each-time-it-shows), and a title or description with every mention's live text, for chips, Task View's titles, and the widget.
- **The "@" list's choices**: up to seven contacts from [search](#search-matches-every-typed-word-in-any-field), the template cycle that starts on the [template used last](#mention-templates-come-from-a-synced-file), the header's text, the mention to insert, and moving the used template first, with the [desktop's words](desktop/task-editor.md#failure-modes) for a failed move.

Decided by the session for step 8, a decision to confirm: **the matching of a search word such as `@anap` moves here too**, as `ContactSearch`. The [desktop's Task list](desktop/task-list.md#search-narrows-the-list) did it itself, and said a second user would move it to a shared home; the Android Task list's [search box](android/task-list.md#search-narrows-the-list) is that second user. Contacts can't use Tasks, so it splits the search and checks a task's mentions, and each Task list passes the other words to Tasks' search. It also makes the word a chosen contact puts in a search box, so writing and reading `@alias` have one home. The rules stay the desktop's:

- **A word that starts with "@" names a contact when the rest of it finds one** through `Find`, by alias, ignoring case.
- **Every other word is a plain word**: one whose rest finds no contact, "@" alone, and an alias two contacts share.
- **A task matches the named contacts when its title or description holds a mention of each**, by the alias in the mention's address, ignoring case, whatever its stored text and template.
- **The word for a contact is "@" and its alias.**

### Both apps show a contact's details through one rule

The user decided on November 30, 2026, on the [Android Task list's](android/task-list.md#a-long-press-on-a-mention-shows-the-contacts-card) question, that Contacts publishes a contact's details as screens show them, labels included, since the Android Task View's contact card must say what the desktop's says. The rules were the desktop [Contact list's](desktop/contact-list.md#the-details-show-every-field-and-edit-in-place); the phone is their second user, so they moved here. The desktop switched to them with its behavior unchanged. This reverses the earlier rule that each screen keeps its own labels. Proposed for [Android delivery step 10](android/README.md#delivery-backlog), as [declared below](#public-interface), and built. The rules are the desktop's, unchanged:

- **Each field has one label**, in plain words: Alias, Employee ID, Full name, First name, Nickname, Title, Location, Level, Working type, Pronouns, Career path, Reports to, Day start time, Level start date, Team member since, and Exit date. "Direct reports" names the contacts that report to this one; it isn't a stored field.
- **The details are the heading, the full name, with the group's heading under it, then every field that has a value**, in the field table's order, with Direct reports right after Reports to, even for a contact with no manager. Team fields show only for a contact in a [team group](#team-groups-show-more-fields). A field with no value is left out.
- **Each value reads as the details show it**: a key field as its entry's name, or the stored key when its data type doesn't list it; a date in the short date format of the user's culture; "Reports to" as the manager's full name, or the name as written when it finds nobody; Direct reports as each contact's full name, by full name; and every other field as the file writes it.
- **"Reports to" and each direct report name their contact**, so a screen can select it, as the Contacts window's details do.
- **The common fields are Alias, Title, Pronouns, Career path, and Reports to**, the same for every group. A card shows them in the details' order; with every detail asked for, it shows every field but Full name, which its heading already shows.
- **The card's contact is the one a mention's address names**, as [`ContactOf`](#a-mentions-text-is-rebuilt-from-the-contact-each-time-it-shows) finds it, in the group that holds it. With nobody, or no group that holds it, there are no details, and the screen shows no card.

Decided by the session, each a decision to confirm:

- **The rules are pure functions over what they're given**, so they read files never, can't fail on one, and log nothing. The screens log what they show, such as the phone's card at Debug.
- **A value names its contact by the instance its group in `Groups` holds**, not by a new reference type, since a screen finds the group there, as with `ContactOf`.

### Sync merges contact files contact by contact and field by field

Sync commits and merges the contact files, the data type files, and the templates file like task files, through [Contacts' merge rules](#public-interface). The user decided how two versions of a group file merge:

- **Three-way, by contact alias and field.** A field only one side changed takes that side's value. When both sides changed it, the remote wins.
- **A contact added on either side is kept.**
- **A deletion on one side deletes**, unless the other side changed that contact; then the edit is kept.

The user also decided that when one side deletes the templates file and the other edits it, the edit wins, so a merge never drops templates the user wrote. The user then decided that a side that only [moved a template first](#mention-templates-come-from-a-synced-file), or otherwise only reordered the templates, counts as unchanged. So a reorder never beats a hand edit made on another device between syncs; that one reorder is lost instead. Proposed, a decision to confirm: a reorder still beats a side that left the templates as they were, so the template used last reaches the other devices even when they synced other changes.

The user decided that a merged group or data type file is always written in this app's layout, as task files are, even when only one side changed it. So a hand-written file another device pushed is reformatted when it merges.

Proposed, each a decision to confirm:

- `position`, `me.json`'s `details`, and unknown fields merge the same way, field by field.
- A merged group or data type file is written as Save writes a group file, with this app's `version`.
- A merge applies the load rules to every present side and to the result, so an unreadable side stops it with `InvalidDataException`. A merged data type entry keeps the remote's property order, then the properties only the local side has.
- A whole file deleted on one side and changed on the other is kept, with the changes, as a contact edit beats a deletion.
- With no common version, such as a file both sides added, every contact is kept, and a field that differs takes the remote's value.
- A data type file merges the same way, by entry `id` and property, with the remote winning a property both changed, and an edit beating a deletion. A list property, such as `alternatives`, counts as one value. The merged entries keep the remote's order, with entries only the local side added after them, in its order.
- The templates file merges as a whole file, since a template's place in the list is its meaning: the changed side wins, and the remote when both changed, except the edit over a deletion above. The merge returns the winning side's bytes unchanged. An empty file is a file with its own bytes here, not a missing one.
- Each side's change from the common version is one of four, from least to most: none, when its bytes are the same; only the layout, when, read, it holds the same templates in the same order; only the order, when it holds each of them as many times, in any order; or an edit. A change of layout or order also keeps the same `version` and the same other top-level fields. The side that changed more wins, and the remote when both changed as much. So an edit beats a reorder, whichever side syncs first, and a reorder beats a file left as it was. A side that only reordered or changed the layout counts as unchanged against a deletion, so the deletion wins. With no common version, the remote wins, as before.
- A file that can't be read on one side follows [Sync's rule](sync.md#sync-manages-contact-files-through-contacts-rules) for contact files: it's kept and reported.

### The app reads only aliases, and converts nothing

The user's own contacts and tasks were converted once, outside the app, on the clone the user chose, before the alias became the identity: each contact got its alias, and each mention and `reportsTo` there came to name an alias. So the app holds no conversion, and no rule for old IDs. A contact with no alias, or a name that holds an old ID, is handled as any other invalid contact or unknown name, as [Failure modes](#failure-modes) says.

### Contacts stays out of the screens

Contacts decides data, never look or layout. It also decides what a contact's [details say](#both-apps-show-a-contacts-details-through-one-rule), their labels and values' text, so both apps' cards say the same; each screen decides how they look. The [Contact list](desktop/contact-list.md) decides the Contacts window; the [desktop](desktop/task-editor.md#typing-an-at-sign-mentions-a-contact) and [Android](android/task-editor.md#typing-an-at-sign-mentions-a-contact) Task editors decide the "@" list and the mention chips; [Rendering](rendering.md#a-mention-shows-on-a-colored-background) decides the mention's look; and [Editing](editing.md#typing-an-at-sign-opens-the-mention-list) decides where "@" opens the list. The Android app has no Contacts screen for now.

## Public interface

The project is `Memoria.ToDo.Shared.Contacts`. It uses the shared platform's [`IFileSystem`](modules.md#the-file-system-interface-reads-and-writes-whole-files), [synced repository](modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload), [JSON style and file rules](modules.md#stores-share-one-json-style-and-one-set-of-file-rules), and [`ContactAddress`](modules.md#a-contact-address-has-one-home). The user confirmed these declarations, with `IsTeam` added for [team groups](#team-groups-show-more-fields), and Contacts implements them in [`src/Shared/Contacts/`](../../src/Shared/Contacts/IContacts.cs). The desktop composition root creates the store right after Tasks' store, before the first Select, and hands its `Files` to [Sync](sync.md#sync-manages-contact-files-through-contacts-rules), from slice (c) of [step 15](desktop/README.md#delivery-backlog). The Android composition root does the same when the Android app is built:

```csharp
namespace Memoria.ToDo.Shared.Contacts;

public static class ContactStore
{
    /// Creates the store and adds it to the repository's parts, so it loads on every Select and Update.
    /// Must be called before the first Select.
    public static IContactStore Create(IFileSystem files, IRepositoryAccess repository);
}

public interface IContactStore
{
    IContacts Contacts { get; }

    /// Sync's file rules; they never read or write files.
    IContactFileRules Files { get; }
}

/// One contact's known fields. Null means the field is missing. Alias is the contact's identity.
/// Proposed, a decision to confirm: Nickname and EmployeeId come last, after ExitDate, unlike their place in the file,
/// so calls that pass fields by position can't silently shift meaning between text fields. Id is removed and Alias
/// becomes the first, required parameter, so every positional call changes; the code moves them to named arguments.
public sealed record Contact(
    string Alias, string FullName, string? FirstName = null, string? Title = null,
    string? PronounsKey = null, string? CareerPathKey = null, string? LevelId = null, string? WorkingType = null,
    string? Location = null, string? ReportsTo = null, TimeOnly? DayStartTime = null,
    DateOnly? LevelStartDate = null, DateOnly? TeamMemberSince = null, DateOnly? ExitDate = null,
    string? Nickname = null, string? EmployeeId = null)
{
    /// The user decided: the nickname, or the first name when the stored nickname is null or empty; null when both are.
    /// The one home of the nickname fallback; {nickname} in a template shows it. Init sets the stored value, which
    /// equality compares and ContactFields' "nickname" TextOf gives, so a file never gains a nickname the user didn't write.
    public string? Nickname { get; init; }
}

/// A contact's time of day as text, the way Contacts reads, writes, and searches dayStartTime.
/// The user decided it's public, so the Contact list's time field reads the same forms (slice (e) of step 15).
public static class ContactTime
{
    /// The time written HH:mm, such as "09:30".
    public static string TextOf(TimeOnly time);

    /// Reads H:mm or HH:mm, from 0:00 to 23:59. False for anything else, null and empty included.
    public static bool TryRead(string? text, out TimeOnly time);
}

/// How a field's value is written: plain text, a data type entry's id, a time HH:mm, or a date yyyy-MM-dd.
public enum ContactFieldKind { Text, Key, Time, Date }

/// One known contact field. The user decided it's public, so the Contact list reads the field table
/// from here instead of keeping its own copy (slice (e) of step 15).
public sealed class ContactField
{
    /// The field's name in the file, such as "reportsTo".
    public string Name { get; }

    public ContactFieldKind Kind { get; }

    /// Whether the field table marks it Team, so the Contact list shows it only in team groups.
    public bool IsTeamField { get; }

    /// Proposed for Android step 10: what screens call the field, such as "Reports to".
    public string Label { get; }

    /// Proposed for Android step 10: whether a contact card shows the field by default. True for alias, title,
    /// pronounsKey, careerPathKey, and reportsTo.
    public bool IsCommon { get; }

    /// The value as the file writes it, or null when the field is missing.
    public string? TextOf(Contact contact);

    /// The contact with this field set from text written as the file writes it. Null or empty makes
    /// the field missing; the alias and full name become empty, which Save rejects.
    /// Throws FormatException for a time or date written in another form.
    public Contact With(Contact contact, string? text);
}

/// The known contact fields.
public static class ContactFields
{
    /// Every known field, in the field table's order.
    public static IReadOnlyList<ContactField> All { get; }
}

/// Proposed for Android step 10. One value of a detail field, as screens show it. Contact is the contact it names, the
/// instance its group in IContacts.Groups holds, for "Reports to" and each direct report; null otherwise.
public sealed record ContactDetailValue(string Text, Contact? Contact);

/// Proposed for Android step 10. One field of a contact's details: its label, whether a card shows it by default, and its
/// values, one except for "Direct reports".
public sealed record ContactDetailField(string Label, bool IsCommon, IReadOnlyList<ContactDetailValue> Values);

/// Proposed for Android step 10. A contact's details as screens show them: the full name as the heading, the group's
/// heading, and every field with a value, in the field table's order, with "Direct reports" after "Reports to". Team
/// fields only in a team group. Pure: reads only its arguments, and logs nothing.
public sealed record ContactDetails(string Heading, string GroupHeading, IReadOnlyList<ContactDetailField> Fields)
{
    /// The details of contact, a member of group, reading data types, the manager, and direct reports from contacts.
    /// Throws ArgumentNullException when an argument is null.
    public static ContactDetails Of(IContacts contacts, ContactGroup group, Contact contact);

    /// The details of the contact a mention's address names, as ContactOf finds it, in the group of Groups that holds it;
    /// null when ContactOf finds nobody or no group holds it. Throws ArgumentNullException when an argument is null.
    public static ContactDetails? OfMention(IContacts contacts, string address);

    /// The fields a contact card shows: the common ones, or, when allDetails is true, every field but "Full name",
    /// which the card's heading shows. Both in Fields' order.
    public IReadOnlyList<ContactDetailField> CardFields(bool allDetails);
}

/// One group file. The user's own group is named "me". IsTeam is true for the team and ex-team groups.
public sealed record ContactGroup(string Name, string Heading, int Position, bool IsTeam, IReadOnlyList<Contact> Members);

/// One entry of a data type file. Text holds every text property but id, by name.
public sealed record DataTypeEntry(string Id, string Shown, IReadOnlyDictionary<string, string> Text);

/// A key field's data type. Loaded is false when its file is missing or skipped; Entries is then empty.
public sealed record DataType(string KeyField, string RelativePath, bool Loaded, IReadOnlyList<DataTypeEntry> Entries);

/// The contacts in the selected clone. Safe to call from any thread; runs one call at a time.
public interface IContacts
{
    /// Whether the clone has at least one group file directly in .autocomplete/contacts/, skipped or not. False with no clone.
    bool HasContactFiles { get; }

    /// Every loaded group, in display order; members by full name, then alias. Empty with no clone.
    IReadOnlyList<ContactGroup> Groups { get; }

    /// The user's own contact, or null when me.json is missing or skipped.
    Contact? Me { get; }

    /// Aliases two or more contacts hold, in alphabetical order.
    IReadOnlyList<string> SharedNames { get; }

    /// The templates, in file order, or the default list when the file is missing, empty, or skipped.
    IReadOnlyList<string> MentionTemplates { get; }

    /// The user decided this member: moves the template to the top of the mention templates file, keeping the others' order,
    /// writes the file, then raises Changed and reports the local save. Re-reads the file under the lock first, so a change
    /// on disk is kept. Writes nothing and reports no local save when the template is already first, when the file is missing
    /// or empty, was skipped at the latest load, or no longer lists the template. Unless the file was skipped, the list then
    /// holds the file as read, or the default for a missing or empty file, and Changed is raised when that differs from before.
    /// Throws, before writing: ArgumentNullException for a null template; NoRepositoryFolderException with no clone;
    /// InvalidDataException when the file can't be read now or needs a newer app, keeping the list; InvalidOperationException
    /// inside a Save change, which holds the lock. A failed write throws the file system's exception and leaves the file whole.
    void MoveTemplateFirst(string template);

    /// Every key field's data type, in the order the form shows the fields, such as "careerPathKey".
    IReadOnlyList<DataType> DataTypes { get; }

    /// The one contact holding the alias, ignoring case; null when none or several do.
    Contact? Find(string alias);

    /// The contact's manager, through reportsTo; null when it finds nobody.
    Contact? ManagerOf(Contact contact);

    /// The contacts whose reportsTo finds this contact, by full name.
    IReadOnlyList<Contact> DirectReportsOf(Contact contact);

    /// Contacts with every word of text in a known field, ignoring case: first those whose every word starts a name,
    /// then those whose every word is in a name, then the rest; each by full name, then alias.
    IReadOnlyList<Contact> Search(string text);

    /// The template's text for the contact, or its full name when it lacks a value the template names, as Markdown
    /// that fits a mention link's text: the template's own text as written, and each value with a backslash before every
    /// ASCII punctuation character, so it shows as written.
    /// Throws ArgumentException for an invalid template.
    string TextOf(Contact contact, string template);

    /// The live text for a stored mention, as the other TextOf gives it; null when the address finds no single contact,
    /// or the template is invalid. The caller then shows the stored text.
    string? TextOf(string address, string template);

    /// The one contact a stored mention's address names, by alias only, ignoring case, as TextOf finds it;
    /// null when the address isn't a contact address, or no contact or several hold the alias. The contact is the
    /// instance its group in Groups holds, so a caller finds its group there.
    /// Throws ArgumentNullException for a null address, as TextOf does.
    Contact? ContactOf(string address);

    /// The whole Markdown link for a new mention: [text](contact:<alias> "<template>"), with TextOf's text as it is.
    /// Throws ArgumentException for an invalid template.
    string MentionOf(Contact contact, string template);

    /// Adds the contact to the group, or replaces the one with its alias, writes the group's file, then raises Changed.
    /// Throws, before writing: NoRepositoryFolderException with no clone; ArgumentException for an invalid
    /// contact, a missing alias, an alias another contact holds, a key its data type doesn't list that the contact
    /// didn't hold, an unknown group, a new contact in "me", or a new alias for the
    /// user's own contact; SkippedFileException when the group's file was skipped.
    void Save(string groupName, Contact contact);

    /// Proposed, a decision to confirm: runs change under the repository's lock with the group's contact holding
    /// the alias, ignoring case, or null when none does, then saves the contact it returns exactly as
    /// Save(groupName, contact) does: the same checks and exceptions before writing, then Changed and the local-save report.
    /// Also throws ArgumentException, before writing, when the returned contact has another alias.
    /// So a caller that changes some fields keeps the latest value of the others, even when a sync or a window saves between.
    /// Throws as Save does for no clone, an unknown group, or a skipped group file, before calling change.
    /// An exception change throws reaches the caller, with nothing written. Because change runs under the lock,
    /// a Save, Delete, MoveGroup, or MoveTemplateFirst inside it throws InvalidOperationException.
    void Save(string groupName, string alias, Func<Contact?, Contact> change);

    /// Removes the contact from the group's file, then raises Changed. Throws, before writing:
    /// NoRepositoryFolderException; ArgumentException for "me", an unknown group, or an alias the group doesn't hold;
    /// SkippedFileException when the group's file was skipped.
    void Delete(string groupName, string alias);

    /// Moves the group between two groups now next to each other, null at either end, rewriting positions
    /// as the design says, then raises Changed. Throws, before writing: SkippedFileException when the file of
    /// the group or a named neighbor was skipped; ArgumentException when a group is unknown,
    /// or previous and next aren't neighbors once the group is taken out; NoRepositoryFolderException.
    void MoveGroup(string groupName, string? previousGroup, string? nextGroup);

    /// Every file skipped at the latest load, with its reason.
    IReadOnlyList<ISkippedRepositoryFile> SkippedFiles { get; }

    /// Raised after any change to what this interface returns, on the thread whose call made it,
    /// or after the repository's reload. Save, Delete, MoveGroup, and MoveTemplateFirst throw
    /// NoticeFailedException<Contact> when the change was saved and then a Changed handler or the local save
    /// report failed, as Failure modes says; Saved is the contact as saved, or null for a change that saves none.
    event EventHandler? Changed;
}

/// Sync's rules for the files Contacts owns.
public interface IContactFileRules
{
    /// Whether the path, relative to the clone, is a group file, a data type file, or the templates file.
    /// Throws ArgumentException for a rooted path or one with "." or ".." parts.
    bool Holds(string relativePath);

    /// Whether changing this relative path affects a data type or mention templates file, including its
    /// ancestor folders. Other valid paths return false. Uses Holds' path validation and case matching.
    /// The desktop's hand-edit watch asks it.
    bool AffectsDataTypesOrTemplates(string relativePath);

    /// The folder that holds every contact file, relative to the clone with "/", such as
    /// ".autocomplete". The desktop's example writer checks it for any file.
    string FolderName { get; }

    /// The path, relative to the clone with "/", where this old-layout contact file now belongs,
    /// such as ".autocomplete/contacts/team.json" for "autocomplete/contacts/team.json"; null for any other path.
    /// Throws ArgumentException for a rooted path or one with "." or ".." parts, as Holds does.
    /// Sync calls it to move the old files: see the shared .autocomplete/ folder above.
    string? CurrentPathOf(string relativePath);

    /// The merged bytes, or null when the merged file is deleted. Null means the side has no file.
    /// Throws InvalidDataException when a present side can't be read or needs a newer app;
    /// ArgumentException when not Holds. Never changes its inputs.
    byte[]? Merge(string relativePath, byte[]? basis, byte[]? local, byte[]? remote);
}
```

Adding the old paths to `Holds` was ruled out: Sync would then treat old and new files as two files that each merge on their own.

For [Android delivery step 8](android/README.md#delivery-backlog), Contacts gains the [shared mention rules](#both-apps-share-their-mention-rules-through-contacts), using Rendering's [`Mention`](rendering.md#public-interface). The user decided `MentionRow`, `LiveMentions`, and `MentionChoices`; `ContactSearch` is decided by the session, a decision to confirm:

```csharp
namespace Memoria.ToDo.Shared.Contacts;

/// A row of the "@" list: the contact's full name and its alias.
public sealed record MentionRow(string FullName, string Alias)
{
    /// "Full Name (alias)".
    public string Text { get; }

    /// Throws ArgumentNullException when contact is null.
    public static MentionRow Of(Contact contact);
}

/// A mention's text as the apps show it.
public static class LiveMentions
{
    /// Contacts' live text for the mention, or its stored text when Contacts has none.
    /// Throws ArgumentNullException when an argument is null.
    public static string TextOf(IContacts contacts, Memoria.ToDo.Shared.Rendering.Mention mention);

    /// The Markdown with each mention's text swapped for TextOf's, through Rendering's WithTexts.
    /// Throws ArgumentNullException when an argument is null.
    public static string Of(IContacts contacts, string markdown, bool title);
}

/// The "@" list's choices for one field. Not thread-safe; used on the UI thread.
/// Throws ArgumentNullException when an argument is null.
public sealed class MentionChoices(IContacts contacts, Serilog.ILogger logger)
{
    /// The most contacts the list shows.
    public const int MostShown = 7;

    /// Starts an opening on the first template, the one used last.
    public void Open();

    /// Up to MostShown contacts Contacts' Search finds for query, in its order.
    public IReadOnlyList<Contact> Find(string query);

    /// Whether there are two or more templates.
    public bool CanChangeTemplate { get; }

    /// Moves to the next template, back to the first after the last.
    public void NextTemplate();

    /// The contact in the current template, as the header shows it. Throws ArgumentNullException when contact is null.
    public string HeaderOf(Contact contact);

    /// The mention to insert for the contact, in the current template. Throws ArgumentNullException when contact is null.
    public string MentionOf(Contact contact);

    /// Moves the template of the last MentionOf first, through MoveTemplateFirst, run by the platform's
    /// StoreFailures.Run as the desktop runs it today. A missing repository folder, unreadable data, or a failed
    /// read or write returns "The mention format wasn't moved first: " and the reason, and a saved move whose
    /// notices failed returns the platform's words for that; each is logged at Error. Returns null when the move
        /// worked, or when MentionOf hasn't been called yet, which writes nothing. Any other exception passes on.
    public string? MoveUsedTemplateFirst();
}

/// A search box's text, split into the words Tasks' search matches and the contacts its "@" words name.
public sealed class ContactSearch
{
    /// Splits search at white space, by the rules above. Throws ArgumentNullException when an argument is null.
    public static ContactSearch Of(IContacts contacts, string search);

    /// The plain words, joined by single spaces, for Tasks' search; empty when there are none.
    public string Words { get; }

    /// Whether the search names any contact.
    public bool NamesContacts { get; }

    /// Whether the title's and the description's Markdown between them mention every named contact.
    /// True when the search names none. Throws ArgumentNullException when an argument is null.
    public bool MentionsAll(string title, string description);

    /// The search word for the contact: "@" and its alias.
    /// Throws ArgumentNullException when contact is null.
    public static string WordFor(Contact contact);
}
```

Each Task list keeps only the step that joins the two: `tasks.Search(search.Words, …)`, then the tasks for which `MentionsAll` holds. The Contacts project gains a reference to Rendering's, which the [module map](modules.md#module-map) allows.

## Failure modes

- **A group file, `me.json`, or the templates file can't be read, breaks a rule, or needs a newer app**: it's skipped, never changed, and listed in the skipped files, which Sync's status shows; one that needs a newer app says so, as a [task file](tasks.md#each-task-file-holds-nine-fields) does. The rest load. A skipped templates file means the default template; an empty one means the default with nothing listed.
- **A data type file can't be read**: it's skipped and listed in the skipped files, and its key field takes no new choice while keeping every stored key, as [above](#key-fields-choose-from-the-users-data-type-files). A missing one is treated the same, but listed only when the clone has contacts.
- **A contact's key isn't in its data type file**: the key is kept and shown as written, and a template that reads its entry shows the full name.
- **Two contacts share an alias**: both load, the alias finds nobody, and it's listed in the shared names.
- **A contact has no alias**, such as one in a file the [one-time conversion](#the-app-reads-only-aliases-and-converts-nothing) didn't reach: its file is skipped and reported, as for any rule it breaks. The rest load.
- **A mention or `reportsTo` holds an old ID**: it finds nobody. The mention shows its stored text, and `reportsTo` shows as written.
- **A device still runs an app older than the alias identity**: that app requires each contact's `id`, so it skips every group file and `me.json` whose contacts have none, and lists them in Sync's status, until it updates. Its mentions that name aliases show their stored text.
- **No clone is selected**: every list is empty, and Save, Delete, MoveGroup, and MoveTemplateFirst fail with `NoRepositoryFolderException` before writing.
- **Moving a template first fails**, because the templates file can't be read now, needs a newer app, or can't be written: `MoveTemplateFirst` throws, the file stays whole, and the list keeps its order. The [Task editor](desktop/task-editor.md#failure-modes) keeps the mention it inserted and says why.
- **A call names a group whose file was skipped**: Save, Delete, and MoveGroup fail with the platform's [`SkippedFileException`](modules.md#a-call-that-needs-a-skipped-file-throws-one-type), naming that file, before writing. The user decided that Contacts, which owns the file layout, says so with a type, so no caller matches paths. Proposed, a decision to confirm: MoveGroup checks the moved group first, then the previous and next neighbors, and checks them before any other rule; until now it said such a group was unknown.
- **A write fails**: the call throws the file system's exception; the file stays whole, as the [file system interface](modules.md#the-file-system-interface-reads-and-writes-whole-files) promises, and the screen that asked says why.
- **A Changed handler or the local save report fails**: after a write, Contacts still raises Changed and reports the local save, each even when the other fails, and the change stays saved. The user decided that Contacts then throws the platform's [`NoticeFailedException<Contact>`](modules.md#steps-that-must-all-run-throw-their-failures-together), holding every failure in order, Changed's first, then the report's, even when only one failed, so a caller can tell a saved change from one that wasn't saved. Its `Saved` is the contact as saved by either `Save`; it's null for `Delete`, `MoveGroup`, and `MoveTemplateFirst`. When the write itself failed partway, as a [partial renumber](#groups-keep-the-order-of-their-positions) can, and a notice fails too, Contacts throws an `AggregateException` as before, the write's own failure first, then Changed's, then the report's. Proposed, a decision to confirm, as for Tasks' [delete](tasks.md#failure-modes). Contacts promises, through `Save`, `Delete`, `MoveGroup`, and `MoveTemplateFirst`:
  - When exactly one of Changed and the report throws, the call throws `NoticeFailedException<Contact>` holding it, never that failure as it is.
  - When both throw, the call throws the same type, holding both in order.
  - The change stays saved, and the report still runs when Changed failed.
  - A failure before or during the write, with no notice failure, is thrown as before.
  - A reload's notices keep the [synced repository's rule](modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) and never throw `NoticeFailedException`.
- **A sync deletes a contact being edited in the Contact list**: Save adds it back. This is an accepted risk, decided with the [Contact list](desktop/contact-list.md#failure-modes).
- **A device still runs an app older than the [nickname](#a-nickname-falls-back-to-the-first-name)**: it keeps and merges `nickname` as an unknown field, so no data is lost, but its search ignores it. It reads a templates file that names `{nickname}` as naming an unknown field, so it skips the file, lists it in Sync's status, and offers only the default `{fullName}` until the device updates. Its mentions still show, rebuilt from their stored template only when that template is valid there; a mention stored with `{nickname}` shows its stored text.
- **A device still runs an app older than the [shared `.autocomplete/` folder](#the-shared-autocomplete-folder-holds-the-contact-files)**: it keeps syncing the old branch and the old folder. Its edits still reach updated devices, through [Sync's bridge](sync.md#commits-an-older-app-pushes-to-the-old-branch-still-merge-in); updated devices' edits don't reach it until it updates.

## Ruled out

- **Contacts as a capability of Tasks**, through `ITaskStore.Contacts`: the user chose a module of its own, so tasks and contacts change apart.
- **A lock or a reload of its own**: a sync could change the clone between the two stores' locks. The platform's [synced repository](modules.md#the-synced-repository-gives-every-store-one-clone-one-lock-and-one-reload) gives both one lock.
- **`reportsTo` by ID only, with the files changed to hold IDs**: the user keeps aliases there, and added the alias field instead.
- **An ID as each contact's identity, with an optional alias as a second name**: the earlier design. The user decided on December 3, 2026 that the alias alone names a contact.
- **`employeeId` as a second name that finds a contact, or as a unique field**: two names for one contact is what the user removed; an employee ID is ordinary data, which may be missing or repeat across companies.
- **An alias that can change**: every mention and `reportsTo` that names it would break or need rewriting.
- **Resolving old ID addresses when a mention shows, instead of converting the tasks**: the old rule would live on forever in every reader, including other Markdown tools. The user chose to convert the tasks.
- **A conversion inside the app**, run by Sync at the start of each pass, by a new module after each reload, or as a desktop command: the user converted the one clone that needed it once, outside the app, so the code would serve no one and keep the old-ID rule in both apps.
- **Reading an old `id` when a file loads, as the alias or as `employeeId`**: no file needs it after the conversion, and an ID taken as an alias would name that person forever.
- **Loading a contact that has no alias**: it couldn't be mentioned, found, or saved, so every caller would need an exception to "every contact has an alias".
- **Version 2 for group files and `me.json`**: an older app would say a file needs a newer app, rather than that a contact lacks its `id`. The user kept version 1, since the app has no older format to tell apart.
- **When two contacts share a name, skipping both, or keeping the first**: the user chose to keep both and resolve the name to nobody, so no data hides and no guess is made.
- How the desktop's [example writer](desktop/configure.md#cloning-an-empty-repository-adds-examples-on-the-desktop-only) finds the contact tree; the user chose `FolderName`:
  - **Only `Holds`**: a file in the contact tree that `Holds` doesn't name, such as `notes.txt`, wouldn't block examples.
  - **The bundle's own folders**: a second home of the layout, and its top folder, `autocomplete`, is broader than the contact tree.
- **Merging whole files, or letting the local side win**: the user chose a three-way merge by contact and field, with the remote winning a field both changed, and an edit beating a deletion.
- **Fields allowed only in some groups**: the user allowed every field everywhere. Allowing [team fields](#team-groups-show-more-fields) only in team groups was ruled out too: a file moved between groups, or written by hand, would be skipped or lose data. Only the Contact list's form hides them.
- **A mention that stores only its text, or only the contact's ID with a fixed look**: the user chose live text from a chosen template, with the stored text as the fallback.
- **A mention that names its template by name or by place in the list**: changing the templates file would change or break old mentions.
- **A template editor, or templates kept in the app's settings**: the user chose a hand-written synced file, with no editor for now.
- **Search over names, the alias, and the ID only**: the user chose every field.
- **A new choices file, or one file for every field's choices**: the user already keeps one file for each data type in `dataTypes/`, with details that templates can show.
- **Deriving a key field's file from its name, such as `<name>Key` to `<name>s.json`**: it fits `careerPathKey` but not `pronounsKey`.
- **Free typing in a key field**: a typed value would find no entry, so templates couldn't show its details. The user adds the entry to the file first.
- **Dropping or clearing a key its file doesn't list**: the user's data would change without the user asking.
- **Templates that show only the contact's own fields**: a short form such as a career path's "EM" lives only in the data type file.
- **Merging a data type file as a whole file**: one device's new entry would be lost when the other device changed any entry.
- **Keeping each contact's own field order when writing, adding new fields at its end**: the merge would have to pick one side's order, and the code would remember every contact's order. The user chose [one fixed order](#the-clone-keeps-contacts-in-group-files-under-autocompletecontacts).
- **Always reporting a missing data type file**: every user without contacts would see two problems in Sync's status. **Never reporting a missing one**: Sync's status would never say the file is missing.
- **Contact files with no `version`, so none ever needs a newer app, or with an optional one**: the user chose a required version, as task files have, so a newer format is skipped unchanged rather than misread.
- **Data type files as plain arrays with no version**: the first design, since the user writes them by hand. The user later chose a versioned object, as the other contact files have, and the app no longer reads the plain array.
- **Reading only `H:mm` for `dayStartTime`, or writing `H:mm`**: a hand-written `09:30` would be skipped, and the two forms would mix. The user chose to read both and write `HH:mm`.
- **Letting a templates file deletion beat an edit**, as "the changed side wins" alone would: a merge would drop templates the user wrote.
- **Keeping a one-side change's bytes unchanged in a group or data type file merge**, in Contacts or in Sync for every file kind: the user chose to write every merged file in this app's layout, as task files are.
- **The contact card reading the address's name with the platform's contact address and looking through `Groups` itself**: the rule for resolving an address would live in two places, which could disagree on a shared alias. The user chose `ContactOf`.
- **A separate `Contact.NicknameOrFirstName` beside a plain stored `Nickname`, or the fallback only inside templates**: a caller could read the stored value and miss the fallback, or a later screen would copy the rule. The user chose `Nickname` itself to fall back.
- **`Find` falling back to a nickname only one contact holds, or nicknames joining IDs and aliases as unique names**: adding a second contact with the same nickname would silently stop a search word working, or shared nicknames would be reported and couldn't hold spaces. The user kept `Find` to unique names, which are now aliases only.
- **`nickname` as a team field**: the user asked for it on all contacts.
- How a mention's text holds a template's Markdown:
  - **Plain text, shown as written**: the first design; the user asked that a template's Markdown show as styling wherever a mention shows.
  - **Escaping only `[`, `]`, and `\` in a value**: a value's own Markdown characters would style it, such as a full name written `Ana *QA*` showing "QA" in italic. The user chose that every value shows as written.
- How the "@" list starts on the template used last:
  - **A separate synced file naming the template used last**: a reorder would never meet a hand edit, but it adds a file, a format, a merge rule, and a path Sync manages, and the user asked to move the template first and sync that.
  - **Today's whole-file merge for a reorder too**: a template moved first on one device would drop a hand edit made on another between syncs. The user chose that a reorder counts as unchanged.
  - **A reorder tying with a file left as it was** (proposed, a decision to confirm): the remote would win whenever another device had synced any change, so the template used last would rarely reach the other devices.
  - **`MentionOf` moving the template itself**: a read with a hidden write, which the MCP server and the local API call too.
  - **A separate small interface for the move**: a second object for one method, while Contacts publishes everything else on `IContacts`. The user chose `IContacts`.
  - **Moving on the MCP server's and the local API's mentions too** (proposed, a decision to confirm): an assistant or a script would change the template the user starts on, on every device.
  - **Swapping the used template with the first** (proposed, a decision to confirm): the old first would jump to the used one's place.
- Which Markdown a template may hold:
  - **Every inline style except those that need brackets**: simpler, but colors in the older form, such as `:red[…]`, would show as text, so not all of the app's Markdown would work.
- Where a contact's labels and its details' rules live, decided by the user on November 30, 2026:
  - **Each screen keeps its own labels**, the earlier rule: the Android Task View's card would need a copy of the desktop Contact list's labels and value rules.
  - **Contacts publishes the value rules, and each app keeps its labels**: the phone would hold a second copy of about 15 labels, which change together.
  - **The phone's card shows its own, smaller content**: the common fields and each value's text would have two homes, and the cards would drift apart.
  - **A new reference type, such as a group name and an ID, for the contact a value names** (decided by the session, a decision to confirm): the screens find the group through `Groups`, as they do for `ContactOf`.
- How search orders its matches, decided by the session:
  - **Only by full name, then the contact's name**, the earlier rule: a word in many people's `reportsTo`, such as a manager's alias, fills the seven "@" choices before a contact whose own name starts with it.
  - **Ranking only the "@" list's choices, leaving search by full name**: the "@" list and the MCP server's search would give two orders for the same text, and the rule would live in a caller.
  - **Two ranks, names and other fields**: a contact whose alias only holds the word inside it, such as "min" in `aleeming`, would still come before one whose first name is Min.
  - **A score for how much of a name the word covers, or for how close the match is**: harder to predict and to test, for a list of seven where three ranks already put the expected contact first.
  - **Showing only name matches in the "@" list**: a contact found only by a field such as `location` couldn't be mentioned by it, which search finds today.
  - **A second method that ranks, beside `Search`**: two searches on `IContacts` for callers to choose between, when every caller is served by the ranked one.

## Open questions

None.
