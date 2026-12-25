using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Assembles the room in front of the player when a case begins.
    ///
    /// Each case now happens somewhere different, and arriving somewhere is a
    /// better moment than cutting to it. The room builds itself back to front,
    /// like a stage being set or a paper diorama opening - which is also the
    /// game's own subject, since the player is learning how a puzzle is put
    /// together while watching one get put together.
    ///
    /// This costs almost nothing because the rooms are generated. Every tile,
    /// wall and prop already exists as a child with a known position; nothing
    /// is hand-placed. So the unfold is not new machinery, it is the same
    /// objects arriving over a second instead of all on frame one.
    ///
    /// Two rules it holds itself to, both learned from games that get this
    /// wrong:
    ///
    ///   - It must be SKIPPABLE. You see this five times in a twenty minute
    ///     game. Charming the first time is an obstacle by the fourth, so any
    ///     key or click finishes it instantly.
    ///
    ///   - It must be SHORT. Just over a second from first tile to last. Long
    ///     enough to read as deliberate, too short to be in the way.
    ///
    /// Only the Room is animated - not the player, the clues or the cast. A
    /// clue that materialises is a clue the player watches arrive rather than
    /// finds, and finding things is the entire game.
    /// </summary>
    public class DioramaUnfold : MonoBehaviour
    {
        // Pieces grow and drop into place rather than fading in, and that is
        // forced by our own shader. HD2DSprite is OPAQUE with alpha clipping -
        // which is exactly why sprites cast shadows and take part in depth of
        // field at all - and a clipped surface has no partial transparency to
        // fade through. Lowering a SpriteRenderer's alpha would simply cross
        // the 0.5 cutoff and pop the piece into existence halfway through its
        // drop. Scale costs nothing and survives the clip.

        [Tooltip("Seconds from the first piece landing to the last.")]
        public float duration = 1.15f;

        [Tooltip("How long each individual piece takes to drop in.")]
        public float pieceDuration = 0.28f;

        [Tooltip("How far above its place each piece starts.")]
        public float dropHeight = 0.7f;

        [Tooltip("Seconds before the first piece lands, so the room is empty for a beat.")]
        public float leadIn = 0.12f;

        [Tooltip("The cast and the evidence: hidden until the set is built, then " +
                 "brought in together. Set by the scene builder.")]
        public List<Transform> cast = new List<Transform>();

        private struct Piece
        {
            public Transform T;
            public Vector3 Home;
            public Vector3 Scale;
            public float Delay;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Vector3> _castScales = new List<Vector3>();
        private float _elapsed;
        private bool _running;

        private void Start()
        {
            var found = new List<Transform>();
            foreach (Transform child in GetComponentsInChildren<Transform>())
                if (child != transform) found.Add(child);

            if (found.Count == 0)
            {
                enabled = false;
                return;
            }

            // Back to front, bottom to top. The back wall goes up first and the
            // floor sweeps toward the camera, which reads as a stage being set.
            // Sorting front-first instead makes the room appear to retreat,
            // which feels like a mistake rather than an effect.
            found.Sort((a, b) =>
            {
                int byZ = b.localPosition.z.CompareTo(a.localPosition.z);
                if (byZ != 0) return byZ;
                int byY = a.localPosition.y.CompareTo(b.localPosition.y);
                if (byY != 0) return byY;
                return a.localPosition.x.CompareTo(b.localPosition.x);
            });

            // Spread the starts across the window, leaving room for the last
            // piece to finish its own drop inside the total duration.
            float window = Mathf.Max(0.01f, duration - pieceDuration - leadIn);

            for (int i = 0; i < found.Count; i++)
            {
                Transform t = found[i];
                var p = new Piece
                {
                    T = t,
                    Home = t.localPosition,
                    Scale = t.localScale,
                    Delay = leadIn + window * (i / (float)found.Count)
                };

                // Scale zero, not a small scale. A piece waiting its turn has
                // to be genuinely ABSENT: left at 55% it sat there visibly,
                // floating and undersized, and the whole floor read as a
                // checkerboard of shrunken tiles with gaps instead of a room
                // coming together. Our shader is alpha-clipped so there is no
                // fade to hide behind - zero scale is the only way to be
                // invisible.
                t.localPosition = p.Home + new Vector3(0f, dropHeight, 0f);
                t.localScale = Vector3.zero;

                _pieces.Add(p);
            }

            // The set is built before anyone is standing on it. Without this
            // the detective, the cast and the clues hovered in black space for
            // the whole unfold, waiting for a floor to arrive under them -
            // which looks like the room failed to load rather than like a
            // scene being set.
            //
            // They come back all at once when the room finishes, so no single
            // clue is singled out by arriving on its own. Scale zero rather
            // than SetActive(false): a disabled object stops its scripts, and
            // these have controllers and triggers that expect to be awake.
            foreach (Transform c in cast)
            {
                if (c == null) continue;
                _castScales.Add(c.localScale);
                c.localScale = Vector3.zero;
            }

            _running = true;

            // Seventy things falling out of the air at once is a lot to ask of
            // somebody who has asked for less of it. The room is just there.
            if (Comfort.Calm) Finish();
        }

        private void Update()
        {
            if (!_running) return;

            if (Skipped())
            {
                Finish();
                return;
            }

            _elapsed += Time.deltaTime;
            bool anyLeft = false;

            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece p = _pieces[i];
                float t = (_elapsed - p.Delay) / pieceDuration;

                if (t <= 0f)
                {
                    p.T.localScale = Vector3.zero;
                    anyLeft = true;
                    continue;
                }

                if (t >= 1f)
                {
                    p.T.localPosition = p.Home;
                    p.T.localScale = p.Scale;
                    continue;
                }

                anyLeft = true;

                // Ease out cubic: fast arrival, soft landing. A linear drop
                // reads as a bug, and a bounce would make a quiet room comic.
                float e = 1f - Mathf.Pow(1f - t, 3f);
                p.T.localPosition = Vector3.LerpUnclamped(
                    p.Home + new Vector3(0f, dropHeight, 0f), p.Home, e);
                p.T.localScale = Vector3.LerpUnclamped(Vector3.zero, p.Scale, e);
            }

            if (!anyLeft) Finish();
        }

        private void Finish()
        {
            foreach (Piece p in _pieces)
            {
                p.T.localPosition = p.Home;
                p.T.localScale = p.Scale;
            }
            for (int i = 0; i < cast.Count && i < _castScales.Count; i++)
            {
                if (cast[i] == null) continue;
                cast[i].localScale = _castScales[i];
                Debug.Log($"[Unfold] restored '{cast[i].name}' scale={_castScales[i]} " +
                          $"pos={cast[i].position} active={cast[i].gameObject.activeInHierarchy}");
            }

            _running = false;
            enabled = false;
        }

        /// <summary>
        /// Any key or click. Deliberately broad: a player reaching for the
        /// skip should not have to find the right button, and the keys that
        /// drive the game are the ones they will try first.
        /// </summary>
        private static bool Skipped()
        {
            Keyboard k = Keyboard.current;
            if (Pad.Any || (k != null && k.anyKey.wasPressedThisFrame)) return true;

            // Any pointer, so a tap skips the unfold on a phone too.
            Pointer p = Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
        }

    }
}
