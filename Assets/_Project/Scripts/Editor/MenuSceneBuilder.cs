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
        private const string PartnerSheet = "Assets/_Project/Art/Characters/partner_walk.png";
        private const string OllieSheet = "Assets/_Project/Art/Characters/ollie_walk.png";
        private const string RufusSheet = "Assets/_Project/Art/Characters/rufus_walk.png";

        private static readonly Color Ink = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color Dim = new Color(0.66f, 0.67f, 0.72f);
        private static readonly Color Backdrop = new Color(0.055f, 0.06f, 0.09f);

        [MenuItem("Perfect Puzzle/Build Title Scene")]
        public static void BuildTitle()
        {
            Scene scene = NewScene();
            var root = new GameObject("Title");
            AudioKit.Build("music_title");

            MansionTitle mansion = MansionBuilder.Build(root.transform);

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            // Under the words, over the house: what the picture fades through
            // between one view and the next. Oversized, because the canvas is
            // held inside the safe area and a notch would show round the edge.
            RectTransform curtain = UiKit.MakePanel(canvas.transform, "Curtain", Vector2.zero, Vector2.one,
                                                    Vector2.zero, new Vector2(600f, 600f), Color.black);
            curtain.GetComponent<Image>().raycastTarget = false;

            var words = new GameObject("Words", typeof(RectTransform), typeof(CanvasGroup));
            words.transform.SetParent(canvas.transform, false);
            var wordsRect = words.GetComponent<RectTransform>();
            wordsRect.anchorMin = Vector2.zero;
            wordsRect.anchorMax = Vector2.one;
            wordsRect.sizeDelta = Vector2.zero;

            // Something dark for the words to stand on: they sit over the
            // porch, which is the brightest part of the house.
            var shadeGo = new GameObject("Shade", typeof(RectTransform), typeof(RawImage));
            shadeGo.transform.SetParent(words.transform, false);
            var shade = shadeGo.GetComponent<RawImage>();
            shade.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Rooms/Mansion/words_shade.png");
            if (shade.texture == null) Debug.LogError("Title: words_shade.png is missing.");
            shade.raycastTarget = false;
            shade.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            shade.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            shade.rectTransform.anchoredPosition = new Vector2(0f, -315f);
            shade.rectTransform.sizeDelta = new Vector2(0f, 440f);

            // Low, because the house has a clock tower and it is the best
            // thing up there.
            Text title = UiKit.MakeText(words.transform, "Title", "The Perfect Puzzle",
                                        font, 92, FontStyle.Bold, Ink);
            Centre(title.rectTransform, new Vector2(0f, -205f), new Vector2(1200f, 120f));
            // One line whatever the screen. On a phone it used to break in two
            // and land on the tagline.
            // MakeText lets a box grow to hold its words, and a box that grows
            // never asks them to shrink.
            Object.DestroyImmediate(title.GetComponent<ContentSizeFitter>());
            title.resizeTextForBestFit = true;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextMinSize = 48;
            title.resizeTextMaxSize = 92;

            Text tagline = UiKit.MakeText(words.transform, "Tagline",
                "A detective goes looking for the perfect puzzle, and learns what one is made of.",
                font, 24, FontStyle.Italic, Ink);
            Centre(tagline.rectTransform, new Vector2(0f, -285f), new Vector2(1100f, 60f));

            Button start = UiKit.MakeButton(words.transform, "StartButton", font,
                                            out Text startLabel);
            startLabel.text = "Take the case";
            startLabel.alignment = TextAnchor.MiddleCenter;
            Centre(start.GetComponent<RectTransform>(), new Vector2(0f, -375f),
                   new Vector2(420f, 76f));
            // Wired by MenuScreen at runtime, not here: a listener added from an
            // editor script is not serialised and vanishes when the scene saves.
            var menu = root.AddComponent<MenuScreen>();
            menu.startGameButton = start;
            menu.mansion = mansion;

            Text footer = UiKit.MakeText(words.transform, "Footer",
                "Tap where to go, and tap a person or a clue.  WASD and E work too.",
                font, 19, FontStyle.Normal, Ink);
            Centre(footer.rectTransform, new Vector2(0f, -450f), new Vector2(900f, 40f));

            // White letters over a lit window need an edge of their own.
            foreach (Text t in new[] { title, tagline, footer })
            {
                var shadow = t.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.02f, 0.03f, 0.08f, 0.9f);
                shadow.effectDistance = new Vector2(2f, -2f);
                var soft = t.gameObject.AddComponent<Outline>();
                soft.effectColor = new Color(0.02f, 0.03f, 0.08f, 0.55f);
                soft.effectDistance = new Vector2(2f, 2f);
            }

            if (mansion != null)
            {
                mansion.words = words.GetComponent<CanvasGroup>();
                mansion.curtain = curtain.GetComponent<Image>();
            }

            Save(scene, TitlePath, "Title");
        }

        [MenuItem("Perfect Puzzle/Build Epilogue Scene")]
        public static void BuildEpilogue()
        {
            Scene scene = NewScene();
            var root = new GameObject("Epilogue");
            AudioKit.Build("music_title");

            MakeCamera(root.transform);

            // The card is the four of them in their own library. It used to be
            // the detective alone on a flat colour, which named what the game
            // was made of; this names who it was made for, which is the better
            // last thing to see.
            LibraryBackdrop(root.transform);

            // Standing on the boards, the dogs at their feet. Smaller than the
            // title screen's detective because there are four of them now and
            // the shelves behind have to still read as a room.
            PlaceCharacter(root.transform, DetectiveSheet, new Vector3(-1.05f, -1.45f, 0f), 1.9f);
            PlaceCharacter(root.transform, PartnerSheet, new Vector3(0.35f, -1.45f, 0f), 1.9f);
            PlaceCharacter(root.transform, OllieSheet, new Vector3(-2.25f, -1.80f, 0f), 1.5f);
            PlaceCharacter(root.transform, RufusSheet, new Vector3(1.65f, -1.82f, 0f), 1.5f);

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            Text heading = UiKit.MakeText(canvas.transform, "Heading", "Merry Christmas 2026",
                                          font, 62, FontStyle.Bold, Ink);
            Centre(heading.rectTransform, new Vector2(0f, 395f), new Vector2(1000f, 100f));

            Text title = UiKit.MakeText(canvas.transform, "Title", "The Perfect Puzzle",
                                        font, 28, FontStyle.Italic, Dim);
            Centre(title.rectTransform, new Vector2(0f, 322f), new Vector2(1000f, 50f));

            // Kept, and compressed. It is what the game is made of, and it has
            // been earned by the time anyone reads it - but it is no longer
            // the point of the screen, so it sits above the picture rather
            // than in place of one.
            Text body = UiKit.MakeText(canvas.transform, "Body",
                "A clear goal. Rules worth obeying. Clues that connect and can be found.\n" +
                "A lie, and the thing that undoes it. A curve that makes the end need " +
                "the beginning.\n" +
                "And somebody to give it to.",
                font, 21, FontStyle.Normal, Dim);
            Centre(body.rectTransform, new Vector2(0f, 240f), new Vector2(1000f, 130f));
            body.alignment = TextAnchor.UpperCenter;

            Button back = UiKit.MakeButton(canvas.transform, "TitleButton", font,
                                           out Text backLabel);
            backLabel.text = "Back to the title";
            backLabel.alignment = TextAnchor.MiddleCenter;
            // Hard to the bottom. At -410 it sat straight across the four of
            // them, which is a poor thing to do to the last picture.
            Centre(back.GetComponent<RectTransform>(), new Vector2(0f, -468f),
                   new Vector2(360f, 64f));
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
        // ---------- the Christmas card ----------

        // The same keys the case builder uses, so the card is made of the
        // room rather than of a separate drawing that has to be kept in step.
        private const string Floor = "6_4";
        private const string Shelf = "41_14";
        private const string Chair = "21_3";
        private const string FruitTree = "23_10";   // green crown, red dots
        private const string FlowersWarm = "29_9";
        private const string BookRed = "46_15";
        private const string BookGreen = "48_15";
        private const string Candelabra = "21_8";
        private const string CandleTall = "20_7";

        private const string TileSheet =
            "Assets/_Project/Art/Kenney_RoguelikeRPG/Spritesheet/roguelikeSheet_transparent.png";

        private static Dictionary<string, Sprite> _tiles;

        /// <summary>
        /// The tileset, keyed the way the case builder keys it. Same art, so
        /// the card is built out of the same room the game is built out of
        /// rather than a drawing that does not match anything.
        /// </summary>
        private static Sprite Tile(string key)
        {
            if (_tiles == null)
            {
                _tiles = new Dictionary<string, Sprite>();
                foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(TileSheet))
                    if (o is Sprite sp)
                        _tiles[sp.name.Replace("roguelikeSheet_transparent_", "")] = sp;
            }

            string[] parts = key.Split('_');
            string lookup = parts.Length == 2 ? $"{parts[1]}_{parts[0]}" : key;
            if (_tiles.TryGetValue(lookup, out Sprite found)) return found;

            Debug.LogWarning($"Epilogue: tile '{lookup}' missing.");
            return null;
        }

        /// <summary>
        /// One piece of scenery. Unlit and flat, like everything else on this
        /// screen - there are no lights here and adding some to get a card to
        /// render would be solving the wrong problem.
        /// </summary>
        private static void Prop(Transform parent, string key, Vector3 pos,
                                 float scale, int order, string name)
        {
            Sprite sprite = Tile(key);
            if (sprite == null) return;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
        }

        /// <summary>
        /// Freddie and Brandon's library, built from the game's own tiles:
        /// a wall of books, a tree, a chair, boards underfoot.
        ///
        /// Not a copy of the photograph - at this resolution a copy would read
        /// as mush. It takes the things that make the room theirs: shelves
        /// floor to ceiling, a tree beside them, warm light, and the red chair.
        /// </summary>
        private static void LibraryBackdrop(Transform parent)
        {
            // Boards, wall to wall, two courses deep so the floor does not
            // stop in mid-air above the bottom of the frame.
            for (float x = -8f; x <= 8f; x += 1f)
            {
                Prop(parent, Floor, new Vector3(x, -2.55f, 0f), 1.05f, -40, "Boards");
                Prop(parent, Floor, new Vector3(x, -3.45f, 0f), 1.05f, -40, "Boards_near");
            }

            // Shelves, five courses, topping out just under the writing.
            //
            // Measured off the built card twice rather than worked out. The
            // tile is about two thirds of a world unit on this screen, not
            // one, so four courses left half the frame black above the room -
            // and the correction for that put the top course straight through
            // the text. This is the third set of numbers and the first that
            // was arrived at by looking.
            for (float x = -8f; x <= 8f; x += 1f)
                for (float y = -2.35f; y <= 1.05f; y += 0.85f)
                    Prop(parent, Shelf, new Vector3(x, y, 0f), 1.05f, -30, "Shelf");

            // The tree is the fruit tree, not the conifer. The conifer is a
            // solid green mass that reads as a bush the moment it is scaled
            // up for a card; the fruit tree is a green crown with red dots in
            // it, which at sixteen pixels is exactly a tree with baubles on.
            Prop(parent, FruitTree, new Vector3(3.85f, -1.70f, 0f), 1.9f, -20, "Tree");
            Prop(parent, BookRed, new Vector3(3.35f, -2.38f, 0f), 1.0f, -10, "Gift_a");
            Prop(parent, BookGreen, new Vector3(4.35f, -2.38f, 0f), 1.0f, -10, "Gift_b");
            Prop(parent, FlowersWarm, new Vector3(3.85f, -2.40f, 0f), 1.0f, -10, "Gift_c");

            // The red chair, and warm light at both ends of the wall.
            Prop(parent, Chair, new Vector3(-3.95f, -1.95f, 0f), 1.5f, -20, "RedChair");
            Prop(parent, Candelabra, new Vector3(-4.95f, -1.95f, 0f), 1.2f, -20, "Lamp");
            Prop(parent, CandleTall, new Vector3(5.15f, -2.00f, 0f), 1.1f, -20, "Candle");
        }

        private static void PlaceCharacter(Transform parent, string sheetPath, Vector3 position,
                                           float scale = 2.6f)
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
            go.transform.localScale = Vector3.one * scale;

            // Deliberately left on the default UNLIT sprite material, unlike
            // every sprite in the case scenes.
            //
            // The title and epilogue are flat presentation screens with no
            // lights in them at all. Giving these the lit HD2D material would
            // render them at its minimum-light floor - a dim grey smear - and
            // the fix would be to add lights to a screen that does not want
            // any. Flat and crisp is correct here.
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = standing;
            sr.sortingOrder = 10;   // in front of the card's scenery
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
