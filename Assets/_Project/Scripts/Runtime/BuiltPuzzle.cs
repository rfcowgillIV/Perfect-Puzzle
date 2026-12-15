using System.Linq;
using PerfectPuzzle.Cases;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The puzzle the player built in Case 6, carried into the last scene.
    ///
    /// The ending's own comments say the partner "falls for the red herring,
    /// and then catches himself", and that "the red herring was a decision
    /// they made in Case 6". It then read none of that: the beats named a
    /// fixed suspect and asserted a lie the player may well have chosen not to
    /// tell. Choose "No lie. Everything in the room is true." - which is legal,
    /// and sound, and which Professor Aha will happily pass - and the last
    /// scene of the game describes a puzzle you did not build.
    ///
    /// That is worth more care than an ordinary bug, because this is the one
    /// scene the whole game walks towards and the only one whose job is to
    /// land emotionally.
    ///
    /// Static, because it outlives the scene that fills it and nothing else
    /// wants to own it. Unset is a legitimate state - the address-bar jump can
    /// open the home scene on its own - and the ending has words for that.
    /// </summary>
    public static class BuiltPuzzle
    {
        /// <summary>False until Case 6 has actually been finished this session.</summary>
        public static bool Known { get; private set; }

        /// <summary>Who the player decided did it.</summary>
        public static string CulpritName { get; private set; }

        /// <summary>
        /// Somebody in the cast who did not do it. The partner says this name
        /// first, is wrong, and catches himself - a beat that only works if the
        /// name is not the answer. Naming the Porter every time meant that a
        /// player who chose the Porter watched him talk himself out of being
        /// right.
        /// </summary>
        public static string WrongGuessName { get; private set; }

        /// <summary>Whether one of the planted clues was called a lie.</summary>
        public static bool HasLie { get; private set; }

        /// <summary>
        /// Whether the player's culprit is the person this name refers to.
        /// Used to keep a recorded line whenever it is still true.
        /// </summary>
        public static bool CulpritIs(string name)
        {
            return Known
                   && !string.IsNullOrEmpty(name)
                   && string.Equals(CulpritName, name, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Called when Aha passes the puzzle, which is the only way to the
        /// ending. Anything missing leaves this unknown rather than half
        /// filled in: the ending would rather use its own words than a blank.
        /// </summary>
        public static void Remember(Suspect[] cast, string culpritId, bool hasLie)
        {
            Known = false;
            CulpritName = null;
            WrongGuessName = null;
            HasLie = hasLie;

            if (cast == null || string.IsNullOrEmpty(culpritId)) return;

            Suspect culprit = cast.FirstOrDefault(s => s != null && s.suspectId == culpritId);
            Suspect wrong = cast.FirstOrDefault(s => s != null && s.suspectId != culpritId);

            // A cast of one has no wrong answer to offer, so there is no beat
            // to build and the written fallback is the better outcome.
            if (culprit == null || wrong == null) return;
            if (string.IsNullOrEmpty(culprit.displayName)) return;
            if (string.IsNullOrEmpty(wrong.displayName)) return;

            CulpritName = culprit.displayName;
            WrongGuessName = wrong.displayName;
            Known = true;
        }
    }
}
