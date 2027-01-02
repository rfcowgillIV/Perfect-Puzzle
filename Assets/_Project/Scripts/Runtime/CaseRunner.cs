using System.Collections.Generic;
using PerfectPuzzle.Cases;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
        [Tooltip("What to call this room in the prompt, e.g. \"the study\" or " +
                 "\"backstage\". Set by the scene builder from the room's style.")]
        public string roomName = "the room";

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

        /// <summary>
        /// The box the hint lives in, hidden until there is a hint to ask for.
        ///
        /// The button inside it was already hidden until HintTimer offered
        /// one, but the panel behind it was not, so every case opened with an
        /// empty teal rectangle parked in the top-right corner for the first
        /// minute of play. An empty container is worse than no container: the
        /// player reads it as a thing that failed to load.
        /// </summary>
        public GameObject hintPanel;

        /// True while the hint panel is showing "where to look" rather than a
        /// rung of the hint ladder. A count of what is left goes stale the
        /// moment the player finds something, so that panel is re-rendered
        /// whenever the notebook changes.
        private bool _showingSearchHint;
        public Button continueButton;
        public Text continueLabel;

        [Header("Dialogue")]
        public Typewriter speakerTypewriter;
        public Typewriter promptTypewriter;

        [Tooltip("Used for lines nobody in particular is speaking.")]
        public AudioClip narratorVoice;
        public Font uiFont;

        [Tooltip("Used by cases whose puzzle is an arrangement. Harmless when unused.")]
        public ArrangementBoard arrangementBoard;

        [Tooltip("Used by cases whose puzzle is a deduction. Harmless when unused.")]
        public DeductionBoard deductionBoard;

        [Tooltip("The character who asks this case's question. Named in prompts.")]
        public NpcController caseNpc;

        [Header("Pacing")]
        [Tooltip("How long a spoken line stays up before the proximity prompt returns.")]
        public float messageHoldSeconds = 4.5f;

        private readonly List<string> _wrongAnswers = new List<string>();
        private float _messageHoldUntil;

        /// <summary>How long a finished line stays, so its last words can be read.</summary>
        private const float ReadAfterSeconds = 2.5f;
        private bool _dialogueOpen;
        private bool _solved;

        /// <summary>
        /// Which round of the case is being played. Cases 1-4 have one round and
        /// never move off zero; Case 5 is three.
        /// </summary>
        private int _round;

        private IReadOnlyList<PuzzleDefinition> _rounds;

        /// <summary>The puzzle the player is being asked right now.</summary>
        private PuzzleDefinition CurrentPuzzle =>
            _rounds != null && _round < _rounds.Count ? _rounds[_round] : null;

        private bool OnLastRound => _rounds == null || _round >= _rounds.Count - 1;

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
            if (continueButton != null) continueButton.gameObject.SetActive(false);
            if (arrangementBoard != null) arrangementBoard.Hide();
            if (deductionBoard != null) deductionBoard.Hide();
            hintButton.gameObject.SetActive(false);
            hintText.text = string.Empty;
            if (hintPanel != null) hintPanel.SetActive(false);

            _rounds = caseDefinition.Rounds;
            _round = 0;
            if (_rounds.Count == 0)
                Debug.LogError($"CaseRunner: case '{caseDefinition.caseId}' has no puzzle " +
                               "in either 'puzzle' or 'rounds'. Nothing to play.");

            // Named by the scene builder from the room's own style. It said
            // "the study" in every case, including the one set backstage at a
            // theatre, which quietly told the player the picture was wrong.
            promptText.text =
                $"Walk around {(string.IsNullOrEmpty(roomName) ? "the room" : roomName)}. " +
                "Press E near anything that catches your eye.";
            RefreshNotebook();

            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                optionButtons[i].onClick.AddListener(() => OnOptionChosen(index));
            }

            hintButton.onClick.AddListener(OnHintPressed);

            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinuePressed);
            hintTimer.HintBecameAvailable += () =>
            {
                if (hintPanel != null) hintPanel.SetActive(true);
                hintButton.gameObject.SetActive(true);
            };

            if (arrangementBoard != null)
            {
                arrangementBoard.Solved += Solve;
                // A rejected attempt is the player working, not stalling, so the
                // stuck timer goes back to the start rather than counting down to
                // an offer of help they have not earned yet.
                arrangementBoard.Rejected += _ => hintTimer.ResetStuckTimer();
            }

            if (deductionBoard != null)
            {
                deductionBoard.Solved += Solve;
                deductionBoard.Rejected += _ => hintTimer.ResetStuckTimer();
            }

            TakeUp(Spot.TakeUp());
            Spot.Notes = () => (_solved ? 0 : _round, _solved ? new string[0] : System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(notebook.Collected, c => c.clueId)));
        }

        private void OnDestroy() => Spot.Notes = null;

        /// <summary>He has been here before, and this is what was in his notebook.</summary>
        private void TakeUp(Spot.Place was)
        {
            if (was == null) return;
            foreach (string id in was.Clues)
            {
                Clue clue = System.Array.Find(caseDefinition.clues, c => c != null && c.clueId == id);
                if (clue != null) notebook.Collect(clue);
            }
            foreach (ClueObject c in FindObjectsByType<ClueObject>(FindObjectsSortMode.None))
                if (c.clue != null && notebook.Has(c.clue)) c.MarkCollected();
            _round = Mathf.Clamp(was.Round, 0, Mathf.Max(0, _rounds.Count - 1));
            Spot.Stand(player, was);
            RefreshNotebook();
            if (was.Clues.Length > 0) Say("Right where you left it. Everything you found is still in the notebook.");
        }

        private void LateUpdate()
        {
            if (_solved || _dialogueOpen || player == null) return;

            // A line someone just said outranks the proximity prompt. Without
            // this the prompt overwrites every message on the very next frame,
            // so anything Gola says while you are stood next to him is drawn
            // for one frame and then gone - which looks like nothing happened.
            //
            // And it keeps the place until it is finished. The hold used to run
            // from the first letter, so a witness with more than four and a
            // half seconds to say was cut off by "Talk to" in mid-sentence.
            if (promptTypewriter != null && promptTypewriter.IsTyping)
                _messageHoldUntil = Mathf.Max(_messageHoldUntil, Time.time + ReadAfterSeconds);
            if (Time.time < _messageHoldUntil) return;

            NpcController npc = player.NearestNpc;
            ClueObject near = player.NearestClue;

            if (npc != null)
                promptText.text = npc.Prompt;
            else if (near != null && near.clue != null)
                promptText.text = $"Examine {near.clue.title}   {InputStyle.ExamineHint}";
            else
                // Clear whatever is there, not only a prompt.
                //
                // This used to clear the line only when it ended in "[E]", so
                // the last "Added to the notebook: ..." stayed on screen
                // indefinitely once the player walked away from everything.
                // That is worse than untidy: the stale line looks like live
                // feedback, so standing next to something and seeing the old
                // message reads as "this object is not interactive" rather
                // than "nothing is in reach". It cost me twenty minutes of
                // believing a clue was unreachable when I was simply stood in
                // the wrong corner.
                promptText.text = string.Empty;
        }

        /// <summary>
        /// True when talking to this character can only produce "nothing else
        /// to add": he asks no question, and either gives no clue or has
        /// already given the one he had.
        /// </summary>
        public bool HasNothingLeft(NpcController npc)
        {
            if (npc == null) return true;
            if (npc.asksTheQuestion) return false;
            return npc.givesClue == null || notebook.Has(npc.givesClue);
        }

        /// <summary>A question is up, or it is all over, or somebody is in the middle of a sentence.</summary>
        public bool Busy => _solved || _dialogueOpen || (promptTypewriter != null && promptTypewriter.IsTyping);

        private void Update()
        {
            if (SkipRequested()) CompleteTyping();
            if (Pad.Ask && hintButton != null && hintButton.gameObject.activeInHierarchy && hintButton.interactable) hintButton.onClick.Invoke();

            if (_solved || _dialogueOpen) return;

            // Pointer, not Mouse. Pointer is the base class that Mouse, Pen
            // and Touchscreen all derive from, so one path covers a click, a
            // stylus and a finger.
            //
            // Reading Mouse.current specifically meant a tap collected
            // nothing at all on a touch device, because the Input System does
            // not fake a mouse for touches - Mouse.current is simply null
            // there. On a phone every clue in the game was unreachable by the
            // only input the phone has.
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            // Not through the UI. A tap on Resume should not also reach into
            // the room behind the pause screen and pick something up.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Vector2 screenPos = pointer.position.ReadValue();
            Ray ray = gameCamera.ScreenPointToRay(screenPos);

            // Every collider along the ray, nearest first - not just the first
            // thing hit. The room is full of props that are solid so the
            // detective cannot walk through them, and any one of them standing
            // between the camera and a clue used to swallow the click whole:
            // the ray hit the prop, found no ClueObject on it, and gave up
            // without ever reaching the clue behind.
            //
            // Case 1's jigsaw box sits low on the floor near the front of the
            // room with furniture in front of it, so it was unclickable from
            // most of the room while the two clues at eye height worked
            // perfectly - which makes it look like that one clue is broken
            // rather than like the click is being intercepted.
            //
            // Same shape as the Wall_Back bug: an invisible collider eating a
            // raycast nobody knew it was in.
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            if (hits.Length == 0) return;

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit h in hits)
            {
                var found = h.collider.GetComponent<ClueObject>();
                if (found == null) continue;

                TryCollect(found);
                return;
            }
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
            AudioManager.ClueFound();
            hintTimer.ResetStuckTimer();
            RefreshNotebook();

            // Name whoever is actually in this room. This line said "Gola" in
            // every case until Case 2 put the Captain in the study and the
            // prompt cheerfully sent the player to someone who was not there.
            string waiting = caseNpc != null
                ? $" {caseNpc.displayName} is waiting."
                : string.Empty;

            Say(notebook.CanAttemptSolution()
                ? $"Added to the notebook: {clueObject.clue.title}.{waiting}"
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

            // Some of the cast are carrying a clue rather than guarding the
            // puzzle. Testimony belongs in a conversation, not lying on a table,
            // so talking to them is how it reaches the notebook.
            if (npc.givesClue != null && !notebook.Has(npc.givesClue))
            {
                notebook.Collect(npc.givesClue);
                AudioManager.ClueFound();
                RefreshNotebook();
                hintTimer.ResetStuckTimer();
                SaySpoken(npc, npc.givesClue.description);
                return;
            }

            AudioManager.Talk();

            if (!npc.asksTheQuestion)
            {
                // Looked up with the name in it: five of them recorded these
                // same words, and each has to be heard in his own voice.
                string done = $"{npc.displayName}: Nothing else to add.";
                Say(done, npc, done);
                return;
            }

            if (notebook.CanAttemptSolution())
            {
                OpenDialogue();
                return;
            }

            int remaining = 0;
            foreach (Clue _ in notebook.MissingRequiredClues()) remaining++;

            SaySpoken(npc, TooSoon.Line(npc.displayName, remaining));
        }

        /// <summary>
        /// Puts a line on screen and keeps it there long enough to be read.
        /// </summary>
        /// <summary>
        /// Puts a line on the prompt and keeps it there long enough to be read.
        /// With a speaker it types out in their voice; without one it simply
        /// appears, because "Added to the notebook" is a label, not speech, and
        /// typing it out would be slow and faintly absurd.
        /// </summary>
        /// <summary>
        /// Somebody saying something out loud: shown as "Name: words", looked
        /// up by the words alone.
        ///
        /// This exists so that the convention lives in one place. The two were
        /// composed at the call site once, the name went into the lookup with
        /// them, and all four witness testimonies quietly played the blip
        /// instead of the recording - while every check passed, because the
        /// words really were in the game, just not the words being looked up.
        /// Anything a character says aloud goes through here.
        /// </summary>
        private void SaySpoken(NpcController speaker, string body)
        {
            if (speaker == null) { Say(body); return; }
            Say($"{speaker.displayName}: {body}", speaker, body);
        }

        private void Say(string line, NpcController speaker = null, string voiceKey = null)
        {
            _messageHoldUntil = Time.time + messageHoldSeconds;

            if (promptTypewriter == null)
            {
                promptText.text = line;
                return;
            }

            if (speaker != null)
                promptTypewriter.Show(line, speaker.voice, speaker.voicePitch, voiceKey);
            else
                promptTypewriter.ShowInstantly(line);
        }

        /// <summary>Speaks a line in the voice of whoever is running this case.</summary>
        /// <param name="voiceKey">
        /// The words that were RECORDED, when the words being shown are not
        /// the same thing. The voice table is keyed on the text, so appending
        /// anything to a line - a banner, a follow-up question - produces a
        /// key that matches no recording, and the line falls back to blips
        /// while every check still passes. That is what happened to the solved
        /// line of five of the six cases.
        /// </param>
        private void SpeakerSays(string line, string voiceKey = null)
        {
            if (speakerTypewriter == null)
            {
                speakerText.text = line;
                return;
            }

            AudioClip voice = caseNpc != null && caseNpc.voice != null
                ? caseNpc.voice
                : narratorVoice;
            float pitch = caseNpc != null ? caseNpc.voicePitch : 1f;

            speakerTypewriter.Show(line, voice, pitch, voiceKey);
        }

        /// <summary>
        /// Keyboard only, deliberately. Skipping on mouse clicks too would mean
        /// the click that finishes a line also presses whatever button is under
        /// the cursor.
        /// </summary>
        private static bool SkipRequested()
        {
            Keyboard k = Keyboard.current;
            return Pad.Act || (k != null && (k.eKey.wasPressedThisFrame ||
                                 k.spaceKey.wasPressedThisFrame ||
                                 k.enterKey.wasPressedThisFrame));
        }

        private void CompleteTyping()
        {
            if (speakerTypewriter != null) speakerTypewriter.CompleteNow();
            if (promptTypewriter != null) promptTypewriter.CompleteNow();
        }

        /// <summary>
        /// The collected clues in the case's own order, not the order they were
        /// found in.
        ///
        /// Discovery order means the notebook reshuffles itself every time
        /// something is added, so a player who had built a picture of the page
        /// has to rebuild it. The case's order is also the order the clues were
        /// written to be read in, which is doing useful work for free: in Case 4
        /// the lie sits above the thing that disproves it.
        /// </summary>
        private IEnumerable<Clue> NotebookOrder()
        {
            Clue[] all = caseDefinition != null ? caseDefinition.clues : null;
            if (all == null) return notebook.Collected;

            List<Clue> ordered = new List<Clue>();
            foreach (Clue c in all)
                if (c != null && notebook.Has(c)) ordered.Add(c);

            // Anything the case does not list - there should be none, but a
            // clue awarded by a round and never placed would otherwise vanish
            // out of the notebook silently.
            foreach (Clue c in notebook.Collected)
                if (!ordered.Contains(c)) ordered.Add(c);

            return ordered;
        }

        private void RefreshNotebook()
        {
            // Which kind of stuck the player would be, if they are stuck.
            if (hintTimer != null)
                hintTimer.StillSearching = !notebook.CanAttemptSolution();

            // "There are 3 things you haven't looked at" must not still be on
            // screen once there are two. When the last one is found the panel
            // turns from where-to-look into the question the case is about,
            // which is the pivot the hint ladder exists for.
            if (_showingSearchHint && hintText != null)
            {
                int left = 0;
                foreach (Clue _ in notebook.MissingRequiredClues()) left++;

                if (left > 0)
                {
                    hintText.text = SearchHint(left);
                }
                else
                {
                    hintText.text = "That's everything you need. Now it's a question of who it points to.";
                    _showingSearchHint = false;
                }
            }

            foreach (Transform child in notebookList) Destroy(child.gameObject);

            foreach (Clue clue in NotebookOrder())
            {
                Clue exposedBy = DiscreditedBy(clue);

                // A discredited clue is struck down rather than deleted. Removing it
                // would hide the thing the case is about - the player needs to see
                // the lie sitting in the notebook next to what disproves it, or the
                // lesson is just "the game took a clue away".
                if (exposedBy != null)
                {
                    MakeLabel(notebookList, $"{clue.title}  -  discredited", 22, FontStyle.Italic,
                              new Color(0.58f, 0.44f, 0.40f));
                    MakeLabel(notebookList, clue.description, 17, FontStyle.Italic,
                              new Color(0.62f, 0.56f, 0.50f));
                    MakeLabel(notebookList, $"Contradicted by: {exposedBy.title}", 16,
                              FontStyle.Bold, new Color(0.52f, 0.30f, 0.24f));
                }
                else
                {
                    MakeLabel(notebookList, clue.title, 22, FontStyle.Bold,
                              new Color(0.16f, 0.14f, 0.11f));
                    MakeLabel(notebookList, clue.description, 17, FontStyle.Normal,
                              new Color(0.34f, 0.3f, 0.25f));
                }
            }

            int remaining = 0;
            foreach (Clue _ in notebook.MissingRequiredClues()) remaining++;

            if (remaining > 0)
            {
                MakeLabel(notebookList, $"\n{remaining} still to find.", 17, FontStyle.Italic,
                          new Color(0.45f, 0.4f, 0.34f));
            }
        }

        /// <summary>
        /// The clue that exposes this one as a lie, if the player is holding it.
        /// Null for an honest clue, and null for a herring the player has not yet
        /// seen through - which is the whole point of the case.
        /// </summary>
        private Clue DiscreditedBy(Clue clue)
        {
            if (clue == null || !clue.IsRedHerring || caseDefinition.clues == null) return null;

            foreach (Clue candidate in caseDefinition.clues)
                if (candidate != null && candidate.clueId == clue.discreditedBy &&
                    notebook.Has(candidate))
                    return candidate;

            return null;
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
            PuzzleDefinition puzzle = CurrentPuzzle;
            if (puzzle == null)
            {
                Debug.LogError($"CaseRunner: case '{caseDefinition.caseId}' has no puzzle " +
                               $"for round {_round + 1}.");
                return;
            }

            _dialogueOpen = true;
            dialoguePanel.SetActive(true);
            SpeakerSays(puzzle.question);
            promptText.text = string.Empty;

            switch (puzzle)
            {
                case MultipleChoicePuzzle choice:
                    ShowChoice(choice);
                    break;
                case ArrangementPuzzle arrangement:
                    ShowArrangement(arrangement);
                    break;
                case DeductionPuzzle deduction:
                    ShowDeduction(deduction);
                    break;
                default:
                    Debug.LogError($"CaseRunner: no presenter for a '{puzzle.PuzzleKind}' puzzle.");
                    break;
            }
        }

        private void ShowChoice(MultipleChoicePuzzle choice)
        {
            if (arrangementBoard != null) arrangementBoard.Hide();
            if (deductionBoard != null) deductionBoard.Hide();

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool hasOption = choice.options != null && i < choice.options.Length;
                optionButtons[i].gameObject.SetActive(hasOption);
                if (hasOption) optionLabels[i].text = choice.options[i].text;
            }
        }

        private void ShowArrangement(ArrangementPuzzle arrangement)
        {
            foreach (Button b in optionButtons) b.gameObject.SetActive(false);
            if (deductionBoard != null) deductionBoard.Hide();

            if (arrangementBoard == null)
            {
                Debug.LogError("CaseRunner: this case needs an arrangement board and the " +
                               "scene has none. Rebuild the scene.");
                return;
            }

            arrangementBoard.Show(arrangement);
        }

        private void ShowDeduction(DeductionPuzzle deduction)
        {
            foreach (Button b in optionButtons) b.gameObject.SetActive(false);
            if (arrangementBoard != null) arrangementBoard.Hide();

            if (deductionBoard == null)
            {
                Debug.LogError("CaseRunner: this case needs a deduction board and the " +
                               "scene has none. Rebuild the scene.");
                return;
            }

            deductionBoard.Show(caseDefinition, deduction);
        }

        /// <summary>
        /// Shared ending for every kind of puzzle: the round is right.
        ///
        /// A case that is one puzzle ends here. A case played in rounds hands
        /// over whatever that round proved, says its line, and waits - the same
        /// button that leaves a finished case moves on to the next round, so
        /// both paths look identical to the player and there is one place that
        /// decides which happened.
        /// </summary>
        private void Solve()
        {
            AudioManager.Solved();
            foreach (Button b in optionButtons) b.gameObject.SetActive(false);

            PuzzleDefinition puzzle = CurrentPuzzle;
            string line = puzzle != null && !string.IsNullOrWhiteSpace(puzzle.solvedLine)
                ? puzzle.solvedLine
                : "That's it.";

            AwardCluesFor(puzzle);

            if (!OnLastRound)
            {
                // Not solved - between rounds. The stuck timer starts again
                // because the next round is a fresh problem, not a continuation
                // of the one the player just cracked.
                SpeakerSays(line);
                hintTimer.ResetStuckTimer();
                ShowContinue(NextRoundLabel());
                return;
            }

            _solved = true;
            GameFlow.Solved(SceneManager.GetActiveScene().name);
            hintTimer.EndCase();
            hintButton.gameObject.SetActive(false);
            if (hintPanel != null) hintPanel.SetActive(false);

            // Angle brackets looked like a rich-text tag and rendered literally,
            // so the player read "<Case solved>" with the brackets showing.
            // The banner is shown, not spoken. Without the key the lookup
            // got the line AND the banner, and no recording is called that.
            SpeakerSays($"{line}\n\n" +
                        $"CASE SOLVED \u2014 {caseDefinition.title}\n{caseDefinition.teaches}",
                        voiceKey: line);

            // The way onward is part of finishing a case. Without it the player
            // solves the thing and is left standing in a room with nothing to do.
            ShowContinue(GameFlow.IsFinalCase(SceneManager.GetActiveScene().name)
                ? "Take it home"
                : "On to the next case");
        }

        /// <summary>
        /// Hands over the evidence a solved round proves.
        ///
        /// These clues are in the case's clue list like any other and are marked
        /// awardedOnSolve, which keeps them out of the room and out of the gate
        /// on attempting a solution. They are evidence the player earned rather
        /// than found, and the later rounds are built to need them.
        /// </summary>
        private void AwardCluesFor(PuzzleDefinition puzzle)
        {
            if (puzzle?.grantsClueIds == null || caseDefinition.clues == null) return;

            foreach (string id in puzzle.grantsClueIds)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;

                Clue clue = System.Array.Find(caseDefinition.clues,
                                              c => c != null && c.clueId == id);
                if (clue == null)
                {
                    Debug.LogError($"CaseRunner: round {_round + 1} of " +
                                   $"'{caseDefinition.caseId}' grants clue '{id}', which is " +
                                   "not in this case. The later rounds will be unsolvable.");
                    continue;
                }

                if (notebook.Collect(clue)) AudioManager.ClueFound();
            }

            RefreshNotebook();
        }

        private string NextRoundLabel() => $"Round {_round + 2} of {_rounds.Count}";

        private void ShowContinue(string label)
        {
            if (continueButton == null) return;
            if (continueLabel != null) continueLabel.text = label;
            continueButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// The one button, doing whichever of its two jobs applies: start the
        /// next round, or leave a finished case.
        /// </summary>
        private void OnContinuePressed()
        {
            if (_solved)
            {
                GameFlow.ContinueFrom(SceneManager.GetActiveScene().name);
                return;
            }

            _round++;
            continueButton.gameObject.SetActive(false);
            OpenDialogue();
        }

        private void OnOptionChosen(int index)
        {
            var choice = CurrentPuzzle as MultipleChoicePuzzle;
            if (choice == null || choice.options == null || index >= choice.options.Length) return;

            string optionId = choice.options[index].optionId;
            AccusationResult result = Deduction.Choose(
                caseDefinition, CurrentPuzzle as MultipleChoicePuzzle, optionId);

            if (result.Correct)
            {
                Solve();
                return;
            }

            // Wrong answers are never dead ends: the rebuttal names the clue that
            // rules the option out, and the option stays on screen to try again.
            AudioManager.Wrong();
            if (!_wrongAnswers.Contains(optionId)) _wrongAnswers.Add(optionId);
            SpeakerSays(result.Explanation + "\n\n\"So - what are we trying to do?\"",
                        voiceKey: result.Explanation);
            optionButtons[index].interactable = false;
        }

        /// <summary>
        /// Where to look next, when the player has not finished searching.
        ///
        /// It points rather than tells: the direction of the nearest thing
        /// still unexamined, in the words someone sitting at the screen would
        /// use. No new data needed - the room already knows where everything
        /// is, and the detective already knows where he is standing.
        /// </summary>
        private string SearchHint(int unfound)
        {
            string count = unfound == 1
                ? "There is one more thing in this room you haven't looked at."
                : $"There are {unfound} things in this room you haven't looked at.";

            var wanted = new HashSet<Clue>();
            foreach (Clue c in notebook.MissingRequiredClues()) wanted.Add(c);

            ClueObject nearest = null;
            float best = float.MaxValue;

            foreach (ClueObject c in FindObjectsByType<ClueObject>(FindObjectsSortMode.None))
            {
                if (c.Collected || c.clue == null) continue;

                // Only things that are actually still wanted. A clue a witness
                // hands over has no object in the room, and an optional one
                // should not be presented as the thing they are missing.
                if (!wanted.Contains(c.clue)) continue;

                float d = (c.transform.position - player.transform.position).sqrMagnitude;
                if (d >= best) continue;

                best = d;
                nearest = c;
            }

            if (nearest == null || player == null) return count;

            Vector3 away = nearest.transform.position - player.transform.position;

            string across = away.x > 1.2f ? "to your right"
                          : away.x < -1.2f ? "to your left"
                          : null;

            // +z is away from the camera, so it is the back of the room.
            string along = away.z > 1.2f ? "towards the back wall"
                         : away.z < -1.2f ? "towards the front of the room"
                         : null;

            if (across == null && along == null)
                return count + " The nearest one is close to where you are standing.";

            string where = across != null && along != null
                ? $"{across} and {along}"
                : across ?? along;

            return count + $" The nearest one is {where}.";
        }

        private void OnHintPressed()
        {
            // Searching comes before reasoning. The ladder is written for a
            // player who has everything and cannot see the answer, so handing
            // out "count your suspects" to somebody who still has three clues
            // lying in the room is worse than saying nothing: it confirms they
            // are thinking about the right problem when they are not.
            //
            // Found by playing Case 4 and getting stuck on exactly this.
            int unfound = 0;
            foreach (Clue _ in notebook.MissingRequiredClues()) unfound++;

            if (unfound > 0)
            {
                // Deliberately does NOT spend a rung of the ladder - the
                // player has not used a puzzle hint, so they should not lose
                // one for admitting they cannot find something.
                hintText.text = SearchHint(unfound);
                _showingSearchHint = true;
                return;
            }

            _showingSearchHint = false;
            string hint = hintTimer.NextHint();
            hintText.text = string.IsNullOrEmpty(hint)
                ? "That's every hint I have."
                : hint;

            if (hintTimer.StepsRemaining == 0) hintButton.interactable = false;
        }
    }
}
