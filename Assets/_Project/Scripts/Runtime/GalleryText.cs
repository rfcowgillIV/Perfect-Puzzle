using System.Linq;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// How it was made, by the person who made it.
    ///
    /// Every word of a story here is said in Freddie's voice, so every word of
    /// it has to be true and he has to have agreed to it. The dates are out of
    /// the log and the pictures are of builds that were on the web that day:
    /// see Tools/gen_gallery.py.
    /// </summary>
    public static class GalleryText
    {
        public sealed class Picture
        {
            public string Key, Name, Then, Now, Story;
        }

        private static Picture P(string key, string name, string then, string now, string story) =>
            new Picture { Key = key, Name = name, Then = then, Now = now, Story = story };

        /// <summary>Clockwise from the door, which is how they hang: HUNG in gen_house_kit.py.</summary>
        public static readonly Picture[] Pictures =
        {
            P("door", "The Front Door", "November 30", "December 24",
              "Two people made of squares, and a button. That was the way in. I asked for a start screen that was shots of a mansion, and for the whole house to open up like a diorama when you press play. So now it does."),
            P("study", "The Study", "November 30", "December 24",
              "The first room you could walk around in. The walls came out white, and the furniture was a free set of parts, standing about like cardboard. It had everything a study needs, and nobody lived there. Most of December went on that second part."),
            P("sheet", "The Ones That Didn't Work", "What I was sent", "What went in",
              "I tried a picture generator for the cast, and got these. They're lovely. They also aren't really made of squares, so they'd never have belonged in a room that was. They stayed out, and everybody got drawn again. Saying no to something nice is most of the job."),
            P("cast", "Everybody", "December 15", "December 24",
              "Same eight people, same two dogs, all standing in the same places. They went from sixteen squares tall to forty. Gola used to have a red cap, blue pants and a mustache, and as soon as you could see him properly, he was somebody else's plumber. So he grew a beard."),
            P("lamps", "The Lamps", "December 19", "December 24",
              "Every lamp in this game had been told to glow since the start of December. Not one of them did. There was a blank in the settings where the glow should have been, and nothing ever complained. We found it on the twenty-second, and redrew everything they shine on. If it looks finished, check it anyway."),
            P("rug", "The Rug", "What you saw", "What he felt",
              "There's nothing wrong with this rug. Now slide it across. That's what was standing on it. Nine posts nobody could see, and twelve more in another room. The game thought they were furniture, because it was called a rug and not a floor."),
            P("phone", "My Phone", "December 18", "December 24",
              "This is my phone, with the question running off the side of it. I'd play it, get annoyed, take a picture, and write down why. This one came with a very long list. Same question, same size of screen, six days later."),
            P("dogs", "Ollie and Rufus", "December 19", "December 24",
              "They used to stand by the fire. That was all they did. I wanted to be able to pet them. Then I wanted zoomies, and naps, and the two of them getting along. You don't need any of it to win. That's not what they're for."),
            P("voices", "The Voices", "A bip every three letters", "The same line, said",
              "Everybody used to go bip. This is the Captain, saying one line, before and after. I recorded sixty-one lines, doing all the voices myself, and a computer learned the rest from those. So if you've ever argued with anybody in this house, that was me."),
        };

        public const string Hint = "Slide it across.";

        public static readonly (string text, string button)[] ComeIn =
        {
            ("A long red room, with a picture on every bit of wall. Each of them is half of one thing and half of another.", "Look closer"),
            ("\"This is how it got made,\" says Freddie. \"I designed it, and directed it, and played it until it broke. Claude wrote the code. Start by the door, and go around.\"", "Go around")
        };

        public static string Freddie(int said) => (said % 3) switch
        {
            0 => "\"It took a month,\" says Freddie. \"The first line in the log is the day before Thanksgiving. I'm glad I kept the ugly ones.\"",
            1 => "\"The trick isn't getting it to make things,\" says Freddie. \"It's looking at what it made, and saying no, and saying why.\"",
            _ => "\"That one's empty on purpose,\" says Freddie, looking at the last frame. \"I'm not finished.\""
        };

        public static string Idle(int seen)
        {
            string[] left = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight" };
            int n = Pictures.Length - seen;
            return seen == 0 ? "Start by the door, and go around." : n == 0 ? "" : $"{left[n]} more to see.";
        }

        public static int Find(string key) => key != null && key.StartsWith("pic_") ? System.Array.FindIndex(Pictures, p => "pic_" + p.Key == key) : -1;
    }
}
