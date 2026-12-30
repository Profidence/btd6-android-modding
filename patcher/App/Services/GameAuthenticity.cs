using MelonLoader.Installer.Core;
using System.Security.Cryptography;

#if ANDROID
using Android.Content.PM;
#endif

namespace MelonLoader.Installer.App.Services;

/// <summary>
/// Only a genuine copy of the game gets patched: signed by Ninja Kiwi and installed by Google Play, which only installs
/// it for accounts that own it.
/// </summary>
public static class GameAuthenticity
{
    private const string PlayStore = "com.android.vending";

    /// <summary>
    /// SHA-256 of the certificate Bloons TD 6 is signed with on Google Play.
    /// </summary>
    public const string Certificate = "3405D7088BF01C1A6CB9CA5A377A8313347C834E5E4708B314B90A0D78349FDA";

    private const string HowToFix = "Uninstall it, install Bloons TD 6 from Google Play, and try again.";

    /// <param name="patchedHere">
    /// The installed copy is signed with the key this app made for it. That key never leaves this app's private storage and
    /// is only made for a copy that passed this check, so the backup of the original is all that's left to look at.
    /// </param>
    /// <returns>Why the game can't be patched, or null if it's genuine.</returns>
    public static string? FindProblem(UnityApplicationFinder.Data data, bool patchedHere, SessionLogger logger)
    {
#if ANDROID
        if (data.Source != UnityApplicationFinder.Source.PackageManager)
            return "Only the game installed from Google Play can be patched, not an APK file.";

        PackageManager packages = Platform.AppContext.PackageManager!;
        if (!IsInstalled(packages, data.PackageName))
            return "The game isn't installed. Tap \"Restore Unpatched APK\" to put the original back, or install it from Google Play. Then patch it again.";

        if (patchedHere)
        {
            string backup = Path.Combine(data.GetBackupDirectory()!, "base.apk");
            if (!File.Exists(backup))
                return null;

            return HasGameCertificate(ApkSignature.GetSignerCertificates(backup), "The backup of the original", logger)
                ? null
                : $"The original game this copy was made from isn't the one from Google Play. {HowToFix}";
        }

        if (!HasGameCertificate(InstalledCertificates(packages, data), "The installed game", logger))
            return $"This copy of the game has been modified, or isn't from Google Play. {HowToFix}";

        if (!HasTrustedInstaller(packages, data.PackageName, logger))
            return $"This copy of the game wasn't installed by Google Play. {HowToFix}";

        logger.Info("The game is genuine");
        return null;
#else
        return "The game can only be checked and patched on the phone it's installed on.";
#endif
    }

    private static bool HasGameCertificate(IEnumerable<byte[]> certificates, string what, SessionLogger logger)
    {
        string[] found = certificates.Select(c => Convert.ToHexString(SHA256.HashData(c))).Distinct().ToArray();
        logger.Info($"{what} is signed by {(found.Length == 0 ? "nobody" : string.Join(", ", found))}");
        return found.Contains(Certificate);
    }

#if ANDROID
    private static bool IsInstalled(PackageManager packages, string package)
    {
        try
        {
            packages.GetPackageInfo(package, 0);
            return true;
        }
        catch (PackageManager.NameNotFoundException)
        {
            return false;
        }
    }

    // Android has already checked these against the game's files
    private static IEnumerable<byte[]> InstalledCertificates(PackageManager packages, UnityApplicationFinder.Data data)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            IReadOnlyList<byte[]> read = ApkSignature.GetSignerCertificates(data.APKPaths.First());
            return read.Any(c => !c.AsSpan().SequenceEqual(read[0])) ? [] : read;
        }

        SigningInfo? signing = packages.GetPackageInfo(data.PackageName, PackageInfoFlags.SigningCertificates)?.SigningInfo;
        // The history has the older certificates too, if a developer has moved to a new one
        Signature[]? signatures = signing == null || signing.HasMultipleSigners ? null : signing.GetSigningCertificateHistory();
        return signatures?.Select(s => s.ToByteArray()!) ?? [];
    }

    // Google Play, or this app: "Restore Unpatched APK" puts back a copy that passed this check before it was patched
    private static bool HasTrustedInstaller(PackageManager packages, string package, SessionLogger logger)
    {
        string? installer;
        string? startedBy = null;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            InstallSourceInfo source = packages.GetInstallSourceInfo(package);
            installer = source.InstallingPackageName;
            startedBy = source.InitiatingPackageName; // unknown for games installed before the phone had Android 11
        }
        else
        {
#pragma warning disable CS0618, CA1422 // the only way before Android 11
            installer = packages.GetInstallerPackageName(package);
#pragma warning restore CS0618, CA1422
        }

        logger.Info($"Installed by {installer ?? "unknown"}{(startedBy == null || startedBy == installer ? "" : $", started by {startedBy}")}");
        return (installer == PlayStore || installer == Platform.AppContext.PackageName) && (startedBy == null || startedBy == installer);
    }
#endif
}
