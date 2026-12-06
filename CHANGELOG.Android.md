# Android changelog

Changes to the Android app. [How to write entries](docs/contributing/changelog.md).

## Unreleased

## 1.7.0

- The app now syncs on its own branch, `memoria-todo`, so it can share a repository with the Memoria Obsidian plugin. The first sync moves your clone to that branch and keeps changes you haven't synced yet. The repository's default branch, usually `main`, is left as it is.
- Contact files moved from `autocomplete/contacts/` to `.autocomplete/contacts/`, and the data type and mention template files to `.autocomplete/dataTypes/`. Each sync moves them, keeping every contact.
- Devices that still run an older version keep syncing `main`. Their changes still reach updated devices, but they don't get changes from updated devices until you update them.

## 1.6.0

- Colored text now uses parentheses, such as `:red(urgent)`, instead of square brackets. Existing tasks with the older `:red[urgent]` form still show in color, and changing their color converts them to parentheses. Unmatched parentheses inside a colored selection are escaped automatically so the whole selection stays colored. Older versions of the Android and desktop apps show `:red(...)` as plain text until updated.

## 1.5.0

- Tables in task descriptions now have lines between their cells and more room around the text, making rows and columns easier to follow.

- The "@" suggestions now list the people whose name, alias or ID starts with what you typed first, then those that contain it, then those that only match in other details such as who they report to. Before, someone whose name started with what you typed could be missing from the list.

- Every contact now needs an alias. Mentions and searches such as `@anap` use that alias. If a contact has no alias, sync lists the skipped file; add the missing alias in the JSON file. A mention that still uses an old ID shows its saved text. Update the app on each device so it can read the new contact format.

## 1.4.0

- Teams links now ask which app should open them instead of going straight to your browser. You can choose work-profile Teams when your organization's policy allows it.

## 1.3.0

- Contact cards now show only their summary details, with no second level to expand.
- Fixed Back in Task View when search is open: it now closes search and clears the filter, instead of leaving the app. Back with search closed works as before.

## 1.2.1

- Tap a picture in a task's description in Task View to see it full screen. Pinch to zoom in, up to five times its size, and drag to look around; Back closes it.
- Fixed pressing and holding a mention in Task View: it now shows the contact's card, in a task's title and in its description, instead of selecting a word or showing nothing.
- A task's description in Task View is now as tall as its text, with no empty space below it, and no longer stays tall after you press and hold in it.
- Fixed the app closing when you save a task in Edit, the screen that changes a task, or go back from it. Both now return to Task View with the task still open; Back there then leaves the app.
- The white checkmark now fits inside the round app icon, with space around it instead of clipped tips.
- Pressing and holding a contact mention in a task title clears any text selection before showing the contact's card.

## 1.2.0

- Configure now groups its settings in three sections, Behavior, App Identity, and Sync settings, and opens the one with your next step. Tap a heading to open its section; only one is open at a time.
- Configure now shows the two swipe sides side by side, with what each does, and one "Swap sides" switch replaces "Swipe left to resolve".
- Configure no longer shows your public key all the time. Tap Show key to see it, and Hide key to put it away again.
- The repository's address is now set on its own page, opened from Sync settings with Set up or Change. It reminds you to use the repository's SSH address and gives an example, and it closes once the setup works.
- Expanding a task in Task View now shows its formatted description, with its colors and pictures, instead of a "Webpage not available" error.
- You can now paste or drop a picture into a task's description, as on the desktop, or insert one from your keyboard, such as a clipboard picture, sticker, or GIF. The picture is kept with the task, shrunk to 1 MB, and its link appears where your cursor is, replacing any selected text. A GIF keeps only its first frame.
- You can now select a task's title in Task View: press and hold a word to select it and copy it.
- Swiping a task in Task View now shows what it will do: a red trash can for delete, a blue check for resolve, and a blue arrow for reopening a resolved task. You have to slide the task most of the way across, and a quick flick no longer counts.
- Undo after deleting a task now shows in a bar above the add button, so the button no longer covers it. Tapping Undo brings the task back into view, even if a search or a hidden group would hide it.
- Task View now groups tasks under a heading for their first tag, in the same order as the desktop app, and tasks without a tag go under "No tag". Tap a heading to hide or show its tasks. The tag chips that filtered the list are gone; search still narrows it.
- Press and hold a mention in Task View to see the contact's card, with a button for every detail.
- Each task in Task View is now its own card, with a handle at its end for dragging it to a new place. Pressing and holding a task no longer drags it.
- Opening a task, the resolved list, or a group in Task View now scrolls so everything that appeared is in view.
- The app now shows the same icon as the desktop app, in your launcher, the app's settings, and the recent apps screen.

## 1.1.1

- Fixed the app closing immediately when opened, before setup or your tasks could appear.

## 1.1.0

- You can now add tasks on the phone. Add, the screen that adds a task, opens with the keyboard up and the cursor in the title. It has a tag row, and a bar above the keyboard for bold, italic, lists, colors, pictures, and snippets. Typing "/" in the description lists the snippets, and a new line in a list continues it, as on the desktop. Leaving Add keeps what you typed for next time, and Clear starts over.
- A long press on the app icon offers "Add task", which opens Add directly.
- Task View now lists your open tasks. Tap a task to see its formatted description, and tap again to close it. Swipe right to resolve a task and swipe left to delete it, with Undo for a few seconds after a delete. Press and drag to reorder tasks. Tag chips and the search button narrow the list, and "N resolved" at the bottom shows resolved tasks. Links to other tasks jump to them.
- An expanded task's Edit button opens it full screen, with the same toolbar and chips as Add. Going back with unsaved changes shows Undo in Task View, which reopens the edit.
- The Settings item opens Configure, where you can change how many days resolved tasks are kept, and turn on "Swipe left to resolve".
- Your tasks now sync with your other devices through the same Git repository the desktop app uses. Until you set it up, opening the app shows Configure, which guides you through it: name the phone, make its key, share or copy the key to add it to your Git host, then enter the repository's address and tap Set up. The key is made inside the phone and never leaves it. Tasks you added before setting up go along with your other tasks. A long press on the app icon still opens Add at once.
- Once set up, the phone syncs when you open the app or come back to it, and soon after you save a change. Pull Task View down to sync at once. When sync fails, a line at the top says why and when the phone last synced; tap it to open Configure, which shows the details and a Sync now button.
- The phone also syncs every 4 hours in the background, when it's on a network and battery saver is off. Changes you leave the app with are pushed once the network is back, even after the app closes.
- Typing "@" in a task's title or description lists your contacts, the people in the desktop app's contact list. Pick one to mention them: the mention shows as a chip, and the Delete key removes it whole. Task View shows each mentioned contact's current name, and typing "@" in its search finds the tasks that mention a contact.
- The app now tells you when a new version is out. Once a day it checks this app's releases on GitHub, and Task View shows "Version X is available". Tap Install to download it and open Android's installer. If you leave the app while it downloads, Task View says "Version X is ready to install" when you come back; tap Install to open the installer. The first time, Android asks you to allow the app to install apps.
- You can add the app's widget to your home screen. It shows your top 5 open tasks and an Add button: tap a task to open it in Task View, or Add to add a task. Until the phone is set up, it shows only the Add button.

## 1.0.0

- An early test APK opens Task View and the placeholder Add and Configure screens. Task storage, editing, sync, and in-app updates are not ready. This is a prerelease for testing, not a replacement for the desktop app.
