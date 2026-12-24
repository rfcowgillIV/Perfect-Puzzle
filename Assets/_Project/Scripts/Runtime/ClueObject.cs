using PerfectPuzzle.Cases;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A clue sitting in the world, waiting to be clicked. Needs a collider so the
    /// camera can hit it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ClueObject : MonoBehaviour
    {
        public Clue clue;

        [Tooltip("Pulses gently so the player can tell it is interactive.")]
        public bool highlightUntilCollected = true;

        private SpriteRenderer _renderer;
        private Color _baseColor;
        private bool _collected;

        public bool Collected => _collected;

        /// <summary>The frame it was picked up on, so the same tap is not also a remark about it.</summary>
        public int CollectedOn { get; private set; } = -1;

        private void Awake()
        {
            _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_renderer != null) _baseColor = _renderer.color;
        }

        private void Update()
        {
            if (_collected || !highlightUntilCollected || _renderer == null) return;

            // A slow breath rather than a hard flash: readable without being noisy.
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 2.2f);
            _renderer.color = new Color(_baseColor.r * pulse + (1f - pulse),
                                        _baseColor.g * pulse + (1f - pulse) * 0.92f,
                                        _baseColor.b * pulse + (1f - pulse) * 0.6f,
                                        _baseColor.a);
        }

        public void MarkCollected()
        {
            _collected = true;
            CollectedOn = Time.frameCount;
            if (_renderer != null) _renderer.color = _baseColor * 0.65f;
        }
    }
}
