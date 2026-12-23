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
        [Serializable] private class Kit { public Tex[] textures; public Group[] groups; }
        [Serializable] private class Tex { public string name; public int w, h; public bool normal, cutout; public float emit; }
        [Serializable] private class Group { public string name; public float x, z; public Sub[] subs; public Solid[] solids; }
        [Serializable] private class Sub { public string tex; public float[] v, uv, ao; public int[] n; }
        [Serializable] private class Solid { public float x, y, z, w, h, d; }

        private const string SurfaceShader = "PerfectPuzzle/HD2D Surface";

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
                Mesh mesh = MeshFor(g);
                if (first) AssetDatabase.CreateAsset(mesh, meshPath);
                else AssetDatabase.AddObjectToAsset(mesh, meshPath);
                first = false;
                triangles += (int)(mesh.vertexCount / 2);

                var go = new GameObject(g.name);
                go.transform.SetParent(isShell ? shell : room, false);
                go.transform.localPosition = new Vector3(g.x, 0f, g.z);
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

            AssetDatabase.SaveAssets();
            Debug.Log($"[CI] Room kit: {kitName} built, {kit.groups.Length} pieces, " +
                      $"{triangles} triangles, {solids} solid.");
            return true;
        }

        private static Mesh MeshFor(Group g)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>();
            var uv = new List<Vector2>(); var c = new List<Color>();
            var tris = new List<int[]>();

            foreach (Sub s in g.subs)
            {
                int start = v.Count, count = s.ao.Length;
                for (int i = 0; i < count; i++)
                {
                    v.Add(new Vector3(s.v[i * 3], s.v[i * 3 + 1], s.v[i * 3 + 2]));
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

        /// <summary>The fire itself: one card, eight frames.</summary>
        public static void AddFlames(Transform parent, string folder, Vector3 centre, Vector2 size)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/flames.mat");
            if (mat == null) { Debug.LogError("Room kit: no flames material."); return; }

            GameObject go = Card("Flames", parent, mat, new[]
            {
                centre + new Vector3(-size.x / 2f, -size.y / 2f, 0f), centre + new Vector3(size.x / 2f, -size.y / 2f, 0f),
                centre + new Vector3(size.x / 2f, size.y / 2f, 0f), centre + new Vector3(-size.x / 2f, size.y / 2f, 0f)
            });
            go.AddComponent<FlipbookStrip>().Show(0);
        }

        /// <summary>Corners in order: floor left, floor right, window right, window left.</summary>
        public static void AddShaft(Transform parent, string folder, Color colour, float strength, Vector3[] corners)
        {
            Shader shader = Shader.Find("PerfectPuzzle/Light Shaft");
            if (shader == null) { Debug.LogError("Room kit: the light shaft shader is missing."); return; }

            string path = $"{folder}/Materials/shaft.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_Tint", colour);
            mat.SetFloat("_Strength", strength);
            EditorUtility.SetDirty(mat);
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
