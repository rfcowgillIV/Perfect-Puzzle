using PerfectPuzzle.Runtime;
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
            go.GetComponent<Image>().color = new Color(0.22f, 0.25f, 0.34f, 1f);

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

            Text paused = MakeText(scrim, "Paused", "Paused", font, 64, FontStyle.Bold, ink);
            Centre(paused.rectTransform, new Vector2(0f, 240f), new Vector2(1200f, 90f));

            Text heading = MakeText(scrim, "Heading", "", font, 30, FontStyle.Bold, dim);
            Centre(heading.rectTransform, new Vector2(0f, 130f), new Vector2(1200f, 50f));

            Text title = MakeText(scrim, "CaseTitle", "", font, 44, FontStyle.Bold, ink);
            Centre(title.rectTransform, new Vector2(0f, 70f), new Vector2(1200f, 70f));

            Text teaches = MakeText(scrim, "Teaches", "", font, 24, FontStyle.Italic, dim);
            Centre(teaches.rectTransform, new Vector2(0f, -10f), new Vector2(1000f, 90f));
            teaches.alignment = TextAnchor.UpperCenter;

            Button resume = MakeButton(scrim, "Resume", font, out Text resumeLabel);
            resumeLabel.text = "Resume";
            resumeLabel.alignment = TextAnchor.MiddleCenter;
            Centre(resume.GetComponent<RectTransform>(), new Vector2(0f, -150f),
                   new Vector2(380f, 64f));

            // Between Resume and Back to the title: it is a setting people
            // will reach for more than once, and Brandon may want to hear the
            // beeps for the novelty after hearing the real thing.
            Button voices = MakeButton(scrim, "Voices", font, out Text voicesLabel);
            voicesLabel.text = "Voices: recorded";
            voicesLabel.alignment = TextAnchor.MiddleCenter;
            Centre(voices.GetComponent<RectTransform>(), new Vector2(0f, -230f),
                   new Vector2(380f, 64f));
            voices.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            Button quit = MakeButton(scrim, "BackToTitle", font, out Text quitLabel);
            quitLabel.text = "Back to the title";
            quitLabel.alignment = TextAnchor.MiddleCenter;
            Centre(quit.GetComponent<RectTransform>(), new Vector2(0f, -310f),
                   new Vector2(380f, 64f));
            quit.GetComponent<Image>().color = new Color(0.20f, 0.19f, 0.24f);

            // Brighter than it looks like it needs to be. The scrim is only
            // partly opaque, so this line sits over whatever the room has
            // there - in Case 3 that is the detective himself, and at 0.5
            // grey it vanished into him.
            Text hint = MakeText(scrim, "Hint", "Menu, Escape or P opens this  ·  V switches voices",
                                 font, 18, FontStyle.Normal,
                                 new Color(0.74f, 0.74f, 0.78f));
            Centre(hint.rectTransform, new Vector2(0f, -390f), new Vector2(800f, 40f));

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
            menu.voiceButton = voices;
            menu.voiceLabel = voicesLabel;
            return menu;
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
