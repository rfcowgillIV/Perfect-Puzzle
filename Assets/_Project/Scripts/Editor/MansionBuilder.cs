using System.Collections.Generic;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// The house on the title screen: geometry from Tools/gen_mansion_kit.py,
    /// lights, snow, everybody at home, and the places it is seen from.
    /// </summary>
    public static class MansionBuilder
    {
        private const string Folder = "Assets/_Project/Art/Rooms/Mansion";
        private const string ProfilePath = "Assets/_Project/Scenes/Title_PostProcess.asset";
        private const float Upstairs = 2.15f;

        public static MansionTitle Build(Transform root)
        {
            var house = new GameObject("Mansion").transform;
            house.SetParent(root, false);
            var grounds = new GameObject("Grounds").transform;
            grounds.SetParent(root, false);
            if (!RoomKit.Build(house, grounds, Folder, "mansion")) return null;

            var title = root.gameObject.AddComponent<MansionTitle>();
            title.doorLeft = house.Find("door_left");
            title.doorRight = house.Find("door_right");
            title.doorGlass = house.Find("door_glass");
            if (title.doorLeft == null || title.doorRight == null)
                Debug.LogError("Mansion: the front of the house has no hinges.");

            title.hourHand = Hand(house, "clockhand_hour");
            title.minuteHand = Hand(house, "clockhand_minute");

            title.rooms = Lights(root);
            Cast(root);
            Snow(root);
            title.cam = MakeCamera(root);

            title.tour = new[]
            {
                View(new Vector3(-0.8f, 2.6f, -21.5f), new Vector3(0.8f, 3.3f, -19.8f), new Vector3(-0.3f, 3.6f, 0f), new Vector3(-0.3f, 3.8f, 0f), 36f, 13f),
                View(new Vector3(0.1f, 0.35f, -16.4f), new Vector3(0.2f, 0.75f, -14.2f), new Vector3(0f, 3.2f, 0f), new Vector3(0f, 3.8f, 0f), 46f, 10f),
                View(new Vector3(6.6f, 1.2f, -10.4f), new Vector3(5.0f, 1.1f, -10.2f), new Vector3(2.4f, 2.5f, 0f), new Vector3(1.6f, 2.7f, 0f), 42f, 10f),
                View(new Vector3(-3.4f, 8.2f, -8.8f), new Vector3(-2.0f, 8.9f, -8.0f), new Vector3(0.2f, 6.6f, 0f), new Vector3(0.4f, 7.2f, 0f), 40f, 10f),
                View(new Vector3(-7.4f, 1.5f, -6.6f), new Vector3(-6.4f, 1.6f, -6.8f), new Vector3(-6.4f, 1.0f, 0f), new Vector3(-4.4f, 1.8f, 0f), 42f, 10f),
            };
            title.opened = View(new Vector3(-0.7f, 3.9f, -17.0f), new Vector3(0f, 1.1f, -4.6f),
                                new Vector3(-0.7f, 3.15f, 0f), new Vector3(0f, 0.75f, 0f), 38f, 1f);
            return title;
        }

        /// <summary>A pin through the middle of the clock, for it to turn about.</summary>
        private static Transform Hand(Transform house, string name)
        {
            Transform hand = house.Find(name);
            if (hand == null) { Debug.LogError($"Mansion: the clock has no {name}."); return null; }
            var pin = new GameObject($"Pin_{name}").transform;
            pin.SetParent(house, false);
            pin.localPosition = new Vector3(0f, 6.46f, hand.localPosition.z);
            hand.SetParent(pin, true);
            return pin;
        }

        private static MansionTitle.View View(Vector3 a, Vector3 b, Vector3 la, Vector3 lb, float fov, float s) =>
            new MansionTitle.View { from = a, to = b, lookFrom = la, lookTo = lb, fieldOfView = fov, seconds = s };

        /// <summary>
        /// Sixteen lamps is the most the web renderer will draw at once, so
        /// the two pairs nearest the gate make do with their halos.
        /// </summary>
        private static Light[] Lights(Transform root)
        {
            var holder = new GameObject("Lighting").transform;
            holder.SetParent(root, false);

            var moon = new GameObject("Light_Moon").AddComponent<Light>();
            moon.transform.SetParent(holder, false);
            moon.transform.rotation = Quaternion.LookRotation(new Vector3(-0.45f, -0.72f, 0.55f));
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.70f, 1f);
            moon.intensity = 0.95f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.38f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.27f, 0.33f, 0.51f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.28f, 0.40f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.10f, 0.16f, 0.32f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 52f;

            // In the order they are played: study, stone hall, greenhouse,
            // backstage, workshop, lecture room, and home last.
            var rooms = new[]
            {
                Lamp(holder, "Room_Study", 3.4f, 1.45f, -0.25f, new Color(1f, 0.68f, 0.38f), 2.6f, 3.4f),
                Lamp(holder, "Room_Hall", -3.4f, 1.45f, -0.25f, new Color(1f, 0.74f, 0.46f), 2.3f, 3.4f),
                Lamp(holder, "Room_Greenhouse", -7.16f, 1.5f, -0.2f, new Color(0.80f, 1f, 0.66f), 2.6f, 4f),
                Lamp(holder, "Room_Backstage", -3.4f, Upstairs + 1.45f, -0.25f, new Color(1f, 0.60f, 0.34f), 2.3f, 3.4f),
                Lamp(holder, "Room_Workshop", 3.4f, Upstairs + 1.45f, -0.25f, new Color(1f, 0.60f, 0.28f), 2.5f, 3.4f),
                Lamp(holder, "Room_Lecture", 0f, Upstairs + 1.45f, -0.25f, new Color(0.74f, 0.82f, 1f), 2.2f, 3.4f),
                Lamp(holder, "Room_Home", 0f, 1.45f, -0.25f, new Color(1f, 0.64f, 0.34f), 2.8f, 3.4f),
            };

            foreach (int side in new[] { -1, 1 })
            {
                Lamp(holder, $"Porch_{side}", side * 0.8f, 1.6f, -2.0f, new Color(1f, 0.72f, 0.38f), 1.1f, 3.4f);
                Lamp(holder, $"Windows_{side}", side * 3.4f, 1.2f, -3.0f, new Color(1f, 0.70f, 0.36f), 1.1f, 3.6f);
                Lamp(holder, $"Drive_{side}", side * 2.9f, 1.75f, -3.4f, new Color(1f, 0.74f, 0.42f), 0.8f, 4.5f);
                Lamp(holder, $"Circle_{side}", side * 1.35f, 1.75f, -8.3f, new Color(1f, 0.74f, 0.42f), 0.8f, 4.5f);
            }
            return rooms;
        }

        private static Light Lamp(Transform parent, string name, float x, float y, float z, Color c, float power, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = new Vector3(x, y, z);
            light.type = LightType.Point;
            light.color = c;
            light.intensity = power;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void Cast(Transform root)
        {
            var holder = new GameObject("Everybody").transform;
            holder.SetParent(root, false);
            Stand(holder, "gola", 3.9f, 0f, -0.75f);
            Stand(holder, "captain", -3.0f, 0f, -0.55f);
            Stand(holder, "clue", -7.6f, 0f, -0.35f);
            Stand(holder, "clue_ette", -6.7f, 0f, -0.35f);
            Stand(holder, "misdirection", -3.35f, Upstairs, 0.1f);
            Stand(holder, "dial", 3.0f, Upstairs, 0.05f);
            Stand(holder, "aha", 0.42f, Upstairs, 0.35f);
            Stand(holder, "partner", -0.25f, 0f, -0.85f);
            Stand(holder, "ollie", 0.38f, 0f, -0.95f, 0.5f);
            Stand(holder, "rufus", 0.72f, 0f, -0.8f, 0.5f);
            Stand(holder, "detective", 0f, -0.42f, -8.6f, 0.72f, 3);   // his back to us, looking at it too
        }

        private static void Stand(Transform parent, string who, float x, float y, float z, float scale = 0.62f, int row = 0)
        {
            // The redrawn cast where there is one, the small sheet until then.
            float feet = 0.5f;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Rooms/Cast/cast_{who}_{row}_0.png");
            if (sprite == null)
            {
                int at = 0;
                foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath($"Assets/_Project/Art/Characters/{who}_walk.png"))
                    if (o is Sprite s && at++ == row * 4) { sprite = s; break; }
            }
            if (sprite == null) { Debug.LogError($"Mansion: nobody called {who} to stand in it."); return; }

            var go = new GameObject(who);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y + feet * scale + 0.01f, z);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = RenderPipelineSetup.SpriteMaterial;
            sr.shadowCastingMode = ShadowCastingMode.TwoSided;
            sr.receiveShadows = true;
        }

        // In front of the house and not over it, or it falls through the
        // bedrooms when the front comes off.
        private static void Snow(Transform root) => Snow(root, new Vector3(0f, 11f, -9.6f), new Vector3(30f, 14f, 0.1f));

        public static void Snow(Transform root, Vector3 from, Vector3 over)
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = from;
            var ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 13f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new Color(0.86f, 0.92f, 1f, 0.8f);
            main.maxParticles = 900;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 65f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = over;
            shape.rotation = new Vector3(90f, 0f, 0f);     // straight down
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.28f;
            noise.frequency = 0.18f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = CaseSceneBuilder.DustMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Camera MakeCamera(Transform root)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 3f, -20.5f);
            go.transform.LookAt(new Vector3(-0.3f, 3.75f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.09f, 0.20f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            go.AddComponent<AudioListener>();

            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            CaseSceneBuilder.Finish(profile, new CaseSceneBuilder.Grade
            {
                Exposure = 0.42f, Contrast = 6f, Saturation = 6f, Bloom = 1.5f, BloomThreshold = 0.85f, Vignette = 0.30f
            });
            CaseSceneBuilder.Keep(profile, "Title");
            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return cam;
        }
    }
}
