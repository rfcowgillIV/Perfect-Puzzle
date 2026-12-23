using System.IO;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Photographs a room without building the game.
    ///
    /// A web build is most of half an hour, and nearly all of that is spent
    /// making something playable when the only question was "is the lamp too
    /// bright". This builds one scene, takes five pictures and stops. It does
    /// need a graphics device, so it runs without -nographics.
    /// </summary>
    public static class LookShots
    {
        private const string Out = "Builds/Look";

        public static void Case1()
        {
            bool failed = false;
            void Watch(string message, string stack, LogType type)
            {
                if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
                failed = true;
            }

            Application.logMessageReceived += Watch;
            try
            {
                Debug.Log($"[CI] Graphics: {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}.");
                CaseSceneBuilder.AuthorAndBuildCase1();
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Case01_Playable.unity");
                Directory.CreateDirectory(Out);

                // Which frame a flipbook shows is worked out while playing, so
                // in a still the whole strip would be in the fireplace.
                foreach (FlipbookStrip strip in Object.FindObjectsByType<FlipbookStrip>(FindObjectsSortMode.None))
                    strip.Show(2);

                Shoot("wide", 1600, 900, new Vector3(5f, 7f, -6.5f));
                ReportFinish();
                Shoot("desk", 1600, 900, new Vector3(5f, 7f, -3.5f));
                Shoot("window", 1600, 900, new Vector3(2f, 7f, -3.5f));
                Shoot("fire", 1600, 900, new Vector3(8f, 7f, -3.5f));
                Shoot("phone", 860, 1864, new Vector3(5f, 7f, -6.5f));

                // Two others to choose between, for one build instead of three.
                Try("alt_brighter", TonemappingMode.Neutral, 0.55f, 14f, 1.8f);
                Try("alt_film", TonemappingMode.ACES, 1.15f, -8f, 1.3f);
            }
            catch (System.Exception e) { failed = true; Debug.LogError($"[CI] {e}"); }
            finally { Application.logMessageReceived -= Watch; }

            Debug.Log($"[CI] Look shots {(failed ? "finished WITH ERRORS" : "done")}.");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private static void Try(string name, TonemappingMode mode, float exposure, float contrast, float glow)
        {
            VolumeProfile p = Object.FindFirstObjectByType<Volume>().sharedProfile;
            if (p.TryGet(out Tonemapping tone)) tone.mode.Override(mode);
            if (p.TryGet(out ColorAdjustments grade)) { grade.postExposure.Override(exposure); grade.contrast.Override(contrast); }
            if (p.TryGet(out Bloom bloom)) bloom.intensity.Override(glow);
            Shoot(name, 1600, 900, new Vector3(5f, 7f, -4.5f));
        }

        /// <summary>
        /// Says whether the finish reached the picture. The first two sets of
        /// stills had bloom set and no bloom in them, and nothing said so.
        /// </summary>
        private static void ReportFinish()
        {
            var volume = Object.FindFirstObjectByType<Volume>();
            VolumeProfile profile = volume != null ? volume.sharedProfile : null;
            int lost = 0, held = 0;
            if (profile != null)
                foreach (VolumeComponent c in profile.components) { if (c == null) lost++; else held++; }

            var bloom = VolumeManager.instance.stack?.GetComponent<Bloom>();
            bool on = Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing;
            Debug.Log($"[CI] Finish reaching the camera: volume {(volume != null)}, profile {(profile != null)}, " +
                      $"{held} effects held, {lost} lost, camera effects {(on ? "on" : "OFF")}, " +
                      $"bloom in force {(bloom != null ? bloom.intensity.value : -1f):0.00}.");
        }

        private static void Shoot(string name, int width, int height, Vector3 from)
        {
            Camera cam = Camera.main;
            if (cam == null) { Debug.LogError("[CI] No camera to photograph with."); return; }

            // The same widening CameraFraming does while playing.
            float narrow = Mathf.Min(1f, width / (float)height / (16f / 9f));
            float half = Mathf.Tan(34f * 0.5f * Mathf.Deg2Rad);
            cam.fieldOfView = Mathf.Min(70f, 2f * Mathf.Atan(half / narrow) * Mathf.Rad2Deg);
            cam.transform.localPosition = from;

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.Render();
            cam.Render();   // the first frame after opening a scene can miss its shadows
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            File.WriteAllBytes($"{Out}/case1_{name}.png", picture.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
            Debug.Log($"[CI] Shot case1_{name}.");
        }
    }
}
