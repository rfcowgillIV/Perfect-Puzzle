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

        [Tooltip("Today's, for somebody who has the desk already and has only come for that.")]
        public Button todayButton;
        public GameObject footer;

        [Header("Who made it")]
        public Button creditsButton;
        public GameObject credits;
        public Button creditsClose;
        public Button howItWasMade;

        [Header("Comfort")]
        public ComfortPanel comfort;
        public ProgressPanel progress;

        /// <summary>Set when the title has a house to open first.</summary>
        public MansionTitle mansion;

        /// <summary>
        /// On the last card, "Have you got another one?" On the title, the same
        /// for somebody who has finished, "Carry on" for somebody who had not,
        /// and nothing at all for somebody who has never been here before.
        /// </summary>
        private void SecondButton(bool title)
        {
            if (anotherOneButton == null) return;

            bool house = !title || House.GameFinished, carryOn = !house && GameFlow.Reached != null;
            // The last day of the year, and there is another one, and it is on the sledge where he saw it a week ago.
            bool tonight = title && house && House.LetterRead && !Woods.Wound && (Woods.Lantern || Woods.Due);
            // Wherever in the house he was. Not back out into a night that is over.
            House.Place? room = title && house && !tonight && Spot.Room is House.Place was && !House.IsLate(was) && House.HasBeenIn(was) ? was : (House.Place?)null;
            anotherOneButton.gameObject.SetActive(house || carryOn);
            anotherOneButton.onClick.AddListener(() =>
            {
                AudioManager.Click();
                if (tonight) GameFlow.GoToTonight(); else if (room is House.Place there) Spot.CarryOn(House.SceneFor(there)); else if (house) GameFlow.GoToHouse(); else GameFlow.CarryOn();
            });

            if (carryOn)
            {
                int at = GameFlow.CaseNumber(GameFlow.Reached);
                anotherOneButton.GetComponentInChildren<Text>().text = at > 0 ? $"Carry on with Case {at}" : "Carry on home";
            }

            if (room is House.Place at2) anotherOneButton.GetComponentInChildren<Text>().text = at2 == House.Place.Home ? "Carry on at home" : $"Carry on: {House.NameOf(at2).ToLowerInvariant()}";
            if (tonight) anotherOneButton.GetComponentInChildren<Text>().text = Woods.Lantern ? WoodsText.CarryOn : WoodsText.OnePresentLeft;

            // Side by side when there are two of them, and in the middle when there is one.
            if (title && !house && !carryOn)
            {
                var one = (RectTransform)startGameButton.transform;
                one.anchoredPosition = new Vector2(0f, one.anchoredPosition.y);
                one.sizeDelta = new Vector2(420f, one.sizeDelta.y);
            }
        }

        /// <summary>The one he has come for goes on top, and the other two make room for it.</summary>
        private void Today(bool title)
        {
            if (todayButton == null) return;
            bool on = title && Daily.Open;
            todayButton.gameObject.SetActive(on);
            if (!on) return;

            todayButton.GetComponentInChildren<Text>().text = Daily.Solved(Daily.Today) ? "The desk" : $"Today's case: No. {Daily.Today}";
            todayButton.onClick.AddListener(() => { AudioManager.Click(); GameFlow.GoToDesk(); });
            if (footer != null) footer.SetActive(false);
            foreach (Button b in new[] { startGameButton, anotherOneButton })
            {
                var rt = (RectTransform)b.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -452f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 60f);
            }
        }

        /// <summary>The title goes away behind them. Two sets of words in one place is neither.</summary>
        private void Credits(bool on)
        {
            credits.SetActive(on);
            credits.transform.SetAsLastSibling();
            creditsButton.transform.parent.gameObject.SetActive(!on);
        }

        private void Update()
        {
            // B is the way out of either page. And the line at the foot of the
            // title is about whatever he is actually holding.
            if (Pad.Back)
            {
                if (comfort != null && comfort.Open) comfort.Show(false);
                else if (progress != null && progress.Open) progress.Show(false);
                else if (credits != null && credits.activeSelf) Credits(false);
            }
            if (footer == null) return;
            _footer ??= footer.GetComponent<Text>();
            _said ??= _footer.text;
            string says = Pad.Used ? Pad.Words("{Stick} to walk.  {A} to look, to talk and to choose.") : _said;
            if (_footer.text != says) _footer.text = says;
        }

        private Text _footer;
        private string _said;

        private void Start()
        {
            bool title = startGameButton != null;
            if (progress != null) progress.open.gameObject.SetActive(Progress.Percent > 0 || GameFlow.Reached != null);
            if (!title) House.FinishGame();
            if (credits != null)
            {
                credits.SetActive(false);
                if (creditsButton != null) creditsButton.onClick.AddListener(() => { AudioManager.Click(); Credits(true); });
                if (howItWasMade != null) howItWasMade.onClick.AddListener(() => { AudioManager.Click(); GameFlow.GoToGallery(); });
                if (creditsClose != null) creditsClose.onClick.AddListener(() => { AudioManager.Click(); Credits(false); });
            }
            SecondButton(title);
            Today(title);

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
