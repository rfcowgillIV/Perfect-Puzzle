using System.Collections.Generic;
using System.Linq;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Turns what the validator found into something Professor Aha would say.
    ///
    /// This is the join the whole finale rests on. The validator's messages
    /// are written for whoever is building the game - they name fields, they
    /// say "correctSuspectId", they are precise and they are not dialogue.
    /// Aha has to say the same thing to a player who has never seen the
    /// inside of this project, without softening it into uselessness.
    ///
    /// Two rules held throughout:
    ///
    /// He says WHAT is wrong and never WHAT TO DO. That is the same rule every
    /// hint ladder in the game follows, and it is the only reason the moment
    /// where it finally validates belongs to the player rather than to him.
    ///
    /// He reports ONE problem at a time, worst first. A list of six faults is
    /// a compiler. One fault, in a sentence, is a teacher - and the player
    /// fixes it, comes back, and gets the next one, which is what learning
    /// five things in sequence actually feels like.
    /// </summary>
    public static class AhaVoice
    {
        /// <summary>
        /// What Aha says about a validation result. An empty list is the aha.
        /// </summary>
        public static string Judge(IReadOnlyList<string> problems)
        {
            if (problems == null || problems.Count == 0) return Solved;

            // Worst first. The order is the order the game taught them, which
            // is also, not by accident, the order they have to be fixed in:
            // there is no point discussing a red herring in a puzzle that has
            // no answer yet.
            string p = Worst(problems);

            if (p.StartsWith("Unsolvable"))
                return "\"Nobody.\" He turns the paper round and pushes it back. \"You have " +
                       "ruled out every single person, including whoever did it. Somewhere in " +
                       "there you have accused your own culprit.\"";

            if (p.StartsWith("Ambiguous"))
                return "\"" + Capital(Survivors(p)) + " still fit.\" Aha taps the list twice. \"Which of " +
                       "them did you mean? Because the solver cannot ask you.\"";

            if (p.Contains("ruled out by only"))
                return "\"This one\" - he underlines a name - \"you have ruled out exactly " +
                       "once. So a solver who misses that single clue is stuck forever and will " +
                       "never know why. Once is luck. Twice is a case.\"";

            if (p.Contains("Red herring") && p.Contains("not a clue in this case"))
                return "\"Ah.\" He looks almost disappointed. \"You have planted a lie and left " +
                       "nothing in the room that undoes it. That is not a red herring. That is " +
                       "just a lie, and they will never forgive you for it.\"";

            if (p.Contains("discredits red herring"))
                return "\"The thing that undoes your lie is optional,\" says Aha. \"So a solver " +
                       "can finish without ever finding it, still believing the lie. You have " +
                       "lied to them and let them leave.\"";

            if (p.Contains("do not build on each other"))
                return "\"Three rounds.\" He counts them off. \"And your last one can be solved " +
                       "without either of the first two. That is not a curve, it is three " +
                       "puzzles sharing a room. Make the last thing NEED the first thing.\"";

            if (p.Contains("at least two suspects") || p.Contains("no suspects") ||
                p.Contains("No puzzle"))
                return "\"There is nothing here to find out,\" Aha says, not unkindly. \"A room " +
                       "to look at is not a puzzle. What do they WANT?\"";

            // Anything the validator can say that has not been given a voice.
            // Shown rather than swallowed: a problem the player cannot see is
            // a puzzle that will not validate for no visible reason, and that
            // is a worse experience than an inelegant sentence.
            return "Aha frowns at the page. \"Something is wrong here that I do not have a " +
                   "tidy word for.\"\n\n<" + p + ">";
        }

        /// <summary>
        /// The part of a line there is a recording of. Two of them have
        /// something in them that is only known while the game runs: the names
        /// of whoever is left, and a problem nobody has written a line for.
        /// </summary>
        public static string Spoken(string shown)
        {
            if (string.IsNullOrEmpty(shown)) return shown;
            int names = shown.IndexOf("still fit.\" Aha", System.StringComparison.Ordinal);
            if (names > 0) return shown.Substring(names);
            int raw = shown.IndexOf("word for.\"\n\n<", System.StringComparison.Ordinal);
            return raw > 0 ? shown.Substring(0, raw + "word for.\"\n\n<".Length) : shown;
        }

        /// <summary>What he says when Validate() comes back empty.</summary>
        public const string Solved =
            "\"...Huh.\"\n\nAha sits back. He reads it again, more slowly, the way you check a " +
            "step you expected to fail.\n\n\"Yes. That's a puzzle.\"";

        private static readonly string[] Order =
        {
            // "at least two suspects" leads: a room with no question in it is
            // the most basic thing that can be wrong, and nothing else Aha
            // could say about such a puzzle would mean anything yet.
            "at least two suspects", "Unsolvable", "Ambiguous", "ruled out by only",
            "Red herring", "discredits red herring", "do not build on each other",
        };

        private static string Worst(IReadOnlyList<string> problems)
        {
            foreach (string key in Order)
            {
                string hit = problems.FirstOrDefault(x => x.StartsWith(key) || x.Contains(key));
                if (hit != null) return hit;
            }
            return problems[0];
        }

        /// <summary>
        /// Pulls the names out of "Ambiguous: 3 suspects survive all clues
        /// (porter, verger, student). ..." so he can say them back.
        ///
        /// Falls back to a vaguer sentence rather than printing the raw
        /// message if the format ever changes, because Aha saying something
        /// slightly woolly is survivable and Aha reading out a parse failure
        /// is not.
        /// </summary>
        private static string Survivors(string problem)
        {
            int open = problem.IndexOf('(');
            int close = problem.IndexOf(')');
            if (open < 0 || close <= open) return "Several of them";

            string[] names = problem.Substring(open + 1, close - open - 1)
                                    .Split(',').Select(n => n.Trim()).ToArray();
            if (names.Length == 0) return "Several of them";
            if (names.Length == 1) return Title(names[0]);
            return string.Join(", ", names.Take(names.Length - 1).Select(Title)) +
                   " and " + Title(names.Last());
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string Title(string id) =>
            string.IsNullOrEmpty(id) ? id : "the " + id;
    }
}
