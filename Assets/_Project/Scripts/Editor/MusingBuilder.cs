using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>Gives the detective something to think about everything in a room.</summary>
    public static class MusingBuilder
    {
        private const string Art = "Assets/_Project/Art/UI/";
        private static readonly string[] Underfoot = { "floor_kit", "rug_kit", "court_kit" };

        public static void Add(Transform root, string folder, string kit, PlayerController player, CaseRunner runner, GameObject panel = null)
        {
            var canvas = root.GetComponentInChildren<Canvas>(true);
            var cloudArt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "thought.png");
            var nearArt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "thought_near.png");
            var farArt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "thought_far.png");
            if (canvas == null || player == null || cloudArt == null || nearArt == null || farArt == null || !Thoughts.Rooms.ContainsKey(kit))
            {
                Debug.LogError($"Thoughts: nothing for him to think in '{kit}'. Canvas {canvas != null}, player {player != null}, " +
                               $"art {cloudArt != null}/{nearArt != null}/{farArt != null}, lines {Thoughts.Rooms.ContainsKey(kit)}.");
                return;
            }

            var pieces = new HashSet<string>(RoomKit.Names(folder, kit));
            Dictionary<string, MeshRenderer> there = root.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => pieces.Contains(r.name)).GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First());

            var things = new List<Musing.Thing>();
            foreach (Thoughts.Thing t in Thoughts.Rooms[kit])
            {
                string[] missing = t.Pieces.Where(p => !there.ContainsKey(p)).ToArray();
                if (missing.Length > 0)
                    Debug.LogError($"Thoughts: he has something to say about {string.Join(", ", missing)} in '{kit}', and it is not there.");
                things.Add(new Musing.Thing
                {
                    name = t.Pieces[0], lines = t.Lines,
                    parts = t.Pieces.Where(there.ContainsKey).Select(p => there[p]).ToArray()
                });
            }

            things.Add(new Musing.Thing
            {
                name = "floor", ground = true, lines = System.Array.Empty<string>(),
                parts = Underfoot.Where(there.ContainsKey).Select(p => there[p]).ToArray()
            });

            // What nobody has written anything for still stands in front of
            // the wall behind it.
            var said = new HashSet<string>(Thoughts.Rooms[kit].SelectMany(t => t.Pieces).Concat(Underfoot));
            foreach (KeyValuePair<string, MeshRenderer> rest in there.Where(p => !said.Contains(p.Key)))
                things.Add(new Musing.Thing { name = rest.Key, lines = System.Array.Empty<string>(), parts = new[] { rest.Value } });

            var all = new GameObject("Thought", typeof(RectTransform), typeof(CanvasGroup));
            all.transform.SetParent(canvas.transform, false);
            all.transform.SetAsFirstSibling();          // under every panel there is
            var rect = all.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            var group = all.GetComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;

            RectTransform near = Puff(rect, "Near", nearArt, new Vector2(15f, 15f));
            RectTransform far = Puff(rect, "Far", farArt, new Vector2(24f, 24f));
            RectTransform cloud = Puff(rect, "Cloud", cloudArt, new Vector2(240f, 90f));
            cloud.GetComponent<Image>().type = Image.Type.Tiled;

            Text words = UiKit.MakeText(cloud, "Words", "", Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 25,
                                        FontStyle.Normal, new Color(0.13f, 0.10f, 0.19f));
            words.alignment = TextAnchor.MiddleCenter;
            words.raycastTarget = false;
            words.rectTransform.anchorMin = words.rectTransform.anchorMax = words.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var musing = all.AddComponent<Musing>();
            musing.things = things.ToArray();
            musing.player = player;
            musing.runner = runner;
            musing.hideWhileOpen = panel;
            musing.bubble = group;
            musing.cloud = cloud;
            musing.words = words;
            musing.near = near;
            musing.far = far;
            Debug.Log($"[CI] Thoughts: {things.Count(t => t.lines.Length > 0)} things to think about in '{kit}'.");
        }

        private static RectTransform Puff(Transform parent, string name, Sprite art, Vector2 size)
        {
            RectTransform rt = UiKit.MakePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var image = rt.GetComponent<Image>();
            image.sprite = art;
            image.raycastTarget = false;
            return rt;
        }
    }
}
