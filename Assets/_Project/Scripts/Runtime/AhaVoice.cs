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
            // A puzzle in three rounds has every round checked, and says which one
            // in front. Nothing below was listening for that, so nearly half of
            // what a player could show him came back as "<Round 1: Ambiguous...>".
            // Brandon found it, on Dec 26.
            string p = Worst(problems.Select(Plain).ToList());

            if (p.StartsWith("Unsolvable"))
                return "\"Nobody.\" He turns the paper round and pushes it back. \"You have " +
                       "ruled out every single person, including whoever did it. Somewhere in " +
                       "there you have accused your own culprit.\"";

            if (p.StartsWith("Ambiguous"))
                return "\"" + Capital(Survivors(p)) + " still fit.\" Aha taps the list twice. \"Which of " +
                       "them did you mean? Because the solver cannot ask you.\"";

            if (p.Contains("but the clues point"))
            {
                string[] who = p.Split('\'');
                return OtherPerson + (who.Length > 3 ? "\n\nYou said it was the " + who[1] + ". The clues say it was the " + who[3] + "." : "");
            }

            if (p.Contains("do not bite") || p.Contains("eliminates nobody"))
                return "\"I believed every word of your lie,\" says Aha, \"and I still got the right " +
                       "answer. A lie has to lead me away from the truth. This one just stands there.\"";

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
            // Said in the log and never on the page. There should be none:
            // Tools/check_aha shows him every puzzle it is possible to build.
            UnityEngine.Debug.LogWarning("Aha has no words for: " + p);
            return NoWord;
        }

        private const string OtherPerson =
            "\"You tell me it was one person.\" He turns the page round. \"Your clues clear that " +
            "person, and point at somebody else. The clues do not take orders from you.\"";

        private const string NoWord =
            "Aha frowns at the page. \"Something is wrong here that I do not have a tidy word for.\"";

        private static string Plain(string problem) =>
            System.Text.RegularExpressions.Regex.Replace(problem, @"^Round \d+: ", "");

        /// <summary>
        /// The part of a line there is a recording of. Two of them have
        /// something in them that is only known while the game runs: the names
        /// of whoever is left, and who it was against who the clues say it was.
        /// </summary>
        public static string Spoken(string shown)
        {
            if (string.IsNullOrEmpty(shown)) return shown;
            int names = shown.IndexOf("still fit.\" Aha", System.StringComparison.Ordinal);
            if (names > 0) return shown.Substring(names);
            return shown.StartsWith(OtherPerson, System.StringComparison.Ordinal) ? OtherPerson : shown;
        }

        /// <summary>The same fault in a few words, to have in front of you while you put it right.</summary>
        public static string InShort(IReadOnlyList<string> problems)
        {
            if (problems == null || problems.Count == 0) return "";
            string p = Worst(problems.Select(Plain).ToList());
            if (p.StartsWith("Unsolvable")) return "the clues rule out everybody, even whoever did it.";
            if (p.StartsWith("Ambiguous")) return Survivors(p) + " could all still have done it.";
            if (p.Contains("but the clues point")) return "the clues point at somebody else.";
            if (p.Contains("ruled out by only")) return "somebody is only ruled out once.";
            if (p.Contains("not a clue in this case")) return "nothing in the room shows that the lie is a lie.";
            if (p.Contains("do not build on each other")) return "the last round doesn't need the others.";
            if (p.Contains("at least two suspects")) return "there was nothing to find out.";
            if (p.Contains("do not bite") || p.Contains("eliminates nobody")) return "the lie doesn't fool anybody.";
            return "something about it doesn't hold.";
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
            "but the clues point", "do not bite",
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
