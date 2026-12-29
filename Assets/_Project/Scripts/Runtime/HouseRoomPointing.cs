using System.Collections;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The house pointing, without being asked and without a word.
    ///
    /// Brandon found all seven pieces and then did not know about the bookcase
    /// (Dec 28). He had been told, twice, in writing. He does not like asking
    /// for hints, and a line of text at the bottom of the screen is a hint
    /// somebody has already asked for on his behalf.
    ///
    /// So from the last piece on, where there is only ever one thing to do
    /// next, that thing does something. It lights up and the dogs go to it at
    /// once. If he is still looking a little later there is an arrow. In any
    /// other room the thing is the door on the way there, and the plan beats
    /// as well, with the room on it he wants.
    ///
    /// New Year's Eve does it too, and waits longer first. There are things to
    /// find in the woods and something to work out in the ring, and nobody
    /// wants to be shown those. So there it is only for somebody who has
    /// stopped getting anywhere: every new thing he notices starts the wait
    /// again, and every wrong answer shortens it.
    ///
    /// Finding the pieces is left alone. That part is the puzzle.
    /// </summary>
    public partial class HouseRoom
    {
        private const float DogsAgain = 20f, RattleAgain = 7f, ArrowAfter = 14f;
        private static readonly Color Gold = new Color(1f, 0.80f, 0.42f);

        private NpcController _next;
        private float _nextFor, _dogsAt, _rattleAt, _patience, _saidAt;
        private int _noticed, _shownAt = int.MaxValue;
        private Light _glow, _lamp;
        private SpriteRenderer _arrow;
        private Coroutine _rattle;
        private Vector3[] _still;
        private AudioSource _knock;

        /// <summary>
        /// The one thing left to do, if it is in here; or the room it is in, if
        /// it isn't. Patience is how long he gets to find it by himself.
        /// </summary>
        private NpcController WhatNext(out House.Place? elsewhere, out float patience)
        {
            elsewhere = null;
            patience = 0f;
            if (place == House.Place.Gallery) return null;
            if (House.IsLate(place)) return WhatNextTonight(out patience);
            if (House.LetterRead) return WhatNextAfterTheLetter(out elsewhere, out patience);

            if (place == House.Place.Library) return Named("letter");
            bool lastButOne = House.Found == House.Pieces - 1 && !House.Has(House.Place.Home);
            if (House.Found < House.Pieces && !lastButOne) return null;
            if (place != House.Place.Home) { elsewhere = House.Place.Home; return null; }

            if (lastButOne)
            {
                foreach (NpcController who in people) if (who != null && who.gameObject.activeInHierarchy) return who;
                return null;
            }
            if (House.BookcaseOpen) return DoorTo(House.Place.Library);
            return House.Built ? _shelf : Named("table");
        }

        /// <summary>The garden; then the last present, but not before its day; then whatever is on the desk.</summary>
        private NpcController WhatNextAfterTheLetter(out House.Place? elsewhere, out float patience)
        {
            elsewhere = null;
            patience = 0f;
            bool desk = Daily.Open && !Daily.Welcomed;
            if (place == House.Place.Home && desk) { patience = 1.5f; return Named("desk"); }

            if (!House.HasBeenIn(House.Place.Garden))
            {
                if (place == House.Place.Greenhouse) return DoorTo(House.Place.Garden);
                elsewhere = House.Place.Greenhouse;
                return null;
            }

            // It says NEXT YEAR on it. He can open it early if he finds it by
            // himself, and until it is time nobody is going to point.
            if (Woods.Lantern ? !Woods.Wound : Woods.Due)
            {
                if (place != House.Place.Garden) { elsewhere = House.Place.Garden; return null; }
                patience = 8f;
                return Woods.Lantern ? DoorTo(House.Place.Eve) : Named("sledge");
            }
            if (desk) elsewhere = House.Place.Home;
            return null;
        }

        private NpcController WhatNextTonight(out float patience)
        {
            patience = 0f;
            switch (place)
            {
                case House.Place.Eve:
                    patience = 12f;
                    return Woods.Wound ? null : DoorTo(House.Place.Woods);
                case House.Place.Woods:
                    if (Woods.Wound) return null;
                    patience = Woods.KeyFound ? 4f : 22f;
                    return Woods.KeyFound || Woods.Has(Woods.Clue.Bark) ? DoorTo(House.Place.Ring) : Person("Dial");
                case House.Place.Ring:
                    if (Woods.Wound) return null;
                    if (Woods.KeyFound) { patience = 3f; return DoorTo(House.Place.Clock); }
                    if (!Woods.PlateRead) return Named("needle");
                    if (chapter.NeedsDial) { patience = 25f; return DoorTo(House.Place.Woods); }
                    // The one thing out here to work out, and he likes working things out. The dogs
                    // go and stand by it a good while before there is an arrow.
                    // Somebody who was shown the last one is not going to want as long over this one.
                    patience = chapter.Hours > _shownAt ? 35f : Mathf.Max(30f, 90f - 10f * Mathf.Max(0, chapter.Wrong - 2));
                    return Named(chapter.Stone);
                default:
                    patience = 20f;
                    return Woods.Wound ? DoorTo(House.Place.Home) : Named("winder");
            }
        }

        private NpcController Person(string name)
        {
            foreach (NpcController who in people) if (who != null && who.displayName == name) return who;
            return null;
        }

        private NpcController Named(string key)
        {
            foreach (var t in _things) if (t.Value.Key == key) return t.Key;
            return null;
        }

        private NpcController DoorTo(House.Place to)
        {
            foreach (var d in _doors) if (d.Value.to == to) return d.Key;
            return null;
        }

        private void PointTheWay()
        {
            NpcController next = WhatNext(out House.Place? elsewhere, out _patience);
            hud.PointAt(elsewhere);
            // It is in another room, so the thing in this one is the door. It was only the plan that said
            // so, and the plan is shut in a button in the corner.
            if (next == null && elsewhere is House.Place there && firstDoor != null && (int)there < firstDoor.Length)
            {
                next = DoorTo(firstDoor[(int)there]);
                // He has just read the letter, and everybody is in there. Nobody is going to hurry him out.
                _patience = place == House.Place.Library ? 40f : 2.5f;
            }

            if (next != _next || Woods.Noticed != _noticed)
            {
                KeepStill();
                _next = next;
                _noticed = Woods.Noticed;
                _nextFor = 0f;
                _dogsAt = 0.8f;
                _rattleAt = 0.5f;
            }

            // Not while there is something open to read, or a stick in his hand. It waits, and carries on.
            bool looking = _next != null && player.enabled && !talk.Open && !_leaving
                           && (chapter == null || !chapter.Busy) && (fetch == null || !fetch.Held);
            if (looking) _nextFor += Time.deltaTime;
            float pointing = _nextFor - _patience;      // how long it has been showing him
            Shine(looking && pointing > 0f, pointing);
            if (!looking || pointing < 0f) return;
            if (Stones) _shownAt = Mathf.Min(_shownAt, chapter.Hours);

            if (pointing >= _dogsAt)
            {
                bool first = _dogsAt < 1f;
                _dogsAt = pointing + DogsAgain;
                Vector3 to = _next.transform.position;
                for (int i = 0; i < dogs.Length; i++)
                    if (first || i == Mathf.FloorToInt(pointing / DogsAgain) % dogs.Length)
                        dogs[i].ShowHim(to + Vector3.right * (first ? (i == 0 ? -0.45f : 0.45f) : 0f));
            }

            if (_next == _shelf && !House.BookcaseOpen && pointing >= _rattleAt)
            {
                _rattleAt = pointing + RattleAgain;
                _rattle = StartCoroutine(Rattle());
            }
        }

        private bool Stones => place == House.Place.Ring && Woods.PlateRead && !Woods.KeyFound && !chapter.NeedsDial;

        private void Shine(bool on, float since)
        {
            if (_glow == null)
            {
                if (!on) return;
                _glow = new GameObject("Glow").AddComponent<Light>();
                _glow.transform.SetParent(transform, false);
                _glow.type = LightType.Point;
                _glow.color = Gold;
                _glow.range = 3.2f;
                _glow.shadows = LightShadows.None;
                _glow.intensity = 0f;

                _arrow = new GameObject("Arrow").AddComponent<SpriteRenderer>();
                _arrow.transform.SetParent(transform, false);
                _arrow.sprite = DrawArrow();
                _arrow.sharedMaterial = spriteMaterial;
                _arrow.receiveShadows = false;

                // Lit by itself, so that it is as gold in a corner as it is by the fire.
                _lamp = new GameObject("Lamp").AddComponent<Light>();
                _lamp.transform.SetParent(_arrow.transform, false);
                _lamp.transform.localPosition = new Vector3(0f, 0f, -0.45f);
                _lamp.type = LightType.Point;
                _lamp.color = new Color(1f, 0.94f, 0.80f);
                _lamp.range = 0.85f;
                _lamp.intensity = 3.2f;
                _lamp.shadows = LightShadows.None;
                _arrow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Vector3 at = _next != null ? Seen(_next) : _glow.transform.position;
            float beat = Comfort.Calm ? 0.75f : 0.55f + 0.45f * Mathf.Sin(since * 2.6f);
            // The bookcase is the biggest thing in the room and dark all over, and took it without showing it.
            // At night there is nothing else on, and half as much is plenty.
            bool big = _next != null && _next == _shelf;
            float bright = big ? 9f : House.IsLate(place) ? 1.5f : 2.6f;
            // The stones stand close together, and one a step in front of ten lit up nine.
            bool stone = Stones;
            if (_next != null) { _glow.transform.position = at + (stone ? new Vector3(0f, 0.45f, -0.42f) : new Vector3(0f, big ? 0.35f : 0.15f, big ? -1.0f : -0.9f)); _glow.range = stone ? 1.5f : big ? 4.6f : 3.2f; }
            _glow.intensity = Mathf.MoveTowards(_glow.intensity, on ? bright * beat : 0f, Time.deltaTime * 14f);

            bool arrow = on && since > (stone ? 2.5f * ArrowAfter : ArrowAfter);
            _arrow.enabled = _lamp.enabled = arrow;
            if (arrow) PutTheArrow(at, Comfort.Calm ? 0f : Mathf.Sin(since * 4.2f));
        }

        /// <summary>
        /// Over it, if he can see it from where he is. If he can't, at the edge
        /// of the picture on the side it is on, and pointing that way: a door
        /// in a side wall is off the end of an iPad until he walks towards it,
        /// and an arrow nobody can see is no help to anybody.
        /// </summary>
        private void PutTheArrow(Vector3 at, float bob)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 thing = cam.WorldToViewportPoint(at), over = cam.WorldToViewportPoint(at + new Vector3(0f, 0.95f, -0.55f));
            const float Side = 0.07f, Head = 0.12f, Foot = 0.17f;
            bool seen = thing.z > 0f && thing.x > 0.02f && thing.x < 0.98f && thing.y > Foot * 0.7f && thing.y < 0.98f;

            // Straight above it on the glass. Being nearer than it is, it came out to one side of anything near an edge.
            Vector3 to = new Vector3(Mathf.Clamp(thing.x, Side, 1f - Side), Mathf.Clamp(over.y, Foot, 1f - Head), Mathf.Max(over.z - (seen ? 0f : 0.7f), 3f));
            Vector2 way = seen && to.x == thing.x && to.y > thing.y ? Vector2.down : new Vector2((thing.x - to.x) * cam.aspect, thing.y - to.y).normalized;
            _arrow.transform.position = cam.ViewportToWorldPoint(to) - (Vector3)way * (0.09f * bob);
            _arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg);

            // For checking it with nobody watching: where it is on the glass, whenever that changes.
            if (Time.unscaledTime < _saidAt) return;
            _saidAt = Time.unscaledTime + 2f;
            Debug.Log($"Points: {_next.displayName} at {to.x:0.000},{1f - to.y:0.000}{(seen ? "" : " off the edge")}.");
        }

        /// <summary>Somebody shown an arrow taps the arrow. That is as good as tapping the thing, wherever the thing is.</summary>
        private NpcController OnTheArrow(Ray ray) =>
            _arrow != null && _arrow.enabled && _next != null && Vector3.Cross(ray.direction, _arrow.transform.position - ray.origin).magnitude < 0.48f ? _next : null;

        /// <summary>The middle of it, as drawn, and not the bit of floor in front of it.</summary>
        private static Vector3 Seen(NpcController n) => n.isThing ? n.seenAt : n.transform.position + Vector3.up * 0.35f;

        // ------------------------------------------------------------ the bookcase, which has had enough of waiting

        private IEnumerator Rattle()
        {
            _still = new Vector3[bookcase.Length];
            for (int i = 0; i < bookcase.Length; i++) _still[i] = bookcase[i].localPosition;

            if (shelfSound != null)
            {
                if (_knock == null) { _knock = gameObject.AddComponent<AudioSource>(); _knock.playOnAwake = false; _knock.clip = shelfSound; }
                _knock.volume = AudioMix.Effects * (AudioMix.Speaking ? 0.15f : 0.45f);
                _knock.Play();
            }
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float push = Comfort.Calm ? 0f : Mathf.Sin(t * 52f) * 0.035f * (1f - t / 0.7f);
                for (int i = 0; i < bookcase.Length; i++) bookcase[i].localPosition = _still[i] + Vector3.right * push;
                yield return null;
            }
            KeepStill();
        }

        /// <summary>Back exactly where it stood, before anybody pushes it for real.</summary>
        private void KeepStill()
        {
            if (_rattle != null) StopCoroutine(_rattle);
            _rattle = null;
            if (_knock != null) _knock.Stop();
            if (_still != null) for (int i = 0; i < bookcase.Length; i++) bookcase[i].localPosition = _still[i];
            _still = null;
        }

        // ------------------------------------------------------------ the arrow

        private static Sprite DrawArrow()
        {
            string[] rows =
            {
                "...#####...",
                "...#ooo#...",
                "...#ooo#...",
                "...#ooo#...",
                "####ooo####",
                "#ooooooooo#",
                ".#ooooooo#.",
                "..#ooooo#..",
                "...#ooo#...",
                "....#o#....",
                ".....#.....",
            };
            int n = rows.Length;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    char c = rows[y][x];
                    t.SetPixel(x, n - 1 - y, c == '#' ? new Color(0.22f, 0.12f, 0.06f) : c == 'o' ? new Color(1f, 0.80f, 0.30f) : Color.clear);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
