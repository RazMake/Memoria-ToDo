# Update the desktop app by hand

Version 1.4.0 of the desktop app, and every version before it, look for updates only among the newest 10 releases on GitHub. The Android app's releases share that list. So once ten Android releases come after the newest desktop release, these versions say "You have the latest version." even when a newer desktop version exists. Install the newer version by hand once. After that, the app finds its own updates again, [past the Android releases](../architecture/android-releases.md#each-updater-finds-only-its-own-releases).

Your version shows on the Update card, the first card in the Application section of Configure, as "Current version".

## Install the new version in four steps

1. **Exit Memoria-ToDo**: right-click its tray icon and click **Exit**.
2. **Open the [Releases page](https://github.com/RazMake/Memoria-ToDo/releases)** and find the newest desktop release. Its name is "Memoria-ToDo" and a version, such as "Memoria-ToDo 1.6.0". Releases named "Memoria-ToDo Android" are for phones.
3. **Under that release's Assets, download `MemoriaToDo-win-Setup.exe`.**
4. **Run it.** It replaces the installed app, without asking for administrator rights, and starts the new version.

## What to know

- **Your tasks, contacts, settings, and log are kept.** They live in your synced folder and in `%LOCALAPPDATA%\Memoria-ToDo`. Setup replaces only the app's own folder, `%LOCALAPPDATA%\MemoriaToDo`, which holds no data ([Velopack](https://github.com/velopack/velopack/issues/1003)).
- **You need this only once per PC.** Each PC you use runs its own copy, so update each one that shows version 1.4.0 or earlier.
- **Until ten Android releases come after the newest desktop release, an old version still finds its updates itself.**
