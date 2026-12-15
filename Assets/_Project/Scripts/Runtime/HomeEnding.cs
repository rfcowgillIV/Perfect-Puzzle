using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The last scene. The detective comes home and gives the puzzle away.
    ///
    /// Structurally this is the simplest thing in the project - an ordered
    /// list of beats and a Continue button - and that is deliberate. Every
    /// other scene asks the player to do something. This one asks them to
    /// watch, because the doing is finished: the puzzle in the partner's
    /// hands is the one the player built in Case 6, and the only thing left
    /// is to find out whether it lands.
    ///
    /// Two rules the beats follow.
    ///
    /// The detective never speaks. He has not spoken for six cases - every
    /// line he has "said" has been narration of what he noticed - and giving
    /// him dialogue in the last five minutes would make him a different
    /// person at the exact moment the player is supposed to feel closest to
    /// him. So the partner talks and the detective is described.
    ///
    /// The partner gets it WRONG first, and then catches himself. That is not
    /// decoration: it is the player watching their own puzzle work from the
    /// outside. A puzzle that is solved correctly on the first read is a
    /// puzzle that proves nothing.
    ///
    /// Which decisions he is working from are the player's, so the beats that
    /// depend on them are built rather than written down - see BuildBeats. He
    /// names somebody from the cast who did not do it, and what he catches is
    /// the lie if there is one and the care if there is not.
    /// </summary>
    public class HomeEnding : StoryBeats
    {
        protected override (string body, string button)[] Beats => _beats ??= BuildBeats();

        protected override void Finish() => GameFlow.GoToEpilogue();

        private (string body, string button)[] _beats;

        /// <summary>
        /// Built rather than declared, because two of the beats depend on the
        /// puzzle the player actually made. When Case 6 has not been played in
        /// this session - the address bar can open this scene on its own - the
        /// original wording stands, which reads perfectly well and is the
        /// puzzle most players will have built anyway.
        /// </summary>
        private (string body, string button)[] BuildBeats()
        {
            // Beat five names somebody who did not do it, and the name is
            // RECORDED: brandon_05, brandon_06 and n_end_5 are takes of this
            // line saying "The porter". Freddie's voice in this scene is worth
            // more than variety, so the recorded wording stands whenever it is
            // still true - which is three times in four - and a name is
            // substituted only when the Porter is the answer, the one case
            // where the recording would have him talk himself out of being
            // right. That beat then plays the blips, which is the smaller loss.
            bool porterWillDo = !BuiltPuzzle.CulpritIs("The porter");

            // Unknown falls back to the lie, because that is what this scene
            // has always said and it is the richer of the two beats.
            bool lie = !BuiltPuzzle.Known || BuiltPuzzle.HasLie;

            // He stops being charmed and starts being good at it. With a lie
            // that is him catching the lie. Without one, it is him catching
            // the care: every suspect in a puzzle Aha passed is ruled out at
            // least twice, because ruling one out exactly once is the fault he
            // rejects. So the player cannot have done it by accident, and the
            // partner - who knows them - would be the one to notice.
            string catchesIt = lie
                ? "\"That's not true, is it,\" he says - not asking you, asking the paper. " +
                  "\"That one is a lie, and you've left me the thing that proves it.\"\n\n" +
                  "He taps it. He has it."
                : "\"No,\" he says - not to you, to the paper. \"No. You've ruled him out " +
                  "twice over.\"\n\n" +
                  "He goes still for a second, the way you do when you realise a thing was " +
                  "left for you.\n\n" +
                  "Then he taps it. He has it.";

            return new (string body, string button)[]
            {
                // "this morning" is literal now: the prologue is this same room,
                // and the player walked out of it. The two pulled-out chairs are
                // the only thing in the room that changed while they were gone.
                ("He has been at the table since you left.\n\n" +
                 "There is a cleared space in front of him, which there was not this morning, " +
                 "and two chairs pulled out, which there has not been for a while.",
                 "Sit down"),

                ("\"You've been somewhere,\" he says, without looking up from what he is " +
                 "doing.\n\n" +
                 "You put it on the table between you.",
                 "Wait"),

                ("He reads it twice. The second time is slower.\n\n" +
                 "\"Oh,\" he says. \"That's a nice one.\"",
                 "Say nothing"),

                ("He does not look up for a long time.\n\n" +
                 "The fire gets quieter. Somewhere behind you the clock does the thing it does.",
                 "Wait"),

                // Written out twice rather than composed, so that the common
                // path is one unbroken run of literals. The voice table is
                // built by reading the strings in these files, and a name
                // spliced in from a variable is a line it can no longer find.
                (porterWillDo
                     ? "\"The porter,\" he says.\n\n" +
                       "Then, almost immediately, in a different voice: \"...no. No, hang on.\"\n\n" +
                       "He goes back to the top. You watch him find the thing you left there for him to " +
                       "find."
                     : "\"" + BuiltPuzzle.WrongGuessName + ",\" he says.\n\n" +
                       "Then, almost immediately, in a different voice: \"...no. No, hang on.\"\n\n" +
                       "He goes back to the top. You watch him find the thing you left there for him to " +
                       "find.",
                 "Watch"),

                (catchesIt, "Wait"),

                // The last beat. It mirrors Professor Aha's "...Huh." on purpose:
                // the expert's verdict and this one are the same sound, and the
                // whole game has been arguing that only one of them was ever the
                // point.
                ("He sits back the way the professor did.\n\n" +
                 "Then he looks up, and he is not looking at the puzzle any more.\n\n" +
                 "\"You made this.\"\n\n" +
                 "It is not a question. He has known since the second clue - the one that was " +
                 "only ever going to be funny to him.\n\n" +
                 "\"...Have you got another one?\"",
                 "The end"),
            };
        }

    }
}
