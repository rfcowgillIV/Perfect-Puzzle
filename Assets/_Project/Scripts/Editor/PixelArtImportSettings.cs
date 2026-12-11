using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Forces correct pixel-art import settings on every texture under
    /// Assets/_Project/Art. Without these, Unity's defaults (bilinear filtering,
    /// compression, 100 pixels per unit) turn crisp pixel art into a blurry mess.
    ///
    /// Applied automatically on import so no one has to remember.
    /// </summary>
    public class PixelArtImportSettings : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/Art";
        private const string UiRoot = "Assets/_Project/Art/UI";

        /// <summary>9-slice border on UI sprites. Must match Tools/gen_notebook.py.</summary>
        private const float UiBorder = 28f;

        /// <summary>One world unit = one 16px tile. Keeps maths simple everywhere.</summary>
        public const float PixelsPerUnit = 16f;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            var importer = (TextureImporter)assetImporter;

            // Only set defaults on first import, so manual tweaks survive reimports.
            if (!importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;

            // UI sprites are 9-sliced, and the border has to be set here: an
            // Image set to Sliced with a zero border silently draws as a plain
            // stretched quad, which looks like the art is wrong rather than
            // the import.
            if (assetPath.StartsWith(UiRoot))
                importer.spriteBorder = new Vector4(UiBorder, UiBorder, UiBorder, UiBorder);
        }
    }
}
