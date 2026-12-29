using System;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// What is on the glass while he walks about the house: the seven pieces,
    /// his note again if he wants it, the name of the room he has just come
    /// into, and a plan of the place that he can get about by.
    /// </summary>
    public class HouseHud : MonoBehaviour
    {
        [Serializable]
        public class PlanRoom
        {
            public House.Place place;
            public Button button;
            public Text title, note;
            public Image face, picture;
            public GameObject piece;
        }

        public Button piecesButton;
        public Image[] pieces;
        public Button noteButton;
        public Text roomName;
        public Text banner;

        [Header("The plan of the house")]
        public GameObject plan;
        public Button planBack;
        public PlanRoom[] rooms;

        public Action ReadNote;
        public Action<House.Place> Travel;
        public Action<bool> PlanOpen;

        private static readonly Color Face = new Color(0.27f, 0.31f, 0.42f), HereFace = new Color(0.93f, 0.70f, 0.30f);
        private static readonly Color Unlit = new Color(0.09f, 0.10f, 0.16f);
        private static readonly Color Missing = new Color(0.05f, 0.06f, 0.10f, 0.55f);
        private House.Place _here;
        private float _nameLeft, _bannerLeft, _pop;
        private int _popped = -1;
        private House.Place? _wanted;

        /// <summary>
        /// What is left to do is in another room. The plan is the way to any of
        /// them, so its button beats like a heart, and so does the room on it.
        /// </summary>
        public void PointAt(House.Place? there)
        {
            if (_wanted == there) return;
            _wanted = there;
            if (piecesButton != null) piecesButton.transform.localScale = Vector3.one;
            foreach (PlanRoom r in rooms)
            {
                r.button.transform.localScale = Vector3.one;
                r.face.color = r.place == _here ? HereFace : Face;
            }
        }

        private void Beat()
        {
            if (_wanted == null) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f), size = Comfort.Calm ? 1f : 1f + 0.06f * k;
            if (piecesButton != null) piecesButton.transform.localScale = Vector3.one * size;
            if (plan == null || !plan.activeSelf) return;
            foreach (PlanRoom r in rooms)
            {
                if (r.place != _wanted) continue;
                r.button.transform.localScale = Vector3.one * size;
                r.face.color = Color.Lerp(Face, new Color(1f, 0.93f, 0.72f), Comfort.Calm ? 0.8f : k);
            }
        }

        private void Start()
        {
            if (plan != null) plan.SetActive(false);
            if (piecesButton != null) piecesButton.onClick.AddListener(() => { AudioManager.Click(); ShowPlan(!plan.activeSelf); });
            if (planBack != null) planBack.onClick.AddListener(() => { AudioManager.Click(); ShowPlan(false); });
            if (noteButton != null) noteButton.onClick.AddListener(() => { AudioManager.Click(); ReadNote?.Invoke(); });
            foreach (PlanRoom r in rooms)
            {
                House.Place to = r.place;
                r.button.onClick.AddListener(() => { AudioManager.Click(); ShowPlan(false); Travel?.Invoke(to); });
            }
        }

        public void Arrive(House.Place here)
        {
            _here = here;
            if (roomName != null) roomName.text = House.NameOf(here);
            _nameLeft = 3.2f;
            if (banner != null) banner.color = Clear(banner.color, 0f);
            Refresh();
        }

        public void Refresh()
        {
            if (House.IsLate(_here)) { if (noteButton != null) noteButton.gameObject.SetActive(Woods.Knows); return; }
            // Somebody who only came to see the pictures has nothing to count, and no business with the plan.
            if (piecesButton != null) piecesButton.gameObject.SetActive(_here != House.Place.Gallery || House.LetterRead);
            for (int i = 0; i < pieces.Length; i++) pieces[i].color = House.Has((House.Place)i) ? Color.white : Missing;
            if (noteButton != null)
                noteButton.gameObject.SetActive(House.HasRead(_here) && !House.Has(_here) && HouseText.NoteFor(_here) != null);
        }

        /// <summary>The one that has just been found, so it can be seen to land.</summary>
        public void Pop(House.Place p) { _popped = (int)p; _pop = 1f; Refresh(); }

        /// <summary>The same big letters, for something other than the name of a room.</summary>
        public void Name(string words) { if (roomName != null) { roomName.text = words; _nameLeft = 3.2f; } }

        public void Announce(string words) { if (banner != null) { banner.text = words; _bannerLeft = 9f; } }

        public void ShowPlan(bool on)
        {
            if (plan == null || plan.activeSelf == on) return;
            if (on)
            {
                foreach (PlanRoom r in rooms)
                {
                    bool library = r.place == House.Place.Library, been = House.HasBeenIn(r.place), here = r.place == _here;
                    r.button.gameObject.SetActive(library ? House.BookcaseOpen : r.place != House.Place.Garden && r.place != House.Place.Gallery || House.LetterRead);
                    r.button.interactable = been && !here;
                    r.title.text = been || here ? House.NameOf(r.place) : "";
                    r.note.text = been || here ? "" : "?";
                    // Nobody has put the light on in the ones he has not been in.
                    r.picture.color = been || here ? Color.white : Unlit;
                    r.face.color = here ? HereFace : Face;
                    r.piece.SetActive(House.Has(r.place));
                }
                plan.transform.SetAsLastSibling();
            }
            plan.SetActive(on);
            PlanOpen?.Invoke(on);
        }

        private void Update()
        {
            Beat();

            // Frozen half way through fading, it showed through the pause screen, right behind the word "Paused".
            bool going = Time.timeScale > 0f;
            if (roomName != null) roomName.enabled = going;
            if (banner != null) banner.enabled = going;

            if (roomName != null && _nameLeft > 0f)
            {
                _nameLeft -= Time.deltaTime;
                roomName.color = Clear(roomName.color, Mathf.Clamp01(_nameLeft / 0.7f) * Mathf.Clamp01((3.2f - _nameLeft) / 0.4f));
            }
            if (banner != null && _bannerLeft > 0f)
            {
                _bannerLeft -= Time.deltaTime;
                banner.color = Clear(banner.color, Mathf.Clamp01(_bannerLeft / 1.5f) * Mathf.Clamp01((9f - _bannerLeft) / 1.2f));
            }
            if (_popped >= 0 && _popped < pieces.Length)
            {
                _pop = Mathf.Max(0f, _pop - Time.deltaTime * 1.6f);
                pieces[_popped].rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(_pop * Mathf.PI) * 0.9f);
                if (_pop <= 0f) _popped = -1;
            }
        }

        private static Color Clear(Color c, float a) { c.a = a; return c; }
    }
}
