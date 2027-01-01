using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MelonLoader.Installer.App.Services;

/// <summary>
/// Gives a game that's already patched the version of BTD6 Android Support that this patcher comes with, so that a newer
/// one doesn't need another patch.
/// </summary>
public static class SupportModUpdater
{
    public const string FileName = "BTD6AndroidSupport.dll";

    private static bool _checked;

    public static async Task CheckOnceAsync()
    {
#if ANDROID
        // Patching adds the file by itself. This runs again when the permissions change.
        if (_checked || PatchCoordinator.IsBusy || !PermissionService.Required.Where(k => k != PermissionKind.InstallPackages).All(PermissionService.IsGranted))
            return;
        _checked = true;

        try
        {
            string installed = Path.Combine(AppPaths.ModsDirectoryFor(UnityApplicationFinder.GamePackage), FileName);

            // The game isn't patched, or the file was removed on purpose
            if (!File.Exists(installed))
                return;

            byte[] included;
            await using (Stream source = await FileSystem.Current.OpenAppPackageFileAsync("BTD6AndroidSupport.bin"))
            {
                using MemoryStream buffer = new();
                await source.CopyToAsync(buffer);
                included = buffer.ToArray();
            }

            Version? newVersion = GetMelonVersion(included);
            Version? oldVersion = GetMelonVersion(await File.ReadAllBytesAsync(installed));
            if (newVersion == null || oldVersion >= newVersion)
            {
                AppLog.Info($"BTD6 Android Support {oldVersion} is up to date");
                return;
            }

            // The loader only loads files that end in .dll, so it can't see a half written one
            string temporary = installed + ".new";
            await File.WriteAllBytesAsync(temporary, included);
            File.Move(temporary, installed, true);

            AppLog.Info($"Updated BTD6 Android Support from {oldVersion?.ToString() ?? "an unknown version"} to {newVersion}");
            await PopupHelper.Alert($"Your modded game now has BTD6 Android Support {newVersion}. You don't have to patch again. If the game is open, close it and start it again.", "Game Updated");
        }
        catch (Exception ex)
        {
            AppLog.Error("Couldn't update BTD6 Android Support", ex);
        }
#else
        await Task.CompletedTask;
#endif
    }

    /// <summary>
    /// Reads a mod's version from its MelonInfo attribute, without loading the mod.
    /// </summary>
    /// <returns>The version, or null if the file is damaged or isn't a mod.</returns>
    internal static Version? GetMelonVersion(byte[] file)
    {
        try
        {
            using PEReader pe = new(new MemoryStream(file));
            MetadataReader reader = pe.GetMetadataReader();
            foreach (CustomAttributeHandle handle in reader.GetAssemblyDefinition().GetCustomAttributes())
            {
                CustomAttribute attribute = reader.GetCustomAttribute(handle);
                if (attribute.Constructor.Kind != HandleKind.MemberReference)
                    continue;

                EntityHandle type = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
                if (type.Kind != HandleKind.TypeReference || reader.GetString(reader.GetTypeReference((TypeReferenceHandle)type).Name) != "MelonInfoAttribute")
                    continue;

                // MelonInfo(Type type, string name, string version, ...)
                BlobReader value = reader.GetBlobReader(attribute.Value);
                value.ReadUInt16();
                value.ReadSerializedString();
                value.ReadSerializedString();
                return Version.TryParse(value.ReadSerializedString(), out Version? version) ? version : null;
            }
        }
        catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or ArgumentException)
        {
            AppLog.Warning($"Couldn't read a mod's version: {ex.Message}");
        }
        return null;
    }
}
