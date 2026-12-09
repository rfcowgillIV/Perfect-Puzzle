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
    /// The partner solves it WRONG first. He falls for the red herring, and
    /// then catches himself. That is not decoration: it is the player
    /// watching their own puzzle work from the outside, and the red herring
    /// was a decision they made in Case 6. A puzzle that is solved correctly
    /// on the first read is a puzzle that proves nothing.
    /// </summary>
    public class HomeEnding : StoryBeats
    {
        protected override (string body, string button)[] Beats => _beats;

        protected override void Finish() => GameFlow.GoToEpilogue();

        /// <summary>One screen of the ending: what it says, and what the button says.</summary>
        private readonly (string body, string button)[] _beats =
        {
            // "this morning" is literal now: the prologue is this same room,
            // and the player walked out of it. The two pulled-out chairs are
            // the only thing in the room that changed while they were gone.
            ("He has been at the table since you left.\n\n" +
             "There is a cleared space in front of him, which there was not this morning, and " +
             "two chairs pulled out, which there has not been for a while.",
             "Sit down"),

            ("\"You've been somewhere,\" he says, without looking up from what he is doing.\n\n" +
             "You put it on the table between you.",
             "Wait"),

            ("He reads it twice. The second time is slower.\n\n" +
             "\"Oh,\" he says. \"That's a nice one.\"",
             "Say nothing"),

            ("He does not look up for a long time.\n\n" +
             "The fire gets quieter. Somewhere behind you the clock does the thing it does.",
             "Wait"),

            ("\"The porter,\" he says.\n\n" +
             "Then, almost immediately, in a different voice: \"...no. No, hang on.\"\n\n" +
             "He goes back to the top. You watch him find the thing you left there for him to " +
             "find.",
             "Watch"),

            ("\"That's not true, is it,\" he says - not asking you, asking the paper. \"That one " +
             "is a lie, and you've left me the thing that proves it.\"\n\n" +
             "He taps it. He has it.",
             "Wait"),

            // The last beat. It mirrors Professor Aha's "...Huh." on purpose:
            // the expert's verdict and this one are the same sound, and the
            // whole game has been arguing that only one of them was ever the
            // point.
            ("He sits back the way the professor did.\n\n" +
             "Then he looks up, and he is not looking at the puzzle any more.\n\n" +
             "\"You made this.\"\n\n" +
             "It is not a question. He has known since the second clue - the one that was only " +
             "ever going to be funny to him.\n\n" +
             "\"...Have you got another one?\"",
             "The end"),
        };

    }
}
