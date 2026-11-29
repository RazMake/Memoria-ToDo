# libgit2 for Android

The Android app ships its own build of libgit2, one file per ABI, committed here, so normal builds need no NDK or CMake. Design: [technology stack](../../../../docs/architecture/technology-stack.md#a-script-in-this-repository-builds-libgit2-for-android-and-its-binaries-are-committed).

| What | Value |
| --- | --- |
| libgit2 commit | `5853918c4c6a7b12f8becf4bd11ff4362ebb9020` (libgit2 1.8.6), the one LibGit2Sharp pins, which these files were built from; the script reads the commit to build from the package's `libgit2_hash` |
| LibGit2Sharp | 0.32.0, with LibGit2Sharp.NativeBinaries 2.0.324 |
| Built with | Android NDK 30.0.16248370 and CMake 3.31.6 |
| ABIs | `arm64-v8a` and `x86_64`; each build packs the ones it targets: release builds of the app `arm64-v8a` only, debug builds both |

- **`build-libgit2.ps1`** builds the files, for the commit the restored package names. It needs the NDK and CMake in `%LOCALAPPDATA%\Memoria-ToDo\android-sdk`.
- **`libgit2.targets`** is imported by the Android app and the Android test app. It leaves out the NuGet package's own libgit2 builds and lists these files for every ABI.
- **`COPYING`** is libgit2's license, from the commit above.

## When to run the script

Run `build-libgit2.ps1` in the same change that updates LibGit2Sharp in `Directory.Packages.props` to a version that moves libgit2 to another commit. Update the NativeBinaries `PackageVersion` beside it to the version LibGit2Sharp pins: `libgit2.targets` references that package directly to leave out its native files, which a reference to LibGit2Sharp alone can't do, so restore fails with NU1605 or NU1608 when the two disagree. Then update the tool versions in the script and the commit and versions in this note, and commit the new files. The Android build fails, naming the script, until the files match the commit.
