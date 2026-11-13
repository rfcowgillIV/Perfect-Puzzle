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
    /// Look test v2: the HD-2D arrangement.
    ///
    /// v1 laid everything on one flat plane and read as top-down. This one puts
    /// the same sprites in 3D space - floor tiles lying flat, walls and props
    /// standing upright - and looks at them with a perspective camera tilted down.
    /// That is what gives HD-2D its lit-diorama feel: you see the tops of things
    /// receding and the fronts of things standing up.
    ///
    /// What this version gives up: pixel-perfect snapping. A perspective camera
    /// cannot keep every sprite pixel aligned to the screen grid, so pixels are no
    /// longer uniformly square. That is the central trade of HD-2D and is exactly
    /// what this test is for.
    ///
    /// Still missing: depth of field. URP's 2D Renderer has no depth buffer, so the
    /// tilt-shift blur needs the 3D renderer and lit materials - a bigger change,
    /// only worth making if this arrangement is clearly better.
    ///
    /// Perfect Puzzle > Build Look Test v2 (3D / HD-2D)
    /// </summary>
    public static class LookTest3DBuilder
    {
        private const string SheetPath =
            "Assets/_Project/Art/Kenney_RoguelikeRPG/Spritesheet/roguelikeSheet_transparent.png";
        private const string ScenePath = "Assets/_Project/Scenes/LookTest3D.unity";
        private const string ProfilePath = "Assets/_Project/Scenes/LookTest3D_PostProcess.asset";

        // cell keys written col_row, same as v1
        private const string Floor = "6_4";
        private const string Wall = "14_12";
        private const string WallTrim = "13_12";
        private const string RugC = "11_14";
        private const string Desk = "20_6";
        private const string Chair = "21_3";
        private const string Cabinet = "28_0";
        private const string Bookshelf = "29_2";
        private const string Mirror = "29_3";
        private const string CandleTall = "20_7";
        private const string CandleShort = "21_7";
        private const string Fireplace = "54_7";
        private const string Window = "46_2";
        private const string Door = "45_7";
        private const string Barrel = "26_0";
        private const string Crate = "27_0";

        private const int RoomWidth = 14;
        private const int RoomDepth = 9;
        /// <summary>
        /// The floor runs past the camera's near edge. Without this the floor
        /// visibly stops partway down the screen and leaves a black band.
        /// </summary>
        private const int FloorNearOverhang = 4;
        private const int WallHeight = 4;

        private static Dictionary<string, Sprite> _sprites;

        [MenuItem("Perfect Puzzle/Build Look Test v2 (3D - HD-2D)")]
        public static void Build()
        {
            if (!LoadSprites()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("LookTest3D");

            BuildFloor(root.transform);
            BuildWalls(root.transform);
            BuildProps(root.transform);
            BuildLighting(root.transform);
            BuildCamera(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"Look test v2 (3D) built and saved to {ScenePath}.");
        }

        private static bool LoadSprites()
        {
            _sprites = new Dictionary<string, Sprite>();
            foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath))
            {
                if (o is Sprite s)
                    _sprites[s.name.Replace("roguelikeSheet_transparent_", "")] = s;
            }

            if (_sprites.Count != 0) return true;

            Debug.LogError("Look test v2: no sprites. Run the slicer first.");
            return false;
        }

        private static Sprite Get(string key)
        {
            string[] p = key.Split('_');
            string lookup = p.Length == 2 ? $"{p[1]}_{p[0]}" : key;
            if (_sprites.TryGetValue(lookup, out Sprite s)) return s;
            Debug.LogWarning($"Look test v2: sprite '{lookup}' missing.");
            return null;
        }

        /// <summary>A sprite lying flat on the ground, facing up.</summary>
        private static GameObject PlaceFlat(Transform parent, string key, float x, float z,
                                            string name = null)
        {
            Sprite sprite = Get(key);
            if (sprite == null) return null;

            var go = new GameObject(name ?? key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, z);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            return go;
        }

        /// <summary>A sprite standing upright, its base resting on the ground.</summary>
        private static GameObject PlaceUpright(Transform parent, string key, float x, float z,
                                               float baseY = 0f, string name = null)
        {
            Sprite sprite = Get(key);
            if (sprite == null) return null;

            var go = new GameObject(name ?? key);
            go.transform.SetParent(parent, false);
            // Sprite pivot is centred, so lift by half a unit to stand it on the floor.
            go.transform.localPosition = new Vector3(x, baseY + 0.5f, z);
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            return go;
        }

        private static void BuildFloor(Transform parent)
        {
            var floor = new GameObject("Floor");
            floor.transform.SetParent(parent, false);
            for (int x = 0; x < RoomWidth; x++)
                for (int z = -FloorNearOverhang; z < RoomDepth; z++)
                    PlaceFlat(floor.transform, Floor, x, z, $"floor_{x}_{z}");
        }

        private static void BuildWalls(Transform parent)
        {
            var walls = new GameObject("Walls");
            walls.transform.SetParent(parent, false);

            float backZ = RoomDepth - 0.5f;
            for (int x = 0; x < RoomWidth; x++)
            {
                for (int y = 0; y < WallHeight; y++)
                {
                    string tile = y == WallHeight - 1 ? WallTrim : Wall;
                    PlaceUpright(walls.transform, tile, x, backZ, y, $"wall_{x}_{y}");
                }
            }

            // Side walls, turned to face inward.
            for (int z = -FloorNearOverhang; z < RoomDepth; z++)
            {
                for (int y = 0; y < WallHeight; y++)
                {
                    GameObject left = PlaceUpright(walls.transform, Wall, -0.5f, z, y,
                                                   $"wallL_{z}_{y}");
                    if (left != null) left.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                    GameObject right = PlaceUpright(walls.transform, Wall, RoomWidth - 0.5f, z, y,
                                                    $"wallR_{z}_{y}");
                    if (right != null) right.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                }
            }

            PlaceUpright(walls.transform, Window, 3, backZ - 0.01f, 2, "Window_A");
            PlaceUpright(walls.transform, Window, 10, backZ - 0.01f, 2, "Window_B");
            PlaceUpright(walls.transform, Door, 7, backZ - 0.01f, 0, "Door_lower");
            PlaceUpright(walls.transform, Door, 7, backZ - 0.01f, 1, "Door_upper");
        }

        private static void BuildProps(Transform parent)
        {
            var props = new GameObject("Props");
            props.transform.SetParent(parent, false);

            // Rug stays flat on the floor, lifted a hair to avoid z-fighting.
            var rug = new GameObject("Rug");
            rug.transform.SetParent(props.transform, false);
            for (int x = 5; x <= 7; x++)
                for (int z = 3; z <= 5; z++)
                {
                    GameObject tile = PlaceFlat(rug.transform, RugC, x, z, $"rug_{x}_{z}");
                    if (tile != null)
                        tile.transform.localPosition += new Vector3(0f, 0.01f, 0f);
                }

            PlaceUpright(props.transform, Fireplace, 1, RoomDepth - 1.2f, 0, "Fireplace");
            PlaceUpright(props.transform, Bookshelf, 12, RoomDepth - 1.2f, 0, "Bookshelf");
            PlaceUpright(props.transform, Cabinet, 11, RoomDepth - 1.2f, 0, "Cabinet");
            PlaceUpright(props.transform, Desk, 6, 5f, 0, "Desk");
            PlaceUpright(props.transform, Chair, 6, 3.6f, 0, "Chair");
            PlaceUpright(props.transform, Mirror, 2, 2f, 0, "Mirror");
            PlaceUpright(props.transform, CandleTall, 9, 5f, 0, "Candle_Tall");
            PlaceUpright(props.transform, CandleShort, 4, 1.5f, 0, "Candle_Short");
            PlaceUpright(props.transform, Barrel, 12.5f, 1f, 0, "Barrel");
            PlaceUpright(props.transform, Crate, 13f, 2.2f, 0, "Crate");
        }

        private static void BuildLighting(Transform parent)
        {
            var lights = new GameObject("Lighting");
            lights.transform.SetParent(parent, false);

            var globalGo = new GameObject("Global Light 2D");
            globalGo.transform.SetParent(lights.transform, false);
            var global = globalGo.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = new Color(0.42f, 0.47f, 0.68f);
            global.intensity = 0.55f;

            AddPoint(lights.transform, "Light_Fireplace", new Vector3(1f, 1.2f, RoomDepth - 1.2f),
                     new Color(1f, 0.62f, 0.28f), 2.1f, 7f);
            AddPoint(lights.transform, "Light_CandleTall", new Vector3(9f, 1f, 5f),
                     new Color(1f, 0.78f, 0.45f), 1.5f, 4.5f);
            AddPoint(lights.transform, "Light_CandleShort", new Vector3(4f, 1f, 1.5f),
                     new Color(1f, 0.78f, 0.45f), 1.2f, 3.5f);
            AddPoint(lights.transform, "Light_WindowA", new Vector3(3f, 2.5f, RoomDepth - 1f),
                     new Color(0.62f, 0.78f, 1f), 1.1f, 5f);
            AddPoint(lights.transform, "Light_WindowB", new Vector3(10f, 2.5f, RoomDepth - 1f),
                     new Color(0.62f, 0.78f, 1f), 1.1f, 5f);
        }

        private static void AddPoint(Transform parent, string name, Vector3 pos,
                                     Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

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

            // Back, up and tilted down - the classic diorama framing.
            camGo.transform.localPosition = new Vector3(RoomWidth / 2f - 0.5f, 7.5f, -7f);
            camGo.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.06f, 0.09f);

            // Sprites now sit at different depths, so sort them by actual distance
            // from the camera rather than by sorting order.
            cam.transparencySortMode = TransparencySortMode.Perspective;

            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            CreateVolume(parent);
        }

        private static void CreateVolume(Transform parent)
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
