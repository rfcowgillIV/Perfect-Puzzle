using System;
using System.Collections;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The clock on the front of the house, from behind.
    ///
    /// It has said nine for the whole game. This is what makes it say
    /// something else: three hours in ten seconds, every wheel in the place
    /// turning at once, and then twelve of them, and fireworks through the
    /// glass. After that it tells the right time, the real one, for as long as
    /// anybody wants to stand there.
    /// </summary>
    public class Midnight : MonoBehaviour
    {
        public Transform hour, minute, pendulum, tolling;
        public GameObject moonbeam;
        public TurningWheel[] wheels;
        public Renderer glass;
        public Light face;
        public ParticleSystem sparks;
        public Vector3 middle;              // of the face
        public float across = 1.5f;         // how far from there a rocket may go off

        [Header("Heard")]
        public AudioClip tick;
        public AudioClip bell;
        public AudioClip ratchet;
        public AudioClip[] bangs;

        private const float Turning = 10.5f;

        // Each one lights the whole room up. More than three flashes a second
        // can start a seizure, so there are never more than two and a bit, for
        // anybody, whatever they have or haven't told us. It used to be nearly five.
        private const float Closest = 0.42f;

        private const float Night = 0.035f;   // how much of the moon is left, once it has gone in

        private float[] _speed;
        private float _toll, _wheel, _pace, _swing, _faceLight, _flash;
        private Color _faceColour, _flashColour;
        private int _said = -1;
        private bool _going, _night, _showOff;
        private Material _pane;
        private float _paneLight = 1f, _nextRocket = float.MaxValue;

        private static readonly Color[] Rockets =
        {
            new Color(1f, 0.80f, 0.34f), new Color(0.98f, 0.36f, 0.44f), new Color(0.45f, 0.78f, 1f), new Color(0.52f, 0.95f, 0.58f), new Color(0.80f, 0.56f, 1f)
        };

        private void Awake()
        {
            _speed = new float[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) { _speed[i] = wheels[i].degreesPerSecond; wheels[i].enabled = false; }
            if (glass != null) _pane = glass.material;
            _faceLight = face.intensity;
            _faceColour = face.color;
        }

        private void Start()
        {
            if (Woods.Wound) RealTime();
            else Point(9f);
        }

        /// <summary>Seen from behind, so they go round the other way.</summary>
        private void Point(float hours)
        {
            hour.localRotation = Quaternion.Euler(0f, 0f, 30f * hours);
            minute.localRotation = Quaternion.Euler(0f, 0f, 360f * (hours % 1f));
        }

        private void RealTime()
        {
            Dim(0.12f);                      // enough moon to tell the time by
            _going = true;
            _pace = 1f;
            _nextRocket = Time.time + 2f;
            _night = true;
        }

        private void Update()
        {
            _wheel += _pace * Time.deltaTime;
            for (int i = 0; i < wheels.Length; i++) wheels[i].transform.localRotation = Quaternion.Euler(0f, 0f, _wheel * _speed[i] % 360f);

            float swing = _going ? 7f : 0f;
            _swing = Mathf.MoveTowards(_swing, swing, Time.deltaTime * 2.2f);
            pendulum.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * Mathf.PI) * _swing);

            _toll = Mathf.MoveTowards(_toll, 0f, Time.deltaTime * 0.35f);
            tolling.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 4.33f) * 15f * _toll);

            if (_night)
            {
                DateTime now = DateTime.Now;
                Point(now.Hour % 12 + now.Minute / 60f + now.Second / 3600f);
                if (now.Second != _said) { _said = now.Second; AudioManager.Instance?.Play(tick); }
            }

            if (Time.time >= _nextRocket) { Rocket(); _nextRocket = Time.time + Mathf.Max(Closest, UnityEngine.Random.Range(0.35f, 1.3f) * (_showOff ? 0.6f : 2.2f)) * (Comfort.Calm ? 2.6f : 1f); }

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 1.1f);
            face.color = Color.Lerp(_faceColour, _flashColour, _flash);
            face.intensity = _faceLight * (Mathf.Lerp(0.42f, 1f, _paneLight) + _flash * 1.5f);
        }

        private void Dim(float to)
        {
            _paneLight = to;
            if (_pane != null) _pane.SetFloat("_Emit", to);
            if (moonbeam != null) moonbeam.SetActive(to > 0.5f);
        }

        /// <summary>One go of the key. It is stiff.</summary>
        public void Turn() => AudioManager.Instance?.Play(ratchet);

        /// <summary>Nine to midnight. Then is called on the first stroke.</summary>
        public IEnumerator Go(Action then)
        {
            _going = true;
            int quarter = 36;
            for (float t = 0f; t < Turning; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                // Slowly, and then all at once, and then taking care over the last of it.
                float k = t / Turning, e = k * k * (3f - 2f * k), h = 9f + 3f * e;
                Point(h);
                _pace = 1f + 26f * k * (1f - k);
                int q = (int)(h * 4f);
                if (q != quarter || (k < 0.18f && (int)(t * 2f) != (int)((t - Time.deltaTime) * 2f))) { quarter = q; AudioManager.Instance?.Play(tick); }
                yield return null;
            }
            Point(12f);
            _pace = 1f;
            StartCoroutine(Strike());
            then?.Invoke();
        }

        private IEnumerator Strike()
        {
            StartCoroutine(MoonGoesIn());
            _nextRocket = Time.time + 1.1f;
            _showOff = true;
            for (int i = 0; i < 12; i++) { _toll = 1f; AudioManager.Instance?.Play(bell); yield return new WaitForSeconds(1.45f); }
            yield return new WaitForSeconds(20f);
            _showOff = false;
            RealTime();
        }

        private IEnumerator MoonGoesIn()
        {
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { Dim(Mathf.Lerp(1f, Night, t / 1.4f)); yield return null; }
            Dim(Night);
        }

        /// <summary>
        /// Between the glass and the numbers, so that the numbers and the hands
        /// are black against it.
        /// </summary>
        private void Rocket()
        {
            Vector2 at = UnityEngine.Random.insideUnitCircle * across * 0.60f;
            float big = UnityEngine.Random.Range(0.80f, 1.35f);
            Color c = Rockets[UnityEngine.Random.Range(0, Rockets.Length)], pale = Color.Lerp(c, Color.white, 0.55f);
            int rays = 38;
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < rays; i++)
                {
                    float a = (i + 0.5f * ring + UnityEngine.Random.Range(-0.2f, 0.2f)) * Mathf.PI * 2f / rays, life = UnityEngine.Random.Range(0.9f, 1.6f);
                    // As far as the rim on that side and no further. It is outside, and the wall isn't.
                    var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float along = Vector2.Dot(at, way), rim = -along + Mathf.Sqrt(Mathf.Max(0f, along * along - at.sqrMagnitude + across * across));
                    float reach = Mathf.Min(big * (1f - 0.33f * ring) * UnityEngine.Random.Range(0.86f, 1.06f), rim);
                    var p = new ParticleSystem.EmitParams
                    {
                        position = middle + new Vector3(at.x, at.y, 0f),
                        velocity = new Vector3(way.x, way.y + 0.05f, 0f) * (reach * 2.6f),      // the drag stops it there
                        startLifetime = life, startSize = UnityEngine.Random.Range(0.055f, 0.10f), startColor = ring == 2 ? pale : c
                    };
                    sparks.Emit(p, 1);
                }
            _flash = Comfort.Calm ? 0.15f : 1f;
            _flashColour = c;
            if (bangs.Length > 0) AudioManager.Instance?.Play(bangs[UnityEngine.Random.Range(0, bangs.Length)]);
        }
    }
}
