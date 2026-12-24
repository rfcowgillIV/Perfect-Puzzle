using System;
using System.Linq;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Place = PerfectPuzzle.Runtime.House.Place;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// What New Year's Eve has that Christmas morning doesn't: Freddie coming
    /// along with a lantern, a question with more than one answer, a circle of
    /// stones, and the clock.
    ///
    /// The places come out of Tools/gen_woods_kit.py. Everything here is
    /// hung on a room HouseSceneBuilder has already made.
    /// </summary>
    public static partial class CaseSceneBuilder
    {
        private static void NewYearsEve(GameObject root, HouseRoom room, Place place, Camera cam)
        {
            var chapter = root.AddComponent<NewYear>();
            chapter.room = room;
            chapter.marks = Array.Empty<GameObject>();
            room.chapter = chapter;
            if (!House.IsLate(place)) return;            // the garden only has the present

            chapter.freddie = room.freddie = WithTheLantern(root.transform, place);
            chapter.hourSound = AudioKit.LoadClip("sfx_hour");
            chapter.owlSound = AudioKit.LoadClip("sfx_owl");
            chapter.stoneSound = AudioKit.LoadClip("sfx_stone");

            Transform furniture = root.transform.Find("Room");
            if (place == Place.Ring)
            {
                // All twelve of them, all of the time. It is a clock face, and it wants looking at like one.
                room.follow.minXZ = new Vector2(4.8f, -6.7f);
                room.follow.maxXZ = new Vector2(5.2f, -6.3f);
                chapter.marks = WoodsText.Wanted.Select(h => furniture.Find($"Mark_{(h == 0 ? 12 : h)}")?.gameObject).ToArray();
                chapter.needleDoor = furniture.Find("door_needle");
                Transform hand = furniture.Find("Shadow_hand");
                var shadow = hand.gameObject.AddComponent<ShadowHand>();
                shadow.lantern = chapter.freddie.glow.transform;
                hand.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (chapter.marks.Any(m => m == null) || chapter.needleDoor == null) Debug.LogError("Woods: the ring has a stone missing.");
            }
            if (place == Place.Clock) chapter.midnight = TheClock(root, cam, room);
        }

        private static Companion WithTheLantern(Transform root, Place place)
        {
            NpcController n = BuildNpc(root, FreddieAt(6f, 1f), null, place.ToString());
            if (n == null) return null;
            n.tagsAlong = true;
            // His own light is the lantern, and his own shadow would fall on whatever he is trying to show you.
            UnityEngine.Object.DestroyImmediate(n.transform.Find("PresenceLight").gameObject);
            n.spriteRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            n.spriteRenderer.sharedMaterial = ByLanternLight();

            var c = n.gameObject.AddComponent<Companion>();
            c.spriteRenderer = n.spriteRenderer;

            var lamp = new GameObject("Lantern");
            lamp.transform.SetParent(n.transform, false);
            lamp.transform.localPosition = new Vector3(0.36f, -0.04f, -0.06f);
            lamp.transform.localScale = Vector3.one * 0.8f;
            var sr = lamp.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_lantern.png");
            if (sr.sprite == null) Debug.LogError("Woods: cast_fx_lantern.png is missing. Run Tools/gen_woods_kit.py.");
            Dress(sr, false);
            sr.sharedMaterial = n.spriteRenderer.sharedMaterial;
            c.lantern = lamp.transform;
            c.halo = RoomKit.AddHalo(n.transform, $"{Rooms}HouseWoods", 0.85f);

            var go = new GameObject("LanternLight");
            go.transform.SetParent(n.transform, false);
            go.transform.localPosition = Companion.Held;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.38f);
            light.intensity = place == Place.Clock ? 0.55f : place == Place.Ring ? 1.5f : 1.3f;
            light.range = place == Place.Ring ? 8f : 7f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = place == Place.Ring ? 0.92f : 0.75f;
            light.shadowNormalBias = 0.2f;
            c.glow = light;
            return c;
        }

        /// <summary>The same as everybody's, except that a lantern a foot from his nose doesn't turn him into one.</summary>
        private static Material ByLanternLight()
        {
            const string Path = Rooms + "HouseWoods/Materials/by_lantern_light.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (mat == null)
            {
                mat = new Material(RenderPipelineSetup.SpriteMaterial);
                AssetDatabase.CreateAsset(mat, Path);
            }
            if (!mat.HasProperty("_Cap")) Debug.LogError("Woods: the sprite shader has no _Cap.");
            mat.SetFloat("_Cap", 1.12f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Everything that goes round. The hands and the pendulum are drawn
        /// where they hang, so each gets a pin put through it to turn about.
        /// </summary>
        private static Midnight TheClock(GameObject root, Camera cam, HouseRoom room)
        {
            Transform furniture = root.transform.Find("Room");
            Transform Pinned(string piece, Vector3 at)
            {
                Transform what = furniture.Find(piece);
                if (what == null) { Debug.LogError($"Woods: the clock has no {piece}."); return new GameObject(piece).transform; }
                var pin = new GameObject($"Pin_{piece}").transform;
                pin.SetParent(furniture, false);
                pin.localPosition = at;
                what.SetParent(pin, true);
                return pin;
            }

            var m = root.AddComponent<Midnight>();
            m.hour = Pinned("Hand_hour", new Vector3(5f, 2.12f, 7.10f));
            m.minute = Pinned("Hand_minute", new Vector3(5f, 2.12f, 7.05f));
            m.pendulum = Pinned("door_pendulum", new Vector3(8.55f, 3.66f, 6.02f));
            m.tolling = Pinned("door_bell", new Vector3(5f, 5.58f, 6.62f));
            m.moonbeam = root.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name == "MoonShaft")?.gameObject;
            m.wheels = root.GetComponentsInChildren<TurningWheel>();
            if (m.wheels.Length < 7) Debug.LogError($"Woods: only {m.wheels.Length} wheels in the clock.");
            m.glass = root.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name == "glass_kit");
            m.face = root.GetComponentsInChildren<Light>().FirstOrDefault(l => l.name == "Light_Face");
            if (m.glass == null || m.face == null) Debug.LogError("Woods: the clock has no face.");
            m.middle = new Vector3(5f, 2.12f, 7.265f);
            m.sparks = Rockets(root.transform);
            m.tick = AudioKit.LoadClip("sfx_tick");
            m.bell = AudioKit.LoadClip("sfx_bell");
            m.ratchet = AudioKit.LoadClip("sfx_ratchet");
            m.bangs = new[] { AudioKit.LoadClip("sfx_firework_1"), AudioKit.LoadClip("sfx_firework_2") };

            // Lower down and further back than anywhere else, because there is
            // something nearly four units across on the far wall and it is the point.
            cam.transform.localPosition = new Vector3(5f, 6.2f, -7.8f);
            cam.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            CameraFollow follow = room.follow;
            follow.offset = new Vector3(0f, 6.2f, -9.6f);
            follow.minXZ = new Vector2(4.1f, -7.9f);
            follow.maxXZ = new Vector2(5.9f, -7.3f);
            return m;
        }

        private static ParticleSystem Rockets(Transform root)
        {
            var go = new GameObject("Rockets");
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.maxParticles = 1200;
            main.gravityModifier = 0.035f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;                   // Midnight says when
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.6f;
            drag.multiplyDragByParticleSize = false;
            drag.multiplyDragByParticleVelocity = false;
            drag.limit = 100f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = DustMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static ChoicePanel Choices(GameObject root, Transform canvas, PlayerController player, Font font, Color warm)
        {
            RectTransform panel = UiKit.MakePanel(canvas, "Choices", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                  new Vector2(0f, -130f), new Vector2(680f, 520f), new Color(0.10f, 0.07f, 0.07f, 0.95f));
            panel.pivot = new Vector2(0.5f, 0.5f);
            UiKit.AddFrame(panel);
            panel.gameObject.AddComponent<FitToCanvas>();

            var c = root.AddComponent<ChoicePanel>();
            c.player = player;
            c.panel = panel.gameObject;
            c.question = Headline(panel, "Question", "", 48, Vector2.zero, HouseInk);
            c.question.rectTransform.sizeDelta = new Vector2(620f, 64f);
            c.answers = Enumerable.Range(0, 6)
                .Select(i => SmallButton(panel, $"Answer_{i}", "", font, Vector2.zero, new Vector2(560f, 62f), warm)).ToArray();
            return c;
        }
    }
}
