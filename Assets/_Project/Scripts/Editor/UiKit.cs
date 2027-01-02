using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// The handful of UI pieces every built scene needs, in one place so the
    /// title screen and the cases cannot drift apart visually.
    ///
    /// Extracted from CaseSceneBuilder once a second kind of scene needed the
    /// same panels and buttons. The case builder still calls these, so there is
    /// one definition of what a button in this game looks like.
    /// </summary>
    internal static class UiKit
    {
        /// <summary>
        /// A screen-space canvas with the event system the new Input System
        /// needs. StandaloneInputModule throws when the project is set to the
        /// new backend only, which this one is.
        /// </summary>
        public static Canvas MakeCanvas(Transform parent, out Font font)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem),
                                             typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler),
                                          typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // Legible letters on a narrow screen, and out from under the
            // notch on a phone. Added here so every screen gets it.
            canvasGo.AddComponent<ScreenFit>();

            // TMP Essentials are not imported, so everything uses the built-in
            // legacy font. Changing that means importing TMP across every scene.
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return canvas;
        }

        /// <summary>
        /// Marks a panel as something to look at, never something to press.
        ///
        /// A Unity Image and Text take raycasts by default, so a caption laid
        /// across the screen quietly swallows every press behind it. The
        /// prompt bar did exactly that to the notebook tab: 900 units wide
        /// over a canvas about 820 wide on a phone, so the notebook could not
        /// be opened by touch at all, and nothing anywhere said so.
        ///
        /// Call this on anything whose job is to be read. Buttons inside it
        /// still work - they are asked for explicitly by the caller.
        /// </summary>
        public static void SetDecoration(RectTransform rt)
        {
            if (rt == null) return;

            foreach (Graphic g in rt.GetComponentsInChildren<Graphic>(true))
            {
                if (g.GetComponentInParent<Selectable>() != null) continue;  // a control, leave it
                g.raycastTarget = false;
            }
        }

        private const string UiArt = "Assets/_Project/Art/UI/";

        /// <summary>
        /// Lettering for the big words only: the title, the last card, the top
        /// of a menu. Everything there is to actually read stays in the plain
        /// font, which is easier on a phone and has not moved a line of text.
        /// Jersey 20, under the Open Font License (Art/Fonts).
        /// </summary>
        public static Font HeadingFont
        {
            get
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/Jersey20-Regular.ttf");
                if (font != null) return font;
                Debug.LogError("UiKit: Jersey20-Regular.ttf is missing from Art/Fonts.");
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>
        /// A brass edge round a panel, drawn at the size of the pixels in the
        /// room behind it. Its own object rather than the panel's sprite, so
        /// the panel keeps whatever colour and fade it already had.
        /// </summary>
        public static void AddFrame(RectTransform panel)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiArt + "frame_panel.png");
            if (sprite == null) { Debug.LogError("UiKit: frame_panel.png is missing from Art/UI."); return; }

            var go = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(panel, false);
            go.transform.SetAsFirstSibling();
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            StretchToParent(go.GetComponent<RectTransform>(), 0f);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.raycastTarget = false;
        }

        public static RectTransform MakePanel(Transform parent, string name, Vector2 anchorMin,
                                              Vector2 anchorMax, Vector2 anchoredPos,
                                              Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, anchorMax.y);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            go.GetComponent<Image>().color = color;
            return rt;
        }

        /// <summary>
        /// A group as big as the screen that keeps what is in it on the
        /// screen. The two distances are how far that reaches from the middle.
        /// </summary>
        public static RectTransform MakeGroup(Transform parent, string name, float above, float below,
                                              float smallest = 0.78f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            var inside = go.AddComponent<KeepInside>();
            inside.above = above;
            inside.below = below;
            inside.smallest = smallest;
            return rect;
        }

        public static Text MakeText(Transform parent, string name, string content, Font font,
                                    int size, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return text;
        }

        public static Button MakeButton(Transform parent, string name, Font font, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            // The sprite is grey and darker than white, so the colour is a
            // little brighter than the flat rectangle's was.
            var face = go.GetComponent<Image>();
            face.color = new Color(0.27f, 0.31f, 0.42f, 1f);
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiArt + "frame_button.png");
            if (face.sprite != null) face.type = Image.Type.Sliced;
            else Debug.LogError("UiKit: frame_button.png is missing from Art/UI.");

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 56f;

            label = MakeText(go.transform, "Label", "", font, 22, FontStyle.Normal,
                             new Color(0.95f, 0.93f, 0.88f));
            StretchToParent(label.rectTransform, 14f);
            label.alignment = TextAnchor.MiddleLeft;

            return go.GetComponent<Button>();
        }

        /// <summary>
        /// The pause screen, identical in every scene that has one.
        ///
        /// Built here rather than in each scene builder because there are
        /// four of them now - the cases, Case 6, the prologue and home - and
        /// a pause menu that looks slightly different depending on which
        /// scene you pressed Escape in is worse than not having one.
        ///
        /// A full-screen scrim, not a panel: pausing should visibly stop the
        /// world rather than put a card on top of it.
        /// </summary>
        public static PerfectPuzzle.Runtime.PauseMenu MakePauseMenu(Transform canvas, Font font)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var dim = new Color(0.68f, 0.68f, 0.72f);

            RectTransform scrim = MakePanel(canvas, "PausePanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.05f, 0.08f, 0.88f));
            StretchToParent(scrim, 0f);

            // It all comes down together on a screen too short for it. A phone
            // on its side was losing the bottom row, and bigger letters make
            // every screen a shorter one.
            RectTransform lines = MakeGroup(scrim, "Lines", 300f, 440f, 0.56f);

            Text paused = MakeText(lines, "Paused", "Paused", HeadingFont, 84, FontStyle.Normal, ink);
            Centre(paused.rectTransform, new Vector2(0f, 240f), new Vector2(1200f, 90f));

            Text heading = MakeText(lines, "Heading", "", font, 30, FontStyle.Bold, dim);
            Centre(heading.rectTransform, new Vector2(0f, 130f), new Vector2(1200f, 50f));

            Text title = MakeText(lines, "CaseTitle", "", HeadingFont, 56, FontStyle.Normal, ink);
            Centre(title.rectTransform, new Vector2(0f, 70f), new Vector2(1200f, 70f));

            Text teaches = MakeText(lines, "Teaches", "", font, 24, FontStyle.Italic, dim);
            Centre(teaches.rectTransform, new Vector2(0f, -10f), new Vector2(1000f, 90f));
            teaches.alignment = TextAnchor.UpperCenter;

            Button resume = MakeButton(lines, "Resume", font, out Text resumeLabel);
            resumeLabel.text = "Resume";
            resumeLabel.alignment = TextAnchor.MiddleCenter;
            Centre(resume.GetComponent<RectTransform>(), new Vector2(0f, -124f),
                   new Vector2(480f, 64f));

            // Between Resume and Back to the title: it is a setting people
            // will reach for more than once, and Brandon may want to hear the
            // beeps for the novelty after hearing the real thing.
            Button voices = MakeButton(lines, "Voices", font, out Text voicesLabel);
            voicesLabel.text = "Voices: recorded";
            voicesLabel.alignment = TextAnchor.MiddleCenter;
            Centre(voices.GetComponent<RectTransform>(), new Vector2(0f, -230f),
                   new Vector2(380f, 64f));
            voices.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            Button quit = MakeButton(lines, "BackToTitle", font, out Text quitLabel);
            quitLabel.text = "Back to the title";
            quitLabel.alignment = TextAnchor.MiddleCenter;
            quitLabel.fontSize = 21;
            Centre(quit.GetComponent<RectTransform>(), new Vector2(122f, -349f),
                   new Vector2(235f, 64f));
            quit.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // Letters, motion and typing. Its own word, because "Settings" is
            // what a thing is called when nobody could think what it was for.
            Button ease = MakeButton(lines, "Comfort", font, out Text easeLabel);
            easeLabel.text = "Comfort";
            easeLabel.fontSize = 21;
            easeLabel.alignment = TextAnchor.MiddleCenter;
            Centre(ease.GetComponent<RectTransform>(), new Vector2(122f, -274f),
                   new Vector2(235f, 64f));
            ease.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // Beside Voices rather than under it. The stack already runs from
            // +240 down to -390, and in landscape on a phone the canvas is
            // only about 880 units tall - so a fifth row would push the hint
            // line off the bottom on exactly the screen this was all for.
            Button controls = MakeButton(lines, "Controls", font, out Text controlsLabel);
            controlsLabel.text = "Controls";
            controlsLabel.alignment = TextAnchor.MiddleCenter;
            Centre(controls.GetComponent<RectTransform>(), new Vector2(-122f, -274f),
                   new Vector2(235f, 64f));
            controls.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // The Voices button becomes Sound and opens a panel of its own.
            // Switching between recorded voices and blips moves inside it,
            // next to the levels, where it always belonged - and the pause
            // stack keeps exactly the height it had.
            Centre(voices.GetComponent<RectTransform>(), new Vector2(122f, -199f),
                   new Vector2(235f, 64f));
            voicesLabel.text = "Sound";
            voicesLabel.fontSize = 21;

            Button how = MakeButton(lines, "Progress", font, out Text howLabel);
            howLabel.text = "Progress";
            howLabel.fontSize = 21;
            howLabel.alignment = TextAnchor.MiddleCenter;
            Centre(how.GetComponent<RectTransform>(), new Vector2(-122f, -199f), new Vector2(235f, 64f));
            how.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            Button save = MakeButton(lines, "SaveSpot", font, out Text saveLabel);
            saveLabel.text = "Save my spot";
            saveLabel.fontSize = 21;
            saveLabel.alignment = TextAnchor.MiddleCenter;
            Centre(save.GetComponent<RectTransform>(), new Vector2(-122f, -349f), new Vector2(235f, 64f));
            save.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            Text saved = MakeText(lines, "Saved", "", font, 20, FontStyle.Normal, new Color(0.90f, 0.82f, 0.60f));
            Centre(saved.rectTransform, new Vector2(0f, -404f), new Vector2(840f, 34f));

            RectTransform controlsPanel = MakeControlsPanel(scrim, font, out Button controlsBack);
            RectTransform soundPanel = MakeSoundPanel(scrim, font, out Button soundBack);
            PerfectPuzzle.Runtime.ComfortPanel comfort = MakeComfortPanel(scrim, ease, font);

            // Brighter than it looks like it needs to be. The scrim is only
            // partly opaque, so this line sits over whatever the room has
            // there - in Case 3 that is the detective himself, and at 0.5
            // grey it vanished into him.
            Text hint = MakeText(lines, "Hint", "Menu, Escape or P opens this  ·  V switches voices",
                                 font, 18, FontStyle.Normal,
                                 new Color(0.74f, 0.74f, 0.78f));
            Centre(hint.rectTransform, new Vector2(0f, -434f), new Vector2(800f, 30f));

            // A way in that is not a key. The menu was Escape-or-P only, which
            // on a phone means no way at all - and the voice toggle lives in
            // here, so a phone player could neither pause nor switch between
            // the recorded cast and the blips. Bottom right: the notebook tab
            // holds the top left, the hint panel the top right, and answers
            // the bottom centre, so this corner is the one that is always
            // free - and it falls under the thumb held either way up.
            Button open = MakeButton(canvas, "PauseButton", font, out Text openLabel);
            RectTransform openRt = open.GetComponent<RectTransform>();
            openRt.anchorMin = new Vector2(1f, 0f);
            openRt.anchorMax = new Vector2(1f, 0f);
            openRt.pivot = new Vector2(1f, 0f);
            openRt.anchoredPosition = new Vector2(-30f, 30f);
            openRt.sizeDelta = new Vector2(132f, 56f);
            openLabel.text = "Menu";
            openLabel.alignment = TextAnchor.MiddleCenter;
            openLabel.fontSize = 20;

            // On top of everything, whenever it happens to be built. Hanging
            // this on call order would mean the scrim sits UNDER the notebook
            // in the case scenes, where it is created before one.
            scrim.SetAsLastSibling();

            var menu = canvas.root.gameObject.AddComponent<PerfectPuzzle.Runtime.PauseMenu>();
            menu.panel = scrim.gameObject;
            menu.headingText = heading;
            menu.titleText = title;
            menu.teachesText = teaches;
            menu.resumeButton = resume;
            menu.openButton = open;
            menu.titleButton = quit;
            menu.soundButton = voices;
            menu.soundPanel = soundPanel.gameObject;
            menu.soundBackButton = soundBack;
            menu.voiceButton = soundVoicesToggle;
            menu.voiceLabel = soundVoicesLabel;
            menu.musicSlider = soundMusic;
            menu.effectsSlider = soundEffects;
            menu.voiceSlider = soundVoice;
            menu.musicValue = soundMusicVal;
            menu.effectsValue = soundEffectsVal;
            menu.voiceValue = soundVoiceVal;
            menu.controlsButton = controls;
            menu.controlsPanel = controlsPanel.gameObject;
            menu.controlsBackButton = controlsBack;
            menu.measuredLabel = menuMeasured;
            menu.bindTexts = menuBinds;
            menu.keyBinds = menuKeys;
            menu.padBinds = menuPads;
            menu.comfort = comfort;
            menu.progress = MakeProgressPanel(scrim, how, font);
            menu.padMap = MakePadMapPanel(scrim, menuRemap, font);
            menu.saveButton = save;
            menu.savedText = saved;
            menu.soundAgainButton = soundAgain;
            return menu;
        }

        /// <summary>
        /// The control map, on a panel of its own over the pause screen.
        ///
        /// Every line here was read out of the code rather than remembered:
        /// PlayerController for the movement keys, CaseRunner for what
        /// advances a line, NotebookPanel for N, PauseMenu for Escape and P,
        /// VoicePlayer for V. A control map that quietly disagrees with the
        /// game is worse than no control map, because the player trusts it
        /// and then blames themselves.
        ///
        /// Opaque and full-bleed on purpose: it has to cover the pause stack
        /// behind it, and its own Image has to eat the presses so the buttons
        /// underneath cannot be hit through it.
        /// </summary>
        /// <summary>
        /// A volume slider with a label and a readout.
        ///
        /// Built tall on purpose. Unity's Slider jumps the handle to a tap
        /// anywhere on its track, so a generous track is a generous touch
        /// target and nobody has to drag a thin bar with a thumb - which is
        /// the interaction this project has had the most trouble with.
        /// </summary>
        private static Slider soundMusic, soundEffects, soundVoice;
        private static Text soundMusicVal, soundEffectsVal, soundVoiceVal;
        private static Button soundVoicesToggle;
        private static Text soundVoicesLabel;

        /// <summary>
        /// Everything about sound, on one panel over the pause screen.
        ///
        /// It takes over the Voices button rather than adding a fourth row,
        /// because the pause stack already runs from +240 to -390 and a phone
        /// held sideways only has about 880 units of height. Switching between
        /// recorded voices and blips belongs here anyway - it was always a
        /// sound setting wearing a button of its own.
        /// </summary>
        /// <summary>
        /// Letters, motion and typing, on a page of its own. Shared by the
        /// pause menu and the title. ComfortPanel does the switching.
        /// </summary>
        public static PerfectPuzzle.Runtime.ComfortPanel MakeComfortPanel(Transform over, Button open, Font font)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var dim = new Color(0.78f, 0.78f, 0.83f);

            RectTransform page = MakePanel(over, "ComfortPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.09f, 1f));
            StretchToParent(page, 0f);
            RectTransform lines = MakeGroup(page, "Lines", 320f, 340f, 0.6f);

            Text heading = MakeText(lines, "ComfortHeading", "Comfort", HeadingFont, 64, FontStyle.Normal, ink);
            Centre(heading.rectTransform, new Vector2(0f, 280f), new Vector2(900f, 70f));

            var comfort = open.gameObject.AddComponent<PerfectPuzzle.Runtime.ComfortPanel>();
            comfort.page = page.gameObject;
            comfort.open = open;

            (Button, Text) Row(string name, float y, string about)
            {
                Button b = MakeButton(lines, name, font, out Text label);
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = 25;
                Centre(b.GetComponent<RectTransform>(), new Vector2(0f, y), new Vector2(440f, 68f));
                Text t = MakeText(lines, name + "About", about, font, 20, FontStyle.Normal, dim);
                Centre(t.rectTransform, new Vector2(0f, y - 60f), new Vector2(780f, 44f));
                return (b, label);
            }
            (comfort.text, comfort.textLabel) = Row("BigText", 178f, "Everything you read, and every button, a size up.");
            (comfort.motion, comfort.motionLabel) = Row("Motion", 38f, "Calm keeps the camera still and the lamps steady. Rooms don't fall into place.");
            (comfort.lines, comfort.linesLabel) = Row("WholeLines", -102f, "For anybody who reads faster than people talk.");

            comfort.close = MakeButton(lines, "ComfortBack", font, out Text backLabel);
            backLabel.text = "Back";
            backLabel.alignment = TextAnchor.MiddleCenter;
            Centre(comfort.close.GetComponent<RectTransform>(), new Vector2(0f, -282f), new Vector2(380f, 64f));
            comfort.close.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            SetDecoration(page);
            page.GetComponent<Image>().raycastTarget = true;
            page.gameObject.SetActive(false);
            return comfort;
        }

        private static Button menuRemap, soundAgain;

        /// <summary>How much of it he has done, and what is next. Shared by the pause menu and the title.</summary>
        public static PerfectPuzzle.Runtime.ProgressPanel MakeProgressPanel(Transform over, Button open, Font font)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var gold = new Color(0.90f, 0.82f, 0.60f);
            RectTransform page = MakePanel(over, "ProgressPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.09f, 1f));
            StretchToParent(page, 0f);
            RectTransform lines = MakeGroup(page, "Lines", 345f, 385f, 0.56f);

            var panel = open.gameObject.AddComponent<PerfectPuzzle.Runtime.ProgressPanel>();
            panel.page = page.gameObject;
            panel.open = open;

            Text heading = MakeText(lines, "ProgressHeading", "How far you've got", HeadingFont, 56, FontStyle.Normal, ink);
            Centre(heading.rectTransform, new Vector2(0f, 310f), new Vector2(900f, 66f));
            panel.percent = MakeText(lines, "Percent", "", font, 30, FontStyle.Bold, gold);
            Centre(panel.percent.rectTransform, new Vector2(0f, 250f), new Vector2(700f, 44f));
            RectTransform track = MakePanel(lines, "Track", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 212f), new Vector2(700f, 20f), new Color(0.17f, 0.17f, 0.22f));
            panel.bar = MakePanel(track, "Bar", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Color(0.86f, 0.68f, 0.28f));
            panel.bar.offsetMin = panel.bar.offsetMax = Vector2.zero;

            panel.whats = new Text[7];
            panel.hows = new Text[7];
            for (int i = 0; i < 7; i++)
            {
                float y = 158f - i * 50f;
                panel.whats[i] = MakeText(lines, $"What{i}", "", font, 25, FontStyle.Bold, ink);
                Centre(panel.whats[i].rectTransform, new Vector2(-120f, y), new Vector2(560f, 44f));
                panel.whats[i].alignment = TextAnchor.MiddleLeft;
                panel.hows[i] = MakeText(lines, $"How{i}", "", font, 24, FontStyle.Normal, gold);
                Centre(panel.hows[i].rectTransform, new Vector2(285f, y), new Vector2(230f, 44f));
                panel.hows[i].alignment = TextAnchor.MiddleRight;
            }

            panel.next = MakeText(lines, "Next", "", font, 24, FontStyle.Italic, ink);
            Centre(panel.next.rectTransform, new Vector2(0f, -238f), new Vector2(820f, 96f));
            panel.next.horizontalOverflow = HorizontalWrapMode.Wrap;

            panel.close = MakeButton(lines, "ProgressBack", font, out Text backLabel);
            backLabel.text = "Back";
            backLabel.alignment = TextAnchor.MiddleCenter;
            Centre(panel.close.GetComponent<RectTransform>(), new Vector2(0f, -335f), new Vector2(380f, 64f));
            panel.close.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            SetDecoration(page);
            page.GetComponent<Image>().raycastTarget = true;
            page.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>Which button does what. Opened from the Controls page.</summary>
        private static PerfectPuzzle.Runtime.PadMapPanel MakePadMapPanel(Transform over, Button open, Font font)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            RectTransform page = MakePanel(over, "PadMapPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.09f, 1f));
            StretchToParent(page, 0f);
            RectTransform lines = MakeGroup(page, "Lines", 345f, 385f, 0.56f);
            var panel = open.gameObject.AddComponent<PerfectPuzzle.Runtime.PadMapPanel>();
            panel.page = page.gameObject;
            panel.open = open;

            Text heading = MakeText(lines, "PadMapHeading", "Controller buttons", HeadingFont, 56, FontStyle.Normal, ink);
            Centre(heading.rectTransform, new Vector2(0f, 310f), new Vector2(900f, 66f));
            panel.note = MakeText(lines, "PadMapNote", "", font, 22, FontStyle.Italic, new Color(0.90f, 0.82f, 0.60f));
            Centre(panel.note.rectTransform, new Vector2(0f, 245f), new Vector2(840f, 44f));

            string[] jobs = { "Talk, examine, choose", "Go back", "A hint, or a note", "Notebook or plan", "Pause", "Walk with" };
            panel.rows = new Button[jobs.Length];
            panel.says = new Text[jobs.Length];
            for (int i = 0; i < jobs.Length; i++)
            {
                Button row = MakeButton(lines, $"Map{i}", font, out Text job);
                Centre(row.GetComponent<RectTransform>(), new Vector2(0f, 180f - i * 72f), new Vector2(760f, 64f));
                row.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);
                job.text = jobs[i];
                job.fontSize = 24;
                job.alignment = TextAnchor.MiddleLeft;
                Text says = MakeText(row.transform, "Says", "", font, 24, FontStyle.Bold, new Color(0.90f, 0.82f, 0.60f));
                StretchToParent(says.rectTransform, 22f);
                says.alignment = TextAnchor.MiddleRight;
                panel.rows[i] = row;
                panel.says[i] = says;
            }

            (Button, Text) Foot(string name, string says, float x)
            {
                Button b = MakeButton(lines, name, font, out Text label);
                label.text = says;
                label.fontSize = 22;
                label.alignment = TextAnchor.MiddleCenter;
                Centre(b.GetComponent<RectTransform>(), new Vector2(x, -335f), new Vector2(370f, 64f));
                b.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);
                return (b, label);
            }
            (panel.reset, _) = Foot("PadMapReset", "Put them back", -195f);
            (panel.close, _) = Foot("PadMapBack", "Back", 195f);

            SetDecoration(page);
            page.GetComponent<Image>().raycastTarget = true;
            page.gameObject.SetActive(false);
            return panel;
        }

        private static Text[] menuBinds;
        private static string[] menuKeys, menuPads;

        private static RectTransform MakeSoundPanel(Transform scrim, Font font,
                                                    out Button back)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var dim = new Color(0.72f, 0.72f, 0.78f);

            RectTransform panel = MakePanel(scrim, "SoundPanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.05f, 0.09f, 1f));
            StretchToParent(panel, 0f);
            RectTransform lines = MakeGroup(panel, "Lines", 310f, 290f, 0.6f);

            Text heading = MakeText(lines, "SoundHeading", "Sound", HeadingFont, 64,
                                    FontStyle.Normal, ink);
            Centre(heading.rectTransform, new Vector2(0f, 270f), new Vector2(900f, 70f));

            soundMusic = MakeVolumeRow(lines, "Music", "Music", font, 150f, out soundMusicVal);
            soundEffects = MakeVolumeRow(lines, "Effects", "Effects", font, 80f, out soundEffectsVal);
            soundVoice = MakeVolumeRow(lines, "Voice", "Voices", font, 10f, out soundVoiceVal);

            Text note = MakeText(lines, "SoundNote",
                                 "The music steps back on its own while anyone is speaking.",
                                 font, 19, FontStyle.Italic, dim);
            Centre(note.rectTransform, new Vector2(0f, -60f), new Vector2(860f, 40f));

            soundVoicesToggle = MakeButton(lines, "VoicesToggle", font, out soundVoicesLabel);
            soundVoicesLabel.alignment = TextAnchor.MiddleCenter;
            soundVoicesLabel.fontSize = 21;
            Centre(soundVoicesToggle.GetComponent<RectTransform>(), new Vector2(-195f, -150f),
                   new Vector2(370f, 60f));
            soundVoicesToggle.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // For a browser that says it is playing and isn't. What it does is most of what a refresh did.
            soundAgain = MakeButton(lines, "SoundAgain", font, out Text againLabel);
            againLabel.text = "No sound? Tap here";
            againLabel.alignment = TextAnchor.MiddleCenter;
            againLabel.fontSize = 21;
            Centre(soundAgain.GetComponent<RectTransform>(), new Vector2(195f, -150f), new Vector2(370f, 60f));
            soundAgain.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            back = MakeButton(lines, "SoundBack", font, out Text backLabel);
            backLabel.text = "Back";
            backLabel.alignment = TextAnchor.MiddleCenter;
            Centre(back.GetComponent<RectTransform>(), new Vector2(0f, -250f),
                   new Vector2(380f, 64f));
            back.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            SetDecoration(panel);
            panel.GetComponent<Image>().raycastTarget = true;

            panel.gameObject.SetActive(false);
            return panel;
        }

        private static Slider MakeVolumeRow(Transform parent, string name, string label,
                                            Font font, float y, out Text readout)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var warm = new Color(0.90f, 0.82f, 0.60f);

            Text caption = MakeText(parent, name + "Label", label, font, 22,
                                    FontStyle.Bold, ink);
            // Three columns that must not touch. Built flush the first time
            // and the track lay over both neighbours: the labels read "Mu",
            // "Effe", "Voic" and the voices readout showed "0%" where it
            // meant 100%. Seen only by opening the panel on the live build,
            // which is the second time this exact mistake has been made on
            // this exact kind of row.
            //
            // label  -370..-170   track  -150..190   readout  210..320
            Centre(caption.rectTransform, new Vector2(-270f, y), new Vector2(200f, 44f));
            caption.alignment = TextAnchor.MiddleRight;

            readout = MakeText(parent, name + "Value", "", font, 20,
                               FontStyle.Normal, warm);
            Centre(readout.rectTransform, new Vector2(265f, y), new Vector2(110f, 44f));
            readout.alignment = TextAnchor.MiddleLeft;

            RectTransform track = MakePanel(parent, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, y),
                new Vector2(340f, 40f), new Color(0.17f, 0.17f, 0.22f));

            RectTransform fill = MakePanel(track, "Fill",
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero,
                Vector2.zero, new Color(0.49f, 0.44f, 0.66f));
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            RectTransform handle = MakePanel(track, "Handle",
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero,
                new Vector2(26f, 0f), new Color(0.88f, 0.86f, 0.80f));

            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            SetDecoration(caption.rectTransform);
            SetDecoration(readout.rectTransform);

            return slider;
        }

        private static Text menuMeasured;

        private static RectTransform MakeControlsPanel(Transform scrim, Font font,
                                                       out Button back)
        {
            var ink = new Color(0.95f, 0.93f, 0.88f);
            var dim = new Color(0.72f, 0.72f, 0.78f);
            var key = new Color(0.90f, 0.82f, 0.60f);

            RectTransform panel = MakePanel(scrim, "ControlsPanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.05f, 0.09f, 1f));
            StretchToParent(panel, 0f);
            RectTransform lines = MakeGroup(panel, "Lines", 340f, 378f, 0.6f);

            Text heading = MakeText(lines, "ControlsHeading", "Controls", HeadingFont, 64,
                                    FontStyle.Normal, ink);
            Centre(heading.rectTransform, new Vector2(0f, 300f), new Vector2(900f, 70f));

            // Action on the left, how you do it on the right. Two columns of
            // one block each, so a long binding wraps under itself instead of
            // shoving the next action sideways.
            // The third is the same thing on a controller, which takes the place
            // of the second while he is holding one. See PauseMenu.
            string[,] rows =
            {
                { "Move",             "W A S D or the arrow keys  ·  tap where to go", "{stick}" },
                { "Talk or examine",  "E, Space or Enter  ·  tap a person or a clue", "{A}" },
                { "Next line",        "E, Space or Enter  ·  tap anywhere", "{A}" },
                { "Answer",           "click or tap an option", "stick to choose, {A} to press  ·  {B} to walk off and think" },
                { "Notebook or plan", "N  ·  tap the notebook, or the seven pieces", "{Y}" },
                { "A hint, or a note","the Hint button  ·  the note in the corner", "{X}" },
                { "Pause",            "Escape or P  ·  the Menu button", "{Menu}" },
                { "Switch voices",    "V  ·  in the menu, under Sound", "in the menu, under Sound" },
            };

            float top = 214f;
            float step = 49f;
            menuBinds = new Text[rows.GetLength(0)];
            menuKeys = new string[rows.GetLength(0)];
            menuPads = new string[rows.GetLength(0)];

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = top - i * step;

                // The two columns meet in the middle with a 20-unit gutter
                // between them: the action's rect ends at -105 and the
                // binding's begins at -85. Built flush the first time, which
                // read as "MoveW A S D" - right-aligned text against
                // left-aligned text with nothing in between.
                //
                // The outer edges stop at -420 and 420, which is inside an
                // 860-unit canvas - the width the live build reports for a
                // phone held upright. Clamping can only widen the gutter,
                // since it shrinks each rect about its own centre.
                Text action = MakeText(lines, $"Action{i}", rows[i, 0], font, 24,
                                       FontStyle.Bold, ink);
                Centre(action.rectTransform, new Vector2(-262.5f, y), new Vector2(315f, 46f));
                action.alignment = TextAnchor.MiddleRight;

                Text bind = MakeText(lines, $"Bind{i}", rows[i, 1], font, 22,
                                     FontStyle.Normal, key);
                Centre(bind.rectTransform, new Vector2(167.5f, y), new Vector2(505f, 46f));
                bind.alignment = TextAnchor.MiddleLeft;
                bind.horizontalOverflow = HorizontalWrapMode.Wrap;
                menuBinds[i] = bind;
                menuKeys[i] = rows[i, 1];
                menuPads[i] = rows[i, 2];
            }

            Text note = MakeText(lines, "ControlsNote",
                                 "Got a controller? Press any button on it, and this page is about that instead.",
                                 font, 19, FontStyle.Italic, dim);
            Centre(note.rectTransform, new Vector2(0f, top - rows.GetLength(0) * step - 24f),
                   new Vector2(860f, 40f));

            // The numbers ScreenFit decided, on screen. An iPhone has no
            // console, so every sizing question so far has been answered from
            // a desktop browser pretending to be a phone - which fakes the
            // safe area AND the dpi, and therefore fakes the canvas size that
            // everything is laid out against. Here they can be photographed.
            Text measured = MakeText(lines, "Measured", "", font, 15,
                                     FontStyle.Normal, new Color(0.55f, 0.55f, 0.62f));
            Centre(measured.rectTransform,
                   new Vector2(0f, top - rows.GetLength(0) * step - 68f),
                   new Vector2(860f, 54f));
            measured.horizontalOverflow = HorizontalWrapMode.Wrap;
            menuMeasured = measured;

            menuRemap = MakeButton(lines, "ControlsRemap", font, out Text remapLabel);
            remapLabel.text = "Change controller buttons";
            remapLabel.alignment = TextAnchor.MiddleCenter;
            remapLabel.fontSize = 22;
            Centre(menuRemap.GetComponent<RectTransform>(), new Vector2(-195f, -340f), new Vector2(370f, 64f));
            menuRemap.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            back = MakeButton(lines, "ControlsBack", font, out Text backLabel);
            backLabel.text = "Back";
            backLabel.alignment = TextAnchor.MiddleCenter;
            Centre(back.GetComponent<RectTransform>(), new Vector2(195f, -340f),
                   new Vector2(370f, 64f));
            back.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // Every caption on here is decoration. Learned the hard way from
            // the Prompt bar, which was a caption nobody had thought about
            // and which silently ate the notebook tab's presses for weeks.
            SetDecoration(panel);

            // ...except the backdrop itself, which has the opposite job: it
            // has to keep eating presses so Resume and Back to the title
            // cannot be hit through the map lying on top of them.
            panel.GetComponent<Image>().raycastTarget = true;

            panel.gameObject.SetActive(false);
            return panel;
        }

        private static void Centre(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (rt.GetComponent<Text>() != null)
                rt.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
        }

        public static void StretchToParent(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
