using System.IO;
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
        private const string RoomRoot = "Assets/_Project/Art/Rooms";
        private const string UiRoot = "Assets/_Project/Art/UI";
        private const string JigsawRoot = "Assets/_Project/Art/Jigsaw";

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

            string file = Path.GetFileName(assetPath);
            bool cast = file.StartsWith("cast_");
            if (assetPath.StartsWith(RoomRoot) && !cast && !file.StartsWith("clue_"))
            {
                RoomSurface(importer);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            // Clues in the rebuilt rooms are drawn at twice the detail.
            importer.spritePixelsPerUnit = assetPath.StartsWith(RoomRoot)
                ? PixelsPerUnit * 2f : PixelsPerUnit;
            if (assetPath.StartsWith(RoomRoot)) importer.spriteImportMode = SpriteImportMode.Single;

            // The new cast are taller than they are wide. Their feet have to
            // land where a square sprite's bottom edge did, half a unit below
            // the character's own position, or they sink into the floor.
            if (cast)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 16f / 40f);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }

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
            if (file.StartsWith("frame_"))
            {
                // Three canvas units to a pixel, whatever the canvas is.
                float edge = file.StartsWith("frame_panel") ? 6f : 4f;
                importer.spriteBorder = new Vector4(edge, edge, edge, edge);
                importer.spritePixelsPerUnit = 100f / 3f;
                importer.spriteImportMode = SpriteImportMode.Single;
            }
            else if (file.StartsWith("thought"))
            {
                // A cloud, whose edge repeats rather than stretches, and the
                // two small ones it comes up from.
                float edge = file == "thought.png" ? 10f : 0f;
                importer.spriteBorder = new Vector4(edge, edge, edge, edge);
                importer.spritePixelsPerUnit = 100f / 3f;
                importer.spriteImportMode = SpriteImportMode.Single;
                var flat = new TextureImporterSettings();
                importer.ReadTextureSettings(flat);
                flat.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(flat);
            }
            else if (assetPath.StartsWith(JigsawRoot))
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                // Photographs of the rooms, more or less, and shown at any size at all.
                if (file.StartsWith("room_")) importer.filterMode = FilterMode.Bilinear;
                if (file.StartsWith("table_")) importer.spritePixelsPerUnit = 64f;
                if (file.StartsWith("letter_"))
                {
                    importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
                    importer.spritePixelsPerUnit = 100f / 3f;
                }
            }
            else if (assetPath.StartsWith(UiRoot))
                importer.spriteBorder = new Vector4(UiBorder, UiBorder, UiBorder, UiBorder);
        }

        /// <summary>
        /// Textures for real geometry rather than sprites. They repeat, which
        /// a sprite must not, and a normal map is numbers rather than colour,
        /// so it must not be brightened on the way in.
        /// </summary>
        private void RoomSurface(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = !Path.GetFileNameWithoutExtension(assetPath).EndsWith("_n");
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
