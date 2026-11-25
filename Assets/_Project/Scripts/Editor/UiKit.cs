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

            // TMP Essentials are not imported, so everything uses the built-in
            // legacy font. Changing that means importing TMP across every scene.
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return canvas;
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
