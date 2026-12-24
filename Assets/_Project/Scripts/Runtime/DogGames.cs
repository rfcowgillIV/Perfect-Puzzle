using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// What Ollie and Rufus do with each other.
    ///
    /// One of them has the idea and runs the whole thing for both, because two
    /// scripts trying to meet nose to nose never do. The other hands himself
    /// over until it is finished. Either can still be called away in the
    /// middle, to be petted or because the story has started, and the one left
    /// behind goes back to pottering there and then.
    /// </summary>
    public partial class Dog
    {
        /// <summary>One bit of play, shared by the two of them.</summary>
        private class Game
        {
            public GameObject toy;
        }

        private Game _game;
        private float _playAt;
        private float _sleepLeft;

        /// <summary>Who he is asleep on top of.</summary>
        private Dog _against;

        // Dealt out like cards, so they get through all of them before any
        // comes round again. Shared, and reshuffled when it runs out.
        private static readonly List<int> Deck = new List<int>();
        private static int _first = -1;
        private static bool _askedAlready;

        private static int AskedFor(string url)
        {
            int at = string.IsNullOrEmpty(url) ? -1 : url.IndexOf("play=", StringComparison.Ordinal);
            return at < 0 || at + 5 >= url.Length || !char.IsDigit(url[at + 5]) ? -1 : url[at + 5] - '0';
        }

        private bool Free => !_taken && !_settled && !_zooming && !_inBed && !_asleep && _game == null;

        private bool WillPlay => _other != null && Free && _other.Free;

        private void LeaveGame()
        {
            _against = null;
            Game was = _game;
            _game = null;
            if (was == null) return;
            if (was.toy != null) Destroy(was.toy);

            // Straight away, not next frame. The one running the game must not
            // get another step in, moving a dog who is no longer playing.
            if (_other == null || _other._game != was) return;
            _other._game = null;
            _playAt = _other._playAt = Mathf.Max(_playAt, Time.time + 4f);
            _other.Begin(_other.Potter());
        }

        private IEnumerator PlayTogether()
        {
            if (Deck.Count == 0) Deck.AddRange(new[] { 0, 1, 2, 3, 4, 5, 6 });
            int pick = Random.Range(0, Deck.Count);

            // "?play=3" in the address starts with that one, for looking at
            // them one at a time. The same idea as "?scene=".
            if (!_askedAlready) { _askedAlready = true; _first = AskedFor(Application.absoluteURL); }
            if (_first >= 0 && Deck.Contains(_first)) pick = Deck.IndexOf(_first);
            _first = -1;
            int what = Deck[pick];

            // Barking at each other is no game if somebody is talking.
            if (what == 4 && !MayMakeNoise) { _playAt = Time.time + 1.5f; yield break; }

            if (what == 6) { Deck.RemoveAt(pick); yield return NapTogether(); yield break; }

            float apart = new[] { 0.72f, 1.5f, 1.16f, 0.58f, 1.2f, 1.9f }[what];
            if (!FindAPitch(apart, what == 5 ? 0.9f : 0f, out Vector3 middle, out float side)) { _playAt = Time.time + 1.5f; yield break; }
            Deck.RemoveAt(pick);

            var game = new Game();
            _other.Begin(_other.PlayAlong());
            _game = _other._game = game;

            // Both to their marks, facing. This one is on the left if side is -1.
            var step = new Vector3(apart / 2f, 0f, 0f);
            Coroutine mine = StartCoroutine(GoRound(middle + step * side, 2.6f));
            yield return _other.StartCoroutine(_other.GoRound(middle - step * side, 2.6f));
            yield return mine;
            Toward(_other);
            _other.Toward(this);

            // Somebody may have been stood in the way.
            float gap = Flat(_other.transform.position - transform.position).magnitude;
            if (Mathf.Abs(gap - apart) < 0.35f && Mathf.Abs(_other.transform.position.z - transform.position.z) < 0.25f)
            {
                Debug.Log($"Dogs: {name} and {_other.name}, {new[] { "nose to nose", "tag", "tug of war", "a wash", "a good bark", "leapfrog" }[what]}.");
                switch (what)
                {
                    case 0: yield return NoseToNose(); break;
                    case 1: yield return Tag(); break;
                    case 2: yield return TugOfWar(game); break;
                    case 3: yield return AWash(); break;
                    case 4: yield return AGoodBark(); break;
                    default: yield return Leapfrog(side); break;
                }
            }

            _energy -= 0.08f;
            _other._energy -= 0.08f;
            float next = Time.time + Random.Range(3.5f, 8f);
            _playAt = next;
            _other._playAt = next + 2f;
            LeaveGame();        // and the other goes his own way
        }

        /// <summary>In the other one's hands until it is done.</summary>
        private static IEnumerator PlayAlongForever()
        {
            while (true) yield return null;
        }

        private IEnumerator PlayAlong()
        {
            Do("wag", 9f);
            return PlayAlongForever();
        }

        // ------------------------------------------------------------ finding room

        private static StoryBeats _story;

        /// <summary>On the screen, and not behind the words, the furniture or the detective.</summary>
        private bool InView(Vector3 p)
        {
            Camera cam = Camera.main;
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(p + Vector3.up * 0.2f);
            if (v.z < 0f || v.x < 0.06f || v.x > 0.94f || v.y < 0.05f || v.y > 0.95f) return false;

            if (Physics.Linecast(cam.transform.position, p + Vector3.up * 0.15f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
            if (_player != null)
            {
                Vector3 him = p - _player.transform.position;       // his hat is wider than he is
                if (him.z > 0f && him.z < 1.35f && Mathf.Abs(him.x) < 0.8f) return false;
            }

            if (room != Room.Morning) return true;
            if (_story == null) _story = FindFirstObjectByType<StoryBeats>();
            if (_story == null || _story.panel == null || !_story.panel.activeInHierarchy) return true;
            return !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_story.panel.transform, cam.WorldToScreenPoint(p + Vector3.up * 0.35f), null);
        }

        /// <summary>
        /// A clear stretch of floor for two, side by side as we see it, near
        /// them both and where it can be watched. <paramref name="beyond"/> is
        /// extra room on the far side, for landing.
        /// </summary>
        private bool FindAPitch(float apart, float beyond, out Vector3 middle, out float side)
        {
            Vector3 a = transform.position, b = _other.transform.position, between = (a + b) / 2f;
            side = a.x <= b.x ? -1f : 1f;
            middle = between;
            float best = float.MaxValue;

            for (int i = 0; i < 90; i++)
            {
                var p = new Vector3(Random.Range(0.8f, 9.2f), _floorY, Random.Range(0.4f, 6.2f));
                Vector3 mine = p + new Vector3(side * apart / 2f, 0f, 0f), his = p - new Vector3(side * (apart / 2f + beyond), 0f, 0f);
                float cost = Flat(p - between).magnitude;
                if (!InView(p) || !InView(mine) || !InView(p - new Vector3(side * apart / 2f, 0f, 0f))) cost += 6f;
                if (cost >= best) continue;
                if (!FloorRoute.Fits(mine, Radius, null, Round) || !FloorRoute.Clear(mine, his, Radius, null, Round)) continue;
                best = cost;
                middle = p;
            }
            return best < 6f || (best < float.MaxValue && Random.value < 0.4f);
        }

        // ------------------------------------------------------------ small things they all use

        private void Toward(Dog d) => _facingRight = d.transform.position.x >= transform.position.x;

        private void Both(string mine, string his, float fps)
        {
            Do(mine, fps);
            _other.Do(his, fps * 0.93f);     // never quite in step
        }

        private void HeartBetween()
        {
            Vector3 middle = (_other.transform.position - transform.position) / 2f;
            Give(new[] { heart }, middle + new Vector3(0f, 0.42f, -0.06f), 0.7f, 1.2f, 0.7f);
        }

        /// <summary>Up, over and down again, covering ground.</summary>
        private IEnumerator Leap(Vector3 to, float height, float seconds)
        {
            Vector3 from = transform.position;
            float ground = _lift;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                Vector3 p = Vector3.Lerp(from, to, k);
                transform.position = new Vector3(p.x, transform.position.y, p.z);
                _lift = ground + Mathf.Sin(k * Mathf.PI) * height;
                Pose("run", 2);
                yield return null;
            }
            transform.position = new Vector3(to.x, transform.position.y, to.z);
            _lift = ground;
        }

        // ------------------------------------------------------------ the games

        private IEnumerator NoseToNose()
        {
            Both("sniff", "sniff", 4f);
            yield return Wait(1.1f);
            HeartBetween();
            yield return Wait(0.9f);
            Both("wag", "wag", 11f);
            StartCoroutine(Hop(0.16f));
            yield return Wait(0.12f);
            _other.StartCoroutine(_other.Hop(0.16f));
            yield return Wait(0.8f);
        }

        /// <summary>You're it. Half way round they change over.</summary>
        private IEnumerator Tag()
        {
            Both("bow", "bow", 9f);
            yield return Wait(0.6f);
            Yap(0.8f);

            Dog runs = _other, chases = this;
            for (int half = 0; half < 2; half++)
            {
                int corners = Random.Range(3, 5);
                for (int i = 0; i < corners; i++)
                {
                    if (!runs.Somewhere(1.6f, 6f, 18, true, out Vector3 to)) break;
                    runs.Give(runs.puff, new Vector3(0f, 0f, 0.02f), 0.04f, 0.34f, 0.9f);

                    // He runs for the corner; the other runs for where he was, and then after him.
                    Vector3 was = runs.transform.position;
                    Coroutine away = runs.StartCoroutine(runs.Go(to, 5.4f));
                    yield return chases.StartCoroutine(chases.Go(was, 5.7f));
                    yield return away;
                }

                // Caught. A tap on the nose, and round the other way.
                Vector3 at = runs.transform.position;
                float from = chases.transform.position.x <= at.x ? -1f : 1f;
                yield return chases.StartCoroutine(chases.GoRound(at + new Vector3(from * 0.72f, 0f, 0f), 5.4f));
                chases.Toward(runs);
                runs.Toward(chases);
                chases.Do("sniff", 6f);
                runs.Do("bow", 9f);
                chases.Yap(0.8f);
                yield return Wait(0.55f);
                (runs, chases) = (chases, runs);
            }

            // The last one caught gives in.
            Dog down = _acts.ContainsKey("belly") ? this : _other, up = down == this ? _other : this;
            down.Do("belly", 6f, down.transform.position.x > up.transform.position.x);
            up.Do("lick", 5f);
            HeartBetween();
            yield return Wait(1.8f);
        }

        private IEnumerator TugOfWar(Game game)
        {
            game.toy = new GameObject("Rope");
            var sr = game.toy.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
            game.toy.transform.localScale = Vector3.one * 0.8f;

            Vector3 mine = transform.position, his = _other.transform.position;
            Both("tug", "tug", 5f);
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                // Back and forth, getting wilder.
                float pull = Mathf.Sin(t * 5.2f) * (0.05f + t * 0.03f);
                transform.position = new Vector3(mine.x + pull, transform.position.y, mine.z);
                _other.transform.position = new Vector3(his.x + pull, _other.transform.position.y, his.z);
                sr.sprite = rope[(int)(t * 7f) % rope.Length];
                game.toy.transform.position = (transform.position + _other.transform.position) / 2f + new Vector3(0f, -0.015f, -0.03f);
                yield return null;
            }

            // Somebody lets go. He always meant to.
            Dog won = Random.value < 0.5f ? this : _other, lost = won == this ? _other : this;
            float away = won.transform.position.x >= lost.transform.position.x ? 1f : -1f;
            lost.Give(lost.puff, new Vector3(0f, 0f, 0.02f), 0.04f, 0.34f, 0.9f);
            lost.StartCoroutine(lost.Hop(0.12f));
            lost.Do("bow", 0f);
            won.Do("wag", 12f);

            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                // A lap of honour on the spot, rope and all.
                won._lift = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.12f;
                sr.sprite = rope[(int)(t * 9f) % rope.Length];
                game.toy.transform.position = won.transform.position + new Vector3(-away * 0.34f, 0.10f + won._lift * 0.5f, -0.03f);
                game.toy.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 14f) * 16f);
                yield return null;
            }
            won._lift = 0f;
            Destroy(game.toy);
            lost.Do("wag", 9f);
            yield return Wait(0.5f);
        }

        /// <summary>Behind the ears, where he cannot reach.</summary>
        private IEnumerator AWash()
        {
            _other.Do("petted", 5f);
            for (int i = 0; i < 3; i++)
            {
                Do("lick", 5f);
                yield return Wait(0.75f);
                HeartBetween();
                yield return Wait(0.35f);
            }
            _other.Do("wag", 11f);
            Do("wag", 9f);
            yield return Wait(0.8f);
        }

        /// <summary>Neither of them has anything to say, and both of them say it.</summary>
        private IEnumerator AGoodBark()
        {
            for (int i = 0; i < 3; i++)
            {
                _other.Do("wag", 8f);
                yield return Bark(Random.Range(1, 3));
                yield return Wait(0.15f);
                yield return _other.StartCoroutine(_other.Bark(Random.Range(1, 3)));
                yield return Wait(0.12f);
            }
            Both("bow", "bow", 9f);
            yield return Wait(0.8f);
        }

        private IEnumerator Leapfrog(float side)
        {
            _other.Do("bow", 0f);
            Do("bow", 9f);
            yield return Wait(0.5f);

            Vector3 him = _other.transform.position;
            yield return Go(him + new Vector3(side * 0.72f, 0f, 0f), 5f);
            _facingRight = side < 0f;
            yield return Leap(him - new Vector3(side * 0.85f, 0f, 0f), 0.62f, 0.55f);
            Give(puff, new Vector3(0f, 0f, 0.02f), 0.04f, 0.34f, 0.9f);

            Toward(_other);
            _other.Toward(this);
            Both("wag", "wag", 12f);
            yield return _other.StartCoroutine(_other.Hop(0.22f));
            HeartBetween();
            Yap(0.8f);
            yield return Wait(0.9f);
        }

        // ------------------------------------------------------------ sleeping on each other

        /// <summary>One of them has had enough. The other gives it a moment, and follows.</summary>
        private IEnumerator NapTogether()
        {
            Vector3[] floor = _other.napSpots;
            Vector3 spot = floor[floor.Length - 1];
            float best = float.MaxValue;
            for (int i = _other.firstSpotIsBed ? 1 : 0; i < floor.Length; i++)
            {
                float cost = Flat(floor[i] - _other.transform.position).magnitude + (InView(floor[i]) ? 0f : 6f);
                if (cost >= best) continue;
                best = cost;
                spot = floor[i];
            }

            Debug.Log($"Dogs: {_other.name} and {name}, a nap together.");
            _other.Begin(_other.LieDownAt(spot));
            _playAt = Time.time + 12f;
            float until = Time.time + 9f;
            Show(sitting, 3f);
            while (!_other._asleep && Time.time < until) yield return null;
            yield return Wait(0.8f);
            if (_other._asleep) yield return SnuggleUp(_ => { });
        }

        private IEnumerator LieDownAt(Vector3 spot)
        {
            yield return GoRound(spot, 1.8f);
            yield return CircleTwice();
            yield return Asleep(16f);
            yield return Potter();
        }

        /// <summary>
        /// Chin on his back. It has to be the tail end he goes to, or it is
        /// two heads in one place.
        /// </summary>
        private IEnumerator SnuggleUp(Action<bool> done, float speed = 1.7f)
        {
            Vector3 spot = BehindHim(_other);
            if (!FloorRoute.Fits(new Vector3(spot.x, _floorY, spot.z), 0.12f, null, Round)) { done(false); yield break; }

            // Round the front of him, not over the top.
            Vector3 front = spot + new Vector3(0f, 0f, -0.42f);
            if (Fits(front)) yield return GoRound(front, speed);
            yield return GoRound(spot, speed);
            if (!_other._asleep || Flat(spot - transform.position).magnitude > 0.5f) { done(false); yield break; }
            yield return Go(BehindHim(_other), speed, false);

            _facingRight = _other._facingRight;
            _against = _other;
            Do("snug", 1.1f);
            Heart();

            if (_settled)
            {
                // The ending. They stay like that until it is over.
                _asleep = true;
                Debug.Log($"Dogs: {name} is asleep on {_other.name}.");
                done(true);
                yield break;
            }

            float both = Random.Range(12f, 18f);
            _other._sleepLeft = both;
            done(true);
            yield return Asleep(both - 0.6f);
        }

        private static Vector3 BehindHim(Dog d) =>
            d.transform.position + new Vector3(d._facingRight ? -0.38f : 0.38f, 0f, -0.04f);

        /// <summary>His pillow has got up.</summary>
        private void LieFlatIfDeserted()
        {
            if (_against == null || _against._asleep) return;
            _against = null;
            if (_asleep) Do("nap", 1.1f);
        }
    }
}
