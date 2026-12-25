using System;
using System.Collections.Generic;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Freddie, with the lantern.
    ///
    /// Everybody else in the game stands still on purpose, so that they can be
    /// found twice. He comes along, because out here he is the only light there
    /// is, and because the whole of the last chapter is that it takes two.
    ///
    /// He keeps close, he is never solid, and he will go and stand somewhere if
    /// he is asked to. The lantern's light belongs to him and throws real
    /// shadows; the circle of stones depends on it.
    /// </summary>
    [RequireComponent(typeof(NpcController))]
    public class Companion : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public Transform lantern;           // the drawing of it
        public Light glow;
        public Transform halo;
        public float speed = 3.1f;

        /// <summary>From the middle of him to the light. In front, so that he is lit by it himself.</summary>
        public static readonly Vector3 Held = new Vector3(0f, 0.62f, -0.46f);

        private const float Radius = 0.26f, Near = 0.92f, FramesPerSecond = 7.5f;

        private NpcController _me;
        private PlayerController _player;
        private Collider _body;            // the player's, which is not in his way
        private readonly List<Vector3> _route = new List<Vector3>();
        private Vector3? _post;             // where he has been asked to stand
        private Vector3? _down;             // where he left the lantern
        private Action _there;
        private float _floorY, _step, _plan, _brightness, _side = 1f;
        private Vector3 _light, _lastSaw, _beside, _going = Vector3.forward;
        private float _by = 1f;
        private bool _walking, _up;
        private Vector3 _facing = Vector3.back;

        /// <summary>
        /// Puts the lantern down where he is standing, and leaves it there
        /// until he next sets off with somebody.
        /// </summary>
        public void PutItDown()
        {
            if (_down != null) return;
            Vector3 d = _player != null && _player.transform.position.x < transform.position.x ? Vector3.right : Vector3.left;
            _down = transform.position + d * 0.52f + new Vector3(0f, -0.26f, -0.18f);
        }

        public bool Posted => _post != null;
        public bool Walking => _walking;

        private void Awake()
        {
            _me = GetComponent<NpcController>();
            _floorY = transform.position.y;
            if (glow != null) { _brightness = glow.intensity; _light = Held; }
        }

        private void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();
            if (_player != null) _body = _player.GetComponent<Collider>();
        }

        /// <summary>Go and stand there, and say when you're there.</summary>
        public void StandAt(Vector3 floor, Action there = null, bool holdItUp = false)
        {
            _up = holdItUp;
            _post = new Vector3(floor.x, _floorY, floor.z);
            _there = there;
            Plan(_post.Value);
        }

        /// <summary>That's enough standing. Come along.</summary>
        public void ComeAlong() { _post = null; _there = null; _down = null; }

        public void Put(Vector3 floor)
        {
            transform.position = new Vector3(floor.x, transform.position.y, floor.z);     // this can come before Awake
            _route.Clear();
        }

        public void Face(Vector3 at)
        {
            Vector3 d = at - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) _facing = d;
        }

        private void Plan(Vector3 to)
        {
            _route.Clear();
            Vector3 from = transform.position; from.y = _floorY;
            _route.AddRange(FloorRoute.Find(from, new Vector3(to.x, _floorY, to.z), Radius, _body));
        }

        private void Update()
        {
            if (_player == null) return;
            Vector3 him = _player.transform.position, me = transform.position; him.y = me.y = 0f;

            if (_post == null) Follow(him, me);

            Walk();

            if (!_walking && _post == null) Face(_player.transform.position);
            Draw();
            Carry();
        }

        /// <summary>
        /// Beside him, not behind him. Behind is off the bottom of the picture
        /// most of the time, and it isn't how the two of them walk.
        /// </summary>
        private void Follow(Vector3 him, Vector3 me)
        {
            Vector3 moved = him - _lastSaw;
            _lastSaw = him;
            if (moved.sqrMagnitude > 1e-6f) _going = moved.normalized;

            // Changing sides is a decision, or he would dither every time he is walked round.
            if (Mathf.Abs(me.x - him.x) > 0.3f) _by = me.x < him.x ? -1f : 1f;

            bool settled = _route.Count == 0;
            if (Time.time < _plan) return;
            _plan = Time.time + 0.2f;
            Vector3 want = Beside(him);
            if (settled ? (want - me).magnitude < 0.45f : (want - _beside).magnitude < 0.12f) return;
            _beside = want;
            Plan(want);
        }

        private Vector3 Beside(Vector3 him)
        {
            Vector3 from = him; from.y = _floorY;
            foreach (Vector3 d in new[] { new Vector3(_by * Near, 0f, 0.06f), new Vector3(-_by * Near, 0f, 0.06f), _going * -0.8f })
            {
                Vector3 to = from + d;
                if (to.x < -0.1f || to.x > 10.1f || to.z < -0.35f) continue;
                if (FloorRoute.Fits(to, Radius, _body) && FloorRoute.Clear(from, to, Radius, _body)) { to.y = 0f; return to; }
            }
            return him;
        }

        private void Walk()
        {
            _walking = false;
            if (_route.Count == 0)
            {
                if (_there != null) { Action now = _there; _there = null; now(); }     // he was there already
                return;
            }

            Vector3 here = transform.position, to = _route[0]; to.y = here.y;
            Vector3 gap = to - here;
            float behind = _post == null ? (_beside - new Vector3(here.x, 0f, here.z)).magnitude : 0f;
            float stride = speed * (behind > 0.9f ? 1.35f : 1f) * Time.deltaTime;      // a few quick steps, when he has been left behind
            if (gap.magnitude <= stride)
            {
                transform.position = to;
                _route.RemoveAt(0);
                if (_route.Count > 0 || _post == null) { _walking = _route.Count > 0; return; }
                Action there = _there; _there = null;
                there?.Invoke();
                return;
            }
            transform.position = here + gap.normalized * stride;
            _facing = gap;
            _walking = true;
        }

        private void Draw()
        {
            bool across = Mathf.Abs(_facing.x) >= Mathf.Abs(_facing.z);
            Sprite[] set = across ? _facing.x < 0f ? _me.leftFrames : _me.rightFrames : _facing.z > 0f ? _me.upFrames : _me.downFrames;
            if (set == null || set.Length == 0) return;
            _step = _walking ? _step + Time.deltaTime * FramesPerSecond : 0f;
            spriteRenderer.sprite = set[(int)_step % set.Length];
            if (across) _side = _facing.x < 0f ? -1f : 1f;
        }

        /// <summary>
        /// It swings a little as he goes. While he is standing for somebody it
        /// is held up straight in front of him, because then it matters exactly
        /// where it is.
        /// </summary>
        private void Carry()
        {
            float t = Time.time, swing = _walking ? Mathf.Sin(_step * Mathf.PI) * 0.03f : Mathf.Sin(t * 1.3f) * 0.008f;
            Vector3 want = _up && _post != null && !_walking ? Held : Held + new Vector3(_side * 0.26f, 0f, 0f);
            _light = Vector3.Lerp(_light, want, 1f - Mathf.Exp(-8f * Time.deltaTime));

            bool away = _facing.z > 0f && Mathf.Abs(_facing.z) > Mathf.Abs(_facing.x);
            if (lantern != null)
            {
                bool up = _up && _post != null && !_walking;
                lantern.localPosition = new Vector3(up ? 0.30f : _side * 0.36f, (up ? 0.22f : -0.04f) + swing, away && !up ? 0.05f : -0.06f);
            }
            if (_down is Vector3 spot)
            {
                lantern.position = spot;
                halo.position = spot + new Vector3(0f, 0f, -0.05f);
                glow.transform.position = spot + new Vector3(0f, 0.34f, -0.30f);
                return;
            }
            if (halo != null) halo.localPosition = lantern.localPosition + new Vector3(0f, 0f, -0.05f);
            if (glow == null) return;
            glow.transform.localPosition = _light + new Vector3(0f, swing, 0f);
            // Two waves that never line up. See LightMood.
            float w = Mathf.Sin(t * 11.1f) * 0.45f + Mathf.Sin(t * 2.9f) * 0.55f;
            glow.intensity = _brightness * (1f + (w < 0f ? -w * w : w) * 0.07f);
        }
    }
}
