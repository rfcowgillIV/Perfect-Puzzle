using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Ollie, or Rufus.
    ///
    /// NpcController says nobody in this game wanders, because the player has
    /// to find the same person in the same place twice. That is a rule about
    /// people who know things. A dog knows nothing about the case and is
    /// exactly the sort of thing that should not be where you left it.
    ///
    /// He strolls, sits, follows you about, falls asleep, and every so often
    /// something comes over him and he does eight laps of the room for no
    /// reason. It is all one loop that picks the next thing to do, and any of
    /// it can be interrupted by being called over or petted.
    ///
    /// Three rules keep him out of the story's way. He is never solid. He
    /// never makes a sound over a recorded line. And once the ending starts he
    /// comes and lies down by the table, because that scene is about somebody
    /// else's face.
    /// </summary>
    public partial class Dog : MonoBehaviour
    {
        public enum Room
        {
            /// <summary>The morning. The story is already being told, so he potters about behind it.</summary>
            Morning,
            /// <summary>The evening. Somebody has just come home, which is the best thing that has ever happened.</summary>
            Evening,

            /// <summary>Christmas morning, in whichever room he is in. They come too.</summary>
            House,

            /// <summary>The last card. He sits for the picture. He can still be tapped.</summary>
            Card
        }

        /// <summary>One thing he can be drawn doing, facing each way.</summary>
        [Serializable]
        public class Act
        {
            public string name;
            public Sprite[] left;
            public Sprite[] right;
        }

        [Header("Who and where")]
        public SpriteRenderer spriteRenderer;
        public Room room;
        [Tooltip("Where he likes to sleep. The first is his favourite.")]
        public Vector3[] napSpots;
        [Tooltip("The first nap spot is a basket he has to climb into.")]
        public bool firstSpotIsBed;
        [Tooltip("Where he lies while the ending is read.")]
        public Vector3 storySpot;
        public float topSpeed = 6.2f;

        [Header("Drawn")]
        public Sprite[] sitting;      // from the walk sheet: sat, facing us
        public Sprite[] walkLeft;
        public Sprite[] walkRight;
        public Act[] acts;
        public Sprite heart;
        public Sprite zed;
        public Sprite[] puff;
        public Sprite[] rope;

        [Header("Heard")]
        public AudioClip[] barks;
        public AudioClip pant;

        private const float Radius = 0.26f;     // he is thinner than the man, and goes where the man cannot
        private const float Beside = 0.60f;     // how far off he sits to be petted: under the hand, not under the knee

        private readonly Dictionary<string, Act> _acts = new Dictionary<string, Act>();
        private PlayerController _player;
        private NpcController _me;
        private Transform _person;
        private Dog _other;
        private AudioSource _voice, _breath;

        private Sprite[] _frames;
        private float _fps, _frameTime;
        private int _frame;
        private bool _facingRight = true;

        private float _floorY, _lift;
        private float _energy;
        private float _zoomAt, _noticeAgain;
        private bool _asleep, _inBed, _settled, _zooming;
        private bool _taken;      // his attention is on the player
        private bool _petting;

        // ------------------------------------------------------------ setting up

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            foreach (Act a in acts) _acts[a.name] = a;

            _voice = Speaker(false);
            _breath = Speaker(true);
            _floorY = transform.position.y;
            Show(sitting, 0f);
        }

        private AudioSource Speaker(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        private void Start()
        {
            _me = GetComponent<NpcController>();
            _player = FindFirstObjectByType<PlayerController>();
            if (_player != null) _player.Talked += OnTalked;

            foreach (Dog d in FindObjectsByType<Dog>(FindObjectsSortMode.None))
                if (d != this) _other = d;
            foreach (NpcController n in FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (!n.isPet && !n.isThing) _person = n.transform;

            _energy = Random.Range(0.55f, 0.9f);
            _zoomAt = Time.time + Random.Range(20f, 36f);
            _playAt = Time.time + Random.Range(4f, 8f);
            Begin(room == Room.Card ? SitForThePicture() : Live());
        }

        private void OnDestroy()
        {
            if (_player != null) _player.Talked -= OnTalked;
        }

        private void OnTalked(NpcController who)
        {
            if (who == _me && _me != null && !_petting && !_settled) Begin(Petted());
        }

        /// <summary>Drops whatever he was doing and does this instead.</summary>
        private void Begin(IEnumerator next)
        {
            StopAllCoroutines();

            // Spoken for while he leaves. His brother is let go in the same
            // breath, and the first thing that one does is look for somebody
            // to play with. He used to find him, start a new game with him,
            // and end it a minute later in the middle of whatever this is:
            // half way back with a stick, for one.
            _taken = true;
            LeaveGame();
            _breath.Stop();
            _taken = _petting = _zooming = false;
            _lift = _inBed ? BedHeight : 0f;
            StartCoroutine(next);
        }

        private void Update()
        {
            Animate();

            Vector3 p = transform.position;
            p.y = _floorY + _lift;
            transform.position = p;

            if (room == Room.Card) { CardTap(); return; }
            if (_player == null || _settled) return;

            // The ending has begun. Nobody races about behind it.
            if (room == Room.Evening && !_player.enabled)
            {
                _settled = true;
                Begin(Settle());
                return;
            }

            LieFlatIfDeserted();

            // Somebody is on his way over to him in particular.
            if (!_taken && _me != null && _player.Approaching == _me) Begin(WaitForHim());
        }

        // ------------------------------------------------------------ drawing

        private void Show(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0) return;
            _fps = fps;
            if (_frames == frames) return;
            _frames = frames;
            _frame = 0;
            _frameTime = 0f;
            spriteRenderer.sprite = frames[0];
        }

        private void Do(string act, float fps) => Do(act, fps, _facingRight);

        private void Do(string act, float fps, bool right)
        {
            _facingRight = right;
            if (_acts.TryGetValue(act, out Act a)) Show(right ? a.right : a.left, fps);
        }

        private void Animate()
        {
            if (_frames == null || _fps <= 0f) return;
            _frameTime += Time.deltaTime;
            if (_frameTime < 1f / _fps) return;
            _frameTime = 0f;
            _frame = (_frame + 1) % _frames.Length;
            spriteRenderer.sprite = _frames[_frame];
        }

        /// <summary>
        /// Side on whenever there is any sideways in it. Straight up and down
        /// the room is the only time he shows his front or his tail.
        /// </summary>
        private void Gait(Vector3 way, float speed)
        {
            bool running = speed > 3f;
            if (Mathf.Abs(way.x) >= Mathf.Abs(way.z) * 0.4f)
            {
                _facingRight = way.x > 0f;
                if (running) Do("run", 15f);
                else Show(_facingRight ? walkRight : walkLeft, 5f + speed * 2f);
            }
            else Do(way.z < 0f ? "trot_f" : "trot_b", running ? 14f : 5f + speed * 2f);
        }

        private void Face(Vector3 at) => _facingRight = at.x >= transform.position.x;

        /// <summary>Something small that drifts off him: a heart, a Z, a bit of dust.</summary>
        private void Give(Sprite[] what, Vector3 from, float rise, float life, float size)
        {
            if (what == null || what.Length == 0 || what[0] == null) return;
            var go = new GameObject("Drift");
            go.transform.position = transform.position + from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
            sr.receiveShadows = false;
            go.AddComponent<DriftAway>().Begin(sr, what, rise, life, size);
        }

        private void Heart() => Give(new[] { heart }, new Vector3(Random.Range(-0.16f, 0.22f), 0.42f, -0.06f), 0.75f, 1.25f, 0.75f);

        // ------------------------------------------------------------ sound

        private bool MayMakeNoise => !AudioMix.Speaking && !_settled;

        private void Yap(float level = 1f)
        {
            if (!MayMakeNoise || barks == null || barks.Length == 0) return;
            AudioClip clip = barks[Random.Range(0, barks.Length)];
            if (clip == null) return;
            _voice.pitch = Random.Range(0.95f, 1.06f);
            _voice.panStereo = Pan();
            _voice.PlayOneShot(clip, AudioMix.Effects * level);
        }

        private void Breathe(bool on)
        {
            if (!on || pant == null || !MayMakeNoise) { _breath.Stop(); return; }
            _breath.clip = pant;
            _breath.pitch = Random.Range(1.05f, 1.2f);   // small dogs, small lungs
            _breath.panStereo = Pan();
            _breath.volume = AudioMix.Effects * 0.55f;
            _breath.Play();
        }

        private float Pan()
        {
            Camera cam = Camera.main;
            return cam == null ? 0f : Mathf.Clamp((transform.position.x - cam.transform.position.x) / 7f, -0.6f, 0.6f);
        }

        private IEnumerator Bark(int times)
        {
            for (int i = 0; i < times; i++)
            {
                if (!MayMakeNoise) yield break;
                Do("bark", 0f);
                yield return Wait(0.05f);
                Yap();
                Pose("bark", 1);
                yield return Wait(0.15f);
                Pose("bark", 0);
                yield return Wait(Random.Range(0.10f, 0.26f));
            }
            Do("wag", 8f);
        }

        private void Pose(string act, int frame)
        {
            Do(act, 0f);
            if (_frames != null && frame < _frames.Length) spriteRenderer.sprite = _frames[frame];
        }

        // ------------------------------------------------------------ getting about

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private bool HimNear(float within) =>
            _player != null && _player.enabled && Flat(_player.transform.position - transform.position).magnitude < within;

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private Vector3? Round => _person != null ? _person.position : (Vector3?)null;

        private bool Fits(Vector3 p) => FloorRoute.Fits(new Vector3(p.x, _floorY, p.z), Radius, null, Round);

        private bool Straight(Vector3 to) =>
            FloorRoute.Clear(new Vector3(transform.position.x, _floorY, transform.position.z), to, Radius, null, Round);

        /// <summary>In a straight line. Stops short if something is in the way, such as a detective.</summary>
        private IEnumerator Go(Vector3 to, float speed, bool minding = true, Func<bool> stop = null)
        {
            while (true)
            {
                Vector3 way = Flat(to - transform.position);
                float left = way.magnitude;
                if (left < 0.04f || (stop != null && stop())) yield break;

                Vector3 next = transform.position + way / left * Mathf.Min(left, speed * Time.deltaTime);
                if (minding && Fits(transform.position) && !Fits(next)) yield break;

                Gait(way, speed);
                transform.position = next;
                yield return null;
            }
        }

        /// <summary>Round the furniture.</summary>
        private IEnumerator GoRound(Vector3 to, float speed, Func<bool> stop = null)
        {
            Vector3 from = new Vector3(transform.position.x, _floorY, transform.position.z);
            foreach (Vector3 corner in FloorRoute.Find(from, new Vector3(to.x, _floorY, to.z), Radius, null, Round))
            {
                if (stop != null && stop()) yield break;
                yield return Go(corner, speed, true, stop);
            }
        }

        /// <summary>
        /// Somewhere on the floor he could go in one straight line, mostly
        /// where the camera can see it.
        /// </summary>
        private bool Somewhere(float nearest, float furthest, int tries, bool far, out Vector3 found)
        {
            found = transform.position;
            float middle = Camera.main != null ? Camera.main.transform.position.x : 5f, best = -1f;

            for (int i = 0; i < tries; i++)
            {
                var p = new Vector3(Mathf.Clamp(middle + Random.Range(-4.2f, 4.2f), 0.3f, 9.3f), _floorY, Random.Range(0.25f, 6.3f));   // any nearer and he is off the bottom of the screen
                float d = Flat(p - transform.position).magnitude;
                if (d < nearest || d > furthest || d < best) continue;
                if (!InView(p) && Random.value < 0.8f) continue;
                if (!Straight(p)) continue;
                found = p;
                best = far ? d : float.MaxValue;
                if (!far) return true;
            }
            return best > 0f;
        }

        private IEnumerator Hop(float height = 0.2f, float seconds = 0.26f)
        {
            float ground = _lift;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                _lift = ground + Mathf.Sin(t / seconds * Mathf.PI) * height;
                yield return null;
            }
            _lift = ground;
        }

        // ------------------------------------------------------------ his day

        private IEnumerator Live()
        {
            if (room == Room.House) yield return ComeInAfterHim();
            else if (room == Room.Evening) yield return Welcome();
            else if (firstSpotIsBed) yield return Sit(Random.Range(3f, 6f));
            else yield return Nap(Random.Range(5f, 9f), false);
            yield return Potter();
        }

        private IEnumerator Potter()
        {
            while (true)
            {
                if (_inBed) yield return OutOfBed();

                float r = Random.value;
                if (room == Room.House && !HimNear(3.6f) && Random.value < 0.75f) yield return Follow();
                else if (Time.time > _zoomAt && _energy > 0.3f && !Comfort.Calm) yield return Zoomies(true);
                else if (Time.time > _playAt && _energy > 0.2f && WillPlay) yield return PlayTogether();
                else if (_energy < 0.2f) yield return Nap(Random.Range(11f, 19f), true);
                else if (HimNear(1.4f) && Time.time > _noticeAgain) yield return Notice();
                else if (r < 0.56f) yield return Stroll();
                else if (r < 0.70f && _player != null && _player.enabled) yield return Follow();
                else if (r < 0.92f) yield return Sit(Random.Range(1.4f, 3.6f));
                else yield return Nap(Random.Range(9f, 15f), true);
                yield return null;
            }
        }

        /// <summary>
        /// Coming home. They hear the door, and that is all it takes.
        /// </summary>
        private IEnumerator Welcome()
        {
            yield return Wait(firstSpotIsBed ? 0.35f : 0.6f);
            Face(_player.transform.position);
            yield return Bark(firstSpotIsBed ? 2 : 1);

            float side = firstSpotIsBed ? 0.85f : -0.85f;
            yield return GoRound(_player.transform.position + new Vector3(side, 0f, 0.35f), topSpeed * 0.85f);
            Face(_player.transform.position);
            Do("wag", 10f);
            StartCoroutine(Hop());
            yield return Bark(firstSpotIsBed ? 3 : 2);
            yield return Wait(Random.Range(1.8f, 2.8f));
            _noticeAgain = Time.time + 6f;
            _playAt = Time.time + Random.Range(1.5f, 4f);
            Debug.Log($"Dogs: {name} says welcome home.");
        }

        /// <summary>Through the door on his heels, and then round him to see what it is.</summary>
        private IEnumerator ComeInAfterHim()
        {
            yield return Wait(firstSpotIsBed ? 0.35f : 0.6f);
            Vector3 him = _player.transform.position;
            yield return GoRound(him + new Vector3(firstSpotIsBed ? 0.9f : -0.9f, 0f, firstSpotIsBed ? 0.55f : -0.25f), topSpeed * 0.6f, () => false);
            Face(_player.transform.position);
            Do("sniff", 5f);
            yield return Wait(Random.Range(0.7f, 1.5f));
            Do("wag", 9f);
            yield return Wait(Random.Range(0.4f, 1.0f));
            _noticeAgain = Time.time + 12f;
        }

        public bool BeingPetted => _petting;

        /// <summary>
        /// He has watched him look in the wrong place for long enough. Goes to
        /// the right one, says so, and looks back to see whether that helped.
        /// Null means that it is on him.
        /// </summary>
        public void ShowHim(Vector3? where)
        {
            if (_taken || _settled) return;
            _asleep = false;
            Debug.Log($"Dogs: {name} knows where it is.");
            Begin(Showing(where));
        }

        private IEnumerator Showing(Vector3? where)
        {
            if (_inBed) yield return OutOfBed();
            Vector3 to = where ?? _player.transform.position + new Vector3(-0.8f, 0f, -0.1f);
            yield return GoRound(to, topSpeed * 0.6f, () => Flat(to - transform.position).magnitude < 0.75f);
            Face(to);
            if (where.HasValue) { Do("sniff", 6f); yield return Wait(1.2f); }
            Face(_player.transform.position);
            yield return Bark(2);
            for (int i = 0; i < 2; i++)
            {
                Do("bow", 7f);
                yield return Wait(0.7f);
                Do("wag", 11f);
                yield return Wait(1.3f);
            }
            yield return Bark(1);
            _noticeAgain = Time.time + 8f;
            yield return Potter();
        }

        /// <summary>Something good has happened. He has no idea what.</summary>
        public void LieDown(Vector3 where)
        {
            if (_taken || _settled) return;
            _asleep = false;
            Begin(LyingDown(where));
        }

        private IEnumerator LyingDown(Vector3 where)
        {
            yield return GoRound(where, topSpeed * 0.5f);
            yield return CircleTwice();
            yield return Asleep(45f);
            yield return Potter();
        }

        public void WellDone()
        {
            if (_taken || _settled || _asleep || _inBed) return;
            Begin(Pleased());
        }

        private IEnumerator Pleased()
        {
            Face(_player.transform.position);
            Do("wag", 12f);
            StartCoroutine(Hop());
            Heart();
            yield return Bark(Random.Range(1, 3));
            StartCoroutine(Hop());
            yield return Wait(1f);
            yield return Potter();
        }

        private IEnumerator Stroll()
        {
            if (!Somewhere(0.8f, 3.2f, 14, false, out Vector3 to)) { yield return Sit(1f); yield break; }
            _energy -= 0.05f;
            yield return Go(to, Random.Range(1.2f, 1.9f), true, () => HimNear(1.1f) && Time.time > _noticeAgain);
        }

        private IEnumerator Sit(float seconds)
        {
            Show(sitting, 3f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (HimNear(1.4f) && Time.time > _noticeAgain) yield break;
                yield return null;
            }
        }

        /// <summary>At his heels, until he is noticed.</summary>
        private IEnumerator Follow()
        {
            yield return GoRound(_player.transform.position + Vector3.forward * (_facingRight ? 0.09f : -0.09f), 2.6f, () => HimNear(0.95f));   // never the same distance away as him, or the two of them are drawn through each other
            if (HimNear(1.6f)) yield return Notice();
        }

        /// <summary>
        /// Stops and looks up. Long enough to be petted, which matters more
        /// than it sounds: a dog who trots off as you reach for the button is
        /// a dog who cannot be petted.
        /// </summary>
        private IEnumerator Notice()
        {
            _noticeAgain = Time.time + 9f;
            Face(_player.transform.position);
            Do("wag", 9f);
            if (Random.value < 0.4f) yield return Bark(1);
            for (float t = 0f; t < 3.2f && HimNear(2.1f); t += Time.deltaTime)
            {
                Face(_player.transform.position);
                Do("wag", 9f);
                yield return null;
            }
        }

        private IEnumerator WaitForHim()
        {
            _taken = true;
            if (_asleep) { while (_player.Approaching == _me) yield return null; }
            else
            {
                Do("wag", 10f);
                while (_player.Approaching == _me)
                {
                    Face(_player.transform.position);
                    Do("wag", 10f);
                    yield return null;
                }
            }

            // Either he has arrived, and Petted has already taken over from
            // this, or he has gone somewhere else instead.
            _taken = false;
            if (_asleep) yield return Asleep(Random.Range(4f, 8f));
            else yield return Wait(0.6f);
            yield return Potter();
        }

        // ------------------------------------------------------------ the zoomies

        /// <summary>
        /// The bow first, always. It is how one dog tells another that what
        /// comes next is a game.
        /// </summary>
        private IEnumerator Zoomies(bool start)
        {
            _zooming = true;
            _zoomAt = Time.time + Random.Range(50f, 85f);
            Debug.Log($"Dogs: {name} has the zoomies.");

            Do("bow", 9f);
            yield return Wait(start ? 0.55f : 0.2f);
            Yap();
            if (start && _other != null) _other.ComeOn();

            int laps = Random.Range(8, 13);
            for (int i = 0; i < laps; i++)
            {
                if (!Somewhere(1.8f, 9f, 18, true, out Vector3 to) && !Somewhere(0.7f, 9f, 18, true, out to)) { yield return null; continue; }
                Give(puff, new Vector3(0f, 0f, 0.02f), 0.04f, 0.34f, 0.9f);
                yield return Go(to, topSpeed * Random.Range(0.92f, 1.08f));
                if (Random.value < 0.16f) Yap(0.8f);
            }
            _zooming = false;

            Show(_acts["pant_f"].right, 7f);
            Breathe(true);
            yield return Wait(Random.Range(2.4f, 3.4f));
            Breathe(false);
            _energy = Random.value < 0.6f ? 0.1f : 0.45f;       // and that is him done, usually
        }

        /// <summary>The other one has started. It is catching.</summary>
        private void ComeOn()
        {
            if (_taken || _settled || _zooming || _inBed || _game != null || Random.value < (_asleep ? 0.6f : 0.3f)) return;
            _asleep = false;
            Begin(JoinIn());
        }

        private IEnumerator JoinIn()
        {
            yield return Zoomies(false);
            yield return Potter();
        }

        // ------------------------------------------------------------ sleep

        private const float BedHeight = 0.09f;

        private IEnumerator Nap(float seconds, bool findASpot)
        {
            // Better than a bed is a brother.
            if (findASpot && _other != null && _other._asleep && !_other._inBed && Random.value < 0.8f)
            {
                bool there = false;
                yield return SnuggleUp(done => there = done);
                if (there) yield break;
            }

            if (findASpot && napSpots != null && napSpots.Length > 0)
            {
                int pick = Random.value < (firstSpotIsBed ? 0.35f : 0.6f) ? 0 : Random.Range(0, napSpots.Length);
                Vector3 spot = napSpots[pick];
                bool bed = pick == 0 && firstSpotIsBed;

                if (bed)
                {
                    Vector3 step = spot + new Vector3(-0.2f, 0f, -0.75f);
                    yield return GoRound(step, 1.5f);
                    if (Flat(step - transform.position).magnitude < 0.4f)
                    {
                        _inBed = true;
                        StartCoroutine(Hop(0.16f));
                        yield return Go(spot, 1.8f, false);
                        _lift = BedHeight;
                    }
                }
                else yield return GoRound(spot, 1.5f);
            }

            yield return CircleTwice();
            yield return Asleep(seconds);
        }

        /// <summary>Round, and round again. Nobody knows why, but they all do it.</summary>
        private IEnumerator CircleTwice()
        {
            for (int turn = 0; turn < 2; turn++)
                foreach (string way in new[] { "r", "f", "l", "b" })
                {
                    if (way == "r" || way == "l") { _facingRight = way == "r"; Show(_facingRight ? walkRight : walkLeft, 8f); }
                    else Do(way == "f" ? "trot_f" : "trot_b", 8f);
                    yield return Wait(0.17f);
                }

            _facingRight = Random.value < 0.5f;
        }

        private IEnumerator Asleep(float seconds)
        {
            _asleep = true;
            _sleepLeft = seconds;
            Do(_against != null ? "snug" : "nap", 1.1f);
            Debug.Log($"Dogs: {name} is asleep{(_inBed ? " in his bed" : _against != null ? $" on {_against.name}" : "")}.");

            float z = 0.8f;
            for (; _sleepLeft > 0f; _sleepLeft -= Time.deltaTime)
            {
                z -= Time.deltaTime;
                if (z <= 0f)
                {
                    z = 1.7f;
                    Give(new[] { zed }, new Vector3(_facingRight ? 0.24f : -0.24f, 0.10f, -0.04f), 0.7f, 1.9f, 0.62f);
                }
                yield return null;
            }

            _asleep = false;
            _against = null;
            _energy = Random.Range(0.75f, 1f);
            _zoomAt = Mathf.Max(_zoomAt, Time.time + Random.Range(14f, 24f));   // nobody wakes up at a run
            _playAt = Time.time + Random.Range(1.5f, 4f);
            Do("bow", 0f);                       // a good long stretch
            yield return Wait(0.6f);
        }

        private IEnumerator OutOfBed()
        {
            StartCoroutine(Hop(0.14f));
            yield return Go(transform.position + new Vector3(-0.2f, 0f, -0.75f), 2f, false);
            _inBed = false;
            _lift = 0f;
        }

        // ------------------------------------------------------------ being petted

        private IEnumerator Petted()
        {
            _taken = _petting = true;
            bool letHimSleep = false;

            if (_asleep) yield return KneelBySleeper(done => letHimSleep = done);
            if (!letHimSleep)
            {
                _asleep = false;
                if (_inBed) yield return OutOfBed();

                // He comes to the hand. Walking the man round to the dog took
                // a second and a half and looked like an argument about where
                // to stand.
                Vector3 him = _player.transform.position;
                float side = transform.position.x >= him.x ? 1f : -1f;
                if (!Fits(BesideHim(him, side)) && Fits(BesideHim(him, -side))) side = -side;

                Vector3 to = BesideHim(him, side);
                float giveUp = Time.time + 1.5f;
                yield return Go(to, 3f, false, () => Time.time > giveUp || Flat(_player.transform.position - him).magnitude > 0.35f);

                if (Flat(_player.transform.position - him).magnitude <= 0.35f)
                {
                    _facingRight = side < 0f;
                    if (_other != null) _other.WhatAboutMe(-side);
                    yield return UnderHisHand(side > 0f);
                }
            }

            _taken = _petting = false;
            if (_asleep) yield return Asleep(Random.Range(6f, 10f));
            yield return Potter();
        }

        private static Vector3 BesideHim(Vector3 him, float side) => him + new Vector3(side * Beside, 0f, 0.05f);

        private IEnumerator UnderHisHand(bool heIsOnMyLeft)
        {
            Debug.Log($"Dogs: {name} is being petted.");
            _player.Kneel(heIsOnMyLeft, false);
            Do("petted", 7f, !heIsOnMyLeft);
            Breathe(true);

            // Rufus will show anybody his stomach.
            float rollAt = _acts.ContainsKey("belly") && Random.value < 0.7f ? 1.3f : 99f, nextHeart = 0.35f;
            for (float t = 0f; t < 3.4f && _player.Kneeling; t += Time.deltaTime)
            {
                nextHeart -= Time.deltaTime;
                if (nextHeart <= 0f) { Heart(); nextHeart = 0.55f; }
                if (t > rollAt)
                {
                    rollAt = 99f;
                    Debug.Log($"Dogs: {name} rolls over.");
                    Do("belly", 6f, heIsOnMyLeft);
                    _player.Kneel(heIsOnMyLeft, true);
                }
                yield return null;
            }

            Breathe(false);
            _player.GetUp();
            _energy = Mathf.Min(1f, _energy + 0.3f);
            _noticeAgain = Time.time + 7f;

            _facingRight = !heIsOnMyLeft;
            Do("wag", 11f);
            StartCoroutine(Hop());
            yield return Bark(Random.Range(1, 3));
            if (Random.value < 0.22f) _zoomAt = Time.time;      // sometimes it is all too much
            else yield return Wait(1f);
        }

        /// <summary>
        /// If he can be reached where he lies, let him lie. The man goes to
        /// him this time, and nobody barks.
        /// </summary>
        private IEnumerator KneelBySleeper(Action<bool> done)
        {
            Vector3 here = transform.position;
            float side = _player.transform.position.x < here.x ? -1f : 1f;
            var spot = new Vector3(here.x + side * (Beside + 0.06f), _player.transform.position.y, here.z - 0.05f);
            if (_inBed || !_player.StepTo(spot)) { done(false); yield break; }

            float giveUp = Time.time + 2.5f;
            while (_player.Walking && Time.time < giveUp) yield return null;
            if (Flat(_player.transform.position - spot).magnitude > 0.25f) { done(false); yield break; }

            Debug.Log($"Dogs: {name} is being petted in his sleep.");
            bool heIsOnMyLeft = side < 0f;
            Do("nap", 1.1f, !heIsOnMyLeft);
            _player.Kneel(heIsOnMyLeft, true);
            float nextHeart = 0.5f;
            for (float t = 0f; t < 3f && _player.Kneeling; t += Time.deltaTime)
            {
                nextHeart -= Time.deltaTime;
                if (nextHeart <= 0f) { Heart(); nextHeart = 0.9f; }
                yield return null;
            }
            _player.GetUp();
            done(true);
        }

        /// <summary>One of them is being petted, which the other can feel from across the room.</summary>
        private void WhatAboutMe(float side)
        {
            if (_taken || _settled || _asleep || _zooming || _inBed || _game != null) return;
            if (Flat(_player.transform.position - transform.position).magnitude > 5f) return;
            Begin(MeToo(side));
        }

        private IEnumerator MeToo(float side)
        {
            Vector3 to = _player.transform.position + new Vector3(side * 0.95f, 0f, 0.3f);
            yield return GoRound(to, 3.4f);
            Face(_player.transform.position);
            Do("wag", 10f);
            yield return Bark(1);
            _noticeAgain = Time.time + 7f;
            yield return Wait(3f);
            yield return Potter();
        }

        // ------------------------------------------------------------ the ending, and the picture

        private IEnumerator Settle()
        {
            _asleep = false;
            if (_inBed) yield return OutOfBed();
            yield return GoRound(storySpot, 2.4f);
            Face(_person != null ? _person.position : transform.position);

            if (firstSpotIsBed)
            {
                // One keeps watch, and one does not. Then neither does.
                Show(sitting, 1.6f);
                yield return Wait(9f);
                if (_other != null) yield return SnuggleUp(_ => { }, 1.6f);
                while (true) yield return null;
            }
            _facingRight = false;
            _asleep = true;
            Do("nap", 1f);
        }

        private IEnumerator SitForThePicture()
        {
            while (true)
            {
                Show(sitting, 0f);
                yield return Wait(Random.Range(2f, 5f));
                Show(_acts["pant_f"].right, 6f);
                yield return Wait(Random.Range(1.5f, 3f));
            }
        }

        private void CardTap()
        {
            Pointer pointer = Pointer.current;
            Camera cam = Camera.main;
            if (_taken || pointer == null || cam == null || !pointer.press.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            // Against the picture he is drawn on, not the floor behind him.
            Ray ray = cam.ScreenPointToRay(pointer.position.ReadValue());
            if (!new Plane(Vector3.back, transform.position).Raycast(ray, out float enter)) return;
            Vector3 at = ray.GetPoint(enter) - transform.position;
            if (Mathf.Abs(at.x) > 0.7f || at.y < -0.7f || at.y > 0.85f) return;
            Begin(HelloFromThePicture(true));
        }

        /// <summary>Whichever is tapped says hello, and the other has to say it too.</summary>
        private IEnumerator HelloFromThePicture(bool answer)
        {
            _taken = true;
            Show(_acts["pant_f"].right, 8f);
            StartCoroutine(Hop());
            Yap();
            Heart();
            yield return Wait(0.32f);
            Yap();
            yield return Wait(0.5f);
            _taken = false;
            if (answer && _other != null && !_other._taken) _other.Begin(_other.HelloFromThePicture(false));
            yield return Wait(0.8f);
            yield return SitForThePicture();
        }
    }
}
