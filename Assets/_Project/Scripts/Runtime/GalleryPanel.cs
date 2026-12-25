using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// One picture off the wall, twice: what it was, with what it is
    /// underneath, and an edge between them that goes where a finger does.
    ///
    /// The pictures are JPEGs and only the two being looked at are ever
    /// unpacked. Eighteen of them as textures is thirty megabytes nobody asked
    /// for.
    /// </summary>
    public class GalleryPanel : MonoBehaviour
    {
        public PlayerController player;
        public GameObject panel;
        public Text title, count, story, thenLabel, nowLabel;
        public Image thenPlate, nowPlate;
        public RectTransform frame, edge;
        public RawImage now, then;
        public GallerySlide slide;
        public Button leave, older, newer;

        [Tooltip("In the order of GalleryText.Pictures.")]
        public TextAsset[] thens, nows;

        public bool Open => panel != null && panel.activeSelf;

        private const float Shape = 960f / 600f;
        private const string Saved = "gallery.v1";

        private int _at;
        private float _split = 1f, _openedAt, _shownAt, _sayAt = -1f;
        private bool _his;                   // he has got hold of it
        private Vector2 _laidOutFor;
        private Texture2D _a, _b;
        private static int _seen = -1;

        // ------------------------------------------------------------ which ones he has looked at

        private static int Mask
        {
            get { if (_seen < 0) try { _seen = PlayerPrefs.GetInt(Saved, 0); } catch (Exception) { _seen = 0; } return _seen; }
        }

        public static int Seen => Enumerable.Range(0, GalleryText.Pictures.Length).Count(i => (Mask & 1 << i) != 0);

        private static void See(int i)
        {
            if ((Mask & 1 << i) != 0) return;
            _seen |= 1 << i;
            try { PlayerPrefs.SetInt(Saved, _seen); PlayerPrefs.Save(); } catch (Exception) { /* it is still true until the page is closed */ }
        }

        // ------------------------------------------------------------ up and down

        private void Awake()
        {
            leave.onClick.AddListener(() => Press(() => Show(-1)));
            older.onClick.AddListener(() => Press(() => Turn(-1)));
            newer.onClick.AddListener(() => Press(() => Turn(1)));
            slide.Moved = To;
            panel.SetActive(false);
        }

        /// <summary>The tap that opened it is still going down.</summary>
        private void Press(Action what)
        {
            if (!Open || Time.unscaledTime - _openedAt < 0.2f) return;
            AudioManager.Click();
            what();
        }

        /// <summary>Which one, or minus one to step back from it.</summary>
        public void Show(int which)
        {
            bool on = which >= 0;
            if (!on && !Open) return;
            VoicePlayer.Silence();
            _sayAt = -1f;
            if (on != Open)
            {
                panel.SetActive(on);
                if (player != null) player.enabled = !on;
                if (on) { panel.transform.SetAsLastSibling(); _openedAt = Time.unscaledTime; PadFocus.First = slide; }
            }
            if (on) Put(which); else Forget();
        }

        private void Turn(int by) => Show((_at + by + GalleryText.Pictures.Length) % GalleryText.Pictures.Length);

        private void Put(int which)
        {
            _at = which;
            See(which);
            GalleryText.Picture p = GalleryText.Pictures[which];
            title.text = p.Name;
            count.text = $"{which + 1} of {GalleryText.Pictures.Length}";
            story.text = p.Story;
            thenLabel.text = p.Then;
            nowLabel.text = p.Now;

            Unpack(ref _a, thens[which]);
            Unpack(ref _b, nows[which]);
            then.texture = _a;
            now.texture = _b;
            _his = false;
            _split = Comfort.Calm ? 0.5f : 1f;
            _shownAt = Time.unscaledTime;
            _sayAt = Time.unscaledTime + 0.25f;       // after whatever he was thinking when he tapped it has been hushed
            _laidOutFor = Vector2.zero;
            Debug.Log($"Gallery: {p.Name}, {_a.width}x{_a.height}, {Seen} seen.");
        }

        private static void Unpack(ref Texture2D into, TextAsset from)
        {
            if (into == null) into = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            into.LoadImage(from.bytes, false);
        }

        private void Forget()
        {
            then.texture = now.texture = null;
            if (_a != null) Destroy(_a);
            if (_b != null) Destroy(_b);
            _a = _b = null;
        }

        private void OnDestroy() => Forget();

        // ------------------------------------------------------------ the edge

        private void To(float share)
        {
            _his = true;
            Split(share);
        }

        private void Split(float share)
        {
            _split = Mathf.Clamp01(share);
            Vector2 size = now.rectTransform.sizeDelta;
            // The old one is on top, and there is only as much of it as there is.
            then.rectTransform.sizeDelta = new Vector2(size.x * _split, size.y);
            then.uvRect = new Rect(0f, 0f, _split, 1f);
            edge.anchoredPosition = new Vector2(now.rectTransform.anchoredPosition.x + size.x * _split, now.rectTransform.anchoredPosition.y);
            // A label goes when there is none of its half left to be the label of.
            Fade(thenPlate, thenLabel, Mathf.InverseLerp(0.10f, 0.26f, _split));
            Fade(nowPlate, nowLabel, Mathf.InverseLerp(0.90f, 0.74f, _split));
        }

        private static void Fade(Image plate, Text words, float a)
        {
            Color c = plate.color; c.a = 0.82f * a; plate.color = c;
            c = words.color; c.a = a; words.color = c;
        }

        private void Update()
        {
            if (!Open) return;
            if (_sayAt >= 0f && Time.unscaledTime >= _sayAt) { _sayAt = -1f; VoicePlayer.Speak(GalleryText.Pictures[_at].Story); }

            Keyboard k = Keyboard.current;
            if (k != null)
            {
                float push = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1f : 0f);
                if (push != 0f) To(_split + push * Time.unscaledDeltaTime * 0.7f);
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Press(() => Turn(1));
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Press(() => Turn(-1));
            }

            // It shows him how, once, and then it is his.
            if (_his || Comfort.Calm) return;
            float t = Time.unscaledTime - _shownAt - 1.3f;
            Split(1f - 0.5f * Mathf.SmoothStep(0f, 1f, t / 1.5f));
        }

        // ------------------------------------------------------------ where it all goes

        private void LateUpdate()
        {
            if (!Open) return;
            Vector2 room = ((RectTransform)panel.transform).rect.size;
            if (room.x < 1f || (room - _laidOutFor).sqrMagnitude < 1f) return;
            _laidOutFor = room;
            Lay(room.x, room.y);
            Split(_split);

            string At(Component c) { var rt = (RectTransform)c.transform; Vector3 p = ((RectTransform)panel.transform).InverseTransformPoint(rt.TransformPoint(rt.rect.center)); return $"{p.x / room.x + 0.5f:0.000},{0.5f - p.y / room.y:0.000}"; }
            Debug.Log($"Gallery: on {room.x:0}x{room.y:0}, words at {story.fontSize}. " + string.Join(" ", new Component[] { leave, older, newer, now }.Select(c => $"{c.name}={At(c)}")) + $" wide={now.rectTransform.sizeDelta.x / room.x:0.000}");
        }

        private static void Set(Component what, float x, float y, float w, float h)
        {
            var rt = (RectTransform)what.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static float Tall(Text t, float w)
        {
            TextGenerationSettings s = t.GetGenerationSettings(new Vector2(w, 0f));
            s.generateOutOfBounds = true;
            return t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, s) / t.pixelsPerUnit + 4f;
        }

        private void Lay(float w, float h)
        {
            const float Gap = 26f, Bar = 70f, Line = 78f, Gilt = 16f;
            float m = Mathf.Clamp(w * 0.028f, 22f, 56f), wide = w - 2f * m;
            bool tall = h > w * 1.02f;
            if (!tall && w < h * 1.5f) { Hang(w, h, m, Gap, Bar, Gilt); return; }

            // Beside the words if there is room beside them, and above them if there isn't.
            float side = tall ? 0f : Mathf.Clamp(w * 0.29f, 380f, 620f);
            float pw = tall ? wide - 2f * Gilt : wide - side - Gap * 1.4f - 2f * Gilt, ph = pw / Shape;
            float most = tall ? h * 0.46f : h - 2f * m - 2f * Gilt;
            if (ph > most) { ph = most; pw = ph * Shape; }

            float fw = pw + 2f * Gilt, fh = ph + 2f * Gilt, top;
            if (tall)
            {
                int size = 34;
                do story.fontSize = size--; while (Tall(story, wide) > h - 2f * m - Line * 2f - fh - Bar - Gap * 2.5f && size > 21);
                float words = Tall(story, wide), all = Line + 34f + fh + Gap + words + Gap + Bar;
                top = Mathf.Max(m, (h - all) * 0.45f);
                Set(title, m, top, wide, Line);
                Set(count, m, top + Line - 6f, wide, 34f);
                float py = top + Line + 34f;
                Set(frame, (w - fw) / 2f, py, fw, fh);
                Set(story, m, py + fh + Gap, wide, words);
                Buttons(m, Mathf.Min(h - m - Bar, py + fh + Gap + words + Gap), wide, Bar);
            }
            else
            {
                float whole = fw + Gap * 1.4f + side, x = (w - whole) / 2f, sx = x + fw + Gap * 1.4f;
                top = (h - fh) / 2f;
                Set(frame, x, top, fw, fh);
                // The words may use more height than the picture has, on a phone.
                float space = Mathf.Max(fh, h - 2f * m), named = Tall(title, side), from = (h - space) / 2f;
                int size = h > 900f ? 34 : 31;
                do story.fontSize = size--; while (Tall(story, side) > space - named - 34f - Bar - Gap * 1.6f && size > 19);
                float words = Tall(story, side), all = named + 34f + Gap * 0.5f + words + Gap + Bar;
                float y = from + Mathf.Max(0f, (space - all) / 2f);
                Set(title, sx, y, side, named);
                Set(count, sx, y + named - 4f, side, 34f);
                Set(story, sx, y + named + 34f + Gap * 0.5f, side, words);
                Buttons(sx, y + all - Bar, side, Bar);
            }

            Glaze(pw, ph, Gilt);
        }

        /// <summary>
        /// On a tablet: the picture as big as it will go, and everything there
        /// is to say about it on a card underneath, the way a gallery would.
        /// </summary>
        private void Hang(float w, float h, float m, float gap, float bar, float gilt)
        {
            const float Left = 440f;
            float pw = w - 2f * m - 2f * gilt, ph = pw / Shape, words;
            int size = 33;
            do { story.fontSize = size--; words = Tall(story, w - 2f * m - Left - gap * 2f); } while (words > h * 0.24f && size > 21);
            float named = Tall(title, Left), card = Mathf.Max(words, named + 40f + gap * 0.7f + bar);
            float most = h - 2f * m - card - gap * 1.3f - 2f * gilt;
            if (ph > most) { ph = most; pw = ph * Shape; }

            float fw = pw + 2f * gilt, fh = ph + 2f * gilt, y = (h - fh - gap * 1.3f - card) / 2f, x = (w - fw) / 2f, under = y + fh + gap * 1.3f;
            Set(frame, x, y, fw, fh);
            Set(title, x, under - 6f, Left, named);
            Set(count, x, under + named - 8f, Left, 34f);
            Buttons(x, under + card - bar, Left, bar);
            Set(story, x + Left + gap * 2f, under, fw - Left - gap * 2f, card);
            // The picture came out narrower than the page, so the words did as well.
            while (Tall(story, fw - Left - gap * 2f) > card + 4f && story.fontSize > 21) story.fontSize--;
            Glaze(pw, ph, gilt);
        }

        /// <summary>What goes inside the frame, once the frame is up.</summary>
        private void Glaze(float pw, float ph, float Gilt)
        {
            float fw = pw + 2f * Gilt, fh = ph + 2f * Gilt;
            Set(now, Gilt, Gilt, pw, ph);
            Set(then, Gilt, Gilt, pw, ph);
            Set(slide, 0f, 0f, fw, fh);
            edge.anchorMin = edge.anchorMax = new Vector2(0f, 1f);
            edge.pivot = new Vector2(0.5f, 1f);
            edge.sizeDelta = new Vector2(8f, ph);

            int small = pw > 800f ? 25 : 21;
            Plate(thenPlate, thenLabel, small, Gilt + 12f, Gilt + ph - small * 1.7f - 12f, false, pw);
            Plate(nowPlate, nowLabel, small, Gilt + pw - 12f, Gilt + ph - small * 1.7f - 12f, true, pw);
        }

        private static void Plate(Image plate, Text words, int size, float x, float y, bool right, float pw)
        {
            words.fontSize = size;
            float w = Mathf.Min(words.preferredWidth + 30f, pw * 0.46f);
            Set(plate, right ? x - w : x, y, w, size * 1.7f);
        }

        private void Buttons(float x, float y, float w, float h)
        {
            const float Gap = 14f, Small = 78f;
            Set(older, x, y, Small, h);
            Set(newer, x + Small + Gap, y, Small, h);
            Set(leave, x + 2f * (Small + Gap), y, Mathf.Min(w - 2f * (Small + Gap), 340f), h);
        }
    }
}
