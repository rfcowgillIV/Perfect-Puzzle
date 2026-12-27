using System.Collections.Generic;
using UnityEngine;
using static PerfectPuzzle.Runtime.House;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Everything anybody says on Christmas morning, and everything there is to
    /// look at. One file, so it can be read through and argued with.
    ///
    /// "You" is Brandon here. The rest of the game has been the detective's.
    /// </summary>
    public static class HouseText
    {
        /// <summary>
        /// The last thing in the game, on the tree in the library.
        ///
        /// Freddie wrote this, on Dec 23. The words are his exactly, and only
        /// the line breaks are not. Nobody else is to improve it.
        /// </summary>
        public const string Letter =
            "I wanted to build you a puzzle from the bottom of my heart.\n\n" +
            "I love you to the moon and back and beyond.\n\n" +
            "Merry Christmas 2026. May 2027 be full of more exciting puzzles for the detective and you.\n\n" +
            "B.F.O.R.E";

        // ------------------------------------------------------------ things to look at

        public sealed class Thing
        {
            public string Key, Name;
            public float X, Z, Y;               // the floor by it, and how high up the part you would tap is
            public float SeenX, SeenZ;          // where that part is, if it is not above the floor by it
            public string Look;
            public bool Holds;                  // the piece is here
            public int Step;                    // or this is one of the workshop's three
            public string Verb = "Look at";
            public float TapReach;              // can be done from over here
        }

        private static Thing T(string key, string name, float x, float z, float y, string look, bool holds = false,
                               int step = 0, float seenX = float.NaN, float seenZ = float.NaN) =>
            new Thing
            {
                Key = key, Name = name, X = x, Z = z, Y = y, Look = look, Holds = holds, Step = step,
                SeenX = float.IsNaN(seenX) ? x : seenX, SeenZ = float.IsNaN(seenZ) ? z : seenZ
            };

        public static IReadOnlyList<Thing> ThingsIn(Place p) => p switch
        {
            Place.Home => Home, Place.Hall => Hall, Place.Greenhouse => Greenhouse, Place.Study => Study,
            Place.Backstage => Backstage, Place.Lecture => Lecture, Place.Workshop => Workshop, Place.Garden => Garden, Place.Library => Library, Place.Gallery => Gallery, _ => WoodsText.ThingsIn(p)
        };

        private static readonly Thing[] Home =
        {
            T("table", "the jigsaw", 4.0f, 4.0f, 0.85f,
              "Most of a jigsaw. The corners are done, because he knows you would only have started there."),
            T("bookcase", "the bookcase", 4.35f, 6.75f, 1.5f,
              "Four shelves, in an order only Freddie understands.\n\nThere are scuff marks on the floor in front of it. You have always blamed the dogs."),
            T("window", "the window", 1.75f, 6.8f, 2.0f,
              "Snow on everything. Somebody has been out in it already, and two somebodies went with him and ran in circles."),
            T("stockings", "the stockings", 8.6f, 6.3f, 1.1f,
              "Four stockings. Two of them are considerably smaller, and one of those has already been got into."),
            T("armchair", "your chair", 1.05f, 5.3f, 0.7f,
              "Your chair. The blanket is the one you said you didn't need, and have not put down since."),
            T("dogbed", "the dog bed", 9.5f, 4.85f, 0.2f,
              "Ollie's. Rufus has one too, and it is anywhere that Ollie's isn't."),
            T("frog", "the frog", 7.05f, 6.7f, 2.2f,
              "A frog on a log. Neither of you remembers buying him. He has never once blinked."),
            T("cuckoo", "the cuckoo clock", 6.3f, 6.7f, 2.3f,
              "It does the thing it does. You have both stopped hearing it, except at four in the morning."),
            T("bowls", "the bowls", 7.45f, 5.95f, 0.1f,
              "Two bowls, both empty. Two witnesses, both prepared to swear they have never been fed in their lives."),
            T("boots", "the boots", 1.0f, 0.75f, 0.3f,
              "Freddie's boots, still wet. He has been up for hours."),
            T("desk", "the desk", 1.85f, 6.45f, 0.95f, "Somebody has left the lamp on."),      // not until January: see Daily
        };

        private static readonly Thing[] Hall =
        {
            T("rack_left", "the measuring rods", 0.15f, 4.4f, 1.1f,
              "Seven measuring rods, racked like pikes, and every one of them taller than you are.\n\nThere is a jigsaw piece wedged in behind the last.", holds: true),
            T("rack_right", "the other measuring rods", 9.85f, 4.4f, 1.1f,
              "Seven measuring rods, racked like pikes. They are a perfect match for the ones across the room.\n\nThose are the ones on the left. These are the ones on the right."),
            T("brazier_left", "the brazier", 1.0f, 6.1f, 0.8f, "It is extremely near a fire. It is a fire."),
            T("brazier_right", "the other brazier", 9.0f, 6.1f, 0.8f, "Also a fire."),
            T("bench_left", "the bench", 2.4f, 2.5f, 0.45f, "You sit on it, to be sure.\n\nWell, that's that one ruled out."),
            T("bench_right", "the other bench", 7.6f, 2.5f, 0.45f, "You don't need to sit on this one as well.\n\nYou do anyway."),
            T("presents", "the presents", 5.0f, 4.5f, 1.0f,
              "Four presents, identical, a hand's width apart and dead on the centre line.\n\nYou move one of them slightly. The Captain breathes in. You move it back."),
            T("anvil", "the anvil", 5.0f, 6.3f, 0.6f, "An anvil, on the centre line. Nobody has ever explained the anvil."),
            T("dummy", "the training dummy", 3.2f, 4.2f, 1.0f, "Somebody has given the training dummy a hat. It is the happiest anybody has ever looked in here."),
            T("crates_left", "the crates", 0.55f, 0.7f, 0.7f, "Two crates. You could sit on them quite comfortably, which rules them out."),
            T("sandbags", "the sandbags", 2.05f, 0.05f, 0.2f, "Sandbags. You could sit here all day, which rules them out."),
            T("lectern", "the standing orders", 1.75f, 5.15f, 0.95f,
              "The Captain's standing orders. Page one is a list of the other pages.\n\nIt is near enough to the fire for the cover to be warm."),
            T("trees", "the trees", 7.28f, 6.4f, 0.9f, "Two trees, the same height to the quarter inch. He will have checked."),
        };

        private static readonly Thing[] Greenhouse =
        {
            T("can", "the watering can", 5.75f, 5.2f, 0.25f, "A brass watering can.\n\nIt rattles. Watering cans are not supposed to rattle.", holds: true),
            T("birdbath", "the bird bath", 6.55f, 3.4f, 0.7f, "It certainly holds water. It is also solid stone, and nobody has ever carried it anywhere in one hand."),
            T("barrow", "the wheelbarrow", 3.2f, 6.15f, 0.5f, "Handles, yes. Water, no. It is full of soil, and of something that has just dived back into the soil."),
            T("tea", "the tea things", 1.15f, 2.9f, 0.7f, "Two cups, both with handles. Both full of tea, which the twins would like you to know is not the same thing as water."),
            T("belljar", "the bell jar", 4.0f, 4.4f, 1.1f, "A bell jar, with nothing under it except a very small label. The label says PATIENCE."),
            T("orange", "the orange tree", 6.35f, 6.45f, 1.4f, "Oranges, at Christmas, with fairy lights on. He has been out here with a ladder."),
            T("shed", "the garden door", 0.1f, 1.75f, 1.2f, "The way out to the garden. Locked, with a wreath on it, and a note under the wreath that says: LATER.", seenX: -0.3f),
            T("snowman", "the snowman", 2.2f, 6.8f, 1.5f, "There is a snowman out there, looking in. He is wearing Freddie's other hat.", seenX: 3.0f, seenZ: 8.5f),
            T("pots", "the flowerpots", 6.95f, 5.85f, 0.3f, "Flowerpots, smallest to largest. Dial has been in here."),
            T("palm", "the palm tree", 1.6f, 6.45f, 1.3f, "A palm tree, in the snow. It has had a harder year than anybody, and looks wonderful."),
        };

        private static readonly Thing[] Study =
        {
            T("frog", "the frog", 9.95f, 3.55f, 2.15f,
              "A frog on a log. There is one exactly like him at home, and you have never seen that one blink either.\n\nThere is something tucked into the corner of the frame.",
              holds: true, seenX: 10.4f, seenZ: 3.65f),
            T("sunset", "the painting", 9.95f, 4.75f, 2.2f, "A sunset over some hills. It doesn't have a face, unless you count the hills.", seenX: 10.4f),
            T("portrait", "the portrait", 9.0f, 6.35f, 2.1f, "He looks thoroughly disapproving. But he only does it in here. There isn't one of him at home."),
            T("clock", "the clock", 4.51f, 6.7f, 2.0f, "It has a face, technically. Gola would like it known that he thought of that.\n\nBut the one at home has a bird in it, and this one doesn't."),
            T("puzzle", "the other jigsaw", 1.75f, 4.2f, 0.7f, "The one with no lid. He finished it in the end. You can see where he gave up, and where he started again."),
            T("books", "the detective stories", 0.2f, 4.3f, 1.3f, "He has guessed the ending in the margin of every one of these. He was mostly wrong. He has left it in."),
            T("chair", "the red armchair", 9.3f, 4.5f, 0.6f, "A red leather armchair, still warm, with nobody else in the room.\n\nRufus looks at the floor."),
            T("seat", "the window seat", 2.0f, 6.55f, 0.6f, "A book, left open at the page where somebody fell asleep."),
            T("candle", "the sideboard", 9.8f, 1.9f, 0.9f, "A candle, two books, and a list headed THINGS HE WOULD LIKE. It is all crossed out except the last line, which says: make him one."),
        };

        private static readonly Thing[] Backstage =
        {
            T("herring", "the red herring", 5.55f, 6.55f, 0.75f,
              "It is a red herring. It is an actual red herring, painted, on a stand, and you have walked straight past it because of course you have.\n\nThere is a jigsaw piece taped to the back.", holds: true),
            T("case", "the glass case", 4.6f, 4.45f, 1.1f,
              "The missing piece! On velvet, with a light under it.\n\nIt is a foot and a half across, and made of cardboard. On the back, in purple ink, it says: \"Oh, DARLING.\""),
            T("mirror", "the mirror", 3.4f, 6.1f, 1.4f, "You, in a very good mirror. Behind you, two dogs pretending not to have followed you."),
            T("trunk", "the trunk", 1.1f, 3.35f, 0.5f, "Old scripts. Every one of them ends with the butler, and in every one of them the butler has been crossed out."),
            T("costumes", "the costumes", 8.45f, 6.15f, 1.0f, "More costumes than there are parts. One of them is a detective's.\n\nYou decide not to say anything."),
            T("dressing", "the dressing table", 9.2f, 3.4f, 0.9f, "Powder, paint, and a card propped on the glass: BREAK A LEG, DARLING. She has written it to herself."),
            T("ghost", "the lamp", 8.45f, 1.8f, 1.4f, "They leave it on all night, so that the theatre is never completely empty. It is the only thing in here that isn't pretending."),
            T("big_present", "the enormous present", 7.35f, 0.4f, 0.8f, "An enormous present, beautifully wrapped. You pick it up. It weighs nothing.\n\nThe label says: THIS ONE TOO."),
            T("ladder", "the ladder", 7.05f, 6.4f, 1.3f, "For getting up to the moon. The moon is cardboard as well."),
        };

        private static readonly Thing[] Workshop =
        {
            T("trough", "the water trough", 9.4f, 4.45f, 0.45f, "", step: 1),
            T("forge", "the forge", 9.3f, 5.8f, 0.95f, "", step: 2),
            T("anvil", "the anvil", 8.35f, 4.65f, 0.7f, "", step: 3),
            T("clocks", "the clocks", 5.0f, 6.75f, 2.4f, "Eleven clocks, and no agreement. One of them is right. Dial knows which, and won't say.", seenZ: 7.4f),
            T("machine", "the machine", 1.3f, 6.2f, 1.0f, "It turns. It has never been for anything, and nobody has ever switched it off."),
            T("safe", "the safe", 9.5f, 2.4f, 0.5f, "Welded shut, all the way round. There is a wreath on it, which doesn't help."),
            T("bench", "the workbench", 5.9f, 5.0f, 0.95f, "Eleven half-built puzzles, and a mince pie with exactly one bite out of it."),
            T("train", "the wooden train", 3.35f, 1.35f, 0.25f, "A wooden train, with presents in the trucks. The paint is still wet."),
            T("parts", "the parts shelf", 0.15f, 4.45f, 1.0f, "Parts, sorted by how hard they are to find. The bottom shelf is empty, and labelled."),
            T("bellows", "the bellows", 8.4f, 6.25f, 0.4f, "They sigh. So does Dial."),
        };

        private static readonly Thing[] Lecture =
        {
            T("board", "the blackboard", 5.6f, 6.75f, 2.1f, "A puzzle piece, a curve going up, and a question mark.\n\nIf you get close there is something else, in much smaller chalk. It says: \"and a dog?\"", seenX: 5.0f, seenZ: 7.4f),
            T("orrery", "the orrery", 8.85f, 5.5f, 1.2f, "The whole solar system, in brass. Somebody has hung a bauble on Jupiter."),
            T("bust", "the bust", 3.62f, 6.45f, 1.1f, "One of the great thinkers, in a party hat. It has done wonders for him."),
            T("gifts", "the presents", 2.6f, 2.7f, 0.85f, "A present at every other seat, each with a number on it. The numbers are a sequence.\n\nYou are not going to get drawn into that now."),
            T("window", "the window", 1.4f, 6.75f, 2.0f, "The drive, the gate, and all that snow. There is one set of footprints going out, and two smaller sets going round and round them."),
            T("globe", "the globe", 6.7f, 6.45f, 0.8f, "It has been turned to the side with nothing on it."),
            T("shelves", "the shelves", 9.75f, 3.6f, 1.3f, "Books about puzzles. A surprising number of them are about patience."),
        };

        private static readonly Thing[] Library =
        {
            T("letter", "the envelope", 7.35f, 3.95f, 1.15f, "", seenX: 7.5f, seenZ: 4.2f),
            T("red_chair", "the red chair", 2.2f, 3.8f, 0.7f, "The wreath got here first, and is not going to move."),
            T("train", "the train", 6.6f, 2.8f, 0.2f, "It has been going round under the tree since four this morning, and nobody has been able to bring themselves to turn it off."),
            T("bears", "the bears", 0.4f, 5.5f, 1.5f, "The bears have a shelf now. They've earned it."),
            T("gifts", "the presents", 9.1f, 3.2f, 0.4f, "Some of these are for the dogs. The dogs know which."),
            T("locked", "the other door", 9.95f, 1.95f, 1.2f, "It's locked. There's a card pinned to it, in handwriting you know.\n\nLETTER FIRST.", seenX: 10.4f),      // until he has read it
            T("shelves", "the shelves", 5.6f, 6.6f, 1.8f, "Every puzzle book you have ever finished, in the order you finished them. He has kept the ones you threw across the room."),
        };

        /// <summary>What a picture says for itself is in GalleryText, in the same order.</summary>
        private static readonly Thing[] Gallery =
        {
            T("pic_door", "The Front Door", 0.05f, 3.95f, 2.0f, "", seenX: -0.4f),
            T("pic_study", "The Study", 0.05f, 5.85f, 2.0f, "", seenX: -0.4f),
            T("pic_sheet", "The Ones That Didn't Work", 1.30f, 6.55f, 2.0f, "", seenZ: 7.4f),
            T("pic_cast", "Everybody", 3.15f, 6.55f, 2.0f, "", seenZ: 7.4f),
            T("pic_lamps", "The Lamps", 5.0f, 6.55f, 2.0f, "", seenZ: 7.4f),
            T("pic_rug", "The Rug", 6.85f, 6.55f, 2.0f, "", seenZ: 7.4f),
            T("pic_phone", "My Phone", 8.70f, 6.55f, 2.0f, "", seenZ: 7.4f),
            T("pic_dogs", "Ollie and Rufus", 9.95f, 5.85f, 2.0f, "", seenX: 10.4f),
            T("pic_voices", "The Voices", 9.95f, 3.95f, 2.0f, "", seenX: 10.4f),
            T("empty", "the last frame", 9.95f, 2.05f, 2.0f, "There's nothing in this one yet. There's a little brass plate under it, though, and it has already been engraved.\n\nIt says: NEXT.", seenX: 10.4f),
            T("settee", "the settee", 5.0f, 2.75f, 0.45f, "It goes all the way round, so that you can sit and look at any of them. Rufus has already decided what it's for."),
            T("book", "the visitors' book", 1.10f, 0.62f, 0.95f, "Two names in it so far. One of them is a paw."),
        };

        private static readonly Thing[] Garden =
        {
            T("sticks", "a stick", 1.35f, 3.65f, 0.2f, "", seenX: 1.2f, seenZ: 4.25f),
            T("snowman", "the snowman", 2.1f, 5.0f, 1.2f, "He is wearing Freddie's other hat. He wears it better, and neither of you is ever going to say so.", seenZ: 5.7f),
            T("pond", "the pond", 6.4f, 3.45f, 0.05f, "Frozen solid. You put one foot on it, to be sure.\n\nThen the other one. Then you get hold of Freddie's sleeve and go round twice.", seenX: 7.05f, seenZ: 4.75f),
            T("kennel", "the kennel", 8.6f, 1.45f, 0.5f, "Two names over the door, in gold. Neither of them has ever slept in it. They have a house.", seenX: 9.15f, seenZ: 1.8f),
            T("bench", "the bench", 8.85f, 6.1f, 0.55f, "There is a gap in the snow, one person wide. He has been sitting out here, working something out.", seenZ: 6.5f),
            T("lamp", "the lamppost", 4.1f, 6.3f, 1.5f, "It came with the house. According to Freddie, so did the snow.", seenZ: 6.7f),
            T("gate", "the gate", 5.25f, 6.85f, 0.6f, "It goes out to the woods. That one's for another day.\n\nYou can practically hear him thinking about it.", seenX: 5.0f, seenZ: 7.34f),
            T("sledge", "the sledge", 1.0f, 1.25f, 0.25f, "One present left over, tied on so that it can't get away. The label says: NEXT YEAR.", seenZ: 0.75f),
            T("windows", "the house", 9.75f, 5.2f, 1.7f, "The fire, the tree, and the jigsaw on the table with all its pieces in.\n\nYou'd never seen it from the outside before.", seenX: 10.4f),
        };

        /// <summary>What comes back is not always the stick. Null, most of the time.</summary>
        public static string Fetched(int times, string dog) => times switch
        {
            1 => $"{dog} drops it on your foot, and backs away from it, and looks at it, and looks at you.",
            4 => $"{dog} has brought something back.\n\nIt's a glove. It's Freddie's. He has been looking for that since last winter.",
            8 => $"It isn't the stick. It's a jigsaw piece.\n\nIt isn't from yours. It isn't from anything you own. {dog} is so proud of it that you tell him it's perfect.",
            13 => "Thirteen. Neither of them is tired.\n\nNeither are you, as it turns out.",
            21 => "Freddie has gone in and come back out with two mugs. He doesn't say anything. He just holds yours until you're ready.",
            _ => null
        };

        public static readonly (string text, string button)[] TheyWantToGoOut =
        {
            ("Something bumps the back of your knee. It is Rufus, and Rufus has a stick.\n\nHe would like you to know that the greenhouse has another door, and that it isn't locked any more.", "All right, all right"),
        };

        // ------------------------------------------------------------ his notes

        public static string NoteFor(Place p) => p switch
        {
            Place.Hall =>
                "FOUR RULES.\n\n" +
                "1.  It is not on the centre line.\n" +
                "2.  There are two of them, and it's not the one on the right.\n" +
                "3.  You couldn't sit on it if you tried.\n" +
                "4.  It is nowhere near a fire.\n\n" +
                "F.",
            Place.Greenhouse =>
                "Nobody ever gets the whole story in here.\n\n" +
                "Ask the twins. They each saw half of it.\n\n" +
                "F.",
            Place.Study =>
                "Every puzzle needs a goal, so here is one.\n\n" +
                "Find the only face that is in this room and is also at home. He has been watching you this whole time, and he hasn't blinked.\n\n" +
                "F.",
            Place.Backstage =>
                "It is in the last place a sensible person would look, because it is so obviously a distraction.\n\n" +
                "F.\n\n" +
                "P.S.  She made me put the other one in as well. I said it was too big.",
            Place.Workshop =>
                "Three steps. Easiest first.\n\n" +
                "Cool your hands.\n" +
                "Warm them up.\n" +
                "Then hit something.\n\n" +
                "F.",
            Place.Lecture =>
                "This one isn't hidden in here.\n\n" +
                "It walked in with you. It has walked into every room with you all morning, and it's been very good about not saying so.\n\n" +
                "F.",
            _ => null
        };

        /// <summary>Where the note is propped, and how high.</summary>
        public static Vector3? NoteAt(Place p) => p switch
        {
            Place.Hall => new Vector3(8.30f, 1.42f, 5.20f),
            Place.Greenhouse => new Vector3(4.72f, 1.42f, 4.56f),
            Place.Study => new Vector3(4.72f, 1.36f, 4.52f),
            Place.Backstage => new Vector3(8.40f, 1.42f, 5.22f),
            Place.Workshop => new Vector3(4.30f, 1.41f, 5.25f),
            Place.Lecture => new Vector3(5.00f, 1.50f, 5.56f),
            Place.Library => new Vector3(7.45f, 1.20f, 4.05f),      // on the tree. It is not a clue; see Letter
            _ => null
        };

        // ------------------------------------------------------------ the workshop's three steps

        public static string Step(int step, int done)
        {
            if (step == done + 1)
                return step switch
                {
                    1 => "You put your hands in the trough. The water is cold enough to count as a step.\n\nSomewhere inside the wall, something goes click.",
                    2 => "You hold them out to the coals until you can feel your fingers. This is a very good step.\n\nClick.",
                    _ => "You pick up the small hammer and ring the anvil. Once, just to see.\n\nClick. A drawer slides out of the wall that you had taken for a brick. He has been planning this since about March."
                };
            if (step <= done) return "You've done that one.";
            return step == 2
                ? "The forge is lovely and warm. So are your hands, though, so it doesn't feel like much of a step."
                : "You ring the anvil. It rings.\n\n\"Too soon,\" says Dial, without turning round. \"Start with the easy one.\"";
        }

        // ------------------------------------------------------------ people

        /// <summary>
        /// What somebody says next. Said is how many times they have been
        /// talked to since they last had something new to say.
        /// </summary>
        public static string[] LinesFor(string who, Place where, int said)
        {
            if (IsLate(where)) return WoodsText.LinesFor(who, where, said);
            if (where == Place.Library) return Party(who, said);
            if (where == Place.Gallery) return One(GalleryText.Freddie(said));
            if (where == Place.Garden) return Outside(said);
            bool found = Has(where);

            switch (who)
            {
                case "Freddie": return Freddie(said);

                case "Captain Constraint":
                    if (found) return One("The Captain salutes.\n\nHe has forgotten about the hat. You are not going to be the one to tell him.");
                    if (said == 0 && !HasRead(where)) return One("\"Rules!\" says the Captain. \"He has left you RULES!\" He is more pleased about this than you have ever seen him about anything. \"On the lectern! Read them!\"");
                    if (said <= 1) return One("\"Obey all four,\" says the Captain, \"and there is only one place in this hall it can possibly be. That is what rules are FOR.\"");
                    return One("\"Ah,\" says the Captain. \"Rule five. I should have mentioned. It is taller than you are.\"");

                case "Clue":
                    if (found) return One("\"Told you,\" says Clue. He is talking to the beetle.");
                    return One(said % 2 == 0
                        ? "Clue doesn't look up from his magnifying glass. \"He put it in something that holds water. I saw him. He thought I was looking at a beetle.\""
                        : "\"I WAS looking at a beetle,\" says Clue. \"I can do two things.\"\n\nHe thinks. \"Something that holds water.\"");

                case "Clue-ette":
                    if (found) return One("Clue-ette puts a tick in her notebook, and then underlines the tick.");
                    return One(said % 2 == 0
                        ? "\"He carried it over there in one hand,\" says Clue-ette, checking her notebook. \"So whatever he put it in has a handle. That's an inference. You're welcome.\""
                        : "\"One handle. That's my half,\" says Clue-ette. \"My brother has the other half, if you can get him off that beetle.\"");

                case "Gola Goalsworth":
                    if (found) return One("\"GOAL!\" says Gola, with both arms up, to an empty room.");
                    if (said == 0) return One("\"A FACE!\" says Gola, who has been standing next to the note all morning so as not to miss this. \"Find the FACE! That's it! That's the whole GOAL! Oh, it's PERFECT!\"");
                    if (said == 1) return One("\"There's one at yours and there's one in here,\" says Gola. \"Same fella!\"");
                    return One("\"He's, er.\" Gola looks at the right-hand wall, and then very hard at the ceiling. \"He's green. I've said too much.\"");

                case "Madame Misdirection":
                    if (found) return One("\"A herring,\" sighs Madame Misdirection. \"A RED one. I have never been so proud of anybody in my life.\"");
                    if (said == 0) return One("\"Darling. It's right THERE. In the case, with a light on it.\" Madame Misdirection fans herself. \"I can't imagine why you're still looking.\"");
                    if (said == 1) return One("\"One of the things in this room has been telling you exactly what it is since the moment you came in,\" says Madame. \"And you said to yourself, oh, that's just a...\"\n\nShe stops. \"No. No, you do it.\"");
                    return One("\"It's a FISH, darling,\" says Madame, who has run out of patience, which she says is a thing that happens to other people.");

                case "Dial":
                    if (found) return One("\"That was about right,\" says Dial.\n\nFrom Dial, that is a parade.");
                    if (said == 0) return One("\"Three steps,\" says Dial, not looking up. \"Every one of them's easy. It's only hard if you start in the middle.\"");
                    return One("\"Cold, then hot, then loud,\" says Dial. \"The trough, the forge, the anvil.\"\n\nHe goes back to his gauge. \"I've made that easier than he wanted. Don't tell him.\"");

                case "Professor Aha":
                    if (found) return One("\"...Huh,\" says Professor Aha.\n\nIt's the best thing he says.");
                    if (said == 0) return One("Professor Aha reads the note over your shoulder. Then he looks at you. Then he looks at somewhere around your knees.\n\n\"Hm,\" he says.");
                    if (said == 1) return One("\"You're searching the room,\" says Professor Aha. \"Everybody does. What did you bring INTO the room?\"");
                    return One("\"Aha! Yes! I would,\" says Professor Aha, with one finger in the air, \"pet the DOG!\"\n\nThe finger stays up. The rest of him goes away and thinks.\n\n\"Hmm. Yes, yes. The BROWN one!\"");
            }
            return One("...");
        }

        private static string[] Freddie(int said)
        {
            if (Built) return One("\"What bookcase?\" says Freddie, who is standing with his back to it.");
            if (Has(Place.Home)) return One("\"Well, go on, then,\" says Freddie, and pulls out your chair.");
            if (Found >= Pieces - 1)
                return new[]
                {
                    "He counts them. Then he counts them again, the way you do when you already know.\n\n\"Six,\" he says. \"That's all the ones that are hidden.\"",
                    "He has had one hand in his coat pocket since you came downstairs.\n\nHe takes it out.\n\n\"I kept the last one. You had to come back for it. That was sort of the whole idea.\""
                };
            if (said == 0)
                return new[]
                {
                    "\"One in every room,\" says Freddie. \"I've left you a note wherever I was being clever. And everyone's here, if you get stuck. I said there'd be breakfast.\"",
                    "\"Take the dogs. They watched me hide most of them, and they have no discretion at all.\"\n\nHe thinks about it.\n\n\"You know every case I went off on was in this house, don't you? You never once looked up.\""
                };
            return One((said % 3) switch
            {
                1 => "\"I'm not helping,\" says Freddie. \"I'm supervising.\"",
                2 => "\"Warmer,\" says Freddie.\n\nThen he admits he only meant the fire.",
                _ => Found == 0
                    ? "\"There are doors now,\" says Freddie. \"There were always doors. You've just got to walk at them.\""
                    : $"\"{Number(Found)} already?\" says Freddie, and looks at the clock, and tries not to look pleased."
            });
        }

        private static string[] Party(string who, int said)
        {
            switch (who)
            {
                case "Freddie":
                    if (LetterRead) return said % 2 == 0 ? One("\"Merry Christmas,\" says Freddie.")
                        : One("\"They've been good all morning,\" says Freddie, meaning the dogs. \"The garden door's open. It's through the greenhouse.\"");
                    return said % 2 == 0
                        ? One("\"It took ages,\" says Freddie. \"The shelves alone.\"\n\nHe nods at the tree. There is an envelope on it, with your name on.")
                        : One("\"That's the last one,\" he says. \"I promise.\"\n\nHe is a terrible liar. There'll be another one.");
                case "Gola Goalsworth": return One("\"We DID it!\" says Gola, who did not do any of it, and is crying.");
                case "Captain Constraint": return One("\"At ease,\" says the Captain, to a mince pie.");
                case "Clue": return One("\"We've known since October,\" says Clue.");
                case "Clue-ette": return One("\"It's in the notebook,\" says Clue-ette, and finds the page. \"October the ninth. 'He is building a ROOM.'\"");
                case "Madame Misdirection": return One("\"A whole month, darling, and I didn't breathe a word,\" says Madame Misdirection. \"It's the most honest lying I've ever done.\"");
                case "Dial": return One("\"Was that hard enough?\" says Dial.\n\nIt is the first time you've ever heard him ask.");
                case "Professor Aha": return One("\"The trick with a last piece,\" says Professor Aha, \"is that it was never really about the piece.\"\n\nHe looks at the two of you, and discovers something in his eye.");
            }
            return One("...");
        }

        private static string[] Outside(int said) => One((said % 3) switch
        {
            0 => "\"I did say that was the last one,\" says Freddie. \"This isn't one. This is just the garden.\"",
            1 => "\"Rufus brings it back,\" says Freddie. \"Ollie takes it somewhere better, and you have to go and admire it.\"",
            _ => "\"Stay out here a bit,\" says Freddie. \"It's not that cold.\"\n\nIt is that cold. You stay."
        });

        // ------------------------------------------------------------ the bits in between

        public static readonly (string text, string button)[] Morning =
        {
            // Nobody had said. Everything up to here was the detective, and then
            // for no reason given it was not. (Brandon, Dec 26.)
            ("The detective is home, and his case is closed. He can put his feet up.\n\nIt's your turn now. This morning, you are Brandon.", "Be Brandon"),
            ("Christmas morning.\n\nYou are downstairs first, which never happens. The dogs were already down, which always does.", "Good morning"),
            ("There is a box on the table with your name on it, and no picture on the lid. He knows how you feel about lids.\n\n" +
             "Inside is most of a jigsaw, and a slip of paper. \"Seven short. Sorry. (Not sorry.)\"", "Count them"),
            ("\"You asked if I had another one,\" says Freddie.\n\n" +
             "He is standing by the fire looking at the ceiling, the way people do when they have hidden something.", "...Have you?"),
        };

        public static readonly (string text, string button)[] AfterJigsaw =
        {
            ("It's a room.\n\nShelves to the ceiling, a red chair, a tree with a star on it, and four people on a rug, if you count the dogs, and you do.", "Look closer"),
            ("You have been in every room in this house this morning.\n\nYou have not been in that one.", "Look up"),
            ("Freddie is not looking at the bookcase.\n\nHe is not looking at it so hard that it's practically a sign.", "...Right"),
        };

        public static readonly (string text, string button)[] PushBookcase =
        {
            ("There are scuff marks on the floor in front of the bookcase, and they go sideways.\n\nYou have always blamed the dogs.", "Push it"),
        };

        public static readonly (string text, string button)[] IntoTheLibrary =
        {
            ("You have seen this room once already.\n\nYou took it for a Christmas card.", "Go in"),
        };

        public static readonly (string text, string button)[] AfterLetter =
        {
            ("You read it twice. The second time is slower.", "Merry Christmas"),
        };

        public const string RufusHasIt =
            "Rufus leans into your hand. There is something tucked under his collar.\n\nHe has been carrying it since breakfast. He is so relieved.";

        public const string OllieHasnt =
            "Ollie has nothing to declare.\n\nHe looks at Rufus. He has been wanting to tell you all morning.";

        /// <summary>Said once, when a piece turns up.</summary>
        public static string Tally()
        {
            int left = Pieces - Found;
            if (left == 0) return "That's all of them.";
            if (left == 1 && !Has(Place.Home)) return "That's six.\n\nThere's one more, and there is only one person left to ask.";
            return Found == 1 ? "That's one. Six to go." : $"That's {Number(Found).ToLowerInvariant()}. {Number(left)} to go.";
        }

        private static string Number(int n) => new[] { "None", "One", "Two", "Three", "Four", "Five", "Six", "Seven" }[Mathf.Clamp(n, 0, 7)];

        private static string[] One(string line) => new[] { line };
    }
}
