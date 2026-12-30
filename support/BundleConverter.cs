using System.IO;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
namespace BTD6AndroidSupport;

/// <summary>
/// Unity only loads asset bundles marked for its own platform. Changes the mark; the content stays as it is.
/// The result has to be LZMA like the original: Mod Helper closes the stream right after opening the bundle, and Unity
/// only unpacks LZMA up front. It would read any other kind from the closed stream later, which crashes the game.
/// </summary>
public static class BundleConverter
{
    private const uint Android = 13;

    public static byte[] ToAndroid(byte[] data, string name)
    {
        AssetsManager manager = new();
        try
        {
            BundleFileInstance bundle = manager.LoadBundleFile(new MemoryStream(data), name, true);
            bool changed = false;
            var entries = bundle.file.BlockAndDirInfo.DirectoryInfos;
            for (int i = 0; i < entries.Count; i++)
            {
                if ((entries[i].Flags & 4) == 0) // not a serialized file
                    continue;
                AssetsFileInstance file = manager.LoadAssetsFileFromBundle(bundle, i, false);
                if (file.file.Metadata.TargetPlatform == Android)
                    continue;
                file.file.Metadata.TargetPlatform = Android;
                entries[i].SetNewData(file.file);
                changed = true;
            }
            if (!changed)
                return data;

            MemoryStream unpacked = new();
            bundle.file.Write(new AssetsFileWriter(unpacked));
            unpacked.Position = 0;

            AssetBundleFile result = new();
            result.Read(new AssetsFileReader(unpacked));
            MemoryStream packed = new();
            result.Pack(new AssetsFileWriter(packed), AssetBundleCompressionType.LZMA);
            return packed.ToArray();
        }
        finally { manager.UnloadAll(); }
    }
}
