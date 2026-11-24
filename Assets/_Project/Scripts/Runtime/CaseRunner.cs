using System.Collections.Generic;
using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Plays one case: collect the clues in the room, then answer the question.
    ///
    /// Deliberately thin. It owns no puzzle logic of its own - the notebook decides
    /// when a solution may be attempted, Deduction decides whether an answer is
    /// right and what to say when it isn't, and HintTimer decides when help is
    /// offered. This class only moves things between them and the screen.
    ///
    /// References are wired by Case01SceneBuilder, so the scene can be rebuilt.
    /// </summary>
    public class CaseRunner : MonoBehaviour
    {
        [Header("Case")]
        public CaseDefinition caseDefinition;
        public Notebook notebook;
        public HintTimer hintTimer;
        public Camera gameCamera;

        [Tooltip("Optional. When set, walking up to a clue and pressing E collects it.")]
        public PlayerController player;

        [Header("UI")]
        public Text promptText;
        public RectTransform notebookList;
        public GameObject dialoguePanel;
        public Text speakerText;
        public Button[] optionButtons;
        public Text[] optionLabels;
        public Button hintButton;
        public Text hintText;
        public Font uiFont;

        [Header("Pacing")]
        [Tooltip("How long a spoken line stays up before the proximity prompt returns.")]
        public float messageHoldSeconds = 4.5f;

        private readonly List<string> _wrongAnswers = new List<string>();
        private float _messageHoldUntil;
        private bool _dialogueOpen;
        private bool _solved;

        private void Start()
        {
            if (caseDefinition == null)
            {
                Debug.LogError("CaseRunner: no case assigned.");
                enabled = false;
                return;
            }

            notebook.BeginCase(caseDefinition);
            hintTimer.BeginCase(caseDefinition);

            dialoguePanel.SetActive(false);
            hintButton.gameObject.SetActive(false);
            hintText.text = string.Empty;

            promptText.text = "Walk around the study. Press E near anything that catches your eye.";
            RefreshNotebook();

            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                optionButtons[i].onClick.AddListener(() => OnOptionChosen(index));
            }

            hintButton.onClick.AddListener(OnHintPressed);
            hintTimer.HintBecameAvailable += () => hintButton.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_solved || _dialogueOpen || player == null) return;

            // A line someone just said outranks the proximity prompt. Without
            // this the prompt overwrites every message on the very next frame,
            // so anything Gola says while you are stood next to him is drawn
            // for one frame and then gone - which looks like nothing happened.
            if (Time.time < _messageHoldUntil) return;

            NpcController npc = player.NearestNpc;
            ClueObject near = player.NearestClue;

            if (npc != null)
                promptText.text = npc.Prompt;
            else if (near != null && near.clue != null)
                promptText.text = $"Examine {near.clue.title}   [E]";
            else if (promptText.text.EndsWith("[E]"))
                promptText.text = string.Empty;
        }

        private void Update()
        {
            if (_solved || _dialogueOpen) return;
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

            Vector2 screenPos = Mouse.current.position.ReadValue();
            Ray ray = gameCamera.ScreenPointToRay(screenPos);

            if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return;

            var clueObject = hit.collider.GetComponent<ClueObject>();
            TryCollect(clueObject);
        }

        /// <summary>
        /// Adds a clue to the notebook. Shared by clicking and by walking up and
        /// pressing E, so both routes behave identically.
        /// </summary>
        public bool TryCollect(ClueObject clueObject)
        {
            if (_solved || _dialogueOpen) return false;
            if (clueObject == null || clueObject.clue == null) return false;
            if (!notebook.Collect(clueObject.clue)) return false;

            clueObject.MarkCollected();
            hintTimer.ResetStuckTimer();
            RefreshNotebook();

            Say(notebook.CanAttemptSolution()
                ? $"Added to the notebook: {clueObject.clue.title}. Gola is waiting by the desk."
                : $"Added to the notebook: {clueObject.clue.title}");

            return true;
        }

        /// <summary>
        /// Talking to a character. Gola is the one who asks the question, but he
        /// will not ask it until the detective has actually read the room - and
        /// turning up early has to be worth something, so he says what is still
        /// missing rather than repeating one stock line.
        /// </summary>
        public void TalkTo(NpcController npc)
        {
            if (_solved || _dialogueOpen || npc == null) return;

            if (notebook.CanAttemptSolution())
            {
                OpenDialogue();
                return;
            }

            int remaining = 0;
            foreach (Clue _ in notebook.MissingRequiredClues()) remaining++;

            Say(remaining == 1
                ? $"{npc.displayName} folds his arms. \"There's one more thing in this room you haven't looked at.\""
                : $"{npc.displayName} folds his arms. \"You've still got {remaining} things to look at before I'll take you seriously.\"");

            hintTimer.ResetStuckTimer();
        }

        /// <summary>
        /// Puts a line on screen and keeps it there long enough to be read.
        /// </summary>
        private void Say(string line)
        {
            promptText.text = line;
            _messageHoldUntil = Time.time + messageHoldSeconds;
        }

        private void RefreshNotebook()
        {
            foreach (Transform child in notebookList) Destroy(child.gameObject);

            foreach (Clue clue in notebook.Collected)
            {
                MakeLabel(notebookList, clue.title, 22, FontStyle.Bold,
                          new Color(0.16f, 0.14f, 0.11f));
                MakeLabel(notebookList, clue.description, 17, FontStyle.Normal,
                          new Color(0.34f, 0.3f, 0.25f));
            }

            int remaining = 0;
            foreach (Clue _ in notebook.MissingRequiredClues()) remaining++;

            if (remaining > 0)
            {
                MakeLabel(notebookList, $"\n{remaining} still to find.", 17, FontStyle.Italic,
                          new Color(0.45f, 0.4f, 0.34f));
            }
        }

        private void MakeLabel(RectTransform parent, string content, int size,
                               FontStyle style, Color color)
        {
            var go = new GameObject("entry", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void OpenDialogue()
        {
            var choice = caseDefinition.puzzle as MultipleChoicePuzzle;
            if (choice == null)
            {
                Debug.LogError("CaseRunner: Case 1 expects a MultipleChoicePuzzle.");
                return;
            }

            _dialogueOpen = true;
            dialoguePanel.SetActive(true);
            speakerText.text = choice.question;
            promptText.text = string.Empty;

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool hasOption = choice.options != null && i < choice.options.Length;
                optionButtons[i].gameObject.SetActive(hasOption);
                if (hasOption) optionLabels[i].text = choice.options[i].text;
            }
        }

        private void OnOptionChosen(int index)
        {
            var choice = caseDefinition.puzzle as MultipleChoicePuzzle;
            if (choice == null || choice.options == null || index >= choice.options.Length) return;

            string optionId = choice.options[index].optionId;
            AccusationResult result = Deduction.Choose(caseDefinition, optionId);

            if (result.Correct)
            {
                _solved = true;
                hintTimer.EndCase();
                hintButton.gameObject.SetActive(false);
                speakerText.text =
                    "Gola straightens up, delighted. \"THAT is the goal. Now we can start.\"\n\n" +
                    $"<Case solved>  {caseDefinition.title} - {caseDefinition.teaches}";

                foreach (Button b in optionButtons) b.gameObject.SetActive(false);
                return;
            }

            // Wrong answers are never dead ends: the rebuttal names the clue that
            // rules the option out, and the option stays on screen to try again.
            if (!_wrongAnswers.Contains(optionId)) _wrongAnswers.Add(optionId);
            speakerText.text = result.Explanation + "\n\n\"So - what are we trying to do?\"";
            optionButtons[index].interactable = false;
        }

        private void OnHintPressed()
        {
            string hint = hintTimer.NextHint();
            hintText.text = string.IsNullOrEmpty(hint)
                ? "That's every hint I have."
                : hint;

            if (hintTimer.StepsRemaining == 0) hintButton.interactable = false;
        }
    }
}
