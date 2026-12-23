using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Wires the title and epilogue buttons at runtime.
    ///
    /// This exists because of a trap: calling onClick.AddListener from an editor
    /// script adds a RUNTIME listener, and runtime listeners are not serialised.
    /// The scene saves, the listener evaporates, and you get a title screen with
    /// a button that looks perfect and does absolutely nothing. Object
    /// references do serialise, so the builder assigns the buttons here and this
    /// hooks them up in Start, exactly as CaseRunner does for a case.
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        public Button startGameButton;
        public Button backToTitleButton;

        /// <summary>Set when the title has a house to open first.</summary>
        public MansionTitle mansion;

        private void Start()
        {
            if (startGameButton != null)
                startGameButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    if (mansion != null) mansion.Open();
                    else GameFlow.StartGame();
                });

            if (backToTitleButton != null)
                backToTitleButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    GameFlow.GoToTitle();
                });
        }
    }
}
