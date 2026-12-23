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
    /// bright". This builds the scenes, photographs them and stops. It does
    /// need a graphics device, so it runs without -nographics.
    /// </summary>
    public static class LookShots
    {
        private const string Out = "Builds/Look";

        /// <summary>Every rebuilt room, from where a player sees it.</summary>
        public static void Rooms()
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
                Directory.CreateDirectory(Out);

                CaseSceneBuilder.AuthorAndBuildCase1(); Room(1);
                CaseSceneBuilder.AuthorAndBuildCase2(); Room(2);
                CaseSceneBuilder.AuthorAndBuildCase3(); Room(3);
                CaseSceneBuilder.AuthorAndBuildCase4(); Room(4);
                CaseSceneBuilder.AuthorAndBuildCase5(); Room(5);
                Case06Authoring.Author(); Case06SceneBuilder.Build(); Room(6);
                Title();
                HomeSceneBuilder.BuildPrologue(); InScene("prologue", "Prologue");
                HomeSceneBuilder.Build(); InScene("home", "Home");
                MenuSceneBuilder.BuildEpilogue(); Card();
                CaseSceneBuilder.BuildHouse();
                foreach (string room in GameFlow.HouseScenes) InScene(room.ToLowerInvariant(), room);
            }
            catch (System.Exception e) { failed = true; Debug.LogError($"[CI] {e}"); }
            finally { Application.logMessageReceived -= Watch; }

            Debug.Log($"[CI] Look shots {(failed ? "finished WITH ERRORS" : "done")}.");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private static void Card()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Epilogue.unity");
            Camera cam = Camera.main;
            Picture("card", cam, 1600, 900, 34f);
            Picture("card_phone", cam, 860, 1864, 34f);
        }

        private static void Room(int number) => InScene($"case{number}", $"Case0{number}_Playable");

        private static void InScene(string name, string scene)
        {
            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{scene}.unity");

            // Which frame a flipbook shows is worked out while playing, so in a
            // still the whole strip would be in the fireplace.
            foreach (FlipbookStrip strip in Object.FindObjectsByType<FlipbookStrip>(FindObjectsSortMode.None))
                strip.Show(2);

            Shoot($"{name}_wide", 1600, 900, new Vector3(5f, 7f, -6.5f));
            ReportFinish();
            Shoot($"{name}_back", 1600, 900, new Vector3(5f, 7f, -3.5f));
            Shoot($"{name}_left", 1600, 900, new Vector3(2f, 7f, -4.5f));
            Shoot($"{name}_right", 1600, 900, new Vector3(8f, 7f, -4.5f));
            Shoot($"{name}_phone", 860, 1864, new Vector3(5f, 7f, -6.5f));
        }

        /// <summary>The title from every place it is seen from, shut and open.</summary>
        private static void Title()
        {
            MenuSceneBuilder.BuildTitle();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Title.unity");
            var house = Object.FindFirstObjectByType<MansionTitle>();
            if (house == null) { Debug.LogError("[CI] The title has no mansion."); return; }

            var lit = new float[house.rooms.Length];
            for (int i = 0; i < lit.Length; i++) { lit[i] = house.rooms[i].intensity; house.rooms[i].intensity = 0f; }
            for (int i = 0; i < house.tour.Length; i++) View($"title_{i}", house, house.tour[i], 1600, 900);
            View("title_phone", house, house.tour[0], 860, 1864);

            for (int i = 0; i < lit.Length; i++) house.rooms[i].intensity = lit[i];
            house.doorLeft.localRotation = Quaternion.Euler(0f, house.doorAngle, 0f);
            house.doorRight.localRotation = Quaternion.Euler(0f, -house.doorAngle, 0f);
            house.doorGlass.localRotation = Quaternion.Euler(0f, house.doorAngle * 0.9f, 0f);
            foreach (Transform door in new[] { house.doorLeft, house.doorRight }) door.Find("Halos").gameObject.SetActive(false);
            View("title_open", house, house.opened, 1600, 900);
        }

        private static void View(string name, MansionTitle house, MansionTitle.View v, int width, int height)
        {
            house.cam.transform.position = v.from;
            house.cam.transform.LookAt(v.lookFrom);
            Picture(name, house.cam, width, height, v.fieldOfView);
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

            cam.transform.localPosition = from;
            Picture(name, cam, width, height, 34f);
        }

        private static void Picture(string name, Camera cam, int width, int height, float fov)
        {
            // The same widening CameraFraming does while playing.
            float narrow = Mathf.Min(1f, width / (float)height / (16f / 9f));
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            cam.fieldOfView = Mathf.Min(70f, 2f * Mathf.Atan(half / narrow) * Mathf.Rad2Deg);

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.Render();
            cam.Render();   // the first frame after opening a scene can miss its shadows
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            File.WriteAllBytes($"{Out}/{name}.png", picture.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
            Debug.Log($"[CI] Shot {name}.");
        }
    }
}
