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
        private const string ProloguePath = "Assets/_Project/Scenes/Prologue.unity";
        private static readonly Color Ink = new Color(0.96f, 0.92f, 0.86f);

        [MenuItem("Perfect Puzzle/Build Home Scene")]
        public static void Build() => BuildOne(false);

        [MenuItem("Perfect Puzzle/Build Prologue Scene")]
        public static void BuildPrologue() => BuildOne(true);

        /// <summary>
        /// Both scenes, because they are the same room with a different thing
        /// said in it. The prologue opens its panel immediately and the ending
        /// waits to be talked to, which is the only behavioural difference and
        /// lives in the StoryBeats subclass rather than here.
        /// </summary>
        private static void BuildOne(bool prologue)
        {
            string path = prologue ? ProloguePath : ScenePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                                                      NewSceneMode.Single);

            GameObject root = CaseSceneBuilder.BuildHomeRoom(out PlayerController player,
                                                             out NpcController partner,
                                                             prologue);
            if (root == null) return;
            if (partner == null)
            {
                Debug.LogError($"{(prologue ? "Prologue" : "Home")} scene: the partner did " +
                               "not build, so there is nobody in the room.");
                return;
            }

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            // Shorter and lower in the prologue. The ending's longest beat
            // needs the full height, but the prologue is about watching the
            // man at the table, and a panel sized for the ending cut him off
            // at the shoulders in the first shot of the game.
            RectTransform panel = UiKit.MakePanel(canvas.transform,
                prologue ? "ProloguePanel" : "EndingPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, prologue ? -215f : -150f),
                new Vector2(1020f, prologue ? 350f : 420f),
                new Color(0.10f, 0.07f, 0.07f, 0.93f));
            panel.pivot = new Vector2(0.5f, 0.5f);
            UiKit.AddFrame(panel);

            // 1020 units wide against a canvas that is about 978 across on a
            // phone held upright - so the prologue and the ending, the first
            // and last things in the game, hung off both edges. The text
            // inside was already being clamped; the box around it was not.
            panel.gameObject.AddComponent<FitToCanvas>();

            Text body = UiKit.MakeText(panel, "Body", "", font, 24, FontStyle.Normal, Ink);
            Place(body.rectTransform, new Vector2(0f, prologue ? 30f : 40f),
                  new Vector2(940f, prologue ? 230f : 280f));
            body.alignment = TextAnchor.UpperLeft;
            body.lineSpacing = 1.15f;

            Button go = UiKit.MakeButton(panel, "Continue", font, out Text label);
            label.alignment = TextAnchor.MiddleCenter;
            Place(go.GetComponent<RectTransform>(), new Vector2(0f, prologue ? -126f : -160f),
                  new Vector2(360f, 56f));
            go.GetComponent<Image>().color = new Color(0.42f, 0.27f, 0.24f);

            Text prompt = UiKit.MakeText(canvas.transform, "NearbyPrompt", "", font, 22,
                                         FontStyle.Normal, Ink);
            var promptRt = prompt.rectTransform;
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 48f);
            promptRt.sizeDelta = new Vector2(900f, 40f);

            // A caption, not a control. 900 units wide is wider than a
            // phone's whole canvas, so left as a raycast target it lies
            // across the bottom of the screen and eats presses meant for
            // what is under it - the Menu button among them.
            UiKit.SetDecoration(promptRt);
            prompt.alignment = TextAnchor.MiddleCenter;

            var nearby = root.AddComponent<NearbyPrompt>();
            nearby.player = player;
            nearby.label = prompt;
            nearby.hideWhileOpen = panel.gameObject;

            // Coming home there was nothing telling you what to do, because
            // the prompt only speaks once you are already beside him. The
            // prologue needs none - it opens on a panel that says it.
            if (!prologue)
                nearby.fallback = "You have everything you need now.  " +
                                  "Go and give him the perfect puzzle.";

            PauseMenu pause = UiKit.MakePauseMenu(canvas.transform, font);
            pause.sceneLabel = prologue ? "Before the first case" : "After the last case";

            StoryBeats beats = prologue
                ? root.AddComponent<Prologue>()
                : (StoryBeats)root.AddComponent<HomeEnding>();
            beats.player = player;
            beats.speakTo = partner;
            beats.panel = panel.gameObject;
            beats.bodyText = body;
            beats.continueButton = go;
            beats.continueLabel = label;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log(prologue
                ? $"Prologue scene built at {path}. It opens on its own."
                : $"Home scene built at {path}. Walk to the table and press E.");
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
