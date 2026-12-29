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
    /// other room it is the plan that moves, and the room on it he wants.
    ///
    /// Finding the pieces is left alone. That part is the puzzle.
    /// </summary>
    public partial class HouseRoom
    {
        private const float DogsAgain = 20f, RattleAgain = 7f, ArrowAfter = 14f;
        private static readonly Color Gold = new Color(1f, 0.80f, 0.42f);

        private NpcController _next;
        private float _nextFor, _dogsAt, _rattleAt;
        private Light _glow, _lamp;
        private SpriteRenderer _arrow;
        private Coroutine _rattle;
        private Vector3[] _still;
        private AudioSource _knock;

        /// <summary>The one thing left to do, if it is in here; or the room it is in, if it isn't.</summary>
        private NpcController WhatNext(out House.Place? elsewhere)
        {
            elsewhere = null;
            if (place == House.Place.Gallery || House.IsLate(place)) return null;

            if (House.LetterRead)
            {
                if (House.HasBeenIn(House.Place.Garden)) return null;
                if (place == House.Place.Greenhouse) return DoorTo(House.Place.Garden);
                elsewhere = House.Place.Greenhouse;
                return null;
            }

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
            NpcController next = WhatNext(out House.Place? elsewhere);
            hud.PointAt(elsewhere);

            if (next != _next)
            {
                KeepStill();
                _next = next;
                _nextFor = 0f;
                _dogsAt = 0.8f;
                _rattleAt = 0.5f;
            }

            // Not while there is something open to read. It waits, and carries on.
            bool looking = _next != null && player.enabled && !talk.Open && !_leaving;
            if (looking) _nextFor += Time.deltaTime;
            Shine(looking);
            if (!looking) return;

            if (_nextFor >= _dogsAt)
            {
                bool first = _dogsAt < 1f;
                _dogsAt = _nextFor + DogsAgain;
                Vector3 to = _next.transform.position;
                for (int i = 0; i < dogs.Length; i++)
                    if (first || i == Mathf.FloorToInt(_nextFor / DogsAgain) % dogs.Length)
                        dogs[i].ShowHim(to + Vector3.right * (first ? (i == 0 ? -0.45f : 0.45f) : 0f));
            }

            if (_next == _shelf && !House.BookcaseOpen && _nextFor >= _rattleAt)
            {
                _rattleAt = _nextFor + RattleAgain;
                _rattle = StartCoroutine(Rattle());
            }
        }

        private void Shine(bool on)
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
            float beat = Comfort.Calm ? 0.75f : 0.55f + 0.45f * Mathf.Sin(_nextFor * 2.6f);
            // The bookcase is the biggest thing in the room and dark all over, and took it without showing it.
            bool big = _next != null && _next == _shelf;
            if (_next != null) { _glow.transform.position = at + new Vector3(0f, big ? 0.35f : 0.15f, big ? -1.0f : -0.9f); _glow.range = big ? 4.6f : 3.2f; }
            _glow.intensity = Mathf.MoveTowards(_glow.intensity, on ? (big ? 9f : 2.6f) * beat : 0f, Time.deltaTime * 14f);

            bool arrow = on && _nextFor > ArrowAfter;
            _arrow.enabled = _lamp.enabled = arrow;
            if (arrow) _arrow.transform.position = at + new Vector3(0f, 0.95f + (Comfort.Calm ? 0f : 0.09f * Mathf.Sin(_nextFor * 4.2f)), -0.55f);
        }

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
