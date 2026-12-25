using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The one he left on the table. Four across and three down, with seven of
    /// them missing until they have been found.
    ///
    /// Drag a piece roughly to where it goes and it goes there. Nothing is
    /// timed and nothing is wrong: a piece in the wrong place just stays where
    /// it was put.
    /// </summary>
    public class Jigsaw : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform board;       // drawn at full size; scaled to fit whatever screen there is
        public JigsawPiece[] loose;
        public Button back;
        public Text heading;
        public CanvasGroup seams;         // the pieces themselves, cut lines and all
        public GameObject whole;          // and the picture without the cuts, which they fade to when it is done
        public PlayerController player;

        public Action Finished;

        public const float Cell = 160f;
        private const int Across = 4, Down = 3;
        private bool _done, _dealt;
        private float _doneFor;
        private Vector2 _laidOutFor;

        public bool Open => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (back != null) back.onClick.AddListener(() => { AudioManager.Click(); Show(false); });
            foreach (JigsawPiece p in loose) p.owner = this;
        }

        public void Show(bool on)
        {
            if (panel == null || panel.activeSelf == on) return;
            panel.SetActive(on);
            if (player != null) player.enabled = !on;
            if (!on) { if (_carried != null) Drop(); return; }
            panel.transform.SetAsLastSibling();
            PadFocus.First = loose[0];
            _laidOutFor = Vector2.zero;
            LateUpdate();
        }

        /// <summary>Put down for now, unless it has just been finished, when it closes by itself.</summary>
        public void Leave() { if (!_done) Show(false); }

        // ------------------------------------------------------------ with a stick instead of a finger

        private JigsawPiece _carried;
        private float _liftedAt;

        public void Carry(JigsawPiece p)
        {
            _carried = p;
            _liftedAt = Time.unscaledTime;
            PadFocus.Carrying = true;
            p.Lift();
            AudioManager.Click();
        }

        private void Update()
        {
            if (_carried == null) return;
            if (!Pad.Used) { Drop(); return; }        // he has gone back to using his finger

            // Quick across the table, and slower over the place it goes, which is where he is trying to stop.
            Vector2 at = _carried.Rect.anchoredPosition;
            float away = (at - HomeOf(_carried.column, _carried.row)).magnitude / Cell;
            at += Pad.Lean * (Cell * Mathf.Lerp(1.5f, 4.2f, (away - 0.3f) / 1.2f) * Time.unscaledDeltaTime);
            Vector2 half = ((RectTransform)panel.transform).rect.size / 2f / board.localScale.x, off = board.anchoredPosition / board.localScale.x;
            at.x = Mathf.Clamp(at.x, -half.x - off.x, half.x - off.x);
            at.y = Mathf.Clamp(at.y, -half.y - off.y, half.y - off.y);
            _carried.Rect.anchoredPosition = at;
            if (Pad.Press && Time.unscaledTime - _liftedAt > 0.18f) Drop();
        }

        private void Drop()
        {
            JigsawPiece p = _carried;
            _carried = null;
            PadFocus.Carrying = false;
            p.Rect.localScale = Vector3.one;
            Debug.Log($"Jigsaw: put {p.name} down at {p.Rect.anchoredPosition.x:0},{p.Rect.anchoredPosition.y:0}.");
            Dropped(p, 0.62f);                        // a stick is not as good at stopping as a finger is
        }

        public static Vector2 HomeOf(int column, int row) =>
            new Vector2((column - (Across - 1) / 2f) * Cell, ((Down - 1) / 2f - row) * Cell);

        private void LateUpdate()
        {
            if (!Open) return;
            LayOut();

            if (!_done) return;
            _doneFor += Time.deltaTime;
            if (seams != null) seams.alpha = 1f - Mathf.Clamp01((_doneFor - 0.3f) / 1.4f);
            if (_doneFor < 3.4f) return;
            _done = false;
            Show(false);
            Finished?.Invoke();
        }

        /// <summary>Pieces go beside the board on a wide screen and under it on a tall one.</summary>
        private void LayOut()
        {
            Vector2 room = ((RectTransform)panel.transform).rect.size;
            if (room.x < 1f || (room - _laidOutFor).sqrMagnitude < 1f) return;
            _laidOutFor = room;

            bool tall = room.y > room.x;
            float w = Across * Cell, h = Down * Cell, tray = tall ? 2.6f * Cell : 2.7f * Cell;
            float size = tall
                ? Mathf.Min((room.x - 70f) / w, (room.y - 330f) / (h + tray))
                : Mathf.Min((room.x - 160f) / (w + tray + 60f), (room.y - 190f) / h);
            size = Mathf.Clamp(size, 0.4f, 1.5f);

            board.localScale = Vector3.one * size;
            board.anchoredPosition = tall ? new Vector2(0f, tray * size / 2f) : new Vector2(-(tray + 60f) * size / 2f, 6f);

            // Dealt the same way every time, and not in order. They are drawn
            // small in the tray, so that none of them is lying on another, and
            // full size as soon as one is picked up.
            float small = tall ? 0.8f : 0.7f;
            int[] deal = { 3, 6, 1, 4, 0, 5, 2 };
            for (int i = 0; i < loose.Length; i++)
            {
                JigsawPiece p = loose[i];
                int k = deal[i % deal.Length];
                Vector2 at = tall
                    ? new Vector2((k % 4 - 1.5f + (k > 3 ? 0.5f : 0f)) * Cell * 1.02f, -h / 2f - Cell * (0.78f + k / 4 * 1.14f))
                    : new Vector2(w / 2f + Cell * (0.95f + k % 2 * 1.16f), (1.26f - k / 2 * 0.86f) * Cell);
                p.Deal(at, small, _dealt && p.Moved);
            }
            _dealt = true;
        }

        public void Dropped(JigsawPiece p, float near = 0.42f)
        {
            Vector2 home = HomeOf(p.column, p.row);
            if ((p.Rect.anchoredPosition - home).magnitude > Cell * near) return;

            p.Fix(home);
            AudioManager.Swap();
            foreach (JigsawPiece q in loose) if (!q.Fixed) return;
            _done = true;
            _doneFor = 0f;
            if (whole != null) whole.SetActive(true);
            if (heading != null) heading.text = "";
            if (back != null) back.gameObject.SetActive(false);
            AudioManager.Solved();
        }
    }
}
