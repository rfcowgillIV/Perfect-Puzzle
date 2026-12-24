using System.Collections.Generic;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// What the detective thinks when he looks at something that is not a clue.
    ///
    /// He is a very good detective and he is very thorough, so he works out
    /// what it is. That is as far as it goes. Freddie asked for it: "hilarious
    /// inner monologue of me the detective thinking out loud", stating the
    /// obvious, and it is said in his own voice.
    ///
    /// All of it is here so it can be read through and argued with. The rule is
    /// that nothing in here may help, and nothing in here may mislead: a thought
    /// about a crate that turns out to matter is a hint, and hints are asked
    /// for. The names are the pieces in the room's kit, from Tools/gen_*_kit.py.
    ///
    /// Reword a line and it loses its voice until it is made again. See
    /// Tools/voice/clone. verify.py will say so.
    /// </summary>
    public static class Thoughts
    {
        public sealed class Thing
        {
            public string[] Pieces;
            public string[] Lines;
        }

        private static Thing T(string pieces, params string[] lines) => new Thing { Pieces = pieces.Split(' '), Lines = lines };

        /// <summary>By the name of the room's kit.</summary>
        public static readonly Dictionary<string, Thing[]> Rooms = new Dictionary<string, Thing[]>
        {
            ["study"] = new[]
            {
                T("Desk", "A desk. Flat on top. Drawers down the side. I'm calling it. Desk.", "Still a desk. Good. I'd have looked silly."),
                T("Chair", "A chair. I can tell by how much I want to sit in it."),
                T("Window", "It's a window. For looking out of. Or in, if you're outside."),
                T("WindowSeat", "A seat. By a window. They've called it a window seat. No notes."),
                T("Bookcase_a Bookcase_b", "Books. Dozens of them. All shut.", "I've read the one on the end. It was about a door. It ended."),
                T("Bookcase_left", "More books, on more shelves. It's a system, and it's working."),
                T("Clock", "A clock. It's telling me the time. I didn't even ask."),
                T("ClockTable", "The world. It's smaller than I was told."),
                T("Sconces", "Candles, stuck to a wall. That's either lighting or a very slow accident."),
                T("Fireplace", "Fire. Hot. I know it's hot because I checked, and I'm not checking again.", "It's a fireplace. It's a place. For fire. I should be paid more."),
                T("LogBasket", "Logs. That's just a tree, waiting its turn."),
                T("Armchair_fire", "An armchair. It's got arms. It's a chair. Whoever named that one went home early."),
                T("Fern", "It's a plant. It's not saying anything. Typical plant."),
                T("PuzzleTable", "That's a puzzle. Not THE puzzle. A puzzle. I'm not touching it. I've touched it. I've stopped."),
                T("Books_chair", "Books on the floor. The floor is not a shelf. Unless you're a book, and you're tired."),
                T("Books_floor Books_floor2", "A pile of books. Somebody meant to put those away. I've met that somebody. It's me."),
                T("SideTable", "A tiny table. Or a normal table, very far away. No. It's tiny."),
                T("Pictures_right", "Two paintings. They're both just hanging there."),
                T("Sideboard", "A sideboard. It's a board. It's at the side. Detective work."),
                T("papers_kit", "Paper, on the floor. I could pick it up. I could also not."),
                T("beams_kit", "A lantern. It's hanging from the ceiling. I'd be up there too, it's warmer."),
                T("wall_back wall_left wall_right", "A wall. It's been holding that ceiling up all day and nobody's said thank you."),
            },
            ["hall"] = new[]
            {
                T("Dummy", "A man made of straw, with a target on his chest. We've all had weeks like that.", "He's not talking. He's good. He's very good."),
                T("Drill_table", "A table, in a tablecloth. It's dressed better than me."),
                T("Anvil", "An anvil. Heavy. I'm guessing heavy. I've seen the cartoons."),
                T("HighWindow_L HighWindow_R", "It's snowing out there. It isn't snowing in here. I've checked both."),
                T("Orders", "A notice board. I noticed it."),
                T("Crest", "A shield, on a wall. It's protecting the wall."),
                T("Banners", "Four flags, and they all say number one. That can't have been much of a competition."),
                T("Rack_L Rack_R", "Sticks. A whole rack of sticks. The dogs must never see this room."),
                T("Brazier_L Brazier_R", "Fire, in a bowl. I'll have the soup, thanks."),
                T("Lectern_L Lectern_R", "A little stand for a book. My arms do that for free."),
                T("Crates_L Crates_R", "A crate. On top of another crate. It's crates the whole way down."),
                T("Sandbags_L Sandbags_R", "Bags of sand. In case we run out of beach."),
                T("Bench_L Bench_R", "A bench. It's a chair for people who get along."),
                T("Lantern_L Lantern_R", "A lantern. You can tell it's on, because it's not off."),
                T("wall_back wall_left wall_right piers_kit", "A stone wall. Made of stone. I don't know what I expected."),
            },
            ["greenhouse"] = new[]
            {
                T("ShedDoor", "A door. It's shut. If it was open, it'd be a hole."),
                T("PottingBench", "A bench, covered in pots. That's a potting bench. I got there in the end."),
                T("Bed_left", "Flowers. They haven't moved since I came in. I'm told that's normal."),
                T("Bed_right", "It's a flower bed. Nobody's asleep in it."),
                T("Bed_front", "Leaves. Loads of leaves. I'm going to say... plant."),
                T("Palm_a Palm_b", "A palm tree. Indoors. In December. Somebody should tell it."),
                T("Orange_a Orange_b", "Oranges. They're orange. I love it when things are honest."),
                T("Fern_a", "That's a fern. Or a very calm spider."),
                T("Barrow", "A wheelbarrow. One wheel. One barrow. It adds up."),
                T("Sacks", "Sacks. Full of something. That's what makes it a sack and not a cloth."),
                T("Can", "A watering can. And it can."),
                T("PotStack", "Empty pots. Just sat there, waiting for something to happen. I know the feeling."),
                T("BirdBath", "A bath, for birds. No taps. No birds. No towel."),
                T("TeaTable", "Tea. It's cold. I know it's cold because I've drunk it. That's called procedure."),
                T("Basket_2.35 Basket_5.1 Basket_7.75", "A plant, in a basket, on a chain. It's made some choices."),
                T("Ivy", "Ivy. It's climbing the wall. No rope. No plan. Respect."),
                T("weeds_kit", "A weed. It's only a weed if you don't like it. Hello, plant."),
                T("wall_back wall_left wall_right sky_kit", "Glass. The whole room is glass. Nobody throw anything."),
            },
            ["backstage"] = new[]
            {
                T("Herring", "That's a fish. A red one. It's a red... Oh. Oh, that's very good.", "I'm not writing the fish down."),
                T("GreatMirror", "A mirror. There's a detective in it. Suspiciously good-looking."),
                T("Wings", "A big red curtain. There's always somebody behind the curtain. Not this time. This time it's a wall."),
                T("curtain_kit", "More curtain. They really didn't want anybody seeing this wall."),
                T("Sandbag_ropes", "Sandbags. On ropes. Above my head. I'm going to go and stand somewhere else."),
                T("Scenery", "The moon. On a string. That explains a lot, actually."),
                T("DressingTable Paints", "Makeup. I could touch up, but I don't like to improve on a classic."),
                T("DressingMirror", "A mirror, with lights all round it. So that's what I look like. Huh. Tired."),
                T("PowderStool", "A stool. It's a chair that gave up halfway."),
                T("Rail", "Costumes. I could be anybody. I'll be a detective."),
                T("HatBoxes", "Boxes, for hats. Mine lives on my head, rent free."),
                T("Crates_thread", "A crate. It's shut. I'd say it's an open and shut case, but it's only the one."),
                T("Crates_front Crates_low", "Crates. Every room I walk into, there's crates. I've never once seen anybody carrying one."),
                T("DisplayCase", "A glass case. You can see right through it. Like half the people I interview."),
                T("Trunk", "A trunk. No elephant."),
                T("Ladder", "A ladder. It goes up. It also goes down. Two for one."),
                T("Bills", "Posters, for shows I've missed. By about a hundred years."),
                T("LatchFrame", "That's the back of the stage. You can tell, because it's behind the front."),
                T("GhostLight", "A lamp on a stick, in the middle of the floor. They call it a ghost light. I'm not asking."),
                T("rope_kit", "It's a rope. It's curled up, and it isn't moving. It's a rope. I've decided it's a rope."),
                T("wall_back wall_left wall_right", "Bricks. One on top of the other. Somebody had a plan."),
            },
            ["workshop"] = new[]
            {
                T("Clocks", "Clocks. Lots of clocks. No two of them agree. That's not a wall. That's a meeting."),
                T("Machine spin_small spin_idler", "Big wheel turns the little wheel. Little wheel turns the big wheel. Nobody knows who started it."),
                T("spin_drive", "It's going round. It's still going round. I could watch this all day. I shouldn't.", "Round it goes."),
                T("spin_wall_a spin_wall_b", "Cogs, on the wall. For decoration. Even the wall's got a job in here."),
                T("Forge", "It's a fireplace, with a job."),
                T("Bellows", "Bellows. It's a bag that breathes. I'm fine with it. I'm fine."),
                T("Anvil", "Another anvil. I've gone years without an anvil, and now it's two in a week."),
                T("Trough", "Water, for hot metal. It's not a bath. I asked."),
                T("LongBench", "A workbench. It's a bench, and it works."),
                T("Stool_a Stool_left Stool_right", "A stool. Nobody's on it. So I can rule out sitting."),
                T("PartsShelf", "Shelves, with things on. If there weren't things on, it'd be a ladder for the lazy."),
                T("CoalBin", "It's coal. If you've been bad this year, that's your Christmas sorted."),
                T("Crates_right", "A crate. I've stopped being surprised."),
                T("Barrel", "A barrel. It's round. I've got nothing to add. It's a very good barrel."),
                T("Safe", "A safe. It's locked. So it works."),
                T("Pegboard", "Tools, on hooks. I know what one of those does. It's the hammer. It hammers."),
                T("HighWindow", "A window, up high. Good for light. Bad for nosy people. Hello."),
                T("hang_kit", "A lamp. It gives off light. Somebody should be told about this."),
                T("wall_back wall_left wall_right posts_kit beam_kit", "A brick wall. I've hit a few of those this week."),
            },
            ["lecture"] = new[]
            {
                T("Blackboards", "A puzzle piece, a line going up, and a question mark. Yep. That's the whole job."),
                T("Globe", "It's the world. I've found it. Case closed."),
                T("Bust", "That's a head. The rest of him's running late.", "He hasn't blinked. I've checked. I've got all day, pal."),
                T("Orrery", "The planets. On sticks. They're a lot closer together than I was told."),
                T("Lectern", "A book, a candle, and nobody reading. So that's either a ghost, or lunch."),
                T("Desk_a Desk_b", "A school desk. My knees remember this."),
                T("Desk_c Desk_d", "A desk with nobody at it. Easiest class I've ever taught."),
                T("TallWindow", "Snow. Falling down. It never falls up. Somebody should look into that."),
                T("Shelves_back", "Books. I'd read one, but I'm working. That's my excuse at home as well."),
                T("Shelves_left", "It's still books."),
                T("Shelves_right", "Books about books. It has to stop somewhere."),
                T("SideTable", "A small table, hiding in the corner at a party. I know how it feels."),
                T("wall_back wall_left wall_right posts_kit", "Blue wall. It's a wall, and it's blue. I'm on fire today."),
            },
        };

        /// <summary>When he has already thought about it.</summary>
        public static readonly string[] Again =
        {
            "Yep. Still there.",
            "I've thought about that one already. I stand by it.",
            "Same thing. Same place. Good. Consistent.",
            "I don't get paid by the thought.",
            "It hasn't changed. Neither have I.",
            "I'm starting to think it's looking at me.",
        };

        /// <summary>A clue he has got.</summary>
        public static readonly string[] Got =
        {
            "Got that one. It's in the notebook.",
            "That's a clue. I've already clued it.",
        };

        /// <summary>He pressed the button, and there is nothing there.</summary>
        public static readonly string[] Nothing =
        {
            "Nothing here. I'll write that down. Nothing.",
            "Air. Fresh-ish.",
        };

        /// <summary>The floor gets tapped to walk on, so he only mentions it when it has come up a lot.</summary>
        public static readonly string[] Floor =
        {
            "That's the floor. I've been standing on it this whole time.",
            "Floor again. Once you've seen it, it's everywhere.",
        };
    }
}
