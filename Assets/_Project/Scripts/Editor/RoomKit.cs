using System;
using System.Collections.Generic;
using System.IO;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds a room out of the geometry a Tools/gen_*_kit.py script baked.
    ///
    /// It makes no decisions. Every position, texture coordinate and shade of
    /// occlusion was worked out in Python and written down; this turns the
    /// numbers into meshes. That is what lets the same room be looked at in a
    /// browser in two seconds and trusted to be the same room here.
    /// </summary>
    public static class RoomKit
    {
        [Serializable] private class Kit { public Tex[] textures; public Group[] groups; public Halo[] halos; public Look look; }
        [Serializable] private class Halo { public string g; public float x, y, z, r; }
        [Serializable] private class Tex { public string name; public int w, h; public bool normal, cutout; public float emit; }
        [Serializable] private class Group { public string name; public float x, z; public Sub[] subs; public Solid[] solids; }
        [Serializable] private class Sub { public string tex; public float[] v, uv, ao, n; }
        [Serializable] private class Solid { public float x, y, z, w, h, d; }

        /// <summary>
        /// How a room is lit and what moves in it, for kits that carry their
        /// own. Written by look() in Tools/case_kit.py.
        /// </summary>
        [Serializable] public class Look
        {
            public float[] sky, equator, ground, fog, key, keyEuler, bg, shadowTint, lightTint;
            public float fogFrom, fogTo, keyPower, keyShadow;
            public float exposure, contrast, saturation, bloom, threshold, vignette;
            public LampSpec[] lamps; public Strip[] strips; public Beam[] shafts, pools; public Spark[] sparks; public Spin[] spins;
        }
        [Serializable] public class LampSpec { public string name, mood; public float x, y, z, r, g, b, power, reach; public bool shadows; }
        [Serializable] public class Strip { public string tex; public float x, y, z, w, h, fps; public int frames; }
        [Serializable] public class Beam { public float r, g, b, power; public float[] p; public int across, down; }
        [Serializable] public class Spark { public float x, y, z; }
        [Serializable] public class Spin { public string name; public float x, y, z, speed; }

        private const string SurfaceShader = "PerfectPuzzle/HD2D Surface";

        public static Look ReadLook(string folder, string kitName)
        {
            string jsonPath = $"{folder}/{kitName}_kit.json";
            Look look = File.Exists(jsonPath) ? JsonUtility.FromJson<Kit>(File.ReadAllText(jsonPath)).look : null;
            if (look?.lamps == null || look.lamps.Length == 0)
            {
                Debug.LogError($"Room kit: {jsonPath} has no lighting in it. Run Tools/gen_case_rooms.py.");
                return null;
            }
            return look;
        }

        /// <summary>What every piece in a room is called.</summary>
        public static string[] Names(string folder, string kitName)
        {
            string jsonPath = $"{folder}/{kitName}_kit.json";
            return File.Exists(jsonPath)
                ? Array.ConvertAll(JsonUtility.FromJson<Kit>(File.ReadAllText(jsonPath)).groups, g => g.name)
                : Array.Empty<string>();
        }

        /// <summary>Everything in a room that is light or weather rather than furniture.</summary>
        public static void AddWeather(Transform shell, string folder, string kitName, Look look, Material sparks)
        {
            Vector3[] Corners(float[] p) => new[]
            {
                new Vector3(p[0], p[1], p[2]), new Vector3(p[3], p[4], p[5]),
                new Vector3(p[6], p[7], p[8]), new Vector3(p[9], p[10], p[11])
            };

            foreach (Strip s in look.strips)
                AddStrip(shell, folder, s.tex, new Vector3(s.x, s.y, s.z), new Vector2(s.w, s.h), s.frames, s.fps);
            for (int i = 0; i < look.shafts.Length; i++)
                AddShaft(shell, folder, new Color(look.shafts[i].r, look.shafts[i].g, look.shafts[i].b),
                         look.shafts[i].power, Corners(look.shafts[i].p), $"{kitName}_shaft{i}");
            for (int i = 0; i < look.pools.Length; i++)
                AddMoonPool(shell, folder, new Color(look.pools[i].r, look.pools[i].g, look.pools[i].b), look.pools[i].power,
                            Corners(look.pools[i].p), look.pools[i].across, look.pools[i].down, $"{kitName}_pool{i}");
            foreach (Spark s in look.sparks) AddSparks(shell, new Vector3(s.x, s.y, s.z), sparks);
        }

        /// <summary>
        /// Furniture goes into <paramref name="room"/>, which assembles itself
        /// when the case opens. The floor, walls and rug go into
        /// <paramref name="shell"/> and are simply there: they are one mesh
        /// each now, and a floor that grows out of its own corner is not a
        /// stage being set.
        /// </summary>
        public static bool Build(Transform room, Transform shell, string folder, string kitName)
        {
            string jsonPath = $"{folder}/{kitName}_kit.json";
            if (!File.Exists(jsonPath))
            {
                Debug.LogError($"Room kit: {jsonPath} is missing. Run Tools/gen_{kitName}_kit.py.");
                return false;
            }

            var kit = JsonUtility.FromJson<Kit>(File.ReadAllText(jsonPath));
            Dictionary<string, Material> materials = Materials(kit, folder);
            if (materials == null) return false;

            string meshPath = $"{folder}/{kitName}_meshes.asset";
            AssetDatabase.DeleteAsset(meshPath);
            bool first = true;
            int solids = 0, triangles = 0;

            foreach (Group g in kit.groups)
            {
                bool isShell = g.name.EndsWith("_kit") || g.name.StartsWith("wall_");

                // A wheel turns about its own middle, so its mesh is moved down
                // to be centred there and its object is moved up to match.
                Spin spin = g.name.StartsWith("spin_") && kit.look?.spins != null
                    ? Array.Find(kit.look.spins, w => w.name == g.name) : null;
                Mesh mesh = MeshFor(g, spin?.y ?? 0f);
                if (first) AssetDatabase.CreateAsset(mesh, meshPath);
                else AssetDatabase.AddObjectToAsset(mesh, meshPath);
                first = false;
                triangles += (int)(mesh.vertexCount / 2);

                var go = new GameObject(g.name);
                go.transform.SetParent(isShell || spin != null ? shell : room, false);
                go.transform.localPosition = new Vector3(g.x, spin?.y ?? 0f, g.z);
                if (spin != null)
                {
                    // Wheels on the machine arrive with the machine.
                    if (!g.name.StartsWith("spin_wall_")) go.transform.SetParent(room.Find("Machine"), true);
                    go.AddComponent<TurningWheel>().degreesPerSecond = spin.speed;
                }
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = Array.ConvertAll(g.subs, s => materials[s.tex]);
                r.receiveShadows = true;
                r.shadowCastingMode = g.name.EndsWith("_kit")
                    ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;

                foreach (Solid s in g.solids ?? Array.Empty<Solid>())
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(s.x - g.x, s.y, s.z - g.z);
                    box.size = new Vector3(s.w, s.h, s.d);
                    solids++;
                }
            }

            // A lamp on something that moves has to take its glow along. Pieces
            // called door_ are the ones that do.
            Halo[] all = kit.halos ?? Array.Empty<Halo>();
            AddHalos(shell, folder, Array.FindAll(all, h => !h.g.StartsWith("door_")));
            foreach (Group g in kit.groups)
            {
                if (!g.name.StartsWith("door_")) continue;
                Halo[] own = Array.FindAll(all, h => h.g == g.name);
                foreach (Halo h in own) { h.x -= g.x; h.z -= g.z; }
                AddHalos(room.Find(g.name), folder, own);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CI] Room kit: {kitName} built, {kit.groups.Length} pieces, " +
                      $"{triangles} triangles, {solids} solid.");
            return true;
        }

        private static Mesh MeshFor(Group g, float drop)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>();
            var uv = new List<Vector2>(); var c = new List<Color>();
            var tris = new List<int[]>();

            foreach (Sub s in g.subs)
            {
                int start = v.Count, count = s.ao.Length;
                for (int i = 0; i < count; i++)
                {
                    v.Add(new Vector3(s.v[i * 3], s.v[i * 3 + 1] - drop, s.v[i * 3 + 2]));
                    n.Add(new Vector3(s.n[i * 3], s.n[i * 3 + 1], s.n[i * 3 + 2]));
                    uv.Add(new Vector2(s.uv[i * 2], s.uv[i * 2 + 1]));
                    c.Add(new Color(s.ao[i], s.ao[i], s.ao[i], 1f));
                }

                // Four corners to a face, always, anticlockwise as seen.
                var t = new int[count / 4 * 6];
                for (int q = 0; q < count / 4; q++)
                {
                    int a = start + q * 4, o = q * 6;
                    t[o] = a; t[o + 1] = a + 2; t[o + 2] = a + 1;
                    t[o + 3] = a; t[o + 4] = a + 3; t[o + 5] = a + 2;
                }
                tris.Add(t);
            }

            var mesh = new Mesh { name = g.name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(c);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Dictionary<string, Material> Materials(Kit kit, string folder)
        {
            Shader shader = Shader.Find(SurfaceShader);
            if (shader == null)
            {
                Debug.LogError($"Room kit: shader '{SurfaceShader}' did not compile or is missing.");
                return null;
            }

            Directory.CreateDirectory($"{folder}/Materials");
            var made = new Dictionary<string, Material>();
            foreach (Tex t in kit.textures)
            {
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{t.name}.png");
                if (map == null)
                {
                    Debug.LogError($"Room kit: texture '{t.name}' is missing from {folder}.");
                    return null;
                }

                string path = $"{folder}/Materials/{t.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                mat.SetTexture("_MainTex", map);
                mat.SetTexture("_NormalTex", t.normal
                    ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{t.name}_n.png") : null);
                mat.SetFloat("_Bump", t.normal ? 0.8f : 0f);
                mat.SetFloat("_Emit", t.emit);
                mat.SetFloat("_Lit", t.emit >= 1f ? 0f : 1f);
                EditorUtility.SetDirty(mat);
                made[t.name] = mat;
            }
            return made;
        }

        /// <summary>One, on its own, for a flame that somebody is carrying about.</summary>
        public static Transform AddHalo(Transform parent, string folder, float radius)
        {
            var holder = new GameObject("Halo").transform;
            holder.SetParent(parent, false);
            AddHalos(holder, folder, new[] { new Halo { r = radius } });
            return holder;
        }

        /// <summary>One mesh for every flame in the room. See GlowHalo.shader.</summary>
        private static void AddHalos(Transform parent, string folder, Halo[] halos)
        {
            if (halos == null || halos.Length == 0) return;
            Material mat = Glow("PerfectPuzzle/Glow Halo", $"{folder}/Materials/halo.mat",
                                new Color(1f, 0.62f, 0.28f), 0.30f);
            if (mat == null) return;

            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var size = new List<Vector2>(); var tris = new List<int>();
            foreach (Halo h in halos)
            {
                int a = v.Count;
                for (int i = 0; i < 4; i++)
                {
                    v.Add(new Vector3(h.x, h.y, h.z));
                    uv.Add(new Vector2(i == 1 || i == 2 ? 1f : 0f, i >= 2 ? 1f : 0f));
                    size.Add(new Vector2(h.r, 0f));
                }
                tris.AddRange(new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
            }

            var mesh = new Mesh { name = "Halos" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, size); mesh.SetTriangles(tris, 0);
            // All four corners of each start in one place, so the real bounds
            // are nothing and Unity would cull the lot. Say how big it gets.
            mesh.RecalculateBounds();
            Bounds b = mesh.bounds; b.Expand(3f); mesh.bounds = b;

            var go = new GameObject("Halos");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Material Glow(string shaderName, string path, Color colour, float strength)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError($"Room kit: shader '{shaderName}' is missing."); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_Tint", colour);
            mat.SetFloat("_Strength", strength);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Moonlight through a window, lying on the floor pane by pane.
        /// Corners run near left, near right, far right, far left.
        /// </summary>
        public static void AddMoonPool(Transform parent, string folder, Color colour, float strength,
                                       Vector3[] c, int across, int down, string key = "moonpool")
        {
            Material mat = Glow("PerfectPuzzle/Light Shaft", $"{folder}/Materials/{key}.mat", colour, strength);
            if (mat == null) return;
            mat.SetFloat("_Flat", 1f);

            Vector3 At(float u, float w) =>
                Vector3.Lerp(Vector3.Lerp(c[0], c[1], u), Vector3.Lerp(c[3], c[2], u), w);
            const float Bar = 0.06f;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < down; j++)
                {
                    float u0 = (i + Bar) / across, u1 = (i + 1 - Bar) / across;
                    float w0 = (j + Bar) / down, w1 = (j + 1 - Bar) / down;
                    Card($"Moon_{i}_{j}", parent, mat, new[] { At(u0, w0), At(u1, w0), At(u1, w1), At(u0, w1) });
                }
        }

        /// <summary>Sparks going up the chimney. A dozen at a time.</summary>
        public static void AddSparks(Transform parent, Vector3 at, Material additive)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.034f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.25f), new Color(1f, 0.42f, 0.12f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 9f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.6f, 0.05f, 0.2f);
            shape.rotation = new Vector3(-90f, 0f, 0f);   // up, not into the room
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.9f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>A card that plays a strip: the fire, the snow outside.</summary>
        public static void AddStrip(Transform parent, string folder, string texture, Vector3 centre,
                                    Vector2 size, int frames, float perSecond)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/{texture}.mat");
            if (mat == null) { Debug.LogError($"Room kit: no {texture} material."); return; }

            GameObject go = Card(texture, parent, mat, new[]
            {
                centre + new Vector3(-size.x / 2f, -size.y / 2f, 0f), centre + new Vector3(size.x / 2f, -size.y / 2f, 0f),
                centre + new Vector3(size.x / 2f, size.y / 2f, 0f), centre + new Vector3(-size.x / 2f, size.y / 2f, 0f)
            });
            var strip = go.AddComponent<FlipbookStrip>();
            strip.frames = frames;
            strip.framesPerSecond = perSecond;
            strip.Show(0);
        }

        /// <summary>Corners in order: floor left, floor right, window right, window left.</summary>
        public static void AddShaft(Transform parent, string folder, Color colour, float strength,
                                    Vector3[] corners, string key = "shaft")
        {
            Material mat = Glow("PerfectPuzzle/Light Shaft", $"{folder}/Materials/{key}.mat", colour, strength);
            if (mat == null) return;
            Card("MoonShaft", parent, mat, corners);
        }

        private static GameObject Card(string name, Transform parent, Material mat, Vector3[] p)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = p;
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
