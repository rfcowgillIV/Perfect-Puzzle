using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Cases;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Turns the player's five decisions in Case 6 into a real CaseDefinition,
    /// so the real validator can judge it and Professor Aha can read out what
    /// it found.
    ///
    /// Every other case is a case asset authored in the editor and checked by
    /// a menu item. This builds the same kind of object at runtime from
    /// choices made in play, which is the whole reason the validation rules
    /// moved out of the editor and onto CaseDefinition itself.
    ///
    /// Nothing here mutates an authored asset. The ingredient box on disk is
    /// read-only as far as this is concerned: clues and the puzzle are cloned
    /// with Instantiate before anything is changed, because a player marking a
    /// clue as a red herring must not write that into the project.
    /// </summary>
    public static class CaseAssembler
    {
        /// <summary>
        /// The five decisions, in the order Aha asks for them.
        ///
        /// A class, not a struct, deliberately. These get passed to helpers
        /// that adjust one field - and a struct handed to an Action is a copy,
        /// so the adjustment would vanish with no error anywhere.
        /// </summary>
        public class Choices
        {
            /// <summary>Step 1. False is "nothing in particular" - the Case 1 trap.</summary>
            public bool HasGoal;

            /// <summary>Step 2. How many of the cast are in play: 3, 4 or 6.</summary>
            public int CastSize = 4;

            /// <summary>Step 3. The three clue ids planted.</summary>
            public List<string> ClueIds;

            /// <summary>Who the player has decided did it.</summary>
            public string CulpritId;

            /// <summary>Step 4. A planted clue called a lie, or null for none.</summary>
            public string HerringClueId;

            /// <summary>Step 4. Whether the thing that exposes the lie is planted too.</summary>
            public bool PlantProof;

            /// <summary>Step 5. 1, or 3 rounds.</summary>
            public int Rounds = 1;

            /// <summary>
            /// Step 5. How many of the planted clues are earned in the earlier
            /// rounds rather than found in the room. Ignored when Rounds is 1.
            /// </summary>
            public int EarnedClues;
        }

        /// <summary>
        /// Builds the case. The result is throwaway: validate it, show it, drop it.
        /// </summary>
        public static CaseDefinition Assemble(CaseDefinition box, Choices c, string proofClueId)
        {
            var built = ScriptableObject.CreateInstance<CaseDefinition>();
            built.caseId = box.caseId;
            built.title = box.title;
            built.teaches = box.teaches;
            built.hintLadder = box.hintLadder;
            built.secondsBeforeHintOffered = box.secondsBeforeHintOffered;

            // Who is actually in this puzzle. Needed before the clues, because
            // a clue's eliminations have to be trimmed to the cast.
            var template = (DeductionPuzzle)box.puzzle;
            Suspect[] cast = template.suspects
                .Take(Mathf.Clamp(c.CastSize, 1, template.suspects.Length)).ToArray();
            var castIds = new HashSet<string>(cast.Select(s => s.suspectId));

            // ---- the clues the player planted, cloned ----
            var clues = new List<Clue>();
            foreach (string id in c.ClueIds ?? new List<string>())
            {
                Clue source = box.clues.FirstOrDefault(x => x != null && x.clueId == id);
                if (source == null) continue;

                Clue copy = Object.Instantiate(source);

                // Drop eliminations naming people who are not in this cast.
                //
                // If the player says three suspects, a clue that clears the
                // Cook clears nobody relevant - it is still a true thing about
                // the world, it just has no work to do here. Without this the
                // deduction reports "eliminates 'cook', which is not a suspect
                // here", which is a rule for catching a mistyped name, not a
                // lesson, and it would arrive in Aha's mouth as gibberish. It
                // also made the whole three-suspect option unwinnable.
                copy.eliminates = (copy.eliminates ?? new string[0])
                    .Where(castIds.Contains).ToArray();

                clues.Add(copy);
            }

            // A clue called a lie needs the thing that exposes it, or it is
            // not a red herring. Leaving PlantProof false is the Case 4 trap,
            // and the validator says so in those words.
            if (!string.IsNullOrEmpty(c.HerringClueId))
            {
                Clue herring = clues.FirstOrDefault(x => x.clueId == c.HerringClueId);
                if (herring != null)
                {
                    herring.discreditedBy = proofClueId;
                    if (c.PlantProof)
                    {
                        Clue proof = box.clues.FirstOrDefault(x => x != null &&
                                                                  x.clueId == proofClueId);
                        if (proof != null) clues.Add(Object.Instantiate(proof));
                    }
                }
            }

            // ---- rounds ----
            // Three rounds means some of the planted clues are EARNED by
            // solving the earlier ones rather than found lying about. That is
            // Case 5's machinery exactly, and it is what the curve rule reads:
            // strip the earned clues and the last round must fall apart.
            //
            // Earning one clue is not enough with this tray. Every valid set
            // covers each wrong suspect exactly twice, so removing one clue
            // leaves them at one - thin, but still a single answer, so the
            // rule fires. Earning two leaves a single clue, which cannot name
            // anybody, and the curve holds. The middle option is a trap, and
            // it is a trap the player can reason their way out of.
            var earned = new List<Clue>();
            if (c.Rounds > 1)
                earned = clues.Where(x => x.clueId != proofClueId)
                              .Take(Mathf.Clamp(c.EarnedClues, 0, clues.Count))
                              .ToList();

            foreach (Clue e in earned) e.awardedOnSolve = true;
            built.clues = clues.ToArray();

            // ---- the puzzle itself ----
            var final = Object.Instantiate(template);
            final.suspects = cast;

            // No goal means no answer to find, which is exactly what Case 1
            // was about.
            //
            // Modelled by emptying the cast, not by blanking the culprit. A
            // puzzle with suspects but no named answer is a puzzle with a
            // TYPO - the validator rightly reports that the clues point at
            // someone the author did not name, which is a different mistake
            // and gets a different sentence out of Aha. "Nothing in
            // particular" is not a mis-set field; it is a room with no
            // question in it, and the honest way to say that is to have
            // nobody to accuse.
            final.correctSuspectId = c.HasGoal ? c.CulpritId : string.Empty;
            if (!c.HasGoal) final.suspects = System.Array.Empty<Suspect>();

            if (c.Rounds <= 1 || earned.Count == 0)
            {
                built.puzzle = final;
                return built;
            }

            // The earlier rounds are Aha's own, and they exist to hand over
            // what the player decided to make the solver earn.
            var warmUp = Object.Instantiate(template);
            warmUp.suspects = final.suspects;
            warmUp.correctSuspectId = final.correctSuspectId;
            warmUp.grantsClueIds = earned.Select(e => e.clueId).ToArray();

            built.rounds = new PuzzleDefinition[] { warmUp, final };
            built.puzzle = null;
            return built;
        }
    }
}
