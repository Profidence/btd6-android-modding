using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
[assembly: MelonInfo(typeof(BTD6AndroidSupport.Mod), "BTD6 Android Support", "0.1.4", "Claude (AI)")]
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
        _mainThread = Environment.CurrentManagedThreadId;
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
