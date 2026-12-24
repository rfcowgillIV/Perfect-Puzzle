using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A room you walk around in, and a short sequence of written beats that
    /// plays in it. The prologue and the ending are both this.
    ///
    /// The prose lives in the subclasses, as code, not as serialised strings
    /// on a scene object. That is deliberate: the last line of the game is
    /// worth a diff, and text typed into an Inspector field arrives in a pull
    /// request as one unreadable line inside 36,000 lines of scene YAML.
    /// </summary>
    public abstract class StoryBeats : MonoBehaviour
    {
        [Header("The room")]
        public PlayerController player;
        public GameObject panel;

        [Tooltip("Only this character starts the sequence. Null means anyone does.")]
        public NpcController speakTo;

        [Header("UI, wired by the scene builder")]
        public Text bodyText;
        public Button continueButton;
        public Text continueLabel;

        /// <summary>What it says, and what the button says, in order.</summary>
        protected abstract (string body, string button)[] Beats { get; }

        /// <summary>Where the story goes when the last beat is done.</summary>
        protected abstract void Finish();

        /// <summary>
        /// False opens the panel the moment the scene loads, for a sequence
        /// that is the first thing a player sees rather than something they
        /// walk up to and start.
        /// </summary>
        protected virtual bool WaitForTalk => true;

        private int _beat = -1;
        private bool _started;

        private void Start()
        {
            if (continueButton != null) continueButton.onClick.AddListener(Next);
            if (panel == null) return;

            if (WaitForTalk && player != null)
            {
                // Shut until spoken to. The room is worth standing still in
                // before anybody says anything.
                panel.SetActive(false);

                // Only the person the scene is about. The ending used to open
                // for ANY character talked to, which was fine while the room
                // held one - and the moment two dogs moved in by the fire,
                // saying hello to Ollie would have played the last scene of
                // the game.
                player.Talked += who =>
                {
                    if (speakTo == null || who == speakTo) Open();
                };
            }
            else
            {
                Open();
            }
        }

        private void Open()
        {
            // Guarded on "have we started", not on "is the panel showing".
            //
            // The builder saves the scene with the panel visible so it can be
            // seen and laid out in the editor, and the ending hides it on
            // Start before anyone can talk to anybody. The prologue does not
            // hide it - it opens straight away - so an activeSelf guard saw a
            // panel that was already on, decided the sequence was running,
            // and returned before writing the first beat into it. The result
            // was an empty box, which is the one thing worse than no box.
            if (_started || panel == null) return;
            _started = true;
            panel.SetActive(true);
            if (player != null) player.enabled = false;   // no walking mid-sentence
            _beat = -1;
            Next();
        }

        private void Next()
        {
            _beat++;

            (string body, string button)[] beats = Beats;
            if (_beat >= beats.Length)
            {
                Finish();
                return;
            }

            if (bodyText != null) bodyText.text = beats[_beat].body;
            if (continueLabel != null) continueLabel.text = beats[_beat].button;

            // This panel has no typewriter - a beat appears whole - so the
            // recording is started here. A beat can hold two voices, the
            // detective noticing and then his husband speaking, and they play
            // in the order they are written on screen.
            if (VoicePlayer.Speak(beats[_beat].body) <= 0f) VoicePlayer.Silence();
            FitPanel();
        }

        // ScreenFit narrows the panel when a phone turns, and narrower text is taller.
        private void LateUpdate()
        {
            if (_started) FitPanel();
        }

        private float _floor = float.NaN;

        /// <summary>
        /// Makes the box as tall as this beat and no taller, growing up from a
        /// fixed bottom edge.
        ///
        /// The scene is about somebody's face while he reads. One box sized
        /// for the longest beat covered him for all seven of them.
        /// </summary>
        private void FitPanel()
        {
            if (panel == null || bodyText == null || continueButton == null) return;

            const float Above = 34f, Between = 26f, Below = 30f;

            var box = (RectTransform)panel.transform;
            var button = (RectTransform)continueButton.transform;
            RectTransform words = bodyText.rectTransform;

            if (float.IsNaN(_floor)) _floor = box.anchoredPosition.y - box.sizeDelta.y / 2f;

            float text = bodyText.preferredHeight;
            float tall = Above + text + Between + button.sizeDelta.y + Below;

            // Not off the bottom of a phone on its side.
            float floor = Mathf.Max(_floor, -((RectTransform)box.parent).rect.height / 2f + 20f);

            box.sizeDelta = new Vector2(box.sizeDelta.x, tall);
            box.anchoredPosition = new Vector2(box.anchoredPosition.x, floor + tall / 2f);
            words.sizeDelta = new Vector2(words.sizeDelta.x, text);
            words.anchoredPosition = new Vector2(words.anchoredPosition.x, tall / 2f - Above - text / 2f);
            button.anchoredPosition = new Vector2(button.anchoredPosition.x, -tall / 2f + Below + button.sizeDelta.y / 2f);
        }
    }
}
