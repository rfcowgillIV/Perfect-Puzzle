using UnityEngine;
using UnityEngine.SceneManagement;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The morning the case starts. Same room as the ending, on purpose.
    ///
    /// The game could have opened on a card of text over the title art, and
    /// that was the plan. It opens here instead because the ending already
    /// happens in this room, and a story that leaves from the place it comes
    /// back to is doing work that no amount of exposition does: the last
    /// scene's "there is a cleared space in front of him, which there was not
    /// this morning" stops being a nice line and becomes something the player
    /// can check, because they were standing here this morning.
    ///
    /// It also sets the stake without stating it. Nothing in the prologue
    /// says "this is for him" - it shows a man finishing a puzzle, being
    /// politely unmoved by it, and a detective deciding to do something about
    /// that. The player works out the rest.
    ///
    /// Opens immediately rather than waiting to be talked to: this is the
    /// first thing anyone sees, and a room with no prompt and no instruction
    /// is a room people stand still in.
    /// </summary>
    public class Prologue : StoryBeats
    {
        protected override bool WaitForTalk => false;

        protected override (string body, string button)[] Beats => _beats;

        protected override void Finish() => SceneManager.LoadScene(GameFlow.CaseScenes[0]);

        private readonly (string body, string button)[] _beats =
        {
            ("Your husband has been at that table since breakfast.\n\n" +
             "Whatever it is, it came in a box, and the box is already on the floor.",
             "Watch him"),

            ("He turns the last piece over twice before he puts it in. Then he sits back and " +
             "looks at the whole thing for a while.\n\n" +
             "\"Hm,\" he says. \"That was alright.\"",
             "\"Alright?\""),

            ("\"It was fine! It was perfectly fine.\" He is already sliding it apart. \"You " +
             "always know who did it by the second page. There's never anything you have to " +
             "work for.\"\n\n" +
             "He says it the way you say a thing you have said before.",
             "Think about that"),

            ("Work has been slow. Nobody has brought you a case in three weeks, and the one " +
             "before that was a missing cat that had not gone anywhere.\n\n" +
             "So you take one of your own.",
             "Take the case"),

            // The brief, in the player's own file. It is also the game's
            // table of contents: five of the six cases are one of these.
            ("THE CASE OF THE PERFECT PUZZLE\n\n" +
             "Client: me.\n" +
             "Fee: none.\n" +
             "Question: what is a good puzzle actually made of?\n\n" +
             "You know people who would know. You should go and ask them.",
             "Close the door quietly"),
        };
    }
}
