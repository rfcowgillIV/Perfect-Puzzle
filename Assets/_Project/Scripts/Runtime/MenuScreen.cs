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

        [Tooltip("\"Have you got another one?\" On the last card always, and on the title once the ending has been seen.")]
        public Button anotherOneButton;

        /// <summary>Set when the title has a house to open first.</summary>
        public MansionTitle mansion;

        private void Start()
        {
            bool title = startGameButton != null;
            if (!title) House.FinishGame();

            if (anotherOneButton != null)
            {
                anotherOneButton.gameObject.SetActive(!title || House.GameFinished);
                anotherOneButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    GameFlow.GoToHouse();
                });

                // Side by side when there are two of them, and in the middle when there is one.
                if (title && !House.GameFinished)
                {
                    var one = (RectTransform)startGameButton.transform;
                    one.anchoredPosition = new Vector2(0f, one.anchoredPosition.y);
                    one.sizeDelta = new Vector2(420f, one.sizeDelta.y);
                }
            }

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
