using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Slices a grid spritesheet into individual sprites, skipping cells that are
    /// completely transparent. Kenney sheets are mostly 16x16 cells with a 1px
    /// margin and a lot of blank space, so skipping empties keeps the sprite list
    /// usable instead of 1,700 entries with hundreds of blanks.
    ///
    /// Select the texture in the Project window, then:
    /// Perfect Puzzle > Slice Selected Sheet (16px, 1px margin)
    /// </summary>
    public static class SpriteSheetSlicer
    {
        private const int CellSize = 16;
        private const int Margin = 1;

        private const string KenneySheetPath =
            "Assets/_Project/Art/Kenney_RoguelikeRPG/Spritesheet/roguelikeSheet_transparent.png";

        [MenuItem("Perfect Puzzle/Slice Kenney Roguelike Sheet")]
        public static void SliceKenneySheet() => Slice(KenneySheetPath);

        [MenuItem("Perfect Puzzle/Slice Selected Sheet (16px, 1px margin)")]
        public static void SliceSelected()
        {
            var texture = Selection.activeObject as Texture2D;
            if (texture == null)
            {
                Debug.LogError("Slicer: select a texture in the Project window first.");
                return;
            }

            Slice(AssetDatabase.GetAssetPath(texture));
        }

        private static void Slice(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Slicer: {path} is not a texture.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.isReadable = true;
            importer.SaveAndReimport();

            // Decode the file directly so alpha is readable regardless of import state.
            var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!probe.LoadImage(File.ReadAllBytes(path)))
            {
                Debug.LogError($"Slicer: could not read pixels from {path}.");
                Object.DestroyImmediate(probe);
                return;
            }

            int width = probe.width;
            int height = probe.height;
            Color32[] pixels = probe.GetPixels32();
            int stride = CellSize + Margin;
            int columns = (width + Margin) / stride;
            int rows = (height + Margin) / stride;

            string baseName = Path.GetFileNameWithoutExtension(path);
            var rects = new List<SpriteRect>();
            int skipped = 0;

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    int x = col * stride;
                    // Texture coordinates start bottom-left; count rows from the top
                    // so sprite names match how the sheet reads on screen.
                    int y = height - (row + 1) * CellSize - row * Margin;
                    if (y < 0 || x + CellSize > width) continue;

                    if (IsEmpty(pixels, width, x, y)) { skipped++; continue; }

                    rects.Add(new SpriteRect
                    {
                        name = $"{baseName}_{row}_{col}",
                        rect = new Rect(x, y, CellSize, CellSize),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = GUID.Generate()
                    });
                }
            }

            Object.DestroyImmediate(probe);

            if (rects.Count == 0)
            {
                Debug.LogError("Slicer: every cell was empty. Check the cell size and margin.");
                return;
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider =
                factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects.ToArray());

            var nameFileIdProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                var pairs = new List<SpriteNameFileIdPair>();
                foreach (SpriteRect r in rects)
                    pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

            provider.Apply();

            importer.isReadable = false;
            importer.SaveAndReimport();

            Debug.Log(
                $"Slicer: {baseName} -> {rects.Count} sprites " +
                $"({columns}x{rows} grid, {skipped} empty cells skipped).");
        }

        /// <summary>
        /// Pixels are passed in rather than re-read per cell: GetPixels32 allocates
        /// the whole texture each call, and this runs once per grid cell.
        /// </summary>
        private static bool IsEmpty(Color32[] pixels, int width, int x, int y)
        {
            for (int py = y; py < y + CellSize; py++)
            {
                int rowStart = py * width;
                for (int px = x; px < x + CellSize; px++)
                {
                    if (pixels[rowStart + px].a > 8) return false;
                }
            }
            return true;
        }
    }
}
