using System.Collections.Generic;
using static PerfectPuzzle.Runtime.House;
using static PerfectPuzzle.Runtime.HouseText;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The Case of Nine O'Clock. Everything anybody says on New Year's Eve, and
    /// everything there is to look at out there.
    ///
    /// The clock on the front of the house has said nine since the first time
    /// anybody saw the title screen. This is why.
    ///
    /// It is a proper puzzle, so it has all five in it. A goal: who stopped the
    /// clock. Rules: the needle only ever points away from the light. Clues:
    /// see Woods.Clue. One lie, and a signpost that has had an apology written
    /// on it. And the hard one comes last.
    ///
    /// "You" is Brandon.
    /// </summary>
    public static class WoodsText
    {
        /// <summary>
        /// What was happening at nine o'clock, in Freddie's words, at the top
        /// of the tower. This one is made up. If there is a real evening, it
        /// goes here, and only here.
        /// </summary>
        public const string NineOClock =
            "\"You'd just finished the last one,\" says Freddie. \"You put it down, and you looked at me, and you said, have you got another one?\n\nAnd I looked up, and it was nine o'clock.\"";

        // ------------------------------------------------------------ things to look at

        private static Thing T(string key, string name, float x, float z, float y, string look, float seenX = float.NaN, float seenZ = float.NaN, string verb = "Look at", float tapReach = 0f) =>
            new Thing { TapReach = tapReach, Key = key, Name = name, X = x, Z = z, Y = y, Look = look, SeenX = float.IsNaN(seenX) ? x : seenX, SeenZ = float.IsNaN(seenZ) ? z : seenZ, Verb = verb };

        public static IReadOnlyList<Thing> ThingsIn(Place p) => p switch { Place.Eve => Eve, Place.Woods => Woodland, Place.Ring => Ring, _ => Clock };

        private static readonly Thing[] Eve =
        {
            T("house", "the house", 9.75f, 5.2f, 1.7f, "Every light in it is on. And over the front doors, the clock, saying nine.\n\nYou check your phone. It's twenty past eleven.", seenX: 10.4f),
            T("snowman", "the snowman", 2.1f, 5.0f, 1.2f, "He's had a good week. The hat has slipped down over one eye, and he's carrying it off.", seenZ: 5.7f),
            T("pond", "the pond", 6.4f, 3.45f, 0.05f, "Two sets of marks in the ice, going round. You remember it being more elegant than that.", seenX: 7.05f, seenZ: 4.75f),
            T("bench", "the bench", 8.85f, 6.1f, 0.55f, "The gap in the snow is two people wide now.", seenZ: 6.5f),
            T("sledge", "the sledge", 1.0f, 1.25f, 0.25f, "Just the ribbon left, and the label.\n\nYou turn it over. On the back he's written: THIS YEAR, THEN.", seenZ: 0.75f),
            T("kennel", "the kennel", 8.6f, 1.45f, 0.5f, "Still nobody's.", seenX: 9.15f, seenZ: 1.8f),
        };

        private static readonly Thing[] Woodland =
        {
            T("sign", "the signpost", 3.35f, 0.75f, 1.0f,
              "Two arms. The one on the right says FIRE, and the one on the left says BRIDGE.\n\nThe bridge is on your right. You can see it from here. Somebody has turned them round.\n\nUnderneath, in very small pencil, it says: sorry.", seenZ: 1.35f),
            T("frog", "the log", 1.30f, 0.50f, 0.45f, "A frog, on a log, in December.\n\nThat's three of them now. You're starting to think it might be one frog.", seenX: 1.0f, seenZ: 1.0f),
            T("family", "the snow people", 8.35f, 0.95f, 0.6f,
              "Two big ones, and two small ones with ears. One of the big ones has got his hat on, and the other one has got yours.\n\nWhoever made them stood the two big ones so close together that the snow has joined up.", seenZ: 1.5f),
            T("prints", "the footprints", 5.15f, 1.75f, 0.05f, "One pair of boots, going out and coming back. And two sets of paws, going round and round them the entire way.\n\nSo whoever it was had company, and the company was having a lovely time.", seenX: 5.5f, seenZ: 2.3f),
            T("brook", "the brook", 3.95f, 2.95f, 0.05f, "Frozen, near enough. The dogs have a look at it, and at each other, and decide to use the bridge.", seenZ: 3.75f),
            T("thread", "the handrail", 6.35f, 3.45f, 0.7f,
              "There's a bit of thread caught on a nail. In the dark you'd have said it was black.\n\nFreddie brings the lantern over, and it's purple.\n\nHe looks at it for slightly too long. \"Could be anybody's,\" he says.", seenX: 6.95f, seenZ: 3.6f),
            T("cog", "something shiny", 4.35f, 4.90f, 0.05f,
              "A small brass cog, lying in the snow all by itself.\n\n\"Aha,\" says Freddie. \"Well. That settles it. Dial.\"\n\nHe's never that quick.", seenZ: 5.05f),
            T("fire", "the fire", 2.25f, 5.15f, 0.4f, "It's a fire. You can hear the Captain from here, in your head. Rule four.", seenZ: 5.8f),
        };

        // The stones are a clock with somebody in the middle of it. Position is worked out in Tools/gen_woods_kit.py.
        public static readonly string[] Hours = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };

        /// <summary>Which hour, and in which order. He puts the kettle on; the one after nine; and midnight.</summary>
        public static readonly int[] Wanted = { 4, 10, 0 };

        private static Thing S(int hour, float x, float z, float y, float seenX, float seenZ) => T($"stone_{hour}", Hours[hour], x, z, y, "", seenX, seenZ, "Stand Freddie at", 30f);

        private static readonly Thing[] Ring =
        {
            T("needle", "the needle", 5.00f, 2.75f, 0.50f, "", seenZ: 3.20f),
            T("owl", "the owl", 2.75f, 6.10f, 1.45f, "An owl, on eleven. He looks at you, and then he looks at Freddie, and he doesn't look surprised.\n\nHe's seen that hat before.", seenX: 3.63f, seenZ: 5.45f),
            S(0, 5.00f, 5.20f, 0.90f, 5.00f, 5.80f), S(1, 6.04f, 4.95f, 0.70f, 6.38f, 5.47f), S(2, 6.80f, 4.28f, 0.60f, 7.38f, 4.57f), S(3, 7.09f, 3.35f, 0.70f, 7.75f, 3.35f),
            S(4, 6.80f, 2.42f, 0.45f, 7.38f, 2.13f), S(5, 6.04f, 1.75f, 0.30f, 6.38f, 1.23f), S(6, 5.00f, 1.50f, 0.30f, 5.00f, 0.90f), S(7, 3.96f, 1.75f, 0.30f, 3.63f, 1.23f),
            S(8, 3.20f, 2.42f, 0.45f, 2.62f, 2.13f), S(9, 2.91f, 3.35f, 0.70f, 2.25f, 3.35f), S(10, 3.20f, 4.28f, 0.60f, 2.62f, 4.57f), S(11, 3.96f, 4.95f, 0.65f, 3.63f, 5.47f),
        };

        private static readonly Thing[] Clock =
        {
            T("face", "the clock", 5.60f, 5.95f, 2.5f, "Nine o'clock, from behind, with the whole moon coming through it.\n\nThere's a card pinned to the wall in Dial's writing. It says: THERE IS NOTHING WRONG WITH IT.", seenX: 5.0f, seenZ: 7.2f),
            T("chairs", "the chairs", 5.35f, 3.85f, 0.7f, "Two chairs. One of them has been sat in a great deal.\n\nThe other one hasn't been sat in at all. It's got a cushion on it. It's the kind you like.", seenX: 4.85f, seenZ: 4.7f),
            T("mugs", "the mugs", 4.20f, 3.45f, 0.6f, "Two mugs. His is still warm.\n\nThe other one is upside down on the tray, the way you'd leave it if you were waiting for somebody.", seenZ: 4.0f),
            T("blanket", "the blanket", 6.45f, 3.55f, 0.1f, "Both dogs go straight to it, turn round twice, and lie down.\n\nThey've been here before.", seenX: 5.95f, seenZ: 4.05f),
            T("gears", "the works", 2.60f, 5.55f, 1.7f, "Every wheel in it has stopped. It isn't broken. There's a folded napkin tucked in between two of the teeth, so that it wouldn't hurt them.", seenX: 1.3f, seenZ: 6.5f),
            T("notebook", "the notebooks", 2.35f, 4.25f, 0.25f, "Four notebooks, all his. The top one has got a title on every single page, and the title is always the same.\n\nIt says ANOTHER ONE.", seenZ: 4.75f),
            T("pendulum", "the pendulum", 8.55f, 5.35f, 0.8f, "You give it a push. It goes over, and comes back, and has a think, and stops.", seenZ: 6.0f),
            T("winder", "the winder", 6.75f, 5.10f, 0.7f, "", seenX: 6.62f, seenZ: 5.55f),
        };

        /// <summary>The same things, once it's going.</summary>
        public static string Afterwards(string key) => key switch
        {
            "face" => "It's right. It's exactly right. You check.",
            "chairs" => "Two chairs. Both of them have been sat in.",
            "mugs" => "Two mugs. Both of them are warm.",
            "gears" => "All of it's going round. You can feel it through the floor.\n\nHe's kept the napkin.",
            "notebook" => "There's something new on the last page. It says:\n\nRULE SIX. It takes two.",
            "pendulum" => "Over, and back. It isn't going to stop for anybody.",
            "winder" => "Wound. It'll want doing again in a year.\n\nIt takes two.",
            _ => null
        };

        // ------------------------------------------------------------ setting out

        public const string NextYear = "One present left over, tied on so that it can't get away. The label says: NEXT YEAR.";
        public const string WaitForIt = NextYear + "\n\nYou look at Freddie. Freddie looks very hard at the snowman.";
        public const string NearEnough = "\"It's near enough,\" says Freddie.";
        public static readonly string[] OpenItOr = { "Open it anyway", "Next year, then" }, OpenItNow = { "Open it", "In a minute" };
        public const string StillOneLeft = "There's still one present left. It's out on the sledge.";
        /// <summary>He has come back in, or put it down and picked it up another day.</summary>
        public const string StillTonight = "The gate's still open.", StillOutThere = "Nobody has wound that clock yet. It's out past the garden.";
        /// <summary>On the title, instead of asking for another one.</summary>
        public const string OnePresentLeft = "There's one present left", CarryOn = "Carry on: New Year's Eve";

        public static readonly (string text, string button)[] TheLantern =
        {
            ("It's a lantern. A proper one, brass, with a handle.\n\nThere's a card tied to it.", "Read the card"),
            ("NEW YEAR'S EVE. LATE.\nWear a coat. Bring the dogs.\n\nHave you ever wondered why it's always nine o'clock?\n\nF.", "Now I am"),
        };

        public const string AfterTheLantern = "You've put the box back on the sledge. It looked wrong without it.";
        public const string GateBefore = "It goes out to the woods. That one's for another day.\n\nYou can practically hear him thinking about it.";

        public const string Title = "The Case of Nine O'Clock";

        public static readonly (string text, string button)[] TheNight =
        {
            ("It's late, and you're both in coats.\n\nFreddie has lit the lantern. The dogs have known since breakfast that something was going on.", null),
            ("\"Listen,\" says Freddie.\n\nYou listen. There isn't anything.\n\n\"Exactly,\" he says. \"There ought to be a clock.\"", null),
            ("You look back at the house. There it is over the front doors, saying nine, the way it has said nine every single time you've ever looked at it.", null),
            ("\"It's New Year's Eve,\" says Freddie. \"And if it never gets past nine, it never gets to midnight.\"\n\nThe dogs look at each other.", null),
            ("\"Somebody stopped it. I'll carry the light,\" he says. \"You do the detecting. It's your turn.\"", "Right, then"),
        };

        // ------------------------------------------------------------ the ring

        public const string Plate =
            "There's a brass plate on it, and somebody has polished it.\n\n" +
            "THREE HOURS, IN ORDER.\n\n" +
            "The one when the kettle goes on.\n" +
            "The one that never came.\n" +
            "The one that everybody's waiting for.\n\n" +
            "And underneath, much smaller:  I only ever point away from the light.";

        /// <summary>
        /// The one he is on, at the foot of the screen, for as long as he is on
        /// it. It used to be on the needle and nowhere else, and by the second
        /// one nobody can remember what the second one was.
        /// </summary>
        public static string Asking(int step) => step switch
        {
            0 => "The one when the kettle goes on.",
            1 => "The one that never came.",
            2 => "The one that everybody's waiting for.",
            _ => ""
        };

        public const string AskDial = "The one when the kettle goes on. Dial had a kettle.";

        public static readonly (string text, string button)[] FirstShadow =
        {
            ("Freddie goes and stands where you've put him, and holds the lantern up.\n\nThe needle's shadow swings right round behind it, all the way across the snow, like a hand.", "Oh, that's good"),
        };

        /// <summary>What it says on the glass when the shadow lands.</summary>
        public static string Pointing(int hour) => hour == 0 ? "Midnight" : char.ToUpperInvariant(Hours[hour][0]) + Hours[hour].Substring(1) + " o'clock";

        public static string Agreed(int step) => step switch
        {
            0 => "Kettle on. Somewhere underneath you, something goes click.",
            1 => "Ten. It's been nine for so long that you'd forgotten what came next.\n\nClick.",
            _ => null
        };

        public const string OnlyTheLight = "Watch the shadow, not Freddie.";

        public static readonly (string text, string button)[] TheKey =
        {
            ("Something very heavy changes its mind.\n\nA piece of the needle has slid out of the way, and behind it there's a hole, about as big as a hand.", "Put your hand in"),
            ("It's a key. It's as long as your forearm, and there's a label on it, in handwriting you'd know anywhere.\n\nIt says: PLEASE DON'T.\n\nYou turn it over. On the other side it says: (UNLESS IT'S YOU.)", "Take it"),
        };

        // ------------------------------------------------------------ the tower

        public static readonly (string text, string button)[] TheStairs =
        {
            ("The path comes out behind the house, at a very small door that you have never once noticed.\n\nBehind the door there are a hundred and twelve stairs. You carry Ollie for the last forty.", null),
            ("And there it is, from the back, with the moon coming through it.\n\nNine o'clock, the wrong way round.", null),
        };

        public static readonly (string text, string button)[] AtTheWinder =
        {
            ("There's a hole in the front of it, exactly the shape of the key.\n\n\"Go on, then,\" says Freddie. He hasn't moved.", null),
            ("\"Only,\" he says, \"don't you want to say who did it first? It's sort of the whole thing.\"", "All right"),
        };

        public const string WinderEarly = "It wants a key. A big one.";

        public const string WhoAsked = "Who stopped the clock?";
        public static readonly string[] Suspects = { "Dial", "Madame Misdirection", "The dogs", "You did, Freddie" };

        public static readonly string[] NotDial = { "\"DIAL?\" says Freddie. \"Dial cried at a sundial once, because it was cloudy.\"\n\nHe seems quite offended, on Dial's behalf." };
        public static readonly string[] NotMadame = { "\"She'd have sold tickets,\" says Freddie.\n\nThat's true. She would." };
        public static readonly string[] NotTheDogs =
        {
            "Ollie looks at you. Rufus looks at you.\n\n\"They've got an alibi,\" says Freddie. \"It's each other.\"\n\nIt isn't a good one. But neither of them can reach."
        };

        public static readonly string[] ItWasYou =
        {
            "It's very quiet up here, without a clock.",
            "\"Me,\" says Freddie.\n\n\"Well. That's a big thing to say to a detective. You'd want to be able to prove it.\"",
        };

        public const string HowAsked = "How do you know?";

        /// <summary>What he can hold up, if he found it, and what Freddie has to say for himself. The last one needs no finding.</summary>
        public static readonly (Woods.Clue? clue, string say, string[] then)[] Proof =
        {
            (Woods.Clue.Thread, "That thread's off your coat", new[] { "He looks at his sleeve. There's a bit missing.\n\n\"I wondered where that went,\" says Freddie." }),
            (Woods.Clue.Bark, "The dogs never made a sound", new[] { "They go off like an alarm at everybody who comes up that path. They do it to DIAL. There are two people in the whole world who can walk up it in peace, and one of them was indoors, being you.\n\nRufus looks at the floor." }),
            (Woods.Clue.Chairs, "There are two chairs", new[] { "Somebody who was hiding would only have needed the one.\n\nFreddie doesn't say anything to that." }),
            (Woods.Clue.Sign, "You said sorry to a signpost", new[] { "\"That could have been anyone,\" says Freddie.\n\nIt could not have been anyone." }),
            (null, "It was fair", new[] { "Whoever hid that key left you a goal, and rules, and clues, and exactly one lie, and saved the hard one for last. There's one person alive who can't hide something without making it FAIR.\n\n\"It might have been the Captain,\" says Freddie. But his heart isn't in it." }),
            (null, "I just know you", new[] { "\"That isn't evidence,\" says Freddie.\n\nIt is from you." }),
        };

        public static readonly string[] Confession =
        {
            "He puts the lantern down.",
            "\"It was Christmas,\" says Freddie. \"It was all of it. The tree, and the dogs, and you.\"",
            NineOClock,
            "\"And I thought, this is it. This is the best one there's ever going to be. And if it never gets to ten, then nobody has to go to bed.\"",
            "\"So I came up here, and I asked it to wait.\"",
            "\"And it WORKED, is the awful thing,\" says Freddie. \"It was lovely. Only then I started thinking about everything else that can't get in, if it's always nine o'clock.\"",
            "\"New Year. Breakfast.\" He thinks about it. \"The next one.\"",
            "\"So I put the key where you'd find it,\" he says. \"You always find it.\"",
            "He holds out his hand.\n\n\"It's really stiff. I never could do it on my own.\"",
        };
        public const string Together = "Together, then";

        public static readonly string[] AtMidnight =
        {
            "Twelve. You count them. All the way down there in the trees, somebody is cheering, and you're fairly sure that it's Dial.",
            "\"Happy New Year,\" says Freddie.",
            "You look at him. He already knows what you're going to say.\n\nYou say it anyway.",
            "\"...Have I got another one?\" says Freddie.\n\n\"I've got all of them.\"",
        };
        public const string Banner = "Happy New Year, Brandon";

        // ------------------------------------------------------------ people

        public static string[] LinesFor(string who, Place where, int said)
        {
            if (who == "Dial") return Dial(said);
            string[] lines = where switch
            {
                Place.Eve => new[]
                {
                    "\"It's through the gate,\" says Freddie. \"I expect.\"",
                    "\"I'll carry the light,\" says Freddie. \"You do the detecting.\"",
                },
                Place.Woods => new[]
                {
                    "\"Nice night for it,\" says Freddie. \"Whatever it is.\"",
                    "\"I haven't touched anything,\" says Freddie.\n\nNobody had asked him.",
                    "\"If I were you, I'd just go by the sign,\" says Freddie.\n\nRufus looks at the floor.",
                    "\"Are you warm enough?\" says Freddie. He has asked you this at every tree.",
                },
                Place.Ring when Woods.KeyFound => new[] { "\"That's a big key,\" says Freddie. \"I wonder what it's for.\"\n\nHe has gone very pink.", "\"There's a light on in the tower,\" says Freddie. \"That's odd. Who'd do that?\"" },
                Place.Ring => new[]
                {
                    "\"I'll stand wherever you like,\" says Freddie. \"I'm only the light.\"",
                    "\"I'd have thought, if you want four o'clock, you'd put me at four,\" says Freddie.\n\nRufus looks at the floor.",
                    "\"Everybody looks at me,\" says Freddie. \"It's the coat. You want to be looking at what's BEHIND the needle.\"",
                },
                _ when Woods.Wound => new[]
                {
                    "\"Look at it GO,\" says Freddie.",
                    "\"You can sit down, you know,\" says Freddie. \"I got you a cushion.\"",
                    "\"I've had an idea for the next one,\" says Freddie. \"I'm not telling you. But I've had it.\"",
                },
                _ => new[]
                {
                    "\"Cosy,\" says Freddie. \"Whoever it was.\"",
                    "\"You've gone quiet,\" says Freddie. \"That's never good. For whoever it was.\"",
                    "\"Have you still got that key?\" says Freddie. \"No reason.\"",
                },
            };
            return new[] { lines[said % lines.Length] };
        }

        private static string[] Dial(int said)
        {
            if (said == 0)
                return new[]
                {
                    "\"Evening,\" says Dial. \"Mind the kettle.\"",
                    "\"I was sat right here,\" says Dial. \"It struck nine. I counted. And then it didn't strike anything.\"",
                    "\"And here's a funny thing. The dogs never made a sound. They go off like an ALARM, every single time I come up that path. And I've known them years.\"",
                    // The ring wants this one, so he says it the first time, whatever else he is asked.
                    "\"Tea?\" he says. \"It's only that I always do it at four o'clock, when Freddie does. You could set a clock by him. I have done.\"",
                };
            if (Woods.Has(Woods.Clue.Cog) && said == 1)
                return new[] { "You show him the cog. \"Oh, that's mine,\" says Dial. \"That's off my bicycle.\"\n\nSo that's that.", };
            return (said - (Woods.Has(Woods.Clue.Cog) ? 2 : 1)) % 2 == 0
                ? new[] { "\"There's nothing to mend,\" says Dial. \"I've been up and looked. It isn't broken. Somebody's just asked it to wait.\"" }
                : new[] { "\"Four o'clock,\" says Dial. \"Kettle. Never misses.\"" };
        }

        // ------------------------------------------------------------ what you've got so far

        public static string Notebook()
        {
            var got = new List<string>();
            void Add(Woods.Clue c, string s) { if (Woods.Has(c)) got.Add("-  " + s); }
            Add(Woods.Clue.Sign, "Somebody turned the sign round, and then said sorry to it.");
            Add(Woods.Clue.Prints, "One pair of boots. Two delighted dogs.");
            Add(Woods.Clue.Thread, "A purple thread. Could be anybody's.");
            if (Woods.Has(Woods.Clue.Cog)) got.Add("-  A brass cog. Freddie says it's Dial. Freddie says that very quickly.");
            Add(Woods.Clue.Bark, "It struck nine, and then it didn't. The dogs never made a sound.\n-  The kettle goes on at four.");
            Add(Woods.Clue.Owl, "The owl has seen that hat before.");
            if (Woods.KeyFound) got.Add("-  A key. PLEASE DON'T. (UNLESS IT'S YOU.)");
            else if (Woods.PlateRead) got.Add("-  The needle wants three hours, in order. When the kettle goes on. The one that never came. The one that everybody's waiting for. It only ever points away from the light.");
            Add(Woods.Clue.Chairs, "Two chairs.");
            Add(Woods.Clue.Napkin, "Whoever did it was gentle about it.");
            return "WHO STOPPED THE CLOCK?\n\n" + string.Join("\n", got);
        }

        /// <summary>The line at the foot of the screen when he isn't next to anything.</summary>
        public static string Idle(Place p) => p switch
        {
            Place.Eve => Woods.Been(Place.Woods) ? "" : "The gate's open.",
            Place.Woods => Woods.Has(Woods.Clue.Bark) ? "Over the bridge, and up through the trees." : "There's a fire going, over the bridge.",
            Place.Ring => Woods.KeyFound ? "There's a light on in the tower." : Woods.PlateRead ? "" : "There's something written on the needle.",
            _ => Woods.Wound ? "It'll be warm by the fire." : "That key must be for something."
        };
    }
}
