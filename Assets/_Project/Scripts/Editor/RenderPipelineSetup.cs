using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Moves the project from URP's 2D Renderer to the 3D (Forward+) renderer,
    /// which is what HD-2D actually requires.
    ///
    /// The 2D Renderer has no depth buffer. That one fact rules out depth of
    /// field, cast shadows and fog - the three things that make Octopath-style
    /// art read as a lit miniature rather than a flat picture. We had been
    /// building an HD-2D game on the one renderer that structurally cannot
    /// produce the HD-2D look, and the symptom was a room whose architecture
    /// read as 3D while every surface inside it read as flat.
    ///
    /// This is done through the Unity API rather than by editing the .asset
    /// YAML by hand: the renderer list is a serialized object reference, and a
    /// malformed edit fails silently at runtime rather than loudly at import.
    ///
    /// Safe to run more than once. It reports every change it makes.
    /// </summary>
    public static class RenderPipelineSetup
    {
        private const string RendererPath = "Assets/Settings/UniversalRenderer.asset";
        private const string MaterialPath = "Assets/_Project/Art/Shaders/HD2DSprite.mat";
        private const string ShaderName   = "PerfectPuzzle/HD2D Sprite";

        [MenuItem("Perfect Puzzle/Rendering/Switch to 3D Renderer (HD-2D)")]
        public static void SwitchTo3D()
        {
            UniversalRendererData renderer = EnsureRenderer();
            if (renderer == null) return;

            if (!EnsureSpriteMaterial()) return;

            int patched = 0;
            foreach (UniversalRenderPipelineAsset urp in FindPipelineAssets())
                if (PointAtRenderer(urp, renderer)) patched++;

            if (patched == 0)
            {
                Debug.LogError("[Rendering] Found no UniversalRenderPipelineAsset to patch. " +
                               "Check Project Settings > Graphics and Quality.");
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Rendering] Switched {patched} pipeline asset(s) to the 3D renderer. " +
                      "Now run Perfect Puzzle > Build All Scenes so the scenes are rebuilt " +
                      "with 3D lights and shadow-casting sprites.");
        }

        private static UniversalRendererData EnsureRenderer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (existing != null)
            {
                Configure(existing);
                EditorUtility.SetDirty(existing);
                Debug.Log($"[Rendering] Reusing {RendererPath}.");
                return existing;
            }

            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            if (data == null)
            {
                Debug.LogError("[Rendering] Could not create a UniversalRendererData.");
                return null;
            }

            Configure(data);
            Directory.CreateDirectory(Path.GetDirectoryName(RendererPath));
            AssetDatabase.CreateAsset(data, RendererPath);
            Debug.Log($"[Rendering] Created {RendererPath}.");
            return data;
        }

        private static void Configure(UniversalRendererData data)
        {
            var so = new SerializedObject(data);

            // Forward+ so the room can have more than a handful of lamps
            // affecting the same sprite. Classic Forward caps additional lights
            // per object at 8, and a lit diorama passes that quickly.
            Set(so, "m_RenderingMode", 2);

            // Depth priming off: it interacts badly with alpha-clipped sprites,
            // which is all of our characters and props.
            Set(so, "m_DepthPrimingMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Without this URP builds no effects pass at all, and says nothing.
            // Bloom, focus and vignette were set in every room from the day of
            // the move to 3D and not one of them ever ran.
            data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (data.postProcessData == null)
                Debug.LogError("[Rendering] URP's PostProcessData is missing, so no effect will run.");
            EditorUtility.SetDirty(data);
        }

        private static bool PointAtRenderer(UniversalRenderPipelineAsset urp,
                                            UniversalRendererData renderer)
        {
            var so = new SerializedObject(urp);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            if (list == null)
            {
                Debug.LogError($"[Rendering] {urp.name} has no m_RendererDataList; URP layout changed.");
                return false;
            }

            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            Set(so, "m_DefaultRendererIndex", 0);

            // Depth of field cannot run without a depth texture, and the whole
            // point of this migration was to get depth of field.
            Set(so, "m_RequireDepthTexture", true);
            Set(so, "m_RequireOpaqueTexture", true);

            // Shadows: the thing that puts a character on the floor rather than
            // in front of it.
            Set(so, "m_MainLightShadowsSupported", true);
            Set(so, "m_AdditionalLightShadowsSupported", true);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_MainLightRenderingMode", 1);          // per-pixel
            Set(so, "m_AdditionalLightsRenderingMode", 2);   // per-pixel

            // One room is about 11x8 units, so a long shadow distance just
            // wastes shadow-map resolution on empty space. Keeping it tight
            // makes the shadows we do have much crisper.
            Set(so, "m_ShadowDistance", 30f);
            Set(so, "m_MainLightShadowmapResolution", 2048);
            Set(so, "m_AdditionalLightsShadowmapResolution", 1024);
            Set(so, "m_ShadowCascadeCount", 1);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            Debug.Log($"[Rendering] Pointed {urp.name} at the 3D renderer.");
            return true;
        }

        /// <summary>
        /// Creates the one material every sprite in the game shares. Without it
        /// SpriteRenderers fall back to an unlit material and take no part in
        /// lighting at all.
        /// </summary>
        private static bool EnsureSpriteMaterial()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[Rendering] Shader '{ShaderName}' not found. It should be at " +
                               "Assets/_Project/Art/Shaders/HD2DSprite.shader - let it compile first, " +
                               "then run this again.");
                return false;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
                AssetDatabase.CreateAsset(mat, MaterialPath);
                Debug.Log($"[Rendering] Created {MaterialPath}.");
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_NormalLean", 0.45f);
            mat.SetFloat("_MinLight", 0.18f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return true;
        }

        /// <summary>The shared sprite material, for the scene builders.</summary>
        public static Material SpriteMaterial =>
            AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

        // ---------- helpers ----------

        private static System.Collections.Generic.List<UniversalRenderPipelineAsset>
            FindPipelineAssets()
        {
            var found = new System.Collections.Generic.List<UniversalRenderPipelineAsset>();

            void Consider(RenderPipelineAsset a)
            {
                if (a is UniversalRenderPipelineAsset u && !found.Contains(u)) found.Add(u);
            }

            Consider(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                Consider(QualitySettings.GetRenderPipelineAssetAt(i));

            // Catch any that are in the project but not currently assigned, so
            // switching quality level later does not silently revert to 2D.
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
                Consider(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                    AssetDatabase.GUIDToAssetPath(guid)));

            return found;
        }

        private static void Set(SerializedObject so, string prop, int value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.intValue = value;
            else Debug.LogWarning($"[Rendering] No property '{prop}' on {so.targetObject.name}.");
        }

        private static void Set(SerializedObject so, string prop, float value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.floatValue = value;
            else Debug.LogWarning($"[Rendering] No property '{prop}' on {so.targetObject.name}.");
        }

        private static void Set(SerializedObject so, string prop, bool value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.boolValue = value;
            else Debug.LogWarning($"[Rendering] No property '{prop}' on {so.targetObject.name}.");
        }
    }
}
