using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Escape to pause. Says which case you are on and what it is about.
    ///
    /// The second half is the point. A six-case game with no save and no
    /// chapter headings asks the player to hold "which one is this and what
    /// was it teaching" entirely in their head, and the answer matters here
    /// more than in most games: Case 6 asks them to use all five lessons at
    /// once. Being able to check is not a convenience, it is the difference
    /// between a finale that tests what you learned and one that tests what
    /// you happened to remember.
    ///
    /// It reads the case's own title and 'teaches' line rather than a list
    /// kept here, so a case cannot be renamed into disagreeing with its own
    /// pause screen.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [Header("Content")]
        [Tooltip("Null in the prologue, home and the epilogue, which are not cases.")]
        public CaseDefinition caseDefinition;

        [Tooltip("Shown where the case number would go, when there is no case.")]
        public string sceneLabel = "";

        [Header("UI, wired by the scene builder")]
        public GameObject panel;
        public Text headingText;
        public Text titleText;
        public Text teachesText;
        public Button resumeButton;

        [Tooltip("The on-screen way in. A phone has no Escape key.")]
        public Button openButton;
        public Button titleButton;
        public Button voiceButton;
        public Text voiceLabel;

        [Header("Sound")]
        public Button soundButton;
        public GameObject soundPanel;
        public Button soundBackButton;
        public Slider musicSlider;
        public Slider effectsSlider;
        public Slider voiceSlider;
        public Text musicValue;
        public Text effectsValue;
        public Text voiceValue;

        [Header("Controls map")]
        public Button controlsButton;
        public GameObject controlsPanel;
        public Button controlsBackButton;
        public Text measuredLabel;
        [Tooltip("The right-hand column, and what goes in it for a keyboard and for a controller.")]
        public Text[] bindTexts;
        public string[] keyBinds, padBinds;

        [Header("Comfort")]
        public ComfortPanel comfort;

        [Header("How far, and where")]
        public ProgressPanel progress;
        public PadMapPanel padMap;
        public Button saveButton, soundAgainButton;
        public Text savedText;

        private bool _paused;
        private float _keepAgain;
        private PlayerController _player;

        private void Keep(bool asked)
        {
            _keepAgain = Time.unscaledTime + 5f;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            bool kept = Spot.Keep(_player);
            if (savedText != null)
                savedText.text = !Spot.CanKeep ? "The game remembers that you got this far."
                    : GameFlow.IsFinalCase(SceneManager.GetActiveScene().name) ? "Cases 1 to 5 are saved. A puzzle half built in Case 6 starts over."
                    : !kept ? "This browser isn't keeping anything. A private tab never does."
                    : $"{(asked ? "Saved!" : "Saved")} {Spot.KeptAt:h:mm tt}. \"Carry on\" on the title brings you back to this spot.";
        }

        private void Start()
        {
            if (panel != null)
            {
                panel.SetActive(false);

                // On top of whatever else the canvas holds, decided at run
                // time rather than at build time. Put last when it was built,
                // the scrim ended up UNDER the notebook and the hint panel,
                // because those are created after it - so pausing dimmed the
                // room and left two bright rectangles sitting over the top.
                panel.transform.SetAsLastSibling();
            }

            // The builder usually hands this over, but it is also found here
            // so the pause screen cannot be blanked by somebody reordering
            // two lines in the scene builder. Which is exactly how it shipped
            // blank the first time.
            if (caseDefinition == null)
            {
                CaseRunner runner = FindFirstObjectByType<CaseRunner>();
                if (runner != null) caseDefinition = runner.caseDefinition;
            }

            if (openButton != null)
            {
                openButton.onClick.AddListener(Pause);
            }

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { AudioManager.Click(); Resume(); });

            if (titleButton != null)
                titleButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();

                    Keep(false);
                    // Unfreeze BEFORE leaving. Time.timeScale survives a scene
                    // load, so quitting from a paused game to the title left
                    // the title screen running at zero - a menu that renders
                    // perfectly and never animates, which looks like a hang.
                    Time.timeScale = 1f;
                    GameFlow.GoToTitle();
                });

            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (soundPanel != null) soundPanel.SetActive(false);
            _keepAgain = Time.unscaledTime + 3f;
            if (saveButton != null) saveButton.onClick.AddListener(() => { AudioManager.Click(); Keep(true); });
            if (soundAgainButton != null) soundAgainButton.onClick.AddListener(() => { SoundCheck.Again(); AudioManager.Click(); });

            Hook(musicSlider, musicValue, AudioMix.SetMusic);
            Hook(effectsSlider, effectsValue, AudioMix.SetEffects);
            Hook(voiceSlider, voiceValue, AudioMix.SetVoice);

            if (soundButton != null)
                soundButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    if (soundPanel == null) return;
                    ShowLevels();
                    soundPanel.transform.SetAsLastSibling();
                    soundPanel.SetActive(true);
                });

            if (soundBackButton != null)
                soundBackButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    if (soundPanel != null) soundPanel.SetActive(false);
                });

            if (controlsButton != null)
                controlsButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    if (controlsPanel == null) return;

                    // Read when it is opened, not when it was built: the
                    // numbers change every time the screen does.
                    if (measuredLabel != null) measuredLabel.text = ScreenFit.Latest;
                    NameTheButtons();

                    controlsPanel.transform.SetAsLastSibling();
                    controlsPanel.SetActive(true);
                });

            if (controlsBackButton != null)
                controlsBackButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    if (controlsPanel != null) controlsPanel.SetActive(false);
                });

            if (voiceButton != null)
                voiceButton.onClick.AddListener(() =>
                {
                    AudioManager.Click();
                    VoicePlayer.UseRecorded = !VoicePlayer.UseRecorded;
                    ShowLevels();
                });

            Fill();
        }

        private void Update()
        {
            // A phone has no keyboard. This used to return here and that was
            // the whole of the input handling, so on a touch device the pause
            // menu - and the voice toggle inside it - could not be opened at
            // all. The button does that job now; this is only the shortcut.
            Keyboard k = Keyboard.current;
            if (!_paused && Time.unscaledTime >= _keepAgain) Keep(false);

            bool escape = k != null && k.escapeKey.wasPressedThisFrame, back = Pad.Back;

            // Whichever he is holding is the one the page is about.
            if (_paused && controlsPanel != null && controlsPanel.activeSelf) NameTheButtons();

            if (escape || back || Pad.Menu || (k != null && k.pKey.wasPressedThisFrame))
            {
                // Escape backs out one layer at a time. Straight to the game
                // from the control map would be a surprise: the player asked
                // for the menu, then asked for the map, and pressing Escape
                // once should undo the second thing rather than both.
                if (_paused && padMap != null && padMap.Open) { if (!padMap.Cancel()) padMap.Show(false); return; }
                if (_paused && progress != null && progress.Open) { progress.Show(false); return; }

                if (_paused && controlsPanel != null && controlsPanel.activeSelf)
                {
                    controlsPanel.SetActive(false);
                    return;
                }

                if (_paused && soundPanel != null && soundPanel.activeSelf)
                {
                    soundPanel.SetActive(false);
                    return;
                }

                if (_paused && comfort != null && comfort.Open)
                {
                    comfort.Show(false);
                    return;
                }

                if (_paused) { Resume(); return; }

                // Something of the scene's own is open on top of it, and it is that he wants out of.
                if ((escape || back) && BackOut != null && BackOut()) return;

                // B is for getting out of things. It never opens one.
                if (!back) Pause();
            }
        }

        private void NameTheButtons()
        {
            if (bindTexts == null) return;
            for (int i = 0; i < bindTexts.Length; i++)
            {
                string says = Pad.Used ? Pad.Words(padBinds[i]) : keyBinds[i];
                if (bindTexts[i].text != says) bindTexts[i].text = says;
            }
        }

        /// <summary>Set by a scene with something Escape should shut first. True if it did.</summary>
        public static System.Func<bool> BackOut;

        /// <summary>
        /// Points a slider at one of the mix levels and keeps its readout in
        /// step. The listener is added once, at Start - re-adding it every
        /// time the panel opens would fire it several times per drag.
        /// </summary>
        private void Hook(Slider slider, Text readout, System.Action<float> set)
        {
            if (slider == null) return;

            slider.onValueChanged.AddListener(v =>
            {
                set(v);
                if (readout != null) readout.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
        }

        /// <summary>
        /// Puts the stored levels on the sliders without firing their
        /// listeners, which would write the value straight back.
        /// </summary>
        private void ShowLevels()
        {
            Put(musicSlider, musicValue, AudioMix.Music);
            Put(effectsSlider, effectsValue, AudioMix.Effects);
            Put(voiceSlider, voiceValue, AudioMix.Voice);

            // The toggle only means something when there is something to
            // switch to, and it reads the same way as the old button did.
            if (voiceButton != null)
                voiceButton.gameObject.SetActive(VoicePlayer.AnyRecordings);

            if (voiceLabel != null)
                voiceLabel.text = VoicePlayer.UseRecorded
                    ? "Voices: recorded"
                    : "Voices: blips";
        }

        private static void Put(Slider slider, Text readout, float value)
        {
            if (slider == null) return;
            slider.SetValueWithoutNotify(value);
            if (readout != null) readout.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void Fill()
        {
            int number = GameFlow.CaseNumber(SceneManager.GetActiveScene().name);

            if (headingText != null)
                headingText.text = number > 0
                    ? $"Case {number} of {GameFlow.CaseCount}"
                    : sceneLabel;

            if (titleText != null)
                titleText.text = caseDefinition != null ? caseDefinition.title : "";

            if (teachesText != null)
                teachesText.text = caseDefinition != null ? caseDefinition.teaches : "";
        }

        private void Pause()
        {
            _paused = true;
            if (openButton != null) openButton.gameObject.SetActive(false);

            // Claimed every time, not once at startup. Ordering decided in
            // Start holds only until something else moves itself - and on a
            // phone the notebook ended up over the top of the pause screen,
            // fully lit while the rest of the room dimmed behind it. Whatever
            // reordered it, asking for the top at the moment it is needed
            // cannot be undone by anything that happened earlier.
            if (panel != null) panel.transform.SetAsLastSibling();

            // Always opens on the menu itself, never where it was left. Pause,
            // read the map, resume, pause again twenty minutes later and the
            // map is not what you were reaching for.
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (soundPanel != null) soundPanel.SetActive(false);
            if (comfort != null) comfort.Show(false);
            if (padMap != null) padMap.Show(false);
            if (progress != null) progress.Show(false);
            Keep(false);
            PadFocus.First = resumeButton;

            Fill();
            if (panel != null) panel.SetActive(true);
            Time.timeScale = 0f;
        }

        private void Resume()
        {
            _paused = false;
            if (openButton != null) openButton.gameObject.SetActive(true);
            if (panel != null) panel.SetActive(false);
            Time.timeScale = 1f;
        }

        // Belt and braces: anything that destroys this while paused - a scene
        // change from somewhere else, a case solved on the same frame - must
        // not leave the game frozen for whatever comes next.
        private void OnDestroy() => Time.timeScale = 1f;
    }
}
