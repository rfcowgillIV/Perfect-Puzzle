using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The needle's shadow, which is the hand of the clock.
    ///
    /// It points away from the lantern wherever the lantern goes, so it has
    /// been swinging about behind Freddie since the two of them walked in, and
    /// anybody watching the ground knows how this works before being told.
    /// </summary>
    public class ShadowHand : MonoBehaviour
    {
        public Transform lantern;
        public Vector2 ring = new Vector2(2.75f, 2.45f);
        public float width = 0.92f;

        private const float ShortOfTheStone = 0.20f;

        private void LateUpdate()
        {
            if (lantern == null) return;
            Vector3 away = transform.position - lantern.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.04f) return;

            float a = Mathf.Atan2(away.x, away.z), s = Mathf.Sin(a) / ring.x, c = Mathf.Cos(a) / ring.y;
            float length = 1f / Mathf.Sqrt(s * s + c * c) - ShortOfTheStone;
            transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            transform.localScale = new Vector3(width, 1f, length);
        }
    }
}
