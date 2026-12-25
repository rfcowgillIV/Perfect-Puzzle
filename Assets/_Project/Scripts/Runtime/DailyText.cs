using System;
using System.Collections.Generic;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The words for the case on the desk: what has gone missing, who might
    /// have done it, and what they say when it turns out they did.
    ///
    /// The reasoning is all in DailyCase, which knows nothing about cookies.
    /// </summary>
    public static class DailyText
    {
        public class Person
        {
            public string Key, Name;
            public string[] Excuses;
            /// <summary>The front of a sentence, where "the Captain" is "The Captain".</summary>
            public string Start => char.ToUpperInvariant(Name[0]) + Name.Substring(1);
            public bool Dog => Key == "ollie" || Key == "rufus";
        }

        /// <summary>Something small that happened. Before and After have to work in "At half past seven, ___".</summary>
        public class Incident
        {
            public string Title, Opening, Before, After, Closing;
            /// <summary>Who it cannot have been, usually because it was done to him.</summary>
            public string[] Not = Array.Empty<string>();
        }

        public static readonly Person[] Cast =
        {
            P("gola", "Gola",
              "\"I had a goal,\" says Gola. \"I reached it.\"",
              "\"Every plan needs a first step,\" says Gola. \"That was the first step.\"",
              "\"I planted a flag in it,\" says Gola. \"That makes it official.\"",
              "\"I knew exactly where I was going,\" says Gola, \"and that was on the way.\"",
              "Gola had it written on a list, with a box next to it. The box is ticked.",
              "\"It was at the top of my list,\" says Gola. \"Well. It was near the top.\"",
              "Gola has made a chart of how it went. The line goes up.",
              "\"Aim for the moon,\" says Gola, \"and you'll end up in the kitchen.\""),
            P("captain", "the Captain",
              "\"There was no rule against it,\" says the Captain. \"There is now.\"",
              "\"I was within regulations,\" says the Captain, and shows you the regulations. The ink is wet.",
              "The Captain reports himself, to himself, in writing, and lets himself off with a warning.",
              "\"I measured it first,\" says the Captain, as if that had been the question.",
              "\"One infraction in thirty years,\" says the Captain. Clue-ette coughs. \"Four,\" says the Captain.",
              "\"I shall write myself a letter,\" says the Captain. It arrives on Thursday. It is very stern.",
              "\"It was a drill,\" says the Captain. Nobody told the kitchen it was a drill.",
              "\"Rule nine,\" says the Captain, and turns a page, and goes a bit pink."),
            P("clue", "Clue",
              "\"I left you everything you needed,\" says Clue. \"I always do.\"",
              "\"I wondered how long you'd be,\" says Clue, very pleased.",
              "Clue has already put a magnifying glass on the evidence, to save you the trouble.",
              "\"I was testing you,\" says Clue. Clue-ette says he was not testing you.",
              "\"In my defense,\" says Clue, \"it was in plain sight.\"",
              "Clue has been standing next to it since breakfast, humming.",
              "\"There were three clues,\" says Clue. \"I counted. I put them there.\"",
              "\"Clue-ette put me up to it,\" says Clue. Clue-ette says he's never needed putting up to anything."),
            P("clue_ette", "Clue-ette",
              "\"I left footprints on purpose,\" says Clue-ette. \"I'm not an animal.\"",
              "\"Clue would have done it worse,\" says Clue-ette.",
              "Clue-ette holds out both wrists. \"It's a fair cop,\" she says. She has always wanted to say it.",
              "\"You read the small one,\" says Clue-ette. \"Nobody ever reads the small one.\"",
              "\"I'd have told you if you'd asked,\" says Clue-ette. You did ask. She says you asked wrong.",
              "\"I'd do it again,\" says Clue-ette, \"but I'd wear gloves.\"",
              "Clue-ette has written it all up already. It's a better report than yours.",
              "\"Took you long enough,\" says Clue-ette, and then, \"No, it was good. It was good.\""),
            P("misdirection", "Madame Misdirection",
              "\"Look over there,\" says Madame Misdirection. You don't. She has nothing else prepared.",
              "\"I was in Vienna,\" says Madame Misdirection, who was in the kitchen.",
              "Madame Misdirection points her fan at the Captain, and keeps pointing it, and it does not help.",
              "\"It was the butler,\" says Madame Misdirection. There has never been a butler.",
              "\"How delightful,\" says Madame Misdirection. \"I was sure you'd say Gola.\"",
              "\"You were supposed to be watching the other hand,\" says Madame Misdirection.",
              "Madame Misdirection faints. She checks that everybody saw, and faints again.",
              "\"I confess,\" says Madame Misdirection, \"to something else entirely.\""),
            P("dial", "Dial",
              "\"I wanted to see how hard it would be,\" says Dial. \"About a four.\"",
              "\"I did it a bit at a time,\" says Dial. \"You hardly notice, a bit at a time.\"",
              "Dial's needle goes round to GUILTY, which you had not known was on there.",
              "\"Too easy?\" says Dial, hopefully. \"I can do it again tomorrow, but harder.\"",
              "\"I was only going to do half of it,\" says Dial, \"and then it was going so well.\"",
              "Dial has gone all the way up to eleven, and is trying to look like a five.",
              "\"Next time,\" says Dial, \"there'll be two of me.\"",
              "\"You were quicker than yesterday,\" says Dial, writing it down."),
            P("aha", "Professor Aha",
              "\"Aha!\" says Professor Aha, and then remembers that it was him.",
              "\"In the interests of science,\" says Professor Aha. You ask which science. He is still thinking.",
              "\"I had the idea in the bath,\" says Professor Aha. This explains the towel.",
              "Professor Aha has drawn a diagram of how he did it. There is an arrow pointing to himself.",
              "\"A thoroughly fair puzzle,\" says Professor Aha, shaking your hand. \"I'd have got away with it, otherwise.\"",
              "\"It came to me all at once,\" says Professor Aha. \"So did the consequences.\"",
              "\"I'd forgotten I did that,\" says Professor Aha, delighted. \"How clever of me.\"",
              "Professor Aha has published his confession. It has footnotes."),
            P("freddie", "Freddie",
              "\"I was going to tell you,\" says Freddie. He was not going to tell you.",
              "\"I'm the detective,\" says Freddie. \"I was undercover.\"",
              "\"You always know,\" says Freddie. \"It's very annoying. Don't stop.\"",
              "\"I was hoping you'd catch me,\" says Freddie, and he does look as though he was.",
              "Freddie says he can explain. He explains. It takes ten minutes, and it is no better at the end of it.",
              "\"It was for your birthday,\" says Freddie. It isn't your birthday. He is going to have to think of something now.",
              "\"The dogs made me,\" says Freddie. Behind him, both dogs shake their heads.",
              "\"I left you a clue,\" says Freddie. \"I left you all of them. I can't help it.\""),
            P("ollie", "Ollie",
              "Ollie says nothing. His ears say everything.",
              "Ollie has lain down on the evidence, so as to be found on top of it.",
              "Ollie looks at the wall until you have finished talking about it.",
              "Ollie would do it again. He has made that very clear by starting to.",
              "Ollie offers you a paw. It is the paw that did it.",
              "Ollie sighs, the long one, all the way down to the floor.",
              "Ollie puts his ears back until you've finished, and then puts them up again.",
              "Ollie looks at the evidence, and at you, and at the evidence. He eats the evidence."),
            P("rufus", "Rufus",
              "Rufus wags. He has no idea it was a crime. He thought it was a Tuesday.",
              "Rufus brings you what's left of it. He is so proud.",
              "Rufus rolls over, which in this house counts as a signed confession.",
              "Rufus blames Ollie, with one look, immediately.",
              "Rufus has already forgotten. He is delighted to hear about it, though.",
              "Rufus runs round the room twice. That's a yes.",
              "Rufus has gone to get his lead. He thinks the punishment is a walk.",
              "Rufus puts his chin on your knee. Case dismissed."),
        };

        // ------------------------------------------------------------ what can be left lying about

        /// <summary>A room, and what comes out of it on somebody's shoes.</summary>
        public static readonly (string name, string trace)[] Rooms =
        {
            ("the greenhouse", "soil"), ("the study", "ink"), ("the workshop", "sawdust"),
            ("the drill hall", "floor polish"), ("backstage", "glitter"), ("the lecture room", "chalk dust")
        };

        public static readonly (string name, string trace)[] Things =
        {
            ("a candle", "candle wax"), ("an umbrella", "a puddle"), ("a red scarf", "red wool"), ("a newspaper", "newsprint"),
            ("a cup of tea", "a ring of tea"), ("a jar of honey", "a sticky patch"), ("a feather duster", "a feather"), ("a balloon", "a bit of string")
        };

        /// <summary>Dial does the timetable.</summary>
        public static readonly string[] Weekday =
        {
            "Sunday. Dial has been looking forward to this one.",
            "Monday. Dial says to start you off gently.",
            "Tuesday. Dial says you're warmed up now.",
            "Wednesday. Dial has turned it up a notch.",
            "Thursday. Dial says this is about the middle.",
            "Friday. Dial has stopped being gentle.",
            "Saturday. Dial is watching from behind the door."
        };

        // ------------------------------------------------------------ what has happened

        public static readonly Incident[] Incidents =
        {
            I("The Last Cookie", "There was one cookie left on the plate. Freddie says he was saving it for you.", "the cookie was still on the plate", "there was only a plate", "The plate has been washed, which is how you know they felt bad about it."),
            I("The Wandering Armchair", "Your chair is four inches to the left of where it was. Nobody will admit to this.", "the chair was where it belongs", "the chair had moved", "The chair is back. You check it with a ruler. The Captain lends you the ruler."),
            I("The Single Sock", "One sock, left foot, was drying by the fire. The right one is still there, looking worried.", "both socks were there", "there was one sock", "The sock turns up. You decide not to ask why it is warm."),
            I("The Whole Pie", "It was a whole pie. Then it was most of a pie. Now it is a pie dish and an atmosphere.", "it was a whole pie", "it was mostly dish", "There is a second pie. There was always a second pie. Freddie is not an amateur."),
            I("The Frog Turned Round", "The frog in the picture frame has been turned to face the wall. He didn't do it himself. You checked.", "the frog was facing the room", "the frog was facing the wall", "The frog faces front again. He has never once blinked, and he does not blink now."),
            I("The Bookmark", "Somebody has moved your bookmark forty pages on. You now know who the uncle is.", "the bookmark was where you left it", "the bookmark had moved", "You go back forty pages and try to forget about the uncle."),
            I("The Unwound Clock", "The cuckoo clock has stopped at ten past four. At last, says everybody, and then, wait, who did that?", "the cuckoo was still going", "the clock had stopped", "You wind it up again. At four in the morning, you regret it."),
            I("The Good Scissors", "The good scissors have been used on wrapping paper. They were labeled. The label has been cut in half.", "the good scissors were in the drawer", "there was wrapping paper everywhere", "The scissors go back in the drawer, with a bigger label."),
            I("The Warm Spot", "Somebody has been in the dog bed, and it was not only the dogs.", "the dog bed was empty", "the dog bed was warm", "Everybody agrees it is a very good bed."),
            I("The Upside-Down Map", "The map of the house has been hung upside down. The greenhouse is now in the attic.", "the map was the right way up", "the map was upside down", "It is the right way up again. Two people have asked if you could put it back."),
            I("The Missing Queen", "The black queen has gone from the chessboard. In her place is a peppermint.", "the queen was on her square", "there was a peppermint on her square", "The queen is back. The peppermint played very well, considering."),
            I("The Empty Kettle", "Somebody used the last of the hot water and put the kettle back empty. There are laws about this.", "the kettle was full", "the kettle was empty", "The kettle is on again. You are brought the first cup, without a word."),
            I("The Humming", "Somebody was humming in the hallway, and now nobody in the house can stop.", "the house was quiet", "everybody was humming", "You know who started it. You don't know how it ends. It has been in your head since breakfast."),
            I("The Relabeled Spices", "Every jar on the spice rack now says CINNAMON.", "the jars said what they were", "the jars all said CINNAMON", "It takes an hour and a lot of sneezing to put right."),
            I("The Snowman's Nose", "There's a carrot missing from the kitchen, and a hole in the middle of somebody's face outside.", "the carrot was in the kitchen", "the carrot was gone", "He gets a new nose. It is a parsnip. It suits him."),
            I("The Portrait's Mustache", "The lady in the painting on the stairs has a mustache. She did not have one yesterday.", "she had no mustache", "she had a mustache", "It wipes off. She looks a little sorry to see it go."),
            I("The Borrowed Hat", "The detective's hat was on the hook. It came back an hour later, with leaves in it.", "the hat was on the hook", "the hook was empty", "The hat is on the hook. Freddie has started counting the leaves.", "freddie"),
            I("The Finished Crossword", "Somebody has filled in the last four answers in your crossword. In pen.", "it still had four to go", "it was finished", "Two of the answers are wrong. You feel a great deal better."),
            I("The Rearranged Shelf", "The books were in an order only Freddie understands. Now they are in order of how much they weigh.", "the books were in Freddie's order", "the books were in order of weight", "Freddie puts them back. It takes him the whole afternoon, and he hums.", "freddie"),
            I("The Tied Laces", "Every pair of shoes by the front door has been tied to every other pair.", "the shoes were in a row", "the shoes were one large shoe", "You undo the last knot. You put your own shoes on a high shelf."),
            I("The Doorbell", "The doorbell rang, and there was nobody there. It rang four more times. It was a very good day for nobody.", "nobody had touched the bell", "the bell had been rung five times", "The bell is quiet. Rufus is still barking at it, to be on the safe side.", "rufus"),
            I("The Eaten Bookmark", "It was a leather bookmark. There are toothmarks in what's left of it.", "the bookmark was in one piece", "the bookmark was in several", "You use a receipt now. Nobody has ever eaten a receipt."),
            I("The Honey", "There is honey on the banister. All of it. All the way down.", "the banister was clean", "the banister was sticky", "It takes three buckets. The dogs say they'd have done it for nothing."),
            I("The Missing Piece", "You had one piece to go. You went to make tea. You came back, and you had one piece to go, and no piece.", "the piece was on the table", "the piece was gone", "You put it in. It goes in with that small sound. There is nothing else like it."),
            I("The Blanket", "The blanket you said you didn't need has gone, and you need it.", "the blanket was on the chair", "the chair was bare", "It comes back folded. Somebody has put a cookie in it, by way of apology."),
            I("The Second Alarm", "Somebody set the alarm clock for half past four and put it inside the piano.", "the piano was only a piano", "there was a clock in the piano", "The clock is out of the piano. The piano is a bit flat about it.", "dial"),
            I("The Footprints", "There are footprints across the clean floor. They go in. They don't come out.", "the floor was clean", "there were footprints", "They took their shoes off at the end. That's all it was. You wish you hadn't lain awake."),
            I("The Swapped Portraits", "The two portraits in the hall have changed places. Now they're looking at each other, and it's awkward.", "the portraits were in their places", "the portraits had changed places", "You're about to swap them back. Then you leave them. They look happy."),
            I("The Whispering Vase", "Somebody has put a note in the vase. The note says NOT THIS ONE.", "the vase was empty", "there was a note in the vase", "You check the other vases. They all say it."),
            I("The Marmalade", "The lid is off the marmalade. So is the marmalade.", "the lid was on", "the jar was empty", "A new jar appears on Thursday. The label says YOURS, and is underlined twice."),
            I("The Rubber Duck", "There is a duck in the soup. It's rubber. The soup was tomato.", "it was only soup", "there was a duck in it", "The duck has been washed. The soup was, everybody admits, quite good."),
            I("The Left Glove", "Somebody has taken every left glove in the house. There are nine right hands outside getting cold.", "the gloves were in pairs", "there were only right ones", "They were in a drawer, sorted by size. It was a kind of filing."),
            I("The Telescope", "The telescope was pointed at Saturn. Now it's pointed at the bakery.", "it was pointed at Saturn", "it was pointed at the bakery", "You have a look before you move it. They've got the ones with the almonds."),
            I("The Squeaky Stair", "The third stair doesn't squeak any more. Somebody has fixed it, and now nobody can hear anybody coming.", "the third stair squeaked", "the third stair was silent", "You thank them. You hang a small bell on it."),
            I("The Paper Airplane", "A paper airplane has been thrown at the back of the Captain's head. It was folded out of his own rules.", "the rules were on the wall", "the rules were in the air", "He unfolds it, smooths it flat, and adds a rule. Then he folds it again, better.", "captain"),
            I("The Painted Bench", "The sign said WET PAINT. Somebody checked. There's a handprint.", "the paint was perfect", "there was a handprint", "It dries that way. In a year or two, it'll be the best thing about the bench."),
            I("The Loose Balloon", "There is a balloon on the ceiling of the hall. Nobody can reach it. It's somebody's birthday somewhere.", "the ceiling was only a ceiling", "there was a balloon on it", "It comes down by itself on Sunday. Everybody happens to be in the hall."),
            I("The Extra Place", "The table was laid for five. Now it's laid for six, and nobody knows who's coming.", "it was laid for five", "it was laid for six", "Nobody came. Ollie sat there. It was his place, it turned out.", "ollie"),
            I("The Sleeping Cuckoo", "Somebody has put a tiny blanket over the cuckoo.", "the cuckoo had no blanket", "the cuckoo had a blanket", "Nobody takes it off. The cuckoo comes out in it, at one, looking distinguished."),
            I("The Toast", "Somebody has taken one bite out of every slice of toast. One.", "the toast was whole", "every slice had a bite out of it", "You eat it anyway, from the other side."),
            I("The Wrong Postcard", "A postcard came for you, and somebody read it first. They've corrected the spelling.", "the postcard was on the mat", "the postcard had been corrected", "It says wish you were here. It's from Freddie. He was in the next room.", "freddie"),
            I("The Flower Bed", "Somebody has dug a hole in the flower bed, filled it in again, and patted it.", "the flower bed was tidy", "the flower bed had been dug", "You dig it up. It's a bone. You bury it again, and pat it."),
            I("The Tuba", "Somebody played one note on the tuba at dawn. It was a long one.", "it was peaceful", "it had been heard in the village", "The tuba is in the attic now. The village sent a card."),
            I("The Reserved Sign", "There's a sign on the sofa. It says RESERVED. It doesn't say who for.", "the sofa was anybody's", "the sofa was reserved", "You turn the sign over. It has your name on the back."),
            I("The Lamp", "The lamp in the study was on all night. Somebody was up reading, and won't say what.", "the lamp was off", "the lamp was on", "It was a book of puzzles. Every page is folded down at the corner. They were picking one for you."),
            I("The Second Snowball", "The first snowball hit the window. The second one hit the Captain.", "the Captain was dry", "the Captain was not", "There's a third one in the freezer. It has a label on it. It says LATER.", "captain"),
            I("The Quiet Piano", "One key on the piano doesn't work. There's a peppermint under it.", "every key worked", "the middle one didn't", "You eat the peppermint. The piano plays. That's the whole report."),
            I("The Lost Button", "A button is missing from the detective's coat, and he only noticed because it's the one he fiddles with.", "the coat had all its buttons", "the coat was one short", "You sew it back on. It's a bit crooked. He says it's his favorite one now.", "freddie"),
            I("The Shopping List", "Somebody has added things to the shopping list. It now ends: milk, eggs, bread, a pony.", "the list ended with bread", "the list ended with a pony", "There's no pony. There is a very small carrot, though, in case."),
            I("The Curtain Call", "The curtain backstage came down in the middle of the Captain's speech.", "the curtain was up", "the curtain was down", "Everybody clapped. The Captain has decided it was for the speech.", "captain"),
            I("The Thermostat", "It was a sensible temperature in here. Somebody has other ideas.", "it was a sensible temperature", "it was August", "You settle it by all sitting on the one sofa. It works better than the thermostat ever did."),
            I("The Suspicious Cake", "There's a cake on the side with a slice gone, and a second, smaller slice gone, as if that would even it up.", "the cake was round", "the cake was not", "You have a slice as well. For evidence."),
            I("The Warm Pillow", "Somebody has been asleep on your side of the bed. They've left a dent.", "the bed was made", "there was a dent in it", "The dent is about the right size. You put your head in it. It's quite comfortable."),
            I("The Password", "There's a password on the greenhouse door now. Nobody will say what it is.", "the door was only a door", "the door had a password", "It was please. It's always please."),
            I("The Tangled Lights", "The lights were in a neat coil. Now they are in a knot the size of a dog.", "the lights were in a coil", "the lights were in a knot", "You find the end of it. It's plugged in. It has been on this whole time."),
            I("The Ink Mustache", "The Captain fell asleep in a chair, and has woken up with a mustache.", "the Captain was clean-shaven", "the Captain was distinguished", "He's decided to grow a real one. It's going slowly.", "captain"),
            I("The Three Spoons", "There were six teaspoons in the drawer. Now there are three, and the plants look guilty.", "there were six spoons", "there were three", "They were holding up the tomatoes. Nobody had the heart to take them back."),
            I("The Wet Paintbrush", "Somebody has painted one brick of the fireplace blue. It's a nice blue.", "the bricks were all red", "one of them was blue", "You leave it. In a week, somebody has done a second one."),
            I("The Second Shadow", "There's a paper shadow stuck to the wall, and it isn't anybody's.", "the wall was bare", "the wall had a shadow", "It stays up. People have started waving to it."),
            I("The Empty Birdhouse", "There's a tiny sign on the birdhouse. It says TO LET.", "there was no sign", "there was a sign", "By the weekend there's a robin in it. The sign has been taken down from the inside."),
            I("The Wrapped Banana", "Every banana in the bowl has been gift-wrapped.", "they were bananas", "they were presents", "You unwrap one. It's exactly what you wanted."),
            I("The Rewritten Ending", "Somebody has written a happier ending in the back of the library book.", "it ended the usual way", "it ended happily", "You take the book back. A week later, there's a waiting list for it."),
            I("The Cold Tea", "You made a cup of tea and put it down. It's empty, and you didn't drink it.", "the cup was full", "the cup was empty", "There's another one next to you. It's hot. It just appears, sometimes. That's how you know you live here."),
            I("The Loud Boots", "Somebody has put bells on Freddie's boots. He thinks he's being followed.", "the boots were quiet", "the boots jingled", "He finds out in the bakery. He's kept them on.", "freddie"),
            I("The Missing Moon", "There was a paper moon in the window backstage. There's a paper hook there now.", "the moon was in the window", "there was only a hook", "It's over the dog bed. They'd been having trouble sleeping."),
            I("The Backwards Sign", "The sign on the workshop says NEPO.", "the sign said OPEN", "the sign said NEPO", "Dial has turned it round. Dial says it was better before, but harder.", "dial"),
            I("The Chocolate Coins", "The chocolate coins have all been opened, eaten, and closed again.", "they were chocolate", "they were only foil", "Somebody leaves you a real coin in one of them. It's the best one of the lot."),
            I("The Long Scarf", "Somebody has been knitting the red scarf in secret. It was four feet long. It's nine.", "the scarf was four feet long", "the scarf was nine", "It goes round both of you now. That was the plan."),
            I("The Hidden Alarm", "Something in the lecture room beeps, every eleven minutes, and nobody can find it.", "the lecture room was quiet", "something was beeping", "It was in the Professor's hat. He'd thought it was an idea.", "aha"),
            I("The Letter to the Dogs", "A letter came for Ollie and Rufus. It's been opened and it smells of ham.", "the letter was sealed", "the letter was open", "It's from the dog next door. It's mostly paw prints. They've had it framed.", "ollie", "rufus"),
            I("The Fifth Candle", "There were four candles on the mantel. Now there are five, and one of them is a carrot.", "there were four candles", "there were five", "It burns surprisingly well. The whole room smells of soup."),
            I("The Last Page", "The last page has been torn out of your puzzle book. It's the one with the answers.", "the answers were in the back", "the answers were gone", "You finish it without them. That was the idea, wasn't it?"),
            I("The Sandcastle", "There's a sandcastle in the hall. It's four hundred miles to the sea.", "there was no sandcastle", "there was a sandcastle", "Nobody will sweep it up. It's got a flag. Gola says it isn't hers.", "gola"),
        };

        /// <summary>Days that get their own, whatever the pack says.</summary>
        public static Incident Special(DateTime day)
        {
            if (day.Month == 1 && day.Day == 1 && day.Year != 2027) return null;      // the desk is only new once
            switch (day.Month * 100 + day.Day)
            {
                case 101: return I("The First One", "It's January. There's a desk under the window that wasn't there last year, and on it there was a card with your name on. Somebody has read the card first.", "the card was sealed", "the card had been opened", "You read it anyway. It still says the same thing. One a day, all year.");
                case 214: return I("The Anonymous Valentine", "There's a card on the desk. It isn't signed. The handwriting has been disguised, badly, by somebody who wanted to be caught.", "there was no card", "there was a card", "There's another one behind it. That one's signed.");
                case 401: return I("The Fool's Errand", "Somebody has swapped the salt and the sugar, the clocks, and two of the doors. It's the first of April, so today every single clue is a lie.", "the salt was salt", "the salt was sugar", "The tea was undrinkable. It was the best morning of the month.");
                case 704: return I("The Early Firework", "There was a box of fireworks for tonight. Somebody couldn't wait for tonight.", "the box was full", "there was a bang", "The rest of them go up at nine. Rufus watches from under your coat.");
                case 1031: return I("The Second Ghost", "There were nine people at the party and ten sheets. One of the ghosts keeps eating the candy.", "the candy bowl was full", "the candy bowl was empty", "The sheet comes off. Nobody can say who the tenth one was. It waved, though.");
                case 1224: return I("The Early Present", "One of the presents has been opened, looked in, and done up again. The tape gives it away.", "the present was wrapped", "the present had been peeked at", "It has your name on it. You're not to look. You already know who peeked, and that's enough for one night.");
                case 1225: return I("Another One", "It's Christmas morning, and there's a case on the desk, because there's always a case on the desk. Somebody has tied a ribbon round it.", "there was no ribbon", "there was a ribbon", "It's been a year. He did say he had another one.");
                case 1231: return I("The Last of the Year", "Somebody has turned the calendar to January already. There are hours left.", "it was still December", "it said January", "You turn it back. There's no hurry. There'll be another one tomorrow.");
            }
            return null;
        }

        /// <summary>He wrote the card, so of course he had read it.</summary>
        public const string FirstExcuse = "\"I wrote it,\" says Freddie. \"I was only checking the spelling.\"";

        // ------------------------------------------------------------ what is said round it

        public const string Welcome =
            "There's a desk under the window. It wasn't there yesterday.\n\nOn it there's a lamp, a calendar with one page showing, and an envelope with today's date on it.";
        public const string WelcomeCard =
            "The card says:\n\nYou asked if I had another one.\n\nOne a day. All year.";
        public const string Tomorrow = "\"Don't worry,\" says Freddie. \"There'll be another one tomorrow.\"";
        /// <summary>For getting it in one, without the Professor.</summary>
        public static readonly string[] FirstGo =
        {
            "\"First go,\" says Freddie. \"I don't know why I bother hiding them.\"",
            "\"In one,\" says Freddie. \"Show-off.\"",
            "\"That's the one,\" says Freddie. \"Never in doubt.\"",
            "\"Straight there,\" says Freddie. \"I'm going to have to make them harder.\"",
            "\"How do you do that?\" says Freddie. He's asked before. He really wants to know.",
        };

        /// <summary>When the last piece goes in. Three hundred and sixty-five of them.</summary>
        public const string Whole = "That's all of it. All four of you.";

        private static Person P(string key, string name, params string[] excuses) => new Person { Key = key, Name = name, Excuses = excuses };
        private static Incident I(string title, string opening, string before, string after, string closing, params string[] not) =>
            new Incident { Title = title, Opening = opening, Before = before, After = after, Closing = closing, Not = not };
    }
}
