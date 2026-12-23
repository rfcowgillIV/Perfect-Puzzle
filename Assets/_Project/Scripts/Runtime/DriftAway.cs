using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A heart, a Z or a puff of dust: it rises, sways, and is gone.
    ///
    /// It goes by shrinking, not fading. The sprites in this game are cut out
    /// rather than blended, so one that fades does nothing and then vanishes.
    /// </summary>
    public class DriftAway : MonoBehaviour
    {
        private SpriteRenderer _sprite;
        private Sprite[] _frames;
        private Vector3 _from;
        private float _rise, _life, _size, _age, _phase;

        public void Begin(SpriteRenderer sprite, Sprite[] frames, float rise, float life, float size)
        {
            _sprite = sprite;
            _frames = frames;
            _rise = rise;
            _life = life;
            _size = size;
            _from = transform.position;
            _phase = Random.Range(0f, 6.28f);
            Draw(0f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _life) { Destroy(gameObject); return; }
            Draw(_age / _life);
        }

        private void Draw(float t)
        {
            _sprite.sprite = _frames[Mathf.Min(_frames.Length - 1, (int)(t * _frames.Length))];
            float sway = _rise > 0.1f ? Mathf.Sin(_phase + t * 5f) * 0.06f : 0f;
            transform.position = _from + new Vector3(sway, _rise * t, 0f);
            float size = _frames.Length > 1 ? 1f : Mathf.Min(1f, t * 7f) * Mathf.Min(1f, (1f - t) * 3.5f);
            transform.localScale = Vector3.one * (_size * Mathf.Max(0.02f, size));
        }
    }
}
