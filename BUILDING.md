# Building

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The patcher also needs the `maui-android` workload, Android SDK platform 36 and a JDK (21 was used).

## BTD6 Android Support

Make a `libs` folder at the top of this project with:

| In `libs/` | Where to get it |
| --- | --- |
| `Il2CppAssemblies/` | From a phone that has started the modded game once: `Internal storage/MelonLoader/com.ninjakiwi.bloonstd6/MelonLoader/Il2CppAssemblies` |
| `net6/` | `MelonLoader/net6` inside `lemon_data.zip` from the Releases page |

`Il2CppAssemblies` is made from the game itself, so never publish it. Git is set to ignore the whole folder.

```sh
dotnet build -c Release support
```

The DLL ends up in `support/bin/Release/net6.0`.

## Patcher

Put these in `patcher/App/Resources/Raw`:

| File | Where to get it |
| --- | --- |
| `lemon_data.zip` | The Releases page, or build it as described below |
| `Btd6ModHelper.bin` | `Btd6ModHelper.dll` from [BTD Mod Helper's releases](https://github.com/gurrenm3/BTD-Mod-Helper/releases), renamed |
| `BTD6AndroidSupport.bin` | `BTD6AndroidSupport.dll` built above, renamed |

To sign it, put a keystore with a key called `melon` at `patcher/App/meloninstaller.keystore`, and its password in `LEMON_KEYSTORE_PASS`. Android only installs an update that's signed with the same key as the version before it.

```sh
cd patcher
dotnet publish App/MelonLoader.Installer.App.csproj -f net10.0-android -c Release -o out \
  -p:RuntimeIdentifier=android-arm64 -p:PublishTrimmed=false -p:AndroidLinkMode=None
```

Build from a clean checkout. An incremental build can leave files out of the APK.

## Loader

`lemon_data.zip` is [LemonLoader](https://github.com/LemonLoader/MelonLoader) at commit `ad14b706` with `loader/btd6-changes.patch` applied (`git apply`), built for `android-arm64`. It was built against these forks, packed as local NuGet packages:

- [LemonLoader/Il2CppInterop](https://github.com/LemonLoader/Il2CppInterop) at `6d50211`, as `1.6.0-lemon.1`
- [TrevTV/MonoMod](https://github.com/TrevTV/MonoMod) at `97f20a7`, as `MonoMod.Core 1.4.0-lemon.1`, `MonoMod.RuntimeDetour 25.4.0-lemon.1` and `MonoMod.Utils 25.1.0-lemon.1`

The build used these properties:

```
-c Release -p:Platform=arm64 -p:ForceRID=android-arm64 -p:SkipPublishAfterBuild=true
-p:Il2CppInteropVersion=1.6.0-lemon.1 -p:MonoModUtilsVersion=25.1.0-lemon.1 -p:MonoModRuntimeDetourVersion=25.4.0-lemon.1
```
