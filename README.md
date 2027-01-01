# BTD6 Mod Patcher for Android

Play Bloons TD 6 with mods on an Android phone. No root and no PC needed.

The app takes the copy of BTD6 you installed from Google Play, adds a mod loader ([LemonLoader](https://github.com/LemonLoader/MelonLoader)) and [BTD Mod Helper](https://github.com/gurrenm3/BTD-Mod-Helper), and installs it again.

**Looking for mods?** [Get the touch-friendly ones here](https://github.com/Profidence/btd6-touch-mods).

> **Unofficial.** Not made, approved or supported by Ninja Kiwi. Don't ask them for help with a modded game.
>
> **Built on other people's work, modified with Claude AI.** See [Credits](#credits) for who made what.

## What you need

- Bloons TD 6 **bought and installed from Google Play**. The patcher checks this and refuses anything else.
- A 64-bit (ARM64) phone with Android 8.1 or newer.
- About 1 GB of free space to be safe, and internet for patching and the first start.

Tested with BTD6 58.2 on one phone, a Galaxy Note 20 Ultra with Android 13. Other phones and game versions may not work.

## Before you start

- **Your local save gets deleted.** The first patch has to uninstall and reinstall the game. Save your progress to a Ninja Kiwi account in the original game first.
- **Don't sign in to your main account in the modded game.** Modded games can get accounts flagged.
- **Google Play can't update the modded game.** See [When the game updates](#when-the-game-updates).
- **Play Protect may block the modded game.** It doesn't know it, because every phone signs its own copy. See [If your phone blocks the install](#if-your-phone-blocks-the-install).

## Install

1. Download the `.apk` file from the [Releases page](../../releases) and open it. Android will ask you to allow installs from your browser or file manager.
2. Open the app and grant what the **Permissions** tab asks for.
3. In the **Apps** tab, tap Bloons TD 6, then tap **Patch**. Accept Android's uninstall and install questions.
4. Start the game. The first start takes several minutes, because the loader has to prepare the game. Keep it open.
5. The main menu now has a **Mods** button.

Keep the patcher installed. It holds the key that lets it update your modded game without reinstalling it, and the backup of the original.

## If your phone blocks the install

Google Play Protect may refuse the modded game, with "Install not allowed" or `INSTALL_FAILED_VERIFICATION_FAILURE` in the patcher.

1. If a Play Protect message appears, tap **More details**, then **Install anyway**.
2. If there's no message, open the Play Store, tap your profile picture, then **Play Protect**, then the gear, and turn off **Scan apps with Play Protect**.
3. Go back to the patcher and tap **Try Again**.
4. Turn the scanning back on right after. Nothing you install is checked while it's off. If it then warns you about the modded game, you can choose to keep it.

If the original game is already gone and you don't want to continue, open the patcher, tap the game and choose **Restore Unpatched APK**, or install it from Google Play again.

**From 2027:** Google is [rolling out developer verification](https://www.heise.de/en/news/Starting-January-2027-Google-expands-Android-developer-verification-worldwide-11534186.html) worldwide in stages, starting in January 2027. Phones it has reached refuse apps from unverified developers unless you turn on Android's "advanced flow" for them. This app and the modded game are not verified.

## Add mods

Put a mod's `.dll` file in this folder on your phone, then restart the game:

`Internal storage/MelonLoader/com.ninjakiwi.bloonstd6/Mods`

[Touch versions of five popular mods](https://github.com/Profidence/btd6-touch-mods) are on their own page. Mods made for PC may load, but anything that needs a keyboard won't be usable.

## When there's a new patcher

Install it over the old one and open it once. If it comes with a newer BTD6 Android Support, it puts that in your modded game by itself. You don't have to patch again.

## When the game updates

Google Play can't update the modded game, so replace it:

1. Uninstall the game. Progress saved only in the modded game is lost. Your mods stay.
2. Install it from Google Play.
3. Patch it again.

A new game version can break the loader or the mods until they're updated.

## Problems

- **"This copy of the game wasn't installed by Google Play"** or **"has been modified"**: uninstall the game, install it from Google Play, and patch again. This also happens if you reinstalled the patcher after patching.
- **The game closes or a mod doesn't load:** open an issue and attach `Internal storage/MelonLoader/com.ninjakiwi.bloonstd6/MelonLoader/Latest.log`.
- **The install is blocked or "not allowed":** see [If your phone blocks the install](#if-your-phone-blocks-the-install).
- **Patching fails:** attach the newest file from `Internal storage/BTD6ModPatcher/Logs`.

## Credits

**I didn't write any of this code.** It's the work of the people below, modified with Claude AI (made by Anthropic). I asked for what I wanted, tested it on my phone and reported what broke.

| What | Made by | What Claude AI was used for |
| --- | --- | --- |
| Patcher app | [LemonLoader installer](https://github.com/LemonLoader/MelonLoaderInstaller) by the **LemonLoader** team, mainly Trevor | Modified it to only patch BTD6, check for a genuine copy, and carry the loader and Mod Helper |
| Mod loader | [LemonLoader](https://github.com/LemonLoader/MelonLoader) by the **LemonLoader** team, the Android version of [MelonLoader](https://github.com/LavaGang/MelonLoader) by **Lava Gang** | Modified a few files so BTD6 and mods built for PC load |
| BTD Mod Helper | [BTD Mod Helper](https://github.com/gurrenm3/BTD-Mod-Helper) by **gurrenm3**, **doombubbles** and contributors | Nothing. It's the official release |
| BTD6 Android Support | New in this project | Wrote it. It adapts the PC-only parts of Mod Helper to Android while the game runs |
| Il2CppInterop | [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop) by **BepInEx** and contributors, in [LemonLoader's version](https://github.com/LemonLoader/Il2CppInterop) | Nothing |
| MonoMod | [MonoMod](https://github.com/MonoMod/MonoMod) by **0x0ade**, **nike4613** and contributors, in [TrevTV's version](https://github.com/TrevTV/MonoMod) | Nothing |

Huge thanks to the LemonLoader team. Getting mods to load on Android at all is their work, and this wouldn't exist without it.

None of these people were involved in this project, so please don't ask them for help with it. [CREDITS.md](CREDITS.md) has the exact versions, licenses and other libraries, and [CHANGES.md](CHANGES.md) lists every change.

## License

[GNU GPL v3](LICENSE), except the loader changes, which are [Apache 2.0](loader/LICENSE.md) like the loader itself. No game files are included. Bloons TD 6 belongs to Ninja Kiwi.
