using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The desk, looked at from the chair: today's case, everybody who might
    /// have done it, and the picture that gets one piece bigger every time.
    ///
    /// Tapping somebody is only ever a note to yourself. Nothing counts until
    /// he has said that he knows who it was.
    /// </summary>
    public class DailyDesk : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public Button button;
            public Image face, portrait;
            public Text who, words, mark;
            public GameObject cross;
        }

        public PlayerController player;
        public GameObject panel;
        public Text title, date, story, message, clues;
        public Image page;
        public Card[] cards;
        public Button accuse, ask, leave, older, newer, look;

        [Header("Afterwards")]
        public Image culprit;
        public Text verdict;

        [Header("The picture")]
        public RectTransform frame;
        public RawImage picture, cover;
        public TextAsset cut;
        public Text tally;

        [Tooltip("In the order of DailyText.Cast.")]
        public Sprite[] portraits;

        /// <summary>Two of the ten don't say anything when they are caught. Not in words.</summary>
        [NonSerialized] public Dog[] dogs;

        public bool Open => panel != null && panel.activeSelf;

        /// <summary>What he had worked out, for as long as the page is open. Putting it down is not giving up.</summary>
        private class Notes { public int[] Marks; public int Goes, Hints; public string Said; }
        private static readonly Dictionary<int, Notes> Kept = new Dictionary<int, Notes>();

        private enum Showing { Case, Answer, Picture }

        private DailyCase _case;
        private Notes _n;
        private Showing _showing;
        private bool _naming;
        private int _picked = -1;
        private float _openedAt, _fresh = -1f;
        private Vector2 _laidOutFor;
        private Texture2D _cover;
        private ushort[] _ids;
        private int _newPiece = -1;

        private static readonly Color Face = new Color(0.30f, 0.26f, 0.32f), Named = new Color(0.78f, 0.58f, 0.24f), Struck = new Color(0.17f, 0.15f, 0.18f);

        private void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                cards[i].button.onClick.AddListener(() => Tap(k));
            }
            accuse.onClick.AddListener(() => Press(Accuse));
            ask.onClick.AddListener(() => Press(Ask));
            leave.onClick.AddListener(() => Press(() => { if (!Back()) Show(false); }));
            older.onClick.AddListener(() => Press(() => Turn(-1)));
            newer.onClick.AddListener(() => Press(() => Turn(1)));
            look.onClick.AddListener(() => Press(() => { _showing = _showing == Showing.Picture ? Showing.Case : Showing.Picture; Draw(); }));
            panel.SetActive(false);
        }

        /// <summary>The tap that opened it is still going down.</summary>
        private void Press(Action what)
        {
            if (!Open || Time.unscaledTime - _openedAt < 0.2f) return;
            AudioManager.Click();
            what();
        }

        public void Show(bool on)
        {
            if (panel.activeSelf == on) return;
            panel.SetActive(on);
            if (player != null) player.enabled = !on;
            VoicePlayer.Silence();
            _toSay.Clear();
            if (!on) return;
            panel.transform.SetAsLastSibling();
            _openedAt = Time.unscaledTime;
            Put(Daily.Today);
        }

        /// <summary>One step back, if there is one to take. Otherwise it is time to get up.</summary>
        public bool Back()
        {
            if (_picked >= 0) { _picked = -1; Draw(); return true; }
            if (_naming) { _naming = false; Draw(); return true; }
            if (_showing == Showing.Picture) { _showing = Showing.Case; Draw(); return true; }
            return false;
        }

        private void Turn(int days) => Put(Mathf.Clamp(_case.Number + days, 1, Daily.Today));

        private void Put(int number)
        {
            VoicePlayer.Silence();
            _toSay.Clear();
            _case = DailyCase.For(DailyCase.DayOf(number));
            if (!Kept.TryGetValue(number, out _n)) Kept[number] = _n = new Notes { Marks = new int[_case.Suspects.Length] };
            _naming = false;
            _picked = -1;
            _newPiece = -1;
            _showing = Showing.Case;
            Debug.Log($"Desk: No. {number}, {_case.Title}, {_case.Kind}, {(Daily.Solved(number) ? "solved" : "not solved")}.");
            Draw();
        }

        // ------------------------------------------------------------ working it out

        private bool Order => _case.Kind == DailyCase.Kinds.Order;
        private bool Done => Daily.Solved(_case.Number);

        /// <summary>
        /// Tapping somebody used to put a red cross on him. It was a note to
        /// yourself, and it said so in small letters underneath, but what a
        /// red cross looks like is "wrong". Anybody who tapped the right one
        /// first would have been told, as far as he could see, that it wasn't.
        ///
        /// So now it asks. It was, or it wasn't, on the buttons at the bottom.
        /// Putting them in order is only numbers, and nobody takes a number
        /// for an answer, so that one stays as it was.
        /// </summary>
        private void Tap(int i)
        {
            if (!Open || Done || _showing != Showing.Case || i >= _case.Suspects.Length || Time.unscaledTime - _openedAt < 0.2f) return;
            if (_naming) { Name(i); return; }
            AudioManager.Click();
            if (Order)
            {
                // The next place nobody else is standing in, and then back to none.
                int at = _n.Marks[i];
                do at++; while (at <= _n.Marks.Length && _n.Marks.Where((m, k) => k != i).Contains(at));
                _n.Marks[i] = at > _n.Marks.Length ? 0 : at;
            }
            else if (_n.Marks[i] > 0) { _n.Marks[i] = 0; _picked = -1; }
            else _picked = _picked == i ? -1 : i;
            _n.Said = null;
            Draw();
        }

        /// <summary>"It wasn't." If there is only one of them left, he will want to know.</summary>
        private void CrossOff(int i)
        {
            _n.Marks[i] = 1;
            _picked = -1;
            int[] left = Enumerable.Range(0, _case.Suspects.Length).Where(k => _n.Marks[k] == 0).ToArray();
            _n.Said = left.Length == 0 ? "That's everybody. It was somebody." : left.Length == 1 ? $"That only leaves {_case.Suspects[left[0]].Who.Name}." : null;
            Draw();
        }

        private void Accuse()
        {
            if (_picked >= 0) { Name(_picked); return; }
            _naming = !_naming;
            _n.Said = null;
            Draw();
        }

        private void Name(int i)
        {
            _naming = false;
            _picked = -1;
            _n.Goes++;
            Debug.Log($"Desk: said it was {_case.Suspects[i].Who.Name}. {(i == _case.Answer ? "It was." : "It wasn't.")}");
            if (i != _case.Answer)
            {
                AudioManager.Wrong();
                _n.Said = _case.Why(i);
                if (!Order) _n.Marks[i] = 1;
                Draw();
                return;
            }
            AudioManager.Solved();
            Daily.Solve(_case.Number, _n.Goes + _n.Hints);
            _newPiece = Daily.PieceFor(_case.Number);
            _fresh = Time.unscaledTime;
            Draw();

            // The one who did it, and then Freddie, who has been waiting to say something.
            _toSay.Clear();
            _toSay.Enqueue(_case.Excuse);
            if (FirstGo) _toSay.Enqueue(Remark);
            else if (_case.Number == Daily.Today) _toSay.Enqueue(DailyText.Tomorrow);
            _sayAt = Time.unscaledTime + 0.9f;
            string key = _case.Suspects[_case.Answer].Who.Key;
            Dog dog = dogs == null || dogs.Length < 2 ? null : key == "ollie" ? dogs[0] : key == "rufus" ? dogs[1] : null;
            if (dog != null && dog.barks.Length > 0) AudioManager.Instance?.Play(dog.barks[_case.Number % dog.barks.Length]);
        }

        private readonly Queue<string> _toSay = new Queue<string>();
        private float _sayAt;

        private bool FirstGo => Daily.Goes(_case.Number) == 1;
        private string Remark => DailyText.FirstGo[_case.Number % DailyText.FirstGo.Length];

        private void Say()
        {
            if (_toSay.Count == 0 || Time.unscaledTime < _sayAt) return;
            _sayAt = Time.unscaledTime + VoicePlayer.Speak(_toSay.Dequeue()) + 0.7f;
        }

        /// <summary>The Professor will do one for you. He would do them all, if you let him.</summary>
        private void Ask()
        {
            if (_picked >= 0) { CrossOff(_picked); return; }
            int[] wrong = Enumerable.Range(0, _case.Suspects.Length).Where(i => i != _case.Answer && (Order ? !Placed(i) : _n.Marks[i] == 0)).ToArray();
            if (wrong.Length == 0)
            {
                _n.Said = Order ? "\"You've got all of them,\" says Professor Aha. \"Who does that leave?\"" : "\"There's only one left,\" says Professor Aha. \"You don't need me.\"";
                Draw();
                return;
            }
            int who = wrong[0];
            _n.Hints++;
            string why = _case.Why(who);
            int stop = why.IndexOf(". ", StringComparison.Ordinal);
            if (Order) Place(who); else _n.Marks[who] = 1;
            _n.Said = Order ? $"\"{why.Substring(stop + 2).TrimEnd('.')},\" says Professor Aha." : $"\"{why.Substring(0, stop)},\" says Professor Aha. \"{why.Substring(stop + 2)}\"";
            Draw();
        }

        private int PlaceOf(int i)
        {
            string why = _case.Why(i);
            string[] nth = { "first", "second", "third", "fourth", "fifth" };
            int k = Array.FindIndex(nth, w => why.EndsWith(w + ".", StringComparison.Ordinal));
            return k < 0 ? _case.Suspects.Length : k + 1;
        }

        private bool Placed(int i) => _n.Marks[i] == PlaceOf(i);

        private void Place(int i)
        {
            int at = PlaceOf(i);
            for (int k = 0; k < _n.Marks.Length; k++) if (_n.Marks[k] == at) _n.Marks[k] = 0;
            _n.Marks[i] = at;
        }

        // ------------------------------------------------------------ what is on it

        private void Draw()
        {
            if (_showing == Showing.Answer || _showing == Showing.Case) _showing = Done ? Showing.Answer : Showing.Case;
            bool work = _showing == Showing.Case, answer = _showing == Showing.Answer, all = _showing == Showing.Picture;

            title.text = all ? "The picture" : _case.Title;
            date.text = all ? "" : $"No. {_case.Number}   {_case.Date:dddd, MMMM} {_case.Date.Day}";
            older.gameObject.SetActive(!all);
            newer.gameObject.SetActive(!all);
            older.interactable = _case.Number > 1;
            newer.interactable = _case.Number < Daily.Today;

            story.gameObject.SetActive(work);
            story.text = $"{_case.What.Opening}\n{_case.Setting}";
            page.gameObject.SetActive(work);
            var lines = new List<string> { $"<b>{_case.Rule}</b>" };
            for (int i = 0; i < _case.Clues.Length; i++) lines.Add($"{i + 1}.  {_case.Clues[i]}");
            lines.Add($"<b>{_case.Question}</b>");
            clues.text = string.Join("\n\n", lines);

            message.gameObject.SetActive(work);
            message.text = _picked >= 0 ? $"Was it {_case.Suspects[_picked].Who.Name}?" : _naming ? "Tap whoever it was."
                : _n.Said ?? (Order ? "Tap somebody to number them. It's only a note to yourself." : "Tap somebody. Was it them, or wasn't it?");
            message.color = _naming || _picked >= 0 ? new Color(1f, 0.86f, 0.5f) : new Color(0.93f, 0.90f, 0.84f);

            for (int i = 0; i < cards.Length; i++)
            {
                Card c = cards[i];
                bool on = work && i < _case.Suspects.Length;
                c.button.gameObject.SetActive(on);
                if (!on) continue;
                DailyCase.Suspect s = _case.Suspects[i];
                bool out_ = !Order && _n.Marks[i] > 0;
                c.portrait.sprite = portraits[Array.IndexOf(DailyText.Cast, s.Who)];
                c.portrait.color = new Color(1f, 1f, 1f, out_ ? 0.3f : 1f);
                c.who.text = s.Who.Start;
                c.words.text = s.Says ?? string.Join("\n", s.Facts);
                Color ink = new Color(0.96f, 0.92f, 0.86f, out_ ? 0.4f : 1f);
                c.who.color = new Color(1f, 0.86f, 0.55f, ink.a);
                c.words.color = ink;
                c.cross.SetActive(out_);
                c.mark.text = Order && _n.Marks[i] > 0 ? _n.Marks[i].ToString() : "";
                c.face.color = _naming || i == _picked ? Named : out_ ? Struck : Face;
            }

            accuse.gameObject.SetActive(work);
            accuse.GetComponentInChildren<Text>().text = _picked >= 0 ? "It was" : _naming ? "Not yet" : "I know who it was";
            ask.gameObject.SetActive(work && !_naming);
            ask.GetComponentInChildren<Text>().text = _picked >= 0 ? "It wasn't" : "Ask the Professor";
            look.gameObject.SetActive(!all && Daily.Count > 0 && _picked < 0);
            look.GetComponentInChildren<Text>().text = "The picture";
            leave.GetComponentInChildren<Text>().text = all ? "Back" : _picked >= 0 ? "Not sure" : "Leave it for now";

            culprit.gameObject.SetActive(answer);
            verdict.gameObject.SetActive(answer);
            frame.gameObject.SetActive(answer || all);
            tally.gameObject.SetActive(answer || all);
            if (answer)
            {
                look.gameObject.SetActive(true);
                look.GetComponentInChildren<Text>().text = "A closer look";
                leave.GetComponentInChildren<Text>().text = "Leave it there";
                DailyCase.Suspect s = _case.Suspects[_case.Answer];
                culprit.sprite = portraits[Array.IndexOf(DailyText.Cast, s.Who)];
                verdict.text = $"<b>It was {s.Who.Name}.</b>\n\n{_case.Excuse}\n\n{_case.What.Closing}" +
                               (FirstGo ? $"\n\n{Remark}" : _case.Number == Daily.Today ? $"\n\n{DailyText.Tomorrow}" : "");
            }
            if (answer || all) Uncover();
            _laidOutFor = Vector2.zero;
        }

        private string Tally()
        {
            int n = Daily.Count, row = Daily.Running;
            if (n >= Daily.Days) return DailyText.Whole;
            string s = _newPiece >= 0 ? "One more piece. " : "";
            s += n == 1 ? $"That's one, out of {Daily.Days}." : $"That's {n}, out of {Daily.Days}.";
            return row > 1 && _case.Number == Daily.Today ? $"{s} {row} days in a row." : s;
        }

        // ------------------------------------------------------------ the picture

        /// <summary>
        /// A lid with holes in it, over the whole picture. The holes are the
        /// shape of the pieces, and so are the pencil lines on the lid.
        /// </summary>
        private void Uncover()
        {
            const int W = 432, H = 224;
            if (_ids == null)
            {
                byte[] b = cut.bytes;
                _ids = new ushort[W * H];
                for (int i = 0; i < _ids.Length; i++) _ids[i] = (ushort)(b[2 * i] | b[2 * i + 1] << 8);
                _cover = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                cover.texture = _cover;
            }
            var shown = new bool[Daily.Across * Daily.Down];
            foreach (int g in Daily.Given) shown[g] = true;
            for (int d = 1; d <= Daily.Days; d++)
                if (Daily.Solved(d) && Daily.PieceFor(d) is int p && p >= 0 && p != _newPiece) shown[p] = true;
            bool whole = Daily.Count >= Daily.Days;

            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, id = _ids[i];
                    bool seam = x > 0 && _ids[i - 1] != id || y > 0 && _ids[i - W] != id;
                    px[(H - 1 - y) * W + x] = shown[id]
                        ? new Color32(8, 8, 20, (byte)(seam && !whole ? 90 : 0))
                        : seam ? new Color32(92, 72, 58, 255) : new Color32(66, 50, 42, 255);
                }
            _cover.SetPixels32(px);
            _cover.Apply(false);
            tally.text = Tally();
        }

        private void Update()
        {
            if (Open) Say();

            // The new one goes in a moment after he has been told who it was.
            if (!Open || _newPiece < 0 || Time.unscaledTime - _fresh < 1.1f) return;
            string says = Tally();
            _newPiece = -1;
            Uncover();
            tally.text = says;
            AudioManager.Swap();
        }

        // ------------------------------------------------------------ where it all goes

        private void LateUpdate()
        {
            if (!Open) return;
            Vector2 room = ((RectTransform)panel.transform).rect.size;
            if (room.x < 1f || (room - _laidOutFor).sqrMagnitude < 1f) return;
            _laidOutFor = room;
            Lay(room.x, room.y);

            // Where everything went, as a share of the screen, so that something with no eyes can play it.
            string At(Component c) { var rt = (RectTransform)c.transform; Vector3 p = ((RectTransform)panel.transform).InverseTransformPoint(rt.TransformPoint(rt.rect.center)); return $"{p.x / room.x + 0.5f:0.000},{0.5f - p.y / room.y:0.000}"; }
            Debug.Log($"Desk: {_showing} on {room.x:0}x{room.y:0}. " + string.Join(" ", new[] { accuse, ask, look, leave, older, newer }.Where(b => b.gameObject.activeSelf).Select(b => $"{b.name}={At(b)}")) +
                      " " + string.Join(" ", cards.Where(c => c.button.gameObject.activeSelf).Select((c, i) => $"card{i}={At(c.button)}")));
        }

        private static void Set(Component what, float x, float y, float w, float h)
        {
            var rt = (RectTransform)what.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>How tall these words are at this width.</summary>
        private static float Tall(Text t, float w)
        {
            TextGenerationSettings s = t.GetGenerationSettings(new Vector2(w, 0f));
            s.generateOutOfBounds = true;
            return t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, s) / t.pixelsPerUnit + 4f;
        }

        private void Lay(float w, float h)
        {
            const float Gap = 18f, Bar = 66f;
            float m = Mathf.Clamp(w * 0.022f, 20f, 40f), wide = Mathf.Min(w - 2f * m, 1760f), x = (w - wide) / 2f, y = m;
            bool tall = h > w * 1.05f;

            // The top line: what it is called, and which day it is.
            Set(title, x, y, wide, 74f);
            title.alignment = TextAnchor.MiddleLeft;
            if (tall) y += 78f;
            float dates = tall ? wide : Mathf.Min(wide * 0.42f, 620f), dx = tall ? x : x + wide - dates;
            if (!tall) title.rectTransform.sizeDelta = new Vector2(wide - (_showing == Showing.Picture ? 0f : dates + Gap), 74f);
            Set(older, dx, y + 5f, 64f, 60f);
            Set(newer, dx + dates - 64f, y + 5f, 64f, 60f);
            Set(date, dx + 64f, y + 5f, dates - 128f, 60f);
            y += (_showing == Showing.Picture && tall ? 0f : 74f) + Gap * 0.6f;

            // The bottom line: what can be done about it.
            float foot = h - m;
            var row = new[] { accuse, ask, look, leave }.Where(b => b.gameObject.activeSelf).ToList();
            if (tall && row.Count > 2)
            {
                for (int i = 0; i < row.Count; i++) Set(row[i], x + (i % 2) * (wide + Gap) / 2f, foot - Bar * (2 - i / 2) - Gap * 0.6f * (1 - i / 2), (wide - Gap) / 2f, Bar);
                foot -= 2f * Bar + Gap * 1.6f;
            }
            else
            {
                float one = Mathf.Min((wide - Gap * (row.Count - 1)) / row.Count, 400f), all = one * row.Count + Gap * (row.Count - 1);
                for (int i = 0; i < row.Count; i++) Set(row[i], x + (wide - all) / 2f + i * (one + Gap), foot - Bar, one, Bar);
                foot -= Bar + Gap;
            }

            if (_showing == Showing.Picture) { LayPicture(x, y, wide, foot - y - 60f, true); return; }
            if (_showing == Showing.Answer) { LayAnswer(x, y, wide, foot - y, tall); return; }

            int n = _case.Suspects.Length, across = tall && w < 1000f ? 2 : 3;
            if (n == 4) across = 2;
            int rows = (n + across - 1) / across;
            // A tablet has room to spare, and is held further away.
            bool roomy = foot - y > (tall ? 1000f : 700f) && w > 900f;
            story.fontSize = message.fontSize = roomy ? 29 : 25;
            float left = tall ? wide : Mathf.Round(wide * 0.60f), told = Tall(story, left);
            Set(story, x, y, left, told);
            float cy = y + told + Gap, say = 66f;

            float pageW = tall ? wide : wide - left - Gap, pageX = tall ? x : x + left + Gap;
            int size = roomy ? 32 : 27;
            float need;
            do { clues.fontSize = size--; need = Tall(clues, pageW - 64f) + 52f; } while (need > (tall ? h * 0.36f : foot - y) && size > 19);

            float space = foot - cy - say - Gap - (tall ? need + Gap : 0f);
            float ch = Mathf.Clamp((space - Gap * (rows - 1)) / rows, 128f, roomy ? 292f : _case.Kind == DailyCase.Kinds.Order ? 190f : 230f), cw = (left - Gap * (across - 1)) / across;
            float after = cy + rows * ch + (rows - 1) * Gap + Gap * 0.6f;

            // What is left over goes above it as well as below.
            float spare = Mathf.Max(0f, foot - (tall ? after + say + Gap * 0.6f + need : Mathf.Max(after + say, y + need))) * 0.4f;
            y += spare;
            cy += spare;
            after += spare;
            Set(story, x, y, left, told);
            for (int i = 0; i < n; i++) LayCard(cards[i], x + i % across * (cw + Gap), cy + i / across * (ch + Gap), cw, ch);
            Set(message, x, after, left, say);
            if (tall) Set(page, pageX, after + say + Gap * 0.6f, pageW, need);
            else Set(page, pageX, y, pageW, Mathf.Max(need, Mathf.Min(after + say, foot) - y));
            Set(clues, 32f, 26f, pageW - 64f, need - 52f);
        }

        private static void LayCard(Card c, float x, float y, float w, float h)
        {
            Set(c.button, x, y, w, h);
            // Whole pixels, or the faces come out uneven.
            float px = Mathf.Clamp(Mathf.Floor((h - 20f) / 40f * 2f) / 2f, 2.5f, 6f);
            if (w < 420f) px = Mathf.Min(px, w < 300f ? 3f : 4f);
            float pw = 32f * px, ph = 40f * px, tx = pw + 20f;
            Set(c.portrait, 8f, (h - ph) / 2f, pw, ph);
            Set(c.cross.transform, 8f, (h - ph) / 2f, pw, ph);
            float tw = w - tx - 12f;
            // A long name in a narrow card goes on two lines. It was getting smaller instead.
            bool alone = c.words.text == "";
            c.who.fontSize = h > 240f ? 30 : 26;
            float named = Tall(c.who, tw);
            c.who.alignment = alone ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft;
            int size = h > 240f ? 29 : 24;
            // And "the greenhouse" stays on one.
            bool Broken() => c.words.text.Contains("\n") && Tall(c.words, tw) > Tall(c.words, 4000f) + 2f;
            do c.words.fontSize = size--; while ((Tall(c.words, tw) > h - named - 22f || Broken()) && size > 16);
            float block = named + 4f + Tall(c.words, tw), top = h > 240f ? (h - block) / 2f : 10f;
            Set(c.who, tx, alone ? 0f : top, tw, alone ? h : named);
            Set(c.words, tx, top + named + 4f, tw, h - top - named - 8f);
            Set(c.mark, w - 74f, 0f, 64f, h);
        }

        private void LayAnswer(float x, float y, float wide, float h, bool tall)
        {
            const float Gap = 22f;
            int size = !tall && h > 760f ? 32 : 28;
            if (tall)
            {
                float ph = Mathf.Min(wide * 224f / 432f + 60f, h * 0.44f);
                Set(culprit, x, y, 32f * 6f, 40f * 6f);
                do verdict.fontSize = size--; while (Tall(verdict, wide - 32f * 6f - Gap) > h - ph - Gap && size > 19);
                Set(verdict, x + 32f * 6f + Gap, y + 8f, wide - 32f * 6f - Gap, h - ph - Gap);
                LayPicture(x, y + h - ph, wide, ph - 60f, false);
                return;
            }
            float left = Mathf.Round(wide * (h > 760f ? 0.42f : 0.47f)), px = 5f, tw = left - 32f * px - Gap;
            do verdict.fontSize = size--; while (Tall(verdict, tw) > h - 20f && size > 19);
            float th = Tall(verdict, tw), top = y + Mathf.Max(0f, (h - Mathf.Max(th, 40f * px)) / 2f - 20f);
            Set(culprit, x, top - 14f, 32f * px, 40f * px);
            Set(verdict, x + 32f * px + Gap, top, tw, th);
            LayPicture(x + left + Gap, y, wide - left - Gap, h - 60f, true);
        }

        /// <summary>As big as it will go in the space, with what it says about itself underneath.</summary>
        private void LayPicture(float x, float y, float w, float h, bool middle)
        {
            const float Edge = 10f;
            float k = Mathf.Min((w - 2f * Edge) / 432f, (h - 2f * Edge) / 224f), pw = 432f * k, ph = 224f * k;
            float px = x + (w - pw) / 2f - Edge, py = y + (middle ? (h - ph) / 2f - Edge : 0f);
            Set(frame, px, py, pw + 2f * Edge, ph + 2f * Edge);
            Set(picture, Edge, Edge, pw, ph);
            Set(cover, Edge, Edge, pw, ph);
            Set(tally, x, py + ph + 2f * Edge + 8f, w, 46f);
        }
    }
}
