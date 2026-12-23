using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Leaves out the one effect a phone cannot afford.
    ///
    /// Bloom and grading are cheap. Lens blur reads every pixel dozens of
    /// times, on a screen with more pixels than most laptops, and what it buys
    /// on something held in the hand is a softness nobody would notice.
    /// Changes a copy of the profile, never the shared one.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class FinishForDevice : MonoBehaviour
    {
        private void Awake()
        {
            if (!Application.isMobilePlatform) return;
            if (GetComponent<Volume>().profile.TryGet(out DepthOfField blur)) blur.active = false;
        }
    }
}
