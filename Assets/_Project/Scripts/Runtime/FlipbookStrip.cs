using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Plays a strip of frames laid side by side in one texture, by sliding
    /// the texture along. The hearth fire uses it.
    ///
    /// Eight or nine frames a second, on purpose. Pixel fire at sixty reads as
    /// a video playing in the fireplace; at nine it reads as drawn, which is
    /// what everything else in the room is.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class FlipbookStrip : MonoBehaviour
    {
        public int frames = 8;
        public float framesPerSecond = 9f;

        private static readonly int MainTexSt = Shader.PropertyToID("_MainTex_ST");
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private int _shown = -1;

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
        }

        private void Update() => Show((int)(Time.time * framesPerSecond) % Mathf.Max(1, frames));

        /// <summary>Public so the preview renderer can show one flame, not eight.</summary>
        public void Show(int frame)
        {
            if (frame == _shown) return;
            if (_renderer == null) Awake();
            _shown = frame;
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(MainTexSt, new Vector4(1f / frames, 1f, frame / (float)frames, 0f));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
