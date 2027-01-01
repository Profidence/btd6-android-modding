using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
[assembly: MelonInfo(typeof(BTD6AndroidSupport.Mod), "BTD6 Android Support", "0.1.8", "Claude (AI)")]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]
[assembly: MelonPriority(-2000)] // before Mod Helper, which is -1000
namespace BTD6AndroidSupport;

/// <summary>Replaces the parts of BTD Mod Helper that only work on a PC.</summary>
public class Mod : MelonMod
{
    private static MelonLogger.Instance _log;

    public override void OnEarlyInitializeMelon()
    {
        _log = LoggerInstance;
        Assembly helper = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "BloonsTD6 Mod Helper");
        if (helper == null) { _log.Warning("Mod Helper isn't installed, nothing to do"); return; }

        _helper = helper;
        Replace(helper, "BTD_Mod_Helper.BloonsMod", "ApplyHarmonyPatches", nameof(IsHookNeeded));
        Replace(helper, "BTD_Mod_Helper.Api.Internal.ResourceHandler", "LoadBundle", nameof(ConvertBundle));
        Replace(helper, "BTD_Mod_Helper.Api.Helpers.ProcessHelper", "Open", nameof(Open));
        Replace(helper, "BTD_Mod_Helper.Api.Helpers.ProcessHelper", "RestartGame", nameof(Quit));
        Replace(helper, "BTD_Mod_Helper.Api.Helpers.FileDialogHelper", "PrepareNativeDlls", nameof(Skip));
        Replace(helper, "BTD_Mod_Helper.Api.Internal.UpdaterPlugin", "CheckForUpdates", nameof(Skip)); // a Windows program
        Replace(helper, "BTD_Mod_Helper.Api.Internal.UpdaterPlugin", "DownloadLatest", nameof(Skip));
        Replace(helper, "BTD_Mod_Helper.Api.Internal.ConsoleHandler", "SetupMelonConsole", nameof(Skip));
        Replace(helper, "BTD_Mod_Helper.Api.Internal.ModHelperGithub", "DownloadLatest", nameof(FinishDownloadOnMainThread));
        Replace(typeof(MelonCoroutines).Assembly, "MelonLoader.MelonCoroutines", "Start", nameof(StartOnMainThread));
    }

    // The mod browser downloads in the background, and shows its popups and buttons from there too. Using the game from
    // any thread but its main one can crash it, so those parts wait here for the next frame.
    private static readonly ConcurrentQueue<Action> _forMainThread = new();
    private static int _mainThread;

    public override void OnUpdate()
    {
        if (_mainThread == 0) SkipScreenLayout();
        _mainThread = Environment.CurrentManagedThreadId;
        if (_displayHook != null) AddDisplayHook();
        while (_forMainThread.TryDequeue(out Action action))
        {
            try { action(); }
            catch (Exception ex) { _log.Error("Something started in the background failed", ex); }
        }
    }

    private static bool StartOnMainThread(IEnumerator routine, ref object __result)
    {
        if (_mainThread == 0 || Environment.CurrentManagedThreadId == _mainThread) return true;
        _forMainThread.Enqueue(() => MelonCoroutines.Start(routine));
        __result = routine;
        return false;
    }

    private static void FinishDownloadOnMainThread(ref Action<string> filePathCallback)
    {
        if (filePathCallback is not { } callback) return;
        filePathCallback = file => _forMainThread.Enqueue(() => callback(file));
    }

    // Mod Helper hooks into these parts of the game only to tell mods about them, and the game waits while every installed
    // mod is told. Some of these happen thousands of times a second in late rounds, which a phone notices. So the ones
    // that no installed mod listens to are left out.
    private static readonly Dictionary<string, string[]> _hooks = new()
    {
        ["Weapon_SpawnDart"] = new[] { "OnWeaponFire" },
        ["Weapon_Initialise"] = new[] { "OnWeaponCreated", "OnWeaponModelChanged" },
        ["Weapon_UpdatedModel"] = new[] { "OnWeaponModelChanged" },
        ["Attack_Initialise"] = new[] { "OnAttackCreated", "OnAttackModelChanged" },
        ["Attack_UpdatedModel"] = new[] { "OnAttackModelChanged" },
        ["Projectile_Initialise"] = new[] { "OnProjectileCreated", "OnProjectileModelChanged" },
        ["Projectile_UpdatedModel"] = new[] { "OnProjectileModelChanged" },
        ["Bloon_Initialize"] = new[] { "OnBloonCreated", "OnBloonModelUpdated" },
        ["Bloon_UpdatedModel"] = new[] { "OnBloonModelUpdated" },
        ["Spawner_Emit"] = new[] { "OnBloonEmitted" },
        ["Tower_UpdatedModel"] = new[] { "OnTowerModelChanged" },
        ["Activate_Patch"] = new[] { "OnAbilityCast" },
        ["Cash_Pickup"] = new[] { "OnBananaPickup" },
        ["AnalyticsTrackerSimManager_OnCashEarned"] = new[] { "OnCashAdded" },
        ["AnalyticsTrackerSimManager_OnCashSpent"] = new[] { "OnCashRemoved" },
        ["GameModel_GetBloon"] = Array.Empty<string>(), // empty, so it's never needed
        // These two run for every step of the match, which is 1500 times a second at 25x. They're only for content that
        // does something each step. They also remember which match it is, but without that Mod Helper asks the game.
        ["Simulation_Simulate"] = new[] { Ticks },
        ["UnityToSimulation_Simulate"] = new[] { Ticks },
    };

    private const string Ticks = "get_DoesTick";

    private static Assembly _helper;
    private static HashSet<string> _heard;

    // Mod Helper's hook for models and pictures that come from mods. It runs for every one that appears, so for every
    // dart and Bloon too. Anything could add one while the game loads, so it's only put in once there is one.
    private static Type _displayHook;
    private static ICollection _displays;

    private static void AddDisplayHook()
    {
        try
        {
            _displays ??= (ICollection) AccessTools.Field(_helper.GetType("BTD_Mod_Helper.Api.Display.ModDisplay", true), "Cache").GetValue(null);
            if (_displays.Count == 0) return;
            _log.Msg($"Added {_displayHook.Name}, because a mod has its own models or pictures");
        }
        catch (Exception ex) { _log.Warning($"Couldn't check for models from mods, so {_displayHook.Name} is added: {ex.Message}"); }

        Type hook = _displayHook;
        _displayHook = null;
        try { MelonBase.RegisteredMelons.First(m => m.MelonAssembly.Assembly == _helper).HarmonyInstance.CreateClassProcessor(hook).Patch(); }
        catch (Exception ex) { _log.Error($"Couldn't add {hook.Name}: {ex}"); }
    }

    /// <summary>
    /// MelonLoader lets mods draw with Unity's old OnGUI, and Unity then works out a layout for that every frame, even if
    /// no mod draws anything.
    /// </summary>
    private static void SkipScreenLayout()
    {
        try
        {
            if (MelonBase.RegisteredMelons.Any(m => m.GetType().GetMethod("OnGUI", Type.EmptyTypes)?.DeclaringType != typeof(MelonBase))) return;

            Type main = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("MelonLoader.Support.Main")).FirstOrDefault(t => t != null);
            if (main?.GetField("component", AccessTools.all)?.GetValue(null) is not UnityEngine.MonoBehaviour component) return;
            component.useGUILayout = false;
            _log.Msg("Turned off the OnGUI layout, because no installed mod uses it");
        }
        catch (Exception ex) { _log.Warning($"Couldn't turn off the OnGUI layout: {ex.Message}"); }
    }

    private static bool IsHookNeeded(Type type)
    {
        try
        {
            if (type.Assembly != _helper) return true;
            bool isTagHook = type.Name == "BloonModel_HasTag";
            bool isDisplayHook = type.Name == "Factory_CreateAsync";
            string[] hooks = null;
            if (!isTagHook && !isDisplayHook && !_hooks.TryGetValue(type.Name, out hooks)) return true;

            // A newer Mod Helper could do more in them than this knows about
            if (MelonBase.RegisteredMelons.FirstOrDefault(m => m.MelonAssembly.Assembly == _helper)?.Info.SemanticVersion
                is not { Major: 3, Minor: 6 }) return true;

            if (isDisplayHook)
            {
                _displayHook = type;
                return false;
            }

            if (isTagHook)
            {
                if (IsAllTagUsed()) return true;
            }
            else
            {
                _heard ??= FindHeardHooks();
                if (hooks.Any(_heard.Contains)) return true;
            }

            _log.Msg($"Left out {type.Name}, because no installed mod uses it");
            return false;
        }
        catch (Exception ex)
        {
            _log.Warning($"Couldn't check {type.Name}, so it's kept: {ex.Message}");
            return true;
        }
    }

    /// <summary>
    /// Mod Helper adds a Bloon tag named All, for mods with towers of their own. The game doesn't have it, but it asks for
    /// a Bloon's tags all the time, and has to copy the tag's name for the hook each time. So this looks for that name in
    /// the installed mods' files, both how code has it and how JSON does.
    /// </summary>
    private static bool IsAllTagUsed()
    {
        ReadOnlySpan<byte> inCode = new byte[] { 7, (byte) 'A', 0, (byte) 'l', 0, (byte) 'l', 0, 0 };
        ReadOnlySpan<byte> inJson = new[] { (byte) '"', (byte) 'A', (byte) 'l', (byte) 'l', (byte) '"' };
        string name = _helper.GetName().Name;
        // Not this mod, because its file has the two things above in it
        HashSet<Assembly> checkedMods = new() { _helper, typeof(Mod).Assembly };
        foreach (MelonAssembly mod in MelonAssembly.LoadedAssemblies)
        {
            if (!checkedMods.Add(mod.Assembly)) continue;
            ReadOnlySpan<byte> file = File.ReadAllBytes(mod.Location);
            if (file.IndexOf(inCode) < 0 && file.IndexOf(inJson) < 0) continue;
            _log.Msg($"Kept BloonModel_HasTag, because {mod.Assembly.GetName().Name} uses the tag All");
            return true;
        }
        // Something else that uses Mod Helper, but whose file isn't known. The loader and Harmony also make code in memory
        // that refers to Mod Helper, but only a mod has something of its own in there that's based on a part of it.
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (checkedMods.Contains(assembly) || !assembly.GetReferencedAssemblies().Any(r => r.Name == name)) continue;
            if (!AccessTools.GetTypesFromAssembly(assembly).Any(IsBasedOnHelper)) continue;
            _log.Msg($"Kept BloonModel_HasTag, because the file of {assembly.GetName().Name} can't be checked");
            return true;
        }
        return false;
    }

    private static bool IsBasedOnHelper(Type type)
    {
        for (Type t = type.BaseType; t != null; t = t.BaseType) if (t.Assembly == _helper) return true;
        return false;
    }

    /// <summary>The names of everything that the installed mods override from Mod Helper's base class.</summary>
    private static HashSet<string> FindHeardHooks()
    {
        const BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Type mod = _helper.GetType("BTD_Mod_Helper.BloonsTD6Mod", true);
        Type content = _helper.GetType("BTD_Mod_Helper.Api.ModContent", true);
        string name = _helper.GetName().Name;
        HashSet<string> heard = new();
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly != _helper && !assembly.GetReferencedAssemblies().Any(r => r.Name == name)) continue;
            foreach (Type type in AccessTools.GetTypesFromAssembly(assembly))
            {
                if (assembly != _helper && type.IsSubclassOf(content) && type.GetMethod(Ticks, declared) != null) heard.Add(Ticks);
                if (!type.IsSubclassOf(mod)) continue;
                foreach (MethodInfo method in type.GetMethods(declared)) if (method.IsVirtual) heard.Add(method.Name);
            }
        }
        return heard;
    }

    private void Replace(Assembly helper, string type, string method, string with)
    {
        try
        {
            MethodInfo target = helper.GetType(type, true).GetMethod(method, AccessTools.all) ?? throw new MissingMethodException(type, method);
            HarmonyInstance.Patch(target, new HarmonyMethod(typeof(Mod), with));
            _log.Msg($"Adapted {target.DeclaringType!.Name}.{method}");
        }
        catch (Exception ex) { _log.Error($"Couldn't adapt {type}.{method}: {ex}"); }
    }

    private static void ConvertBundle(string name, ref byte[] bytes)
    {
        try
        {
            // Compressing takes a while, so it's only done once for each bundle
            string cached = Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "AndroidBundles",
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) + ".bundle");
            if (File.Exists(cached)) { bytes = File.ReadAllBytes(cached); return; }

            byte[] converted = BundleConverter.ToAndroid(bytes, name);
            if (ReferenceEquals(converted, bytes)) return;
            bytes = converted;
            _log.Msg($"Converted bundle '{name}' for Android");

            Directory.CreateDirectory(Path.GetDirectoryName(cached)!);
            File.WriteAllBytes(cached + ".tmp", converted);
            File.Move(cached + ".tmp", cached, true);
        }
        catch (Exception ex) { _log.Warning($"Couldn't convert bundle '{name}': {ex.Message}"); }
    }

    private static bool Open(string target)
    {
        if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase)) UnityEngine.Application.OpenURL(target);
        else _log.Msg($"Can't open files from the game on Android. It's here: {target}");
        return false;
    }

    // Android can't reliably relaunch a game that has closed itself
    private static bool Quit() { UnityEngine.Application.Quit(); return false; }

    private static bool Skip() => false;
}
