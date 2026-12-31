using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Pixelive.Editor
{
    public static class PixeliveTailorAssetImporter
    {
        private const string LayersRoot = "Assets/Pixelive/Resources/Tailor/Layers";
        private const string FittedRoot = "Assets/Pixelive/Resources/Tailor/HairHatFitted";
        private const string MaskRoot = "Assets/Pixelive/Resources/Tailor/HatMasks";
        private const string UiRoot = "Assets/Pixelive/Resources/Tailor/Ui";

        [MenuItem("Pixelive/Tailor/Configure Layer Import")]
        public static void ConfigureAll()
        {
            AssetDatabase.Refresh();
            int count = 0;
            count += ConfigureFolder(LayersRoot, readable: true, point: true);
            count += ConfigureFolder(FittedRoot, readable: true, point: true);
            count += ConfigureFolder(MaskRoot, readable: true, point: true);
            if (Directory.Exists(UiRoot))
            {
                foreach (var file in Directory.GetFiles(UiRoot, "*.png"))
                {
                    string path = file.Replace('\\', '/');
                    bool backdrop = path.EndsWith("ui_backdrop.png", StringComparison.OrdinalIgnoreCase);
                    ConfigureTexture(path, readable: false, point: !backdrop);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Pixelive Tailor] Configured " + count + " layer textures.");
        }

        private static int ConfigureFolder(string root, bool readable, bool point)
        {
            int count = 0;
            if (!Directory.Exists(root)) return 0;
            foreach (var file in Directory.GetFiles(root, "*.png"))
            {
                ConfigureTexture(file.Replace('\\', '/'), readable, point);
                count++;
            }
            return count;
        }

        private static void ConfigureTexture(string assetPath, bool readable, bool point)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.spriteImportMode = SpriteImportMode.None;
            importer.mipmapEnabled = false;
            importer.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.isReadable = readable;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
    }
}
