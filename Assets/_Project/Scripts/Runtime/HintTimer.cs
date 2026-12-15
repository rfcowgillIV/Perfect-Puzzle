using System;
using PerfectPuzzle.Cases;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Offers a hint after the player has been stuck for a while, and walks up the
    /// three-step ladder on request.
    ///
    /// Hints are free by design. A hint that costs something punishes being stuck,
    /// which is the likeliest way to make deduction feel frustrating. Revisit this
    /// only if the interviews say otherwise.
    /// </summary>
    public class HintTimer : MonoBehaviour
    {
        [SerializeField] private CaseDefinition currentCase;

        [Tooltip("How long to wait before offering help while clues are still "
                 + "unfound. Much shorter than the puzzle wait on purpose.")]
        [SerializeField] private float secondsBeforeSearchHint = 45f;

        /// <summary>
        /// Set by CaseRunner: true while the player has not finished looking.
        ///
        /// Being stuck searching and being stuck thinking are different kinds
        /// of stuck and deserve different patience. Case 4 waits 150 seconds,
        /// which is right for someone turning a deduction over and far too
        /// long for someone who cannot tell which objects in a dark room are
        /// worth clicking - by then they have decided the room is empty.
        /// </summary>
        public bool StillSearching { get; set; }

        private float stuckSeconds;
        private int step;          // 0 = none given yet
        private bool running;

        public event Action HintBecameAvailable;

        public bool HintAvailable { get; private set; }
        public int StepsRemaining =>
            currentCase?.hintLadder == null ? 0 : Mathf.Max(0, currentCase.hintLadder.Length - step);

        public void BeginCase(CaseDefinition def)
        {
            currentCase = def;
            stuckSeconds = 0f;
            step = 0;
            HintAvailable = false;
            running = true;
        }

        /// <summary>Call whenever the player makes real progress.</summary>
        public void ResetStuckTimer()
        {
            stuckSeconds = 0f;
        }

        public void EndCase() => running = false;

        private void Update()
        {
            if (!running || currentCase == null || HintAvailable) return;

            stuckSeconds += Time.deltaTime;

            float wait = StillSearching
                ? Mathf.Min(secondsBeforeSearchHint, currentCase.secondsBeforeHintOffered)
                : currentCase.secondsBeforeHintOffered;

            if (stuckSeconds >= wait)
            {
                HintAvailable = true;
                HintBecameAvailable?.Invoke();
            }
        }

        /// <summary>Returns the next hint, or empty when the ladder is exhausted.</summary>
        public string NextHint()
        {
            if (currentCase?.hintLadder == null || step >= currentCase.hintLadder.Length)
                return string.Empty;

            string hint = currentCase.hintLadder[step];
            step++;
            stuckSeconds = 0f;
            return hint;
        }
    }
}
