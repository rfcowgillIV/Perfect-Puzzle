using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds the HD-2D look test scene from the Kenney sheet.
    ///
    /// The question this scene answers: does URP's 2D renderer, with warm point
    /// lights and bloom over flat pixel art, give us the lit-diorama feel we want,
    /// or do we need sprites standing in a 3D scene with a perspective camera?
    ///
    /// Built by script rather than by hand so it can be rebuilt after tweaking
    /// values, and so the setup is reviewable in the diff.
    ///
    /// Perfect Puzzle > Build Look Test Scene
    /// </summary>
    public static class LookTestBuilder
    {
        private const string SheetPath =
            "Assets/_Project/Art/Kenney_RoguelikeRPG/Spritesheet/roguelikeSheet_transparent.png";
        private const string ScenePath = "Assets/_Project/Scenes/LookTest.unity";
        private const string ScenePathSmooth = "Assets/_Project/Scenes/LookTest_SmoothLight.unity";
        private const string ProfilePath = "Assets/_Project/Scenes/LookTest_PostProcess.asset";

        // How the Pixel Perfect Camera scales to the display. This is the single
        // most important 4K decision in the project:
        //
        //   UpscaleRenderTexture - renders the WHOLE frame at 320x180, then scales
        //     it up. Sprites, lights, light falloff and bloom are all 320x180, so
        //     on a 4K screen the glow around a candle is made of 12x12 blocks.
        //     Maximum retro purity.
        //
        //   PixelSnapping - sprites still snap to the pixel grid so the art stays
        //     crisp and never wobbles, but the camera renders at the display's real
        //     resolution. Lighting gradients and bloom are full 4K and smooth.
        //
        // Both give perfectly square pixels at 4K (320x180 x12 = 3840x2160).
        private static PixelPerfectCamera.GridSnapping _snapping =
            PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
        private static string _scenePath = ScenePath;

        // Tile picks, read off the sheet. Named so the choices are reviewable.
        private const string Floor      = "6_4";    // wooden planks
        private const string Wall       = "14_12";  // plain plaster wall
        private const string WallTrim   = "13_12";  // wall with edge detail
        private const string RugTL = "10_13", RugT = "11_13", RugTR = "12_13";
        private const string RugL  = "10_14", RugC = "11_14", RugR  = "12_14";
        private const string RugBL = "10_15", RugB = "11_15", RugBR = "12_15";
        private const string Desk       = "20_6";
        private const string Chair      = "21_3";
        private const string Cabinet    = "28_0";
        private const string Bookshelf  = "29_2";
        private const string Mirror     = "29_3";
        private const string CandleTall = "20_7";
        private const string CandleShort= "21_7";
        private const string Fireplace  = "54_7";   // lit
        private const string Window     = "46_2";
        private const string Door       = "45_7";
        private const string Barrel     = "26_0";
        private const string Crate      = "27_0";

        private const int RoomWidth = 14;
        private const int RoomHeight = 9;

        private static Dictionary<string, Sprite> _sprites;

        [MenuItem("Perfect Puzzle/Build Look Test (chunky lighting)")]
        public static void BuildChunky()
        {
            _snapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            _scenePath = ScenePath;
            Build();
        }

        [MenuItem("Perfect Puzzle/Build Look Test (smooth lighting)")]
        public static void BuildSmooth()
        {
            _snapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            _scenePath = ScenePathSmooth;
            Build();
        }

        private static void Build()
        {
            if (!LoadSprites()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(_scenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("LookTest");

            BuildFloor(root.transform);
            BuildWalls(root.transform);
            BuildRug(root.transform);
            BuildFurniture(root.transform);
            BuildLighting(root.transform);
            BuildCamera(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, _scenePath);
            AssetDatabase.Refresh();

            Debug.Log($"Look test built ({_snapping}) and saved to {_scenePath}.");
        }

        private static bool LoadSprites()
        {
            _sprites = new Dictionary<string, Sprite>();
            Object[] all = AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath);
            foreach (Object o in all)
            {
                if (o is Sprite s)
                {
                    // names are roguelikeSheet_transparent_{row}_{col}
                    string key = s.name.Replace("roguelikeSheet_transparent_", "");
                    _sprites[key] = s;
                }
            }

            if (_sprites.Count == 0)
            {
                Debug.LogError(
                    "Look test: no sprites found. Run Perfect Puzzle > Slice Kenney " +
                    "Roguelike Sheet first.");
                return false;
            }

            Debug.Log($"Look test: {_sprites.Count} sprites available.");
            return true;
        }

        /// <summary>Sprite keys are "col_row" on the sheet but named "row_col".</summary>
        private static Sprite Get(string key)
        {
            // Keys in the constants above are written col_row for readability when
            // reading the sheet; the slicer names them row_col. Swap here.
            string[] parts = key.Split('_');
            string lookup = parts.Length == 2 ? $"{parts[1]}_{parts[0]}" : key;

            if (_sprites.TryGetValue(lookup, out Sprite s)) return s;

            Debug.LogWarning($"Look test: sprite '{lookup}' not found (cell {key}).");
            return null;
        }

        private static GameObject Place(Transform parent, string key, float x, float y,
                                        int sortingOffset = 0, string name = null)
        {
            Sprite sprite = Get(key);
            if (sprite == null) return null;

            var go = new GameObject(name ?? key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            // Lower on screen draws in front.
            sr.sortingOrder = Mathf.RoundToInt(-y * 10f) + sortingOffset;
            return go;
        }

        private static void BuildFloor(Transform parent)
        {
            var floor = new GameObject("Floor");
            floor.transform.SetParent(parent, false);
            for (int x = 0; x < RoomWidth; x++)
                for (int y = 0; y < RoomHeight; y++)
                    Place(floor.transform, Floor, x, y, -1000, $"floor_{x}_{y}");
        }

        private static void BuildWalls(Transform parent)
        {
            var walls = new GameObject("Walls");
            walls.transform.SetParent(parent, false);

            // Two courses of wall across the back, plus a trim row at the top.
            for (int x = 0; x < RoomWidth; x++)
            {
                Place(walls.transform, Wall, x, RoomHeight, -900, $"wall_{x}_0");
                Place(walls.transform, Wall, x, RoomHeight + 1, -900, $"wall_{x}_1");
                Place(walls.transform, WallTrim, x, RoomHeight + 2, -900, $"walltrim_{x}");
            }

            Place(walls.transform, Window, 3, RoomHeight + 1, 5, "Window_A");
            Place(walls.transform, Window, 10, RoomHeight + 1, 5, "Window_B");
            Place(walls.transform, Door, 7, RoomHeight, 5, "Door");
        }

        private static void BuildRug(Transform parent)
        {
            var rug = new GameObject("Rug");
            rug.transform.SetParent(parent, false);

            float ox = 5f, oy = 3f;
            Place(rug.transform, RugTL, ox,     oy + 2, -500);
            Place(rug.transform, RugT,  ox + 1, oy + 2, -500);
            Place(rug.transform, RugTR, ox + 2, oy + 2, -500);
            Place(rug.transform, RugL,  ox,     oy + 1, -500);
            Place(rug.transform, RugC,  ox + 1, oy + 1, -500);
            Place(rug.transform, RugR,  ox + 2, oy + 1, -500);
            Place(rug.transform, RugBL, ox,     oy,     -500);
            Place(rug.transform, RugB,  ox + 1, oy,     -500);
            Place(rug.transform, RugBR, ox + 2, oy,     -500);
        }

        private static void BuildFurniture(Transform parent)
        {
            var props = new GameObject("Props");
            props.transform.SetParent(parent, false);

            Place(props.transform, Fireplace, 1, RoomHeight - 1, 0, "Fireplace");
            Place(props.transform, Bookshelf, 12, RoomHeight - 1, 0, "Bookshelf");
            Place(props.transform, Cabinet,   11, RoomHeight - 1, 0, "Cabinet");
            Place(props.transform, Desk,       6, 6, 0, "Desk");
            Place(props.transform, Chair,      6, 5, 0, "Chair");
            Place(props.transform, Mirror,     2, 2, 0, "Mirror");
            Place(props.transform, CandleTall, 9, 6, 0, "Candle_Tall");
            Place(props.transform, CandleShort, 4, 2, 0, "Candle_Short");
            Place(props.transform, Barrel,    12, 1, 0, "Barrel");
            Place(props.transform, Crate,     13, 2, 0, "Crate");
        }

        private static void BuildLighting(Transform parent)
        {
            var lights = new GameObject("Lighting");
            lights.transform.SetParent(parent, false);

            // Dim, cool ambient so the warm pools of light read strongly.
            var globalGo = new GameObject("Global Light 2D");
            globalGo.transform.SetParent(lights.transform, false);
            var global = globalGo.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = new Color(0.42f, 0.47f, 0.68f);
            global.intensity = 0.55f;

            AddPointLight(lights.transform, "Light_Fireplace", new Vector2(1f, 8f),
                          new Color(1f, 0.62f, 0.28f), 2.1f, 6.5f);
            AddPointLight(lights.transform, "Light_CandleTall", new Vector2(9f, 6f),
                          new Color(1f, 0.78f, 0.45f), 1.5f, 4f);
            AddPointLight(lights.transform, "Light_CandleShort", new Vector2(4f, 2f),
                          new Color(1f, 0.78f, 0.45f), 1.2f, 3.2f);
            AddPointLight(lights.transform, "Light_WindowA", new Vector2(3f, 10f),
                          new Color(0.62f, 0.78f, 1f), 1.1f, 5f);
            AddPointLight(lights.transform, "Light_WindowB", new Vector2(10f, 10f),
                          new Color(0.62f, 0.78f, 1f), 1.1f, 5f);
        }

        private static void AddPointLight(Transform parent, string name, Vector2 pos,
                                          Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);

            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.15f;
            light.falloffIntensity = 0.7f;
        }

        private static void BuildCamera(Transform parent)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(parent, false);
            camGo.transform.localPosition =
                new Vector3(RoomWidth / 2f - 0.5f, RoomHeight / 2f + 1f, -10f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.055f, 0.06f, 0.09f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            // upscaleRT + pixelSnapping are obsolete since 2021.2; gridSnapping
            // replaces both. See the note on _snapping above.
            ppc.gridSnapping = _snapping;

            CreatePostProcessVolume(parent);
        }

        private static void CreatePostProcessVolume(Transform parent)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.1f);
            bloom.threshold.Override(0.75f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.78f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(new Color(0.04f, 0.03f, 0.08f));

            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(0.18f);
            grade.contrast.Override(14f);
            grade.saturation.Override(8f);

            // Note: Depth of Field is deliberately absent. URP's 2D Renderer has no
            // depth buffer, so DoF does nothing here. If we want the tilt-shift
            // diorama blur, the scene has to move to a 3D setup with a perspective
            // camera, which is the other half of this look test.

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volumeGo = new GameObject("Global Volume");
            volumeGo.transform.SetParent(parent, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
