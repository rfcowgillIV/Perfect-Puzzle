namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// What somebody says when they are asked too early, each in their own way.
    ///
    /// They all used to wait with their arms folded and say the same sentence,
    /// which is a message box with a face on it. The number matters and stays:
    /// it is the only thing on the screen that says how much is left to find.
    ///
    /// {0} is that number, as a word, because it is said out loud.
    /// </summary>
    public static class TooSoon
    {
        private static readonly string[] Words = { "No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight" };

        public static string Line(string who, int left)
        {
            (string last, string more) = For(who);
            return left == 1 ? last : string.Format(more, left < Words.Length ? Words[left] : left.ToString());
        }

        private static (string last, string more) For(string who) => who switch
        {
            "Gola Goalsworth" => ("One more! There's one more thing in here you haven't looked at! Go on!",
                                  "{0} things you haven't looked at yet! You can't score from the changing room!"),
            "Captain Constraint" => ("One thing left, lad. Look lively.",
                                     "{0} things not looked at, lad. An inspection means all of it."),
            "Clue-ette" => ("You've missed one. I'm not going to say which. But it's bothering me.",
                            "{0} things you haven't looked at. I've been keeping a list."),
            "Madame Misdirection (in the mirror)" => ("One more, darling. You walked right past it.",
                                                      "{0} things you haven't looked at, darling, and you come to me?"),
            "Dial" => ("One left. You'll want it.",
                       "{0} left to look at. Read the dial before you turn it."),
            _ => ("There's one more thing here you haven't looked at.",
                  "{0} things still to look at.")
        };
    }
}
