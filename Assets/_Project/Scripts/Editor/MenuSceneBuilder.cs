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
    /// Neither is text on a colour: one is the whole house from outside, the
    /// other is the library with the four of them in it.
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string TitlePath = "Assets/_Project/Scenes/Title.unity";
        private const string EpiloguePath = "Assets/_Project/Scenes/Epilogue.unity";
        private const string HomePath = "Assets/_Project/Scenes/Home.unity";
        private const string ProloguePath = "Assets/_Project/Scenes/Prologue.unity";
        private static readonly Color Ink = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color Dim = new Color(0.66f, 0.67f, 0.72f);

        [MenuItem("Perfect Puzzle/Build Title Scene")]
        public static void BuildTitle()
        {
            Scene scene = NewScene();
            var root = new GameObject("Title");
            AudioKit.Build("music_01_title", "music_title");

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
            var shadeInside = shadeGo.AddComponent<KeepInside>();
            shadeInside.below = 475f;     // moves with the words, and stays as wide as the screen
            shadeInside.smallest = 1f;

            RectTransform lines = UiKit.MakeGroup(words.transform, "Lines", 0f, 475f);
            lines.GetComponent<KeepInside>().across = 410f;      // the two buttons, on a phone held upright

            // Low, because the house has a clock tower and it is the best
            // thing up there.
            Text title = UiKit.MakeText(lines, "Title", "The Perfect Puzzle",
                                        UiKit.HeadingFont, 116, FontStyle.Normal, Ink);
            Centre(title.rectTransform, new Vector2(0f, -205f), new Vector2(1200f, 120f));
            // One line whatever the screen. On a phone it used to break in two
            // and land on the tagline.
            // MakeText lets a box grow to hold its words, and a box that grows
            // never asks them to shrink.
            Object.DestroyImmediate(title.GetComponent<ContentSizeFitter>());
            title.resizeTextForBestFit = true;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextMinSize = 48;
            title.resizeTextMaxSize = 116;

            Text tagline = UiKit.MakeText(lines, "Tagline",
                "A detective goes looking for the perfect puzzle, and learns what one is made of.",
                font, 24, FontStyle.Italic, Ink);
            Centre(tagline.rectTransform, new Vector2(0f, -285f), new Vector2(1100f, 60f));

            Button start = UiKit.MakeButton(lines, "StartButton", font,
                                            out Text startLabel);
            startLabel.text = "Take the case";
            startLabel.alignment = TextAnchor.MiddleCenter;
            Centre(start.GetComponent<RectTransform>(), new Vector2(-200f, -375f),
                   new Vector2(380f, 76f));

            // Only for somebody who has seen the ending. MenuScreen hides it
            // from everybody else, and puts the other one back in the middle.
            Button another = UiKit.MakeButton(lines, "AnotherOneButton", font, out Text anotherLabel);
            anotherLabel.text = "Another one";
            anotherLabel.alignment = TextAnchor.MiddleCenter;
            Centre(another.GetComponent<RectTransform>(), new Vector2(200f, -375f), new Vector2(380f, 76f));
            another.GetComponent<Image>().color = new Color(0.46f, 0.20f, 0.20f);
            // Wired by MenuScreen at runtime, not here: a listener added from an
            // editor script is not serialised and vanishes when the scene saves.
            var menu = root.AddComponent<MenuScreen>();
            menu.startGameButton = start;
            menu.anotherOneButton = another;
            menu.mansion = mansion;
            Credits(canvas.transform, words.transform, menu, font);

            // Before the first word, for whoever needs the words to be bigger.
            Button ease = UiKit.MakeButton(words.transform, "ComfortButton", font, out Text easeLabel);
            easeLabel.text = "Comfort";
            easeLabel.alignment = TextAnchor.MiddleCenter;
            var easeAt = ease.GetComponent<RectTransform>();
            easeAt.anchorMin = easeAt.anchorMax = easeAt.pivot = Vector2.one;
            easeAt.anchoredPosition = new Vector2(-190f, -24f);
            easeAt.sizeDelta = new Vector2(150f, 60f);
            menu.comfort = UiKit.MakeComfortPanel(canvas.transform, ease, font);

            Button how = UiKit.MakeButton(words.transform, "ProgressButton", font, out Text howLabel);
            howLabel.text = "Progress";
            howLabel.alignment = TextAnchor.MiddleCenter;
            var howAt = how.GetComponent<RectTransform>();
            howAt.anchorMin = howAt.anchorMax = howAt.pivot = Vector2.one;
            howAt.anchoredPosition = new Vector2(-356f, -24f);
            howAt.sizeDelta = new Vector2(150f, 60f);
            menu.progress = UiKit.MakeProgressPanel(canvas.transform, how, font);

            menu.todayButton = UiKit.MakeButton(lines, "TodayButton", font, out Text todayLabel);
            todayLabel.alignment = TextAnchor.MiddleCenter;
            todayLabel.fontSize = 26;
            Centre(menu.todayButton.GetComponent<RectTransform>(), new Vector2(0f, -368f), new Vector2(780f, 78f));
            menu.todayButton.GetComponent<Image>().color = new Color(0.62f, 0.44f, 0.16f);

            Text footer = UiKit.MakeText(lines, "Footer",
                "Tap where to go, and tap a person or a clue.  WASD and E work too.",
                font, 19, FontStyle.Normal, Ink);
            Centre(footer.rectTransform, new Vector2(0f, -450f), new Vector2(900f, 40f));

            menu.footer = footer.gameObject;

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

        // The voices are said out loud on purpose. Half of them are recordings
        // and half were made from the recordings, and both are him.
        private const string WhoMadeIt =
            "<color=#F0BD4A>Idea, direction and testing</color>\nFreddie\n\n" +
            "<color=#F0BD4A>Voices</color>\nFreddie, all of them. He read sixty-one of the lines,\nand the rest were made from those recordings.\n\n" +
            "<color=#F0BD4A>Code, rooms and pictures</color>\nClaude\n\n" +
            "<color=#F0BD4A>Music</color>\nChatGPT, and two tunes by Claude\n\n" +
            "<color=#F0BD4A>Ollie and Rufus</color>\nThemselves. Their barks are by Mewsel, GH0STY_XD\nand craigsmith, from freesound.org\n\n" +
            "<color=#F0BD4A>Lettering</color>\nJersey 20, under the SIL Open Font License";

        private static void Credits(Transform canvas, Transform words, MenuScreen menu, Font font)
        {
            Button open = UiKit.MakeButton(words, "CreditsButton", font, out Text openLabel);
            openLabel.text = "Credits";
            openLabel.alignment = TextAnchor.MiddleCenter;
            var corner = open.GetComponent<RectTransform>();
            corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
            corner.anchoredPosition = new Vector2(-24f, -24f);
            corner.sizeDelta = new Vector2(150f, 60f);

            RectTransform scrim = UiKit.MakePanel(canvas, "Credits", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.09f, 0.94f));
            UiKit.StretchToParent(scrim, 0f);
            RectTransform g = UiKit.MakeGroup(scrim, "Lines", 470f, 470f, 0.5f);
            g.GetComponent<KeepInside>().across = 400f;

            Text heading = UiKit.MakeText(g, "Heading", "Made for Brandon", UiKit.HeadingFont, 84, FontStyle.Normal, Ink);
            Centre(heading.rectTransform, new Vector2(0f, 408f), new Vector2(1000f, 100f));
            Text body = UiKit.MakeText(g, "Body", WhoMadeIt, font, 24, FontStyle.Normal, Ink);
            Centre(body.rectTransform, new Vector2(0f, -10f), new Vector2(780f, 720f));
            body.alignment = TextAnchor.UpperCenter;
            Object.DestroyImmediate(body.GetComponent<ContentSizeFitter>());

            Button close = UiKit.MakeButton(g, "Close", font, out Text closeLabel);
            closeLabel.text = "Back";
            closeLabel.alignment = TextAnchor.MiddleCenter;
            Centre(close.GetComponent<RectTransform>(), new Vector2(215f, -426f), new Vector2(230f, 70f));

            Button made = UiKit.MakeButton(g, "HowItWasMade", font, out Text madeLabel);
            madeLabel.text = "See how it was made";
            madeLabel.alignment = TextAnchor.MiddleCenter;
            Centre(made.GetComponent<RectTransform>(), new Vector2(-125f, -426f), new Vector2(400f, 70f));

            menu.creditsButton = open;
            menu.credits = scrim.gameObject;
            menu.creditsClose = close;
            menu.howItWasMade = made;
        }

        [MenuItem("Perfect Puzzle/Build Epilogue Scene")]
        public static void BuildEpilogue()
        {
            Scene scene = NewScene();
            var root = new GameObject("Epilogue");
            AudioKit.Build("music_10_epilogue", "music_title");

            // The card is the four of them in their own library. It used to be
            // the detective alone on a flat colour, which named what the game
            // was made of; this names who it was made for, which is the better
            // last thing to see.
            CaseSceneBuilder.BuildLibraryCard(root.transform);

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            RectTransform top = UiKit.MakeGroup(canvas.transform, "Greeting", 505f, 0f);
            RectTransform bottom = UiKit.MakeGroup(canvas.transform, "Way out", 0f, 502f);
            bottom.GetComponent<KeepInside>().across = 425f;

            Text heading = UiKit.MakeText(top, "Heading", "Merry Christmas 2026",
                                          UiKit.HeadingFont, 84, FontStyle.Normal, Ink);
            Centre(heading.rectTransform, new Vector2(0f, 452f), new Vector2(1000f, 100f));

            Text title = UiKit.MakeText(top, "Title", "The Perfect Puzzle",
                                        font, 28, FontStyle.Italic, Dim);
            Centre(title.rectTransform, new Vector2(0f, 386f), new Vector2(1000f, 44f));

            // Kept, and compressed. It is what the game is made of, and it has
            // been earned by the time anyone reads it - but it is no longer
            // the point of the screen, so it sits above the picture rather
            // than in place of one.
            Text body = UiKit.MakeText(top, "Body",
                "A clear goal. Rules worth obeying. Clues that connect and can be found.\n" +
                "A lie, and the thing that undoes it. A curve that makes the end need " +
                "the beginning.\n" +
                "And somebody to give it to.",
                font, 21, FontStyle.Normal, Dim);
            Centre(body.rectTransform, new Vector2(0f, 300f), new Vector2(1000f, 130f));
            body.alignment = TextAnchor.UpperCenter;

            Button back = UiKit.MakeButton(bottom, "TitleButton", font,
                                           out Text backLabel);
            backLabel.text = "Back to the title";
            backLabel.alignment = TextAnchor.MiddleCenter;
            // Hard to the bottom, clear of the four of them.
            Centre(back.GetComponent<RectTransform>(), new Vector2(-205f, -468f),
                   new Vector2(380f, 64f));

            // The last thing he says in the ending, and the way into the rest of it.
            Button another = UiKit.MakeButton(bottom, "AnotherOneButton", font, out Text anotherLabel);
            anotherLabel.text = "\"...Have you got another one?\"";
            anotherLabel.alignment = TextAnchor.MiddleCenter;
            Centre(another.GetComponent<RectTransform>(), new Vector2(205f, -468f), new Vector2(400f, 64f));
            another.GetComponent<Image>().color = new Color(0.46f, 0.20f, 0.20f);

            var last = root.AddComponent<MenuScreen>();
            last.backToTitleButton = back;
            last.anotherOneButton = another;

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
            CaseSceneBuilder.BuildHouse();

            var order = new List<string> { TitlePath, ProloguePath };
            order.AddRange(GameFlow.CaseScenes.Select(n => $"Assets/_Project/Scenes/{n}.unity"));
            order.Add(HomePath);
            order.Add(EpiloguePath);
            order.AddRange(GameFlow.HouseScenes.Select(n => $"Assets/_Project/Scenes/{n}.unity"));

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
