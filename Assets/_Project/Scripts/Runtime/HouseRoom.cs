using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// One room of the house on Christmas morning: the doors out of it, what
    /// there is to look at, who is in it, and where he hid the piece.
    ///
    /// The words, and the places things are, live in HouseText. What has been
    /// found so far lives in House. This is the part that knows it is a room.
    /// </summary>
    public partial class HouseRoom : MonoBehaviour
    {
        [Serializable]
        public class Way
        {
            public House.Place to;
            public Vector3 at;           // the threshold, on the floor
            public Vector3 inward;       // the direction that is back into the room
        }

        public House.Place place;
        public PlayerController player;
        public CameraFollow follow;
        public Way[] ways;
        /// <summary>For every room there is, in the order of House.Place, the one to go through first. Worked out when the house is built.</summary>
        public House.Place[] firstDoor;
        public Dog[] dogs;
        public NpcController[] people;
        public SpriteRenderer note;
        public Sprite pieceSprite;
        public Material spriteMaterial;

        [Header("On the glass")]
        public TalkBox talk;
        public HouseHud hud;
        public NearbyPrompt nearby;
        public Jigsaw jigsaw;
        public Image curtain;

        [Header("The letter, in the library")]
        public GameObject letter;
        public Text letterText;
        public Button letterClose;

        [Header("The bookcase, at home")]
        public Transform[] bookcase;
        public float slide = 1.75f;
        public GameObject finished;     // the jigsaw, done, on the table

        [Header("The desk, at home, from January")]
        public DailyDesk desk;
        public GameObject deskItself;
        public SpriteRenderer envelope;

        [Header("Heard")]
        public AudioClip doorSound;
        public AudioClip shelfSound;

        [Header("Before and after, in the gallery")]
        public GalleryPanel gallery;

        [Header("The stick, in the garden")]
        public Fetch fetch;

        [Header("New Year's Eve")]
        public NewYear chapter;
        public Companion freddie;

        private const float Threshold = 0.62f;
        private const float DogsKnowAfter = 50f;

        private readonly Dictionary<NpcController, HouseText.Thing> _things = new Dictionary<NpcController, HouseText.Thing>();
        private readonly Dictionary<NpcController, Way> _doors = new Dictionary<NpcController, Way>();
        private readonly Dictionary<NpcController, int> _said = new Dictionary<NpcController, int>();
        private NpcController _noteNpc;
        private Way _in;
        private bool _armed, _leaving, _petting;
        private int _steps;
        private float _looking;
        private Color _noteColour;

        // ------------------------------------------------------------ coming in

        private void Awake()
        {
            Time.timeScale = 1f;
            House.Visit(place);

            // The library is not there until he has pushed the bookcase, and
            // Freddie is in it once he has.
            if (place == House.Place.Home && House.BookcaseOpen)
            {
                foreach (Transform t in bookcase) if (t != null) t.localPosition += Vector3.right * slide;
                foreach (NpcController who in people) who.gameObject.SetActive(false);
            }

            foreach (Way w in ways) if (House.From == w.to) _in = w;
            // Eight tenths in from a side door. The bookcase has a chair in
            // front of it, so he steps out of that one only half as far.
            Vector3 start = _in != null ? _in.at + _in.inward * (_in.to == House.Place.Library ? 0.4f : 0.8f) : new Vector3(5f, 0f, 0.6f);
            Put(player.transform, start);
            for (int i = 0; i < dogs.Length; i++)
            {
                Vector3 side = _in != null ? new Vector3(_in.inward.z, 0f, _in.inward.x) : Vector3.right;
                Vector3 back = _in != null ? _in.at + _in.inward * 0.25f : start;
                Put(dogs[i].transform, back + side * (i == 0 ? 0.35f : -0.35f) + (_in == null ? Vector3.right * (i == 0 ? -1.1f : 1.1f) : Vector3.zero));
            }
            if (freddie != null)
            {
                Vector3 beside = _in != null ? new Vector3(_in.inward.z, 0f, _in.inward.x) : Vector3.right;
                freddie.Put(start + beside * 0.85f);
            }
            if (follow != null) follow.Snap();

            foreach (HouseText.Thing t in HouseText.ThingsIn(place))
            {
                if ((t.Key == "shed" || t.Key == "locked") && House.LetterRead) continue;       // it is a door now
                if (t.Key == "desk" && !Daily.Open || t.Key == "window" && place == House.Place.Home && Daily.Open) continue;      // one is in front of the other
                NpcController n = Stand(t.Key, t.Verb, t.Name, new Vector3(t.X, 0.5f, t.Z), new Vector3(t.SeenX, t.Y, t.SeenZ));
                n.tapReach = t.TapReach;
                _things[n] = t;
                if (place == House.Place.Home && t.Key == "bookcase") { _shelf = n; if (House.BookcaseOpen) MoveTheShelf(); }
            }
            foreach (Way w in ways) MakeDoor(w);
            if (place == House.Place.Clock && Woods.Wound) DownToTheFire();

            if (note != null)
            {
                bool wanted = HouseText.NoteFor(place) != null;
                note.gameObject.SetActive(wanted || place == House.Place.Library);
                _noteColour = note.color;
                Vector3 at = note.transform.position;
                if (wanted) _noteNpc = Stand("note", "Read", "his note", new Vector3(at.x, 0.5f, at.z - 0.25f), at);
            }

            if (finished != null) finished.SetActive(House.Built);
            if (deskItself != null) deskItself.SetActive(Daily.Open);
            if (envelope != null) envelope.gameObject.SetActive(Daily.Open);
            if (letter != null) letter.SetActive(false);
            if (letterClose != null) letterClose.onClick.AddListener(CloseLetter);
            if (letterText != null) letterText.text = HouseText.Letter;
            if (curtain != null) curtain.color = Dark(1f);
        }

        private NpcController _shelf;

        /// <summary>What there is to look at has to go along with it.</summary>
        private void MoveTheShelf()
        {
            _shelf.transform.position += Vector3.right * slide;
            _shelf.seenAt += Vector3.right * slide;
        }

        private static void Put(Transform who, Vector3 floor)
        {
            var body = who.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            who.position = new Vector3(floor.x, who.position.y, floor.z);
            if (body != null) body.enabled = true;
        }

        private void MakeDoor(Way w)
        {
            // Only from this side. Somebody with a link to the gallery has never seen the bookcase, and was shut in.
            if (w.to == House.Place.Library && place == House.Place.Home && !House.BookcaseOpen) return;
            if ((w.to == House.Place.Garden || w.to == House.Place.Gallery) && !House.LetterRead) return;
            if (!NewYear.DoorIsThere(place, w.to)) return;
            NpcController n = Stand($"way_{w.to}", "Go to", Visiting ? "the front door" : place == House.Place.Woods && w.to == House.Place.Eve ? "the garden" : Lower(House.NameOf(w.to)), w.at + Vector3.up * 0.5f, w.at + Vector3.up * 1.0f - w.inward * 0.35f);
            n.reach = 0.95f;
            _doors[n] = w;
        }

        /// <summary>
        /// After midnight the way out of the tower is straight down into the
        /// house. It was back round by the ring, the woods, the garden and
        /// three more rooms, in the dark, with nothing left to do in any of
        /// them, and what there is to do next is on a desk by the fire.
        /// </summary>
        public void DownToTheFire()
        {
            foreach (var d in _doors)
            {
                d.Value.to = House.Place.Home;
                d.Key.displayName = Lower(House.NameOf(House.Place.Home));
            }
        }

        /// <summary>Somebody with a link to the gallery, who hasn't played it. Their way out is not into the end of the story.</summary>
        private bool Visiting => place == House.Place.Gallery && !House.LetterRead;

        private static string Lower(string name) =>
            name == "Home" ? "the fire" : name == "Backstage" ? "backstage" : name.StartsWith("New") ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);

        /// <summary>Something that can be walked up to and has no picture of its own, because the room already does.</summary>
        private NpcController Stand(string key, string verb, string what, Vector3 floor, Vector3 seen)
        {
            var go = new GameObject($"Look_{key}");
            go.transform.SetParent(transform, false);
            go.transform.position = floor;
            var n = go.AddComponent<NpcController>();
            n.isThing = true;
            n.seenAt = seen;
            n.examineVerb = verb;
            n.displayName = what;
            return n;
        }

        private void Start()
        {
            player.Talked += OnTalked;
            player.TapMeant = OnTheArrow;
            hud.ReadNote = () => { if (House.IsLate(place)) chapter.ReadNotebook(); else ReadNote(null); };
            hud.Travel = to => Leave(to, null);
            PauseMenu.BackOut = BackOut;
            hud.PlanOpen = on => { if (!talk.Open) player.enabled = !on; };
            if (jigsaw != null) jigsaw.Finished = AfterJigsaw;
            if (desk != null) desk.dogs = dogs;
            if (fetch != null) fetch.Say = line => { if (!talk.Open && !_leaving) Tell(line); };
            hud.Arrive(place);
            Spot.Stand(player, Spot.TakeUp());
            Debug.Log($"House: in {House.NameOf(place)}, {House.Found} found.");
            StartCoroutine(ComeIn());
        }

        /// <summary>Escape shuts whatever is open on top of the room before it is the menu.</summary>
        private bool BackOut()
        {
            if (hud.plan != null && hud.plan.activeSelf) { hud.ShowPlan(false); return true; }
            if (jigsaw != null && jigsaw.Open) { jigsaw.Leave(); return true; }
            if (letter != null && letter.activeSelf) { CloseLetter(); return true; }
            if (desk != null && desk.Open) { if (!desk.Back()) desk.Show(false); return true; }
            if (gallery != null && gallery.Open) { gallery.Show(-1); return true; }
            return fetch != null && fetch.Drop();
        }

        private void OnDestroy()
        {
            PauseMenu.BackOut = null;
            if (player != null) player.Talked -= OnTalked;
        }

        private IEnumerator ComeIn()
        {
            for (float t = 0f; t < 0.45f; t += Mathf.Min(Time.deltaTime, 0.05f)) { curtain.color = Dark(1f - t / 0.45f); yield return null; }
            curtain.color = Dark(0f);

            if (Daily.Straight && desk != null) { Daily.Straight = false; SitDown(); }
            else if (place == House.Place.Gallery) { if (GalleryPanel.Seen == 0) Tell(GalleryText.ComeIn); }
            else if (House.IsLate(place)) chapter.ComeIn();
            else if (place == House.Place.Home && !House.Begun)
            {
                House.Begin();
                Tell(HouseText.Morning);
            }
            else if (place == House.Place.Library && !House.PartySeen)
            {
                House.SeeParty();
                Tell(HouseText.IntoTheLibrary);
            }
        }

        private static Color Dark(float a) => new Color(0.02f, 0.02f, 0.04f, a);

        // ------------------------------------------------------------ getting about

        private void Update()
        {
            if (_leaving) return;
            Vector3 him = Flat(player.transform.position);

            // Not until he has stepped clear of the one he came in by, or he
            // would go straight back out of it.
            if (!_armed) _armed = _in == null || (him - Flat(_in.at)).magnitude > Threshold + 0.35f;
            else if (player.enabled)
                foreach (Way w in _doors.Values)
                    if ((him - Flat(w.at)).magnitude < Threshold) { Leave(w.to, w); return; }

            // On a controller the things in the corners have buttons of their own.
            if (Pad.Notebook && hud.piecesButton != null && hud.piecesButton.gameObject.activeInHierarchy && (player.enabled || hud.plan != null && hud.plan.activeSelf)) hud.piecesButton.onClick.Invoke();
            if (Pad.Ask && player.enabled && hud.noteButton != null && hud.noteButton.gameObject.activeInHierarchy) hud.noteButton.onClick.Invoke();

            nearby.fallback = Idle();
            nearby.takeTurns = chapter != null && chapter.Asking;
            Breathe();
            if (envelope != null) envelope.enabled = !Daily.Solved(Daily.Today);
            LetTheDogsTell();
            PointTheWay();
            WatchThePetting();
        }

        /// <summary>What to say when he is not standing next to anything.</summary>
        private string Idle()
        {
            if (!player.enabled) return "";
            if (place == House.Place.Gallery) return GalleryText.Idle(GalleryPanel.Seen);
            if (chapter != null && chapter.Idle() is string late) return late;
            if (Woods.Due && House.HasBeenIn(House.Place.Garden) && House.LetterRead && !Woods.Lantern && (fetch == null || fetch.Remark == "" || _nextFor > 20f)) return WoodsText.StillOneLeft;
            if (Woods.Lantern && !Woods.Wound) return place == House.Place.Garden ? WoodsText.StillTonight : WoodsText.StillOutThere;
            if (desk != null && Daily.Open && !Daily.Solved(Daily.Today)) return "There's one on the desk.";
            if (place == House.Place.Garden) return fetch != null ? fetch.Remark : "";
            if (House.LetterRead && !House.HasBeenIn(House.Place.Garden))
                return place == House.Place.Greenhouse ? "That door isn't locked any more." : "The dogs want to go out. Try the greenhouse.";
            if (place == House.Place.Library) return House.LetterRead ? "" : "There is an envelope on the tree.";
            if (House.BookcaseOpen) return place == House.Place.Home && !House.PartySeen ? "There is a light on behind the bookcase." : "";
            if (House.Built) return place == House.Place.Home ? "Have a look at the bookcase." : "";
            if (House.Found == House.Pieces) return place == House.Place.Home ? "Finish the jigsaw." : "Take them home.";
            if (House.Found == House.Pieces - 1 && !House.Has(House.Place.Home)) return place == House.Place.Home ? "Show Freddie." : "Go home and show Freddie.";
            if (place == House.Place.Home) return House.Found == 0 ? "Try the doors. Take the dogs." : "";
            return !House.Has(place) && !House.HasRead(place) ? "He has left a note." : "";
        }

        private void Leave(House.Place to, Way by)
        {
            if (_leaving) return;
            _leaving = true;
            player.enabled = false;
            // It is still Christmas morning in the greenhouse, and that is the garden's door.
            House.From = place == House.Place.Eve && to == House.Place.Greenhouse ? House.Place.Garden : place;
            if (doorSound != null) AudioManager.Instance?.Play(doorSound);
            StartCoroutine(GoOut(to));
        }

        private IEnumerator GoOut(House.Place to)
        {
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { curtain.color = Dark(t / 0.3f); yield return null; }
            curtain.color = Dark(1f);
            yield return null;
            if (Visiting) GameFlow.GoToTitle(); else SceneManager.LoadScene(House.SceneFor(to));
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>The note glows until it has been read, the way a clue does.</summary>
        private void Breathe()
        {
            if (note == null || !note.gameObject.activeSelf) return;
            if (place == House.Place.Library ? House.LetterRead : House.HasRead(place)) { note.color = _noteColour * new Color(0.78f, 0.78f, 0.78f, 1f); return; }
            float k = 0.86f + 0.14f * Mathf.Sin(Time.time * 2.4f);
            note.color = new Color(_noteColour.r * k + (1f - k), _noteColour.g * k + (1f - k) * 0.9f, _noteColour.b * k, _noteColour.a);
        }

        // ------------------------------------------------------------ talking and looking

        /// <summary>For the chapter, which knows when a door has appeared and when it is time to go through one.</summary>
        public void OpenDoors(House.Place to) { foreach (Way w in ways) if (w.to == to) MakeDoor(w); }
        public void GoTo(House.Place to) => Leave(to, null);

        private void OnTalked(NpcController who)
        {
            if (_leaving || talk.Open || talk.JustShut || who == null) return;
            if (chapter != null && chapter.choices.Open) return;
            Debug.Log($"House: {who.examineVerb} {who.displayName}, from {player.transform.position.x:0.00},{player.transform.position.z:0.00}.");
            if (_doors.TryGetValue(who, out Way w)) { Leave(w.to, w); return; }
            if (who == _noteNpc) { ReadNote(who); return; }
            if (who.isPet) { _petting = true; return; }     // the dog does the rest; see WatchThePetting
            if (_things.TryGetValue(who, out HouseText.Thing t)) { LookAt(t, who); return; }
            Speak(who);
        }

        private void Tell(IEnumerable<(string text, string button)> pages, Action then = null) =>
            talk.Say(pages.Select(p => new TalkBox.Page(p.text, p.button)), then);

        private void Tell(string line, string button = null, Action then = null) =>
            talk.Say(new[] { new TalkBox.Page(line, button) }, then);

        private void ReadNote(NpcController from)
        {
            if (talk.Open || HouseText.NoteFor(place) == null) return;
            Tell(HouseText.NoteFor(place), House.Has(place) ? "Found it" : "Right, then", () =>
            {
                if (!House.HasRead(place)) { House.Read(place); _said.Clear(); _looking = 0f; }
                hud.Refresh();
            });
        }

        private void Speak(NpcController who)
        {
            _said.TryGetValue(who, out int n);
            bool handsItOver = place == House.Place.Home && House.Found == House.Pieces - 1 && !House.Has(place);
            string[] lines = HouseText.LinesFor(who.displayName, place, n);
            _said[who] = n + 1;
            talk.Say(lines.Select((l, i) => new TalkBox.Page(l, handsItOver && i == lines.Length - 1 ? "Take it" : null, who.voice, who.voicePitch)),
                     handsItOver ? () => Found(who.transform.position + Vector3.up * 0.4f)
                     : chapter != null ? () => chapter.Spoke(who) : (Action)null);
        }

        private void LookAt(HouseText.Thing t, NpcController at)
        {
            if (chapter != null && chapter.LookAt(t, at)) return;
            if (place == House.Place.Home && t.Key == "table" && House.Has(House.Place.Home) && !House.Built) { jigsaw.Show(true); return; }
            if (place == House.Place.Home && t.Key == "table" && House.Built) { Tell("Finished. You leave it where it is."); return; }
            if (place == House.Place.Home && t.Key == "bookcase" && House.BookcaseOpen) { Tell("It's on wheels. It has been on wheels this whole time."); return; }
            if (place == House.Place.Home && t.Key == "bookcase" && House.Built) { Tell(HouseText.PushBookcase, () => StartCoroutine(Push())); return; }
            if (t.Key == "letter") { OpenLetter(); return; }
            if (gallery != null && GalleryText.Find(t.Key) is int hung && hung >= 0) { gallery.Show(hung); return; }
            if (t.Key == "desk" && desk != null) { SitDown(); return; }
            if (t.Key == "sticks" && fetch != null) { fetch.PickUp(); return; }
            if (t.Step > 0) { TryStep(t, at); return; }

            bool here = t.Holds && !House.Has(place);
            if (t.Holds && !here) { Tell("That's where it was."); return; }
            Tell(t.Look, here ? "Take it" : null, here ? () => Found(at.seenAt) : (Action)null);
        }

        /// <summary>The first time, there is a card to read.</summary>
        private void SitDown()
        {
            if (Daily.Welcomed) { desk.Show(true); return; }
            Daily.Welcome();
            Tell(new[] { (DailyText.Welcome, "Read the card"), (DailyText.WelcomeCard, "Open the envelope") }, () => desk.Show(true));
        }

        private void TryStep(HouseText.Thing t, NpcController at)
        {
            if (House.Has(place)) { Tell("That's one of the steps. You've done all of those."); return; }
            string says = HouseText.Step(t.Step, _steps);
            bool right = t.Step == _steps + 1, last = right && t.Step == 3;
            if (right) { _steps++; if (!last) AudioManager.Swap(); }
            else if (t.Step > _steps) { _steps = 0; AudioManager.Wrong(); }
            Tell(says, last ? "Take it" : null, last ? () => Found(new Vector3(9.9f, 1.3f, 5.2f)) : (Action)null);
        }

        // ------------------------------------------------------------ a piece

        private void Found(Vector3 from)
        {
            if (House.Has(place)) return;
            House.Find(place);
            Debug.Log($"House: found the one in {House.NameOf(place)}, {House.Found} of {House.Pieces}.");
            _said.Clear();
            AudioManager.ClueFound();
            Rise(pieceSprite, from);
            hud.Pop(place);
            foreach (Dog d in dogs) d.WellDone();
            StartCoroutine(CountThem());
        }

        private IEnumerator CountThem()
        {
            yield return new WaitForSeconds(1.0f);
            if (!talk.Open && !_leaving) Tell(HouseText.Tally());
        }

        private void Rise(Sprite what, Vector3 from)
        {
            if (what == null) return;
            var go = new GameObject("Piece");
            go.transform.position = from + new Vector3(0f, 0f, -0.3f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = spriteMaterial;
            sr.receiveShadows = false;
            go.AddComponent<DriftAway>().Begin(sr, new[] { what }, 0.9f, 1.5f, 1f);
        }

        // ------------------------------------------------------------ the dogs, who know

        /// <summary>
        /// Long enough at it, and one of them gives it away. Only once he has
        /// read the note: before that he is not stuck, he is looking round.
        /// </summary>
        private void LetTheDogsTell()
        {
            if (dogs.Length == 0 || House.Has(place) || !House.HasRead(place) || !player.enabled) return;
            _looking += Time.deltaTime;
            if (_looking < DogsKnowAfter) return;
            _looking = DogsKnowAfter - 24f;

            if (place == House.Place.Lecture) { dogs[dogs.Length - 1].ShowHim(null); return; }
            foreach (KeyValuePair<NpcController, HouseText.Thing> t in _things)
                if (t.Value.Holds || t.Value.Step == _steps + 1)
                {
                    dogs[UnityEngine.Random.Range(0, dogs.Length)].ShowHim(t.Key.transform.position);
                    return;
                }
        }

        /// <summary>The one in the lecture room is wearing it.</summary>
        private void WatchThePetting()
        {
            if (!_petting || !player.Kneeling) return;
            _petting = false;
            if (place != House.Place.Lecture || House.Has(place) || !House.HasRead(place)) return;

            Dog who = null;
            foreach (Dog d in dogs) if (d.BeingPetted) who = d;
            if (who == null) return;
            bool rufus = who == dogs[dogs.Length - 1];
            StartCoroutine(AfterAMoment(1.5f, () =>
                Tell(rufus ? HouseText.RufusHasIt : HouseText.OllieHasnt, rufus ? "Good boy" : null,
                     rufus ? () => Found(who.transform.position + Vector3.up * 0.3f) : (Action)null)));
        }

        private IEnumerator AfterAMoment(float seconds, Action then)
        {
            yield return new WaitForSeconds(seconds);
            while (letter != null && letter.activeSelf) yield return new WaitForSeconds(1.5f);   // he has opened it again, and nobody talks over that
            if (!talk.Open && !_leaving) then();
        }

        // ------------------------------------------------------------ the jigsaw, the bookcase and the letter

        private void AfterJigsaw()
        {
            House.Build();
            if (finished != null) finished.SetActive(true);
            Debug.Log("House: the jigsaw is finished.");
            Tell(HouseText.AfterJigsaw);
        }

        private IEnumerator Push()
        {
            KeepStill();
            House.OpenBookcase();
            Debug.Log("House: the bookcase is open.");
            if (shelfSound != null) AudioManager.Instance?.Play(shelfSound);
            player.enabled = false;
            var from = bookcase.Select(b => b.localPosition).ToArray();
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.4f), shake = Mathf.Sin(t * 41f) * 0.008f * (1f - t / 2.4f);
                for (int i = 0; i < bookcase.Length; i++) bookcase[i].localPosition = from[i] + new Vector3(slide * k, shake, 0f);
                yield return null;
            }
            for (int i = 0; i < bookcase.Length; i++) bookcase[i].localPosition = from[i] + Vector3.right * slide;
            Physics.SyncTransforms();
            MoveTheShelf();
            AudioManager.Solved();
            foreach (Dog d in dogs) d.WellDone();
            foreach (Way w in ways) if (w.to == House.Place.Library) MakeDoor(w);
            player.enabled = true;
        }

        private void OpenLetter()
        {
            if (letter == null) return;
            player.enabled = false;
            letter.SetActive(true);
            letter.transform.SetAsLastSibling();
            StartCoroutine(ReadAloud());
        }

        /// <summary>
        /// Freddie, reading it. His own recording, Dec 24, not the made voice
        /// everybody else has. A moment late, because whatever the detective was
        /// thinking out loud when he tapped the envelope is hushed on the next
        /// frame, and that would hush this too.
        /// </summary>
        private IEnumerator ReadAloud()
        {
            yield return new WaitForSecondsRealtime(0.15f);
            if (letter.activeSelf) VoicePlayer.Speak(HouseText.Letter);
        }

        private void CloseLetter()
        {
            AudioManager.Click();
            VoicePlayer.Silence();
            letter.SetActive(false);
            player.enabled = true;
            bool first = !House.LetterRead;
            House.ReadLetter();
            if (!first) return;
            Tell(HouseText.AfterLetter, () =>
            {
                AudioManager.Solved();
                hud.Announce("Merry Christmas, Brandon");
                foreach (Dog d in dogs) d.WellDone();
                StartCoroutine(AfterAMoment(10f, () => { foreach (Dog d in dogs) d.WellDone(); Tell(HouseText.TheyWantToGoOut); }));
            });
        }
    }
}
