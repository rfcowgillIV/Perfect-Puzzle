using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Marks a panel that must never be wider than the canvas it sits on.
    ///
    /// Panels here are laid out at the size that suits a desktop - the
    /// dialogue bar is 1180 units across - and a phone held upright gives a
    /// canvas about 820 units wide. Left alone, such a panel hangs off both
    /// edges and takes the answer buttons and their words with it, which is
    /// how a question can end up with options you cannot read or reach.
    ///
    /// ScreenFit does the work; this only says which panels want it. It is a
    /// marker rather than a rule applied to everything, because plenty of
    /// panels are meant to run full width and squeezing those would be worse
    /// than the problem.
    /// </summary>
    public class FitToCanvas : MonoBehaviour
    {
        [Tooltip("Space left either side when the canvas is narrower than this panel.")]
        public float margin = 24f;
    }
}
