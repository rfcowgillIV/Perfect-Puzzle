using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds the two scenes that are not cases: the title and the epilogue.
    ///
    /// They are built by script for the same reason the cases are - so a change
    /// is a diff rather than a half-remembered afternoon in the Inspector - and
    /// they borrow the same UiKit, so a button here looks like a button there.
    ///
    /// Both put the detective on screen rather than being text on a colour. He
    /// is the one the player is about to be, and at 16 pixels he costs nothing.
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string TitlePath = "Assets/_Project/Scenes/Title.unity";
        private const string EpiloguePath = "Assets/_Project/Scenes/Epilogue.unity";
        private const string HomePath = "Assets/_Project/Scenes/Home.unity";
        private const string ProloguePath = "Assets/_Project/Scenes/Prologue.unity";
        private const string DetectiveSheet =
            "Assets/_Project/Art/Characters/detective_walk.png";
        private const string GolaSheet = "Assets/_Project/Art/Characters/gola_walk.png";

        private static readonly Color Ink = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color Dim = new Color(0.66f, 0.67f, 0.72f);
        private static readonly Color Backdrop = new Color(0.055f, 0.06f, 0.09f);

        [MenuItem("Perfect Puzzle/Build Title Scene")]
        public static void BuildTitle()
        {
            Scene scene = NewScene();
            var root = new GameObject("Title");
            AudioKit.Build("music_title");

            MakeCamera(root.transform);
            PlaceCharacter(root.transform, DetectiveSheet, new Vector3(-1.1f, -0.05f, 0f));
            PlaceCharacter(root.transform, GolaSheet, new Vector3(1.1f, -0.12f, 0f));

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            Text title = UiKit.MakeText(canvas.transform, "Title", "The Perfect Puzzle",
                                        font, 86, FontStyle.Bold, Ink);
            Centre(title.rectTransform, new Vector2(0f, 300f), new Vector2(1200f, 120f));

            Text tagline = UiKit.MakeText(canvas.transform, "Tagline",
                "A detective goes looking for the perfect puzzle, and learns what one is made of.",
                font, 24, FontStyle.Italic, Dim);
            Centre(tagline.rectTransform, new Vector2(0f, 215f), new Vector2(1100f, 60f));

            Button start = UiKit.MakeButton(canvas.transform, "StartButton", font,
                                            out Text startLabel);
            startLabel.text = "Take the case";
            startLabel.alignment = TextAnchor.MiddleCenter;
            Centre(start.GetComponent<RectTransform>(), new Vector2(0f, -330f),
                   new Vector2(420f, 76f));
            // Wired by MenuScreen at runtime, not here: a listener added from an
            // editor script is not serialised and vanishes when the scene saves.
            root.AddComponent<MenuScreen>().startGameButton = start;

            Text footer = UiKit.MakeText(canvas.transform, "Footer",
                "Tap where to go, and tap a person or a clue.  WASD and E work too.",
                font, 19, FontStyle.Normal, Dim);
            Centre(footer.rectTransform, new Vector2(0f, -405f), new Vector2(900f, 40f));

            Save(scene, TitlePath, "Title");
        }

        [MenuItem("Perfect Puzzle/Build Epilogue Scene")]
        public static void BuildEpilogue()
        {
            Scene scene = NewScene();
            var root = new GameObject("Epilogue");
            AudioKit.Build("music_title");

            MakeCamera(root.transform);
            // Lower than he used to stand. The epilogue now lists five things
            // instead of three, and the extra line landed on his hat.
            PlaceCharacter(root.transform, DetectiveSheet, new Vector3(0f, -0.75f, 0f));

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            // This used to be the ending - "time to go home and give it to
            // them" - and it stopped being the ending the moment going home
            // became a scene you can walk around in. A card that tells the
            // player to go and do the thing they have just finished doing
            // reads as a bug in the writing, so the card now does what a
            // card after an ending is for: it names what it was made of.
            Text heading = UiKit.MakeText(canvas.transform, "Heading", "The Perfect Puzzle",
                                          font, 64, FontStyle.Bold, Ink);
            Centre(heading.rectTransform, new Vector2(0f, 300f), new Vector2(1000f, 110f));

            Text body = UiKit.MakeText(canvas.transform, "Body",
                "A clear goal. Rules worth obeying. Clues that connect and can be found.\n" +
                "A lie, and the thing that undoes it. A curve that makes the end need the " +
                "beginning.\n\n" +
                "And somebody to give it to.",
                font, 26, FontStyle.Normal, Dim);
            Centre(body.rectTransform, new Vector2(0f, 170f), new Vector2(1000f, 200f));
            body.alignment = TextAnchor.UpperCenter;

            Button back = UiKit.MakeButton(canvas.transform, "TitleButton", font,
                                           out Text backLabel);
            backLabel.text = "Back to the title";
            backLabel.alignment = TextAnchor.MiddleCenter;
            Centre(back.GetComponent<RectTransform>(), new Vector2(0f, -360f),
                   new Vector2(380f, 72f));
            root.AddComponent<MenuScreen>().backToTitleButton = back;

            Save(scene, EpiloguePath, "Epilogue");
        }

        private static void BuildHome() => HomeSceneBuilder.Build();

        /// <summary>
        /// Builds every scene and writes the build list in play order.
        ///
        /// GameFlow loads scenes by name, and a name that is not in Build
        /// Settings fails at runtime with an error most people read as "the
        /// scene is missing". Registering them here means the list cannot drift
        /// away from the order the game is actually played in.
        /// </summary>
        [MenuItem("Perfect Puzzle/Build All Scenes")]
        public static void BuildAll()
        {
            BuildTitle();
            HomeSceneBuilder.BuildPrologue();
            CaseSceneBuilder.AuthorAndBuildCase1();
            CaseSceneBuilder.AuthorAndBuildCase2();
            CaseSceneBuilder.AuthorAndBuildCase3();
            CaseSceneBuilder.AuthorAndBuildCase4();
            CaseSceneBuilder.AuthorAndBuildCase5();
            Case06Authoring.Author();
            Case06SceneBuilder.Build();
            BuildHome();
            BuildEpilogue();

            var order = new List<string> { TitlePath, ProloguePath };
            order.AddRange(GameFlow.CaseScenes.Select(n => $"Assets/_Project/Scenes/{n}.unity"));
            order.Add(HomePath);
            order.Add(EpiloguePath);

            var missing = order.Where(p => !File.Exists(p)).ToList();
            if (missing.Count > 0)
            {
                Debug.LogError("Build list: these scenes were not produced - " +
                               string.Join(", ", missing));
                return;
            }

            EditorBuildSettings.scenes = order
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();

            Debug.Log($"Build list set, {order.Count} scenes in play order: " +
                      string.Join(" -> ", order.Select(Path.GetFileNameWithoutExtension)));
        }

        // ---------- shared pieces ----------

        private static Scene NewScene()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void MakeCamera(Transform parent)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(parent, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.2f;

            // Without this the decorations keep their world size while the
            // visible width collapses, and on a phone held upright the
            // detective's face covers a third of the title screen.
            var framing = camGo.AddComponent<CameraFraming>();
            framing.designOrthographicSize = 3.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.transparencySortMode = TransparencySortMode.Perspective;

            // Without this Unity logs "there are no audio listeners in the
            // scene" every frame and plays nothing at all.
            camGo.AddComponent<AudioListener>();
        }

        /// <summary>
        /// Drops a character's standing frame into the scene, scaled up so a
        /// 16-pixel sprite reads at title size.
        /// </summary>
        private static void PlaceCharacter(Transform parent, string sheetPath, Vector3 position)
        {
            Sprite standing = AssetDatabase.LoadAllAssetRepresentationsAtPath(sheetPath)
                .OfType<Sprite>()
                .FirstOrDefault(s => s.name.EndsWith("_0_0"));

            if (standing == null)
            {
                Debug.LogWarning($"Menu scene: no standing frame in {sheetPath}. " +
                                 "Run Perfect Puzzle > Slice Character Sheets.");
                return;
            }

            var go = new GameObject(Path.GetFileNameWithoutExtension(sheetPath));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * 2.6f;

            // Deliberately left on the default UNLIT sprite material, unlike
            // every sprite in the case scenes.
            //
            // The title and epilogue are flat presentation screens with no
            // lights in them at all. Giving these the lit HD2D material would
            // render them at its minimum-light floor - a dim grey smear - and
            // the fix would be to add lights to a screen that does not want
            // any. Flat and crisp is correct here.
            go.AddComponent<SpriteRenderer>().sprite = standing;
        }

        private static void Centre(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            var text = rt.GetComponent<Text>();
            if (text != null && text.alignment == TextAnchor.UpperLeft)
                text.alignment = TextAnchor.MiddleCenter;
        }

        private static void Save(Scene scene, string path, string label)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log($"{label} scene built at {path}.");
        }
    }
}
