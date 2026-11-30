# Android changelog

Changes to the Android app. [How to write entries](docs/contributing/changelog.md).

## Unreleased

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
