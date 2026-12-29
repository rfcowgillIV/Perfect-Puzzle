using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The Case of Nine O'Clock, told in the same rooms-and-doors that
    /// Christmas morning is.
    ///
    /// HouseRoom knows how to be a room. This knows what is different about
    /// five of them: a present that is a week early, a gate, some trees, a
    /// circle of stones with a job for two people, and a tower. The room asks
    /// this first about anything he walks up to.
    /// </summary>
    public class NewYear : MonoBehaviour
    {
        public HouseRoom room;
        public ChoicePanel choices;
        public Companion freddie;

        [Header("The ring")]
        public Vector3 needle = new Vector3(5f, 0f, 3.35f);
        public Vector2 ring = new Vector2(2.75f, 2.45f);
        public GameObject[] marks;          // in the order they are wanted
        public Transform needleDoor;
        public AudioClip hourSound, owlSound, stoneSound;

        [Header("The tower")]
        public Midnight midnight;

        private House.Place Here => room.place;
        private int _step, _wrong;
        private bool _swinging;

        /// <summary>Something is going on that he is only watching, or being asked.</summary>
        public bool Busy => _swinging || choices.Open;
        /// <summary>How many times the owl has had something to say about it since the last one that was right.</summary>
        public int Wrong => _wrong;
        /// <summary>The first hour is when the kettle goes on, and there is one person out here with a kettle. He may have walked straight past him.</summary>
        public bool NeedsDial => _step == 0 && !Woods.Has(Woods.Clue.Bark);
        /// <summary>There are stones on every side of him in there, and the question was behind "Stand Freddie at two" the whole time.</summary>
        public bool Asking => Here == House.Place.Ring && Woods.PlateRead && !Woods.KeyFound && !_swinging;
        /// <summary>How many of the hours he has got.</summary>
        public int Hours => _step;
        /// <summary>The stone Freddie wants standing at next. Not the hour that is wanted: the one across from it.</summary>
        public string Stone => _step < WoodsText.Wanted.Length ? $"stone_{(WoodsText.Wanted[_step] + 6) % 12}" : null;

        private void Awake()
        {
            if (Here == House.Place.Ring)
            {
                if (Woods.KeyFound) _step = WoodsText.Wanted.Length;
                for (int i = 0; i < marks.Length; i++) marks[i].SetActive(i < _step);
                if (Woods.KeyFound) needleDoor.localPosition += Vector3.down * 0.26f;
            }
        }

        // ------------------------------------------------------------ what the room asks

        /// <summary>Whether that door is there yet.</summary>
        public static bool DoorIsThere(House.Place from, House.Place to)
        {
            if (to == House.Place.Eve) return from != House.Place.Garden || Woods.Lantern;
            return to != House.Place.Clock || Woods.KeyFound;
        }

        public string Idle()
        {
            if (_swinging) return "";
            if (Here == House.Place.Garden) return null;      // the room has the stick to think about
            if (Here == House.Place.Ring && !Woods.KeyFound && Woods.PlateRead)
                return _wrong >= 3 && (int)(Time.time / 6f) % 2 == 0 ? WoodsText.OnlyTheLight : NeedsDial ? WoodsText.AskDial : WoodsText.Asking(_step);
            return WoodsText.Idle(Here);
        }

        public void ComeIn()
        {
            if (Here == House.Place.Eve && !Woods.SetOut)
            {
                Woods.Begin();
                Say(WoodsText.TheNight, () => room.hud.Announce(WoodsText.Title));
            }
            else if (Here == House.Place.Clock && !Woods.StairsClimbed)
            {
                Woods.ClimbStairs();
                Say(WoodsText.TheStairs);
            }
        }

        public void ReadNotebook() { if (!room.talk.Open && !choices.Open && !_swinging) Say(WoodsText.Notebook(), "Hm"); }

        /// <summary>He has just been spoken to.</summary>
        public void Spoke(NpcController who)
        {
            if (who.displayName == "Dial") Notice(Woods.Clue.Bark);
        }

        /// <summary>True if this has dealt with it, and the room needn't.</summary>
        public bool LookAt(HouseText.Thing t, NpcController at)
        {
            if (_swinging) return true;
            switch (Here)
            {
                case House.Place.Garden: return InTheGarden(t);
                case House.Place.Eve: return false;
                case House.Place.Woods:
                    if (t.Key == "sign") After(t, Woods.Clue.Sign);
                    else if (t.Key == "prints") After(t, Woods.Clue.Prints);
                    else if (t.Key == "thread") After(t, Woods.Clue.Thread);
                    else if (t.Key == "cog") After(t, Woods.Clue.Cog);
                    else return false;
                    return true;
                case House.Place.Ring:
                    if (t.Key.StartsWith("stone_")) { Send(int.Parse(t.Key.Substring(6))); return true; }
                    if (t.Key == "owl") { Play(owlSound); After(t, Woods.Clue.Owl); return true; }
                    if (t.Key == "needle")
                    {
                        if (Woods.KeyFound) Say("There's a hole in it, about as big as a hand. It's empty now.");
                        else Say(WoodsText.Plate, null, () => { Woods.ReadPlate(); room.hud.Refresh(); });
                        return true;
                    }
                    return false;
                case House.Place.Clock: return InTheTower(t);
            }
            return false;
        }

        private void After(HouseText.Thing t, Woods.Clue c) => Say(t.Look, null, () => Notice(c));

        private void Notice(Woods.Clue c)
        {
            if (Woods.Has(c)) return;
            Woods.Notice(c);
            AudioManager.ClueFound();
            room.hud.Refresh();
            Debug.Log($"Woods: noticed {c}.");
        }

        // ------------------------------------------------------------ a week early

        private bool InTheGarden(HouseText.Thing t)
        {
            if (t.Key == "gate") { if (Woods.Lantern) room.GoTo(House.Place.Eve); else Say(WoodsText.GateBefore); return true; }
            if (t.Key != "sledge") return false;
            if (Woods.Lantern) { Say(WoodsText.AfterTheLantern); return true; }
            Say(Woods.Due ? new[] { (WoodsText.NextYear, (string)null), (WoodsText.NearEnough, null) } : new[] { (WoodsText.WaitForIt, (string)null) }, () => choices.Ask("NEXT YEAR", Woods.Due ? WoodsText.OpenItNow : WoodsText.OpenItOr, n =>
            {
                if (n != 0) return;
                Woods.OpenPresent();
                AudioManager.ClueFound();
                Say(WoodsText.TheLantern, () => room.GoTo(House.Place.Eve));
            }));
            return true;
        }

        // ------------------------------------------------------------ the ring

        /// <summary>
        /// Where to stand so that the light is exactly on the line from that
        /// stone through the needle. The light is out in front of him, so he
        /// stands a little behind it.
        /// </summary>
        private Vector3 PostFor(int hour)
        {
            float a = hour * Mathf.PI / 6f;
            var light = new Vector3(needle.x + ring.x * 0.72f * Mathf.Sin(a), 0f, needle.z + ring.y * 0.72f * Mathf.Cos(a));
            return light - new Vector3(Companion.Held.x, 0f, Companion.Held.z);
        }

        private void Send(int hour)
        {
            _swinging = true;
            room.nearby.fallback = "";
            Debug.Log($"Woods: Freddie to {WoodsText.Hours[hour]}.");
            freddie.StandAt(PostFor(hour), () => StartCoroutine(Shadow(hour)), true);
        }

        private IEnumerator Shadow(int hour)
        {
            freddie.Face(freddie.transform.position + Vector3.back);
            yield return new WaitForSeconds(0.45f);
            int points = (hour + 6) % 12;
            _swinging = false;

            if (!Woods.RuleSeen)
            {
                Woods.SeeRule();
                bool read = false;
                Say(WoodsText.FirstShadow, () => read = true);
                while (!read) yield return null;
            }
            room.hud.Name(WoodsText.Pointing(points));
            if (Woods.KeyFound) { Play(hourSound); yield break; }

            if (points != WoodsText.Wanted[_step])
            {
                _wrong++;
                Play(owlSound);
                yield break;
            }

            marks[_step].SetActive(true);
            Play(hourSound);
            _wrong = 0;
            _step++;
            Debug.Log($"Woods: {_step} of {WoodsText.Wanted.Length} hours.");
            foreach (Dog d in room.dogs) d.WellDone();
            yield return new WaitForSeconds(1.1f);
            if (_step < WoodsText.Wanted.Length) { Say(WoodsText.Agreed(_step - 1)); yield break; }

            _swinging = true;
            room.player.enabled = false;
            Play(stoneSound);
            Vector3 from = needleDoor.localPosition;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                needleDoor.localPosition = from + new Vector3(Mathf.Sin(t * 47f) * 0.006f * (1f - t / 1.9f), -0.26f * Mathf.SmoothStep(0f, 1f, t / 1.9f), 0f);
                yield return null;
            }
            needleDoor.localPosition = from + Vector3.down * 0.26f;
            _swinging = false;
            room.player.enabled = true;
            Say(WoodsText.TheKey, () =>
            {
                Woods.FindKey();
                AudioManager.Solved();
                Debug.Log("Woods: the key.");
                freddie.ComeAlong();
                room.hud.Refresh();
                room.OpenDoors(House.Place.Clock);
            });
        }

        // ------------------------------------------------------------ the tower

        private bool InTheTower(HouseText.Thing t)
        {
            string after = Woods.Wound ? WoodsText.Afterwards(t.Key) : null;
            if (after != null) { Say(after); return true; }
            switch (t.Key)
            {
                case "chairs": After(t, Woods.Clue.Chairs); return true;
                case "gears": After(t, Woods.Clue.Napkin); return true;
                case "blanket":
                    for (int i = 0; i < room.dogs.Length; i++) room.dogs[i].LieDown(new Vector3(5.95f + (i == 0 ? -0.22f : 0.24f), 0f, i == 0 ? 4.02f : 4.10f));
                    Say(t.Look);
                    return true;
                case "winder":
                    if (Woods.KeyFound) StartCoroutine(BothOfThem());
                    else Say(WoodsText.WinderEarly);
                    return true;
            }
            return false;
        }

        private static readonly Vector3 HisPlace = new Vector3(6.05f, 0.5f, 5.10f), YourPlace = new Vector3(7.20f, 0f, 5.10f);

        /// <summary>
        /// One either side of it, facing each other. He may have asked about
        /// it from half way across the room, with Freddie somewhere behind him
        /// and off the bottom of the picture.
        /// </summary>
        private IEnumerator BothOfThem()
        {
            _swinging = true;
            room.player.StepTo(HisPlace);
            bool there = false;
            freddie.StandAt(YourPlace, () => there = true);
            for (float t = 0f; t < 3.5f && (!there || room.player.Walking); t += Time.deltaTime) yield return null;
            room.player.Look(PlayerController.Facing.Right);
            freddie.Face(room.player.transform.position);
            _swinging = false;
            Say(WoodsText.AtTheWinder, Accuse);
        }

        private void Accuse() => choices.Ask(WoodsText.WhoAsked, WoodsText.Suspects, n =>
        {
            Debug.Log($"Woods: he says it was {WoodsText.Suspects[n]}.");
            if (n == 3) { StartCoroutine(ComeCloser()); Freddie(WoodsText.ItWasYou, null, Prove); return; }
            if (n == 2) foreach (Dog d in room.dogs) d.WellDone();
            Freddie(n == 0 ? WoodsText.NotDial : n == 1 ? WoodsText.NotMadame : WoodsText.NotTheDogs, "Hm", Accuse);
        });

        /// <summary>Anything he has noticed will do. So will not having noticed anything.</summary>
        private void Prove()
        {
            var can = WoodsText.Proof.Where(p => p.clue == null || Woods.Has(p.clue.Value)).ToArray();
            choices.Ask(WoodsText.HowAsked, can.Select(p => p.say).ToArray(), n =>
                Freddie(can[n].then, null, () =>
                {
                    freddie.PutItDown();
                    Freddie(WoodsText.Confession, WoodsText.Together, () => StartCoroutine(TwelveOClock()));
                }));
        }

        private Vector3 _camAt;
        private Quaternion _camTurned;
        private Coroutine _gliding;

        /// <summary>Near enough to see his face, with the clock still over his shoulder.</summary>
        private IEnumerator ComeCloser()
        {
            Transform cam = room.follow.transform;
            room.follow.enabled = false;
            _camAt = cam.position;
            _camTurned = cam.rotation;
            _gliding = StartCoroutine(Glide(cam, new Vector3(5.9f, 4.9f, -3.6f), Quaternion.Euler(22f, 0f, 0f), 2.6f));
            yield break;
        }

        private IEnumerator TwelveOClock()
        {
            _swinging = true;
            Quiet(true);
            room.player.StepTo(HisPlace);
            bool there = false;
            freddie.StandAt(YourPlace, () => there = true);
            for (float t = 0f; t < 4f && (!there || room.player.Walking); t += Time.deltaTime) yield return null;
            room.player.enabled = false;
            room.player.LookUp();
            freddie.Face(freddie.transform.position + Vector3.forward);

            // Up a little, and closer, so that the whole of it is in the picture.
            Transform cam = room.follow.transform;
            if (_gliding != null) StopCoroutine(_gliding);
            StartCoroutine(Glide(cam, new Vector3(5f, 4.5f, -4.6f), Quaternion.Euler(12f, 0f, 0f), 3.2f));

            for (int i = 0; i < 4; i++) { midnight.Turn(); yield return new WaitForSeconds(i == 1 ? 1.5f : 1.0f); }
            yield return midnight.Go(() =>
            {
                Woods.Wind();
                Debug.Log("Woods: midnight.");
                foreach (Dog d in room.dogs) d.WellDone();
            });
            yield return new WaitForSeconds(2.6f);
            room.hud.Announce(WoodsText.Banner);
            yield return new WaitForSeconds(7.5f);
            room.player.LookUp();
            Freddie(WoodsText.AtMidnight, null, () =>
            {
                StartCoroutine(Afterwards(cam));
            });
        }

        /// <summary>Nothing on the glass.</summary>
        private void Quiet(bool on)
        {
            room.nearby.enabled = !on;
            if (on) { room.nearby.label.text = ""; room.hud.noteButton.gameObject.SetActive(false); }
            else room.hud.Refresh();
        }

        private IEnumerator Afterwards(Transform cam)
        {
            room.player.enabled = false;
            yield return new WaitForSeconds(3.5f);
            yield return Glide(cam, _camAt, _camTurned, 2.6f);
            room.follow.enabled = true;
            room.player.enabled = true;
            freddie.ComeAlong();
            _swinging = false;
            Quiet(false);
            room.DownToTheFire();
        }

        private static IEnumerator Glide(Transform what, Vector3 to, Quaternion look, float seconds)
        {
            Vector3 from = what.position;
            Quaternion was = what.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                what.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(was, look, k));
                yield return null;
            }
            what.SetPositionAndRotation(to, look);
        }

        // ------------------------------------------------------------ saying things

        private static void Play(AudioClip clip) { if (clip != null) AudioManager.Instance?.Play(clip); }

        private void Say(string line, string button = null, Action then = null) => room.talk.Say(new[] { new TalkBox.Page(line, button) }, then);

        private void Say(IEnumerable<(string text, string button)> pages, Action then = null) =>
            room.talk.Say(pages.Select(p => new TalkBox.Page(p.text, p.button)), then);

        /// <summary>His blip under it, whoever is doing the telling. It's his scene.</summary>
        private void Freddie(string[] pages, string last, Action then)
        {
            NpcController him = freddie.GetComponent<NpcController>();
            room.talk.Say(pages.Select((p, i) => new TalkBox.Page(p, i == pages.Length - 1 ? last : null, him.voice, him.voicePitch)), then);
        }
    }
}
