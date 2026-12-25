using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Makes a light breathe.
    ///
    /// A fire that holds a constant brightness is the deadest thing you can put
    /// in a room. The eye is extremely good at spotting light that does not
    /// move, and once it does, the whole scene reads as a painting of a room
    /// rather than a room. This is the cheapest possible fix: no particles, no
    /// animation clips, just the intensity wandering.
    ///
    /// Two things keep it from looking like a broken bulb:
    ///
    /// Two sine waves at unrelated speeds, rather than one. A single sine is a
    /// pulse, and a pulse reads as mechanical - a heartbeat or a warning lamp.
    /// Two incommensurable periods never quite repeat, so the eye cannot find
    /// the loop and stops looking for it.
    ///
    /// The flicker is asymmetric. Real flame spends most of its time near its
    /// brightest and dips briefly, so the curve is biased upward. An even
    /// wobble around the middle reads as a dimmer switch being fiddled with.
    ///
    /// The light also drifts a little in space. A flame is not a fixed point,
    /// and letting the source wander a few centimetres makes every shadow it
    /// casts move with it, which is what actually sells the room as alive.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LightMood : MonoBehaviour
    {
        public enum Mood
        {
            /// <summary>Hearth fire: big, slow swells with quick dips.</summary>
            Fire,

            /// <summary>Candle: small, quicker, more nervous.</summary>
            Candle,

            /// <summary>Daylight: almost still, a cloud passing now and then.</summary>
            Daylight,

            /// <summary>Steady. Here so a lamp can opt out explicitly.</summary>
            Steady
        }

        public Mood mood = Mood.Fire;

        [Tooltip("How far the light may wander from where it was placed, in world units.")]
        public float driftRadius = 0.06f;

        private Light _light;
        private float _baseIntensity;
        private Vector3 _basePosition;

        // Unrelated speeds per mood, and an offset so two candles in one room
        // are never in step with each other.
        private float _fastHz, _slowHz, _depth, _driftHz;
        private float _phase;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _basePosition = transform.localPosition;

            // Seeded from the object name, not Random, so a scene looks the
            // same every time it is played. A room that lights differently on
            // each run is impossible to art-direct.
            _phase = Mathf.Abs(name.GetHashCode() % 1000) * 0.01f;

            switch (mood)
            {
                case Mood.Fire:
                    _fastHz = 7.3f;  _slowHz = 1.7f;  _depth = 0.22f; _driftHz = 0.9f;
                    break;
                case Mood.Candle:
                    _fastHz = 11.1f; _slowHz = 2.9f;  _depth = 0.16f; _driftHz = 1.6f;
                    break;
                case Mood.Daylight:
                    _fastHz = 0.11f; _slowHz = 0.37f; _depth = 0.07f; _driftHz = 0.05f;
                    break;
                default:
                    enabled = false;
                    return;
            }
        }

        private void Update()
        {
            // A lamp, not a flame. Still lit, and nothing on the wall moves.
            if (Comfort.Calm)
            {
                _light.intensity = _baseIntensity;
                transform.localPosition = _basePosition;
                return;
            }

            float t = Time.time + _phase;

            // Two unrelated waves, averaged. Range is roughly -1..1 but it
            // rarely reaches either end, which is what we want.
            float wobble = (Mathf.Sin(t * _fastHz) * 0.45f) + (Mathf.Sin(t * _slowHz) * 0.55f);

            // Bias upward: flame sits near its brightest and dips. Squaring the
            // negative half makes dips shallower and rarer than swells.
            if (wobble < 0f) wobble = -(wobble * wobble);

            _light.intensity = _baseIntensity * (1f + wobble * _depth);

            if (driftRadius > 0f)
            {
                // Lissajous rather than random: smooth, bounded, and it never
                // jumps, so shadows slide instead of snapping.
                transform.localPosition = _basePosition + new Vector3(
                    Mathf.Sin(t * _driftHz) * driftRadius,
                    Mathf.Sin(t * _driftHz * 1.37f) * driftRadius * 0.5f,
                    Mathf.Cos(t * _driftHz * 0.83f) * driftRadius);
            }
        }
    }
}
