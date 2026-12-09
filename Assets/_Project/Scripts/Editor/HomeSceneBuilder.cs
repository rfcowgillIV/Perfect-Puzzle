using System.IO;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds the home scene: the ending.
    ///
    /// The panel is narrower and shorter than Case 6's, and sits lower. The
    /// builder's job was to hold seven clue rows, so it had to be a slab; this
    /// one holds a paragraph, and the room behind it - the fire, the two
    /// chairs, the man at the table - is doing as much of the work as the
    /// words are. Covering it up would be throwing that away.
    ///
    /// Perfect Puzzle > Build Home Scene
    /// </summary>
    public static class HomeSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Home.unity";
        private static readonly Color Ink = new Color(0.96f, 0.92f, 0.86f);

        [MenuItem("Perfect Puzzle/Build Home Scene")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                                                      NewSceneMode.Single);

            GameObject root = CaseSceneBuilder.BuildHomeRoom(out PlayerController player,
                                                             out NpcController partner);
            if (root == null) return;
            if (partner == null)
            {
                Debug.LogError("Home scene: the partner did not build, so there is nobody " +
                               "to give the puzzle to.");
                return;
            }

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            RectTransform panel = UiKit.MakePanel(canvas.transform, "EndingPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -150f), new Vector2(1020f, 420f),
                new Color(0.10f, 0.07f, 0.07f, 0.93f));
            panel.pivot = new Vector2(0.5f, 0.5f);

            Text body = UiKit.MakeText(panel, "Body", "", font, 24, FontStyle.Normal, Ink);
            Place(body.rectTransform, new Vector2(0f, 40f), new Vector2(940f, 280f));
            body.alignment = TextAnchor.UpperLeft;
            body.lineSpacing = 1.15f;

            Button go = UiKit.MakeButton(panel, "Continue", font, out Text label);
            label.alignment = TextAnchor.MiddleCenter;
            Place(go.GetComponent<RectTransform>(), new Vector2(0f, -160f),
                  new Vector2(360f, 56f));
            go.GetComponent<Image>().color = new Color(0.34f, 0.22f, 0.20f);

            Text prompt = UiKit.MakeText(canvas.transform, "NearbyPrompt", "", font, 22,
                                         FontStyle.Normal, Ink);
            var promptRt = prompt.rectTransform;
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 48f);
            promptRt.sizeDelta = new Vector2(900f, 40f);
            prompt.alignment = TextAnchor.MiddleCenter;

            var nearby = root.AddComponent<NearbyPrompt>();
            nearby.player = player;
            nearby.label = prompt;
            nearby.hideWhileOpen = panel.gameObject;

            var ending = root.AddComponent<HomeEnding>();
            ending.player = player;
            ending.panel = panel.gameObject;
            ending.bodyText = body;
            ending.continueButton = go;
            ending.continueLabel = label;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"Home scene built at {ScenePath}. Walk to the table and press E.");
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
