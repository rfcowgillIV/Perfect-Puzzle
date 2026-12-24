using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Case 6. The player builds a puzzle; Professor Aha judges it.
    ///
    /// Five decisions, in the order the game taught them - a goal, a cast, who
    /// did it, the clues, a lie, a curve - then the real validator runs on
    /// what they made and Aha reads back the first thing wrong with it. Fix
    /// one thing, show him again. When Validate() comes back empty, that is
    /// the end of the game.
    ///
    /// The revise loop is why this works as a puzzle rather than a form. A
    /// failed verdict does not send the player back to the beginning; it
    /// offers the five decisions again and lets them change ONE. So the thing
    /// they are actually doing is holding five constraints in their head at
    /// once and working out which one to move - which is what making a puzzle
    /// is, and what the previous five cases have been quietly teaching.
    /// </summary>
    public class CaseBuilderScreen : MonoBehaviour
    {
        [Header("Content")]
        public CaseDefinition ingredientBox;
        public string proofClueId = "second_box_still_full";

        [Header("The room")]
        [Tooltip("The builder stays shut until the player walks over and talks to him.")]
        public PlayerController player;
        public GameObject panel;

        [Header("UI, wired by the scene builder")]
        public Text headerText;
        public Text promptText;
        public Button[] optionButtons;
        public Button readyButton;
        public Text readyLabel;

        private enum Step { Intro, Goal, Cast, Culprit, Clues, Herring, Proof, Rounds, Revise, Verdict, Done }

        private readonly CaseAssembler.Choices _c = new CaseAssembler.Choices();
        private Step _step = Step.Intro;
        private bool _revising;
        private bool _sound;
        private readonly List<string> _picked = new List<string>();

        private DeductionPuzzle Template => ingredientBox != null
            ? ingredientBox.puzzle as DeductionPuzzle : null;

        private void Start()
        {
            if (ingredientBox == null || Template == null)
            {
                Debug.LogError("CaseBuilderScreen: no ingredient box. Run " +
                               "Perfect Puzzle > Author Case 6 (The Aha).");
                enabled = false;
                return;
            }

            if (readyButton != null) readyButton.onClick.AddListener(OnReady);

            // Shut until spoken to. The lecture room is worth walking into,
            // and a menu that appears over it before the player has looked at
            // it wastes the one room in the game that is cold on purpose.
            if (player != null && panel != null)
            {
                panel.SetActive(false);
                player.Talked += _ => Open();
            }
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                optionButtons[i].onClick.AddListener(() => OnOption(index));
            }

            Show(Step.Intro);
        }

        private void Open()
        {
            if (panel == null || panel.activeSelf) return;
            panel.SetActive(true);
            if (player != null) player.enabled = false;   // no walking mid-sentence
            Say();
        }

        /// <summary>
        /// Out loud, whatever is on the board. Freddie recorded every one of
        /// Aha's lines on Dec 14 and this screen went on showing them in
        /// silence until Dec 23: the other five cases speak through their
        /// Typewriter, and this one has never had one.
        /// </summary>
        private void Say()
        {
            if (panel != null && !panel.activeSelf) return;
            if (VoicePlayer.Speak(AhaVoice.Spoken(promptText.text)) <= 0f) VoicePlayer.Silence();
        }

        // ---------- the screens ----------

        private void Show(Step step)
        {
            _step = step;
            foreach (Button b in optionButtons) b.gameObject.SetActive(false);
            SetReady(null);

            switch (step)
            {
                case Step.Intro:
                    headerText.text = "Professor Aha";
                    promptText.text =
                        "\"Everyone who comes to me wants to be told whether their puzzle is " +
                        "any good.\" He clears a space on the bench with his forearm. \"I can " +
                        "only tell you whether it HOLDS. Five decisions. Make them, and I will " +
                        "tell you the first thing wrong.\"";
                    SetReady("Make the first decision");
                    break;

                case Step.Goal:
                    Ask("One of five - the goal",
                        "\"What is the solver trying to find out?\"",
                        "Who took it.", "Where it ended up.",
                        "Nothing in particular. Just a look round.");
                    break;

                case Step.Cast:
                    Ask("Two of five - the cast",
                        "\"And how many people could have done it?\"",
                        "Three.", "Four.", "Six.");
                    break;

                case Step.Culprit:
                    headerText.text = "Two of five - the cast";
                    promptText.text = "\"Which of them did it? You need to know, even if they " +
                                      "do not.\"";
                    ShowOptions(Cast().Select(s => s.displayName).ToArray());
                    break;

                case Step.Clues:
                    headerText.text = "Three of five - the clues";
                    RefreshClueList();
                    break;

                case Step.Herring:
                    headerText.text = "Four of five - the lie";
                    promptText.text = "\"Now. Would you like one of these to be a lie?\"";
                    ShowOptions(new[] { "No lie. Everything in the room is true." }
                        .Concat(_picked.Select(id => "Make \"" + ClueTitle(id) + "\" a lie."))
                        .ToArray());
                    break;

                case Step.Proof:
                    headerText.text = "Four of five - the lie";
                    promptText.text = "\"Then do you also plant the thing that undoes it? The " +
                                      "second box, still full, at the back of the cupboard.\"";
                    ShowOptions("Yes. Plant it.", "No. Let the lie stand.");
                    break;

                case Step.Rounds:
                    Ask("Five of five - the curve",
                        "\"Last thing. All at once, or in stages?\"",
                        "One round. Everything in the room from the start.",
                        "Three rounds. One clue has to be earned first.",
                        "Three rounds. Two clues have to be earned first.");
                    break;

                case Step.Revise:
                    headerText.text = "Change one thing";
                    promptText.text = "\"Well?\" Aha pushes the paper back across the bench.";
                    ShowOptions("The goal.", "The cast.", "Who did it.",
                                "The clues.", "The lie.", "The curve.");
                    break;

                case Step.Verdict:
                    ShowVerdict();
                    break;

                case Step.Done:
                    headerText.text = "The Aha!";
                    SetReady("Take it home");
                    break;
            }

            // The verdict is still on the board when it is Done, and he is
            // still in the middle of saying it.
            if (step != Step.Done) Say();
        }

        private void ShowVerdict()
        {
            headerText.text = "Professor Aha reads it";

            CaseDefinition built = CaseAssembler.Assemble(ingredientBox, _c, proofClueId);
            List<string> problems;
            try { problems = built.Validate(); }
            finally { Destroy(built); }

            _sound = problems.Count == 0;
            promptText.text = AhaVoice.Judge(problems);

            if (_sound)
            {
                // The ending is about to describe this puzzle, so it needs to
                // know what it was. Passing it here rather than reaching back
                // into this screen keeps the last scene readable on its own.
                BuiltPuzzle.Remember(Cast(), _c.CulpritId,
                                     !string.IsNullOrEmpty(_c.HerringClueId));

                AudioManager.Solved();
                Show(Step.Done);
                return;
            }

            _revising = true;
            SetReady("Change one thing");
        }

        // ---------- input ----------

        private void OnReady()
        {
            switch (_step)
            {
                case Step.Intro: Show(Step.Goal); break;
                case Step.Clues: if (_picked.Count == 3) Advance(Step.Clues); break;
                case Step.Verdict: Show(Step.Revise); break;
                case Step.Done: GameFlow.ContinueFrom(SceneManager.GetActiveScene().name); break;
            }
        }

        private void OnOption(int i)
        {
            switch (_step)
            {
                case Step.Goal:
                    _c.HasGoal = i < 2;
                    Advance(Step.Goal);
                    break;

                case Step.Cast:
                    _c.CastSize = i == 0 ? 3 : i == 1 ? 4 : 6;
                    // A smaller cast can orphan the culprit chosen last time.
                    if (!Cast().Any(s => s.suspectId == _c.CulpritId)) _c.CulpritId = null;
                    if (string.IsNullOrEmpty(_c.CulpritId)) { Show(Step.Culprit); return; }
                    Advance(Step.Cast);
                    break;

                case Step.Culprit:
                    _c.CulpritId = Cast()[i].suspectId;
                    Advance(Step.Culprit);
                    break;

                case Step.Clues:
                    Toggle(Case06TrayIds()[i]);
                    RefreshClueList();
                    if (_picked.Count == 3) Say();
                    break;

                case Step.Herring:
                    if (i == 0)
                    {
                        _c.HerringClueId = null;
                        _c.PlantProof = false;
                        Advance(Step.Herring);
                    }
                    else
                    {
                        _c.HerringClueId = _picked[i - 1];
                        Show(Step.Proof);
                    }
                    break;

                case Step.Proof:
                    _c.PlantProof = i == 0;
                    Advance(Step.Herring);
                    break;

                case Step.Rounds:
                    _c.Rounds = i == 0 ? 1 : 3;
                    _c.EarnedClues = i == 0 ? 0 : i;
                    Advance(Step.Rounds);
                    break;

                case Step.Revise:
                    Show(new[] { Step.Goal, Step.Cast, Step.Culprit,
                                 Step.Clues, Step.Herring, Step.Rounds }[i]);
                    break;
            }
        }

        /// <summary>
        /// Move on. While revising, every finished decision goes straight back
        /// to the verdict rather than marching through the remaining four -
        /// the player came back to change one thing, not to redo all of them.
        /// </summary>
        private void Advance(Step from)
        {
            if (_revising) { Show(Step.Verdict); return; }

            switch (from)
            {
                case Step.Goal: Show(Step.Cast); break;
                case Step.Cast: Show(Step.Clues); break;
                case Step.Culprit: Show(Step.Clues); break;
                case Step.Clues: Show(Step.Herring); break;
                case Step.Herring: Show(Step.Rounds); break;
                default: Show(Step.Verdict); break;
            }
        }

        // ---------- the clue tray ----------

        private void Toggle(string id)
        {
            if (_picked.Contains(id)) _picked.Remove(id);
            else if (_picked.Count < 3) _picked.Add(id);

            _c.ClueIds = new List<string>(_picked);

            // A clue that is no longer planted cannot still be the lie.
            if (!string.IsNullOrEmpty(_c.HerringClueId) && !_picked.Contains(_c.HerringClueId))
            {
                _c.HerringClueId = null;
                _c.PlantProof = false;
            }
        }

        private void RefreshClueList()
        {
            promptText.text = _picked.Count == 3
                ? "\"Three. Good. Show me when you are ready.\""
                : _picked.Count == 0 ? "\"Plant three of them.\""
                : $"\"Plant three of them. You have {_picked.Count}.\"";

            string[] ids = Case06TrayIds();
            ShowOptions(ids.Select(id =>
                (_picked.Contains(id) ? "[planted]  " : "              ") + ClueText(id)).ToArray());

            SetReady(_picked.Count == 3 ? "Show Aha" : null);
        }

        private string[] Case06TrayIds() => ingredientBox.clues
            .Where(c => c != null && c.clueId != proofClueId)
            .Select(c => c.clueId).ToArray();

        private string ClueTitle(string id) =>
            ingredientBox.clues.FirstOrDefault(c => c != null && c.clueId == id)?.title ?? id;

        private string ClueText(string id)
        {
            Clue c = ingredientBox.clues.FirstOrDefault(x => x != null && x.clueId == id);
            return c == null ? id : c.title + " - " + c.description;
        }

        // ---------- plumbing ----------

        private Suspect[] Cast() => Template.suspects
            .Take(Mathf.Clamp(_c.CastSize, 1, Template.suspects.Length)).ToArray();

        private void Ask(string header, string prompt, params string[] options)
        {
            headerText.text = header;
            promptText.text = prompt;
            ShowOptions(options);
        }

        private void ShowOptions(params string[] labels)
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool used = i < labels.Length;
                optionButtons[i].gameObject.SetActive(used);
                if (used)
                    optionButtons[i].GetComponentInChildren<Text>().text = labels[i];
            }

            if (labels.Length > optionButtons.Length)
                Debug.LogError($"CaseBuilderScreen: {labels.Length} options but only " +
                               $"{optionButtons.Length} buttons. Some are unreachable.");
        }

        private void SetReady(string label)
        {
            if (readyButton == null) return;
            readyButton.gameObject.SetActive(label != null);
            if (label != null && readyLabel != null) readyLabel.text = label;
        }
    }
}
