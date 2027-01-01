# What's different from the originals

All of these changes were written by Claude, an AI, in December 2026 and January 2027. [CREDITS.md](CREDITS.md) has the exact version each part started from.

## Patcher

- Only lists and patches Bloons TD 6.
- Checks that the game is signed by Ninja Kiwi and was installed by Google Play before touching it (`App/Services/GameAuthenticity.cs`). Patching a loose APK file was removed.
- Has the loader built in instead of downloading it, and adds BTD Mod Helper and BTD6 Android Support to the `Mods` folder after patching.
- Handles BTD6's extra app bundle splits, and won't install a patched game that's missing one.
- Reads the Unity version from the file header when the usual way fails.
- Warns about saves and accounts before patching.
- Explains what to do when Play Protect blocks the install, and can restore the original when the game is gone.
- Updates BTD6 Android Support in a game that's already patched when the patcher is opened (`App/Services/SupportModUpdater.cs`).
- Has its own name, app id and folder, so it can be installed next to the original.

## Loader

`loader/btd6-changes.patch` has the full list:

- Loads mods that were built for x64 PCs if they hold no native code.
- Gives mods the game name they expect. It can't be read from BTD6 on Android.
- Exports `CodePatch` from the Android bootstrap library.

## BTD6 Android Support (new)

Changes parts of BTD Mod Helper that only work on a PC, while the game runs:

- Converts Unity asset bundles made for Windows to Android ones.
- Opens links with Android, and skips the Windows updater, console and file picker.
- Moves work that Mod Helper starts in the background to the game's main thread.
- Leaves out Mod Helper's hooks that no installed mod uses. Some run thousands of times a second in late rounds, which lags on a phone. The log says which ones.
