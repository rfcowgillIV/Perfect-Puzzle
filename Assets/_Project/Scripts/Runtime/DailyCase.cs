using System;
using System.Collections.Generic;
using System.Linq;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// "...Have you got another one?"
    ///
    /// One small case for every day there is, made from nothing but the date,
    /// so that the same day is the same case on any machine and there is no
    /// list of them to run out.
    ///
    /// Three kinds. FACTS is a table and some clues about whoever did it. ORDER
    /// is who came down when. LIARS is what everybody says. The week goes round
    /// all three and gets steadily worse, which was Dial's idea.
    ///
    /// Everything it hands out has been solved here first by trying every
    /// answer: exactly one fits, and there is no clue you could do without.
    /// There is no Unity in this file, so Tools/daily can try ten years of them
    /// at a time.
    /// </summary>
    public class DailyCase
    {
        public enum Kinds { Facts, Order, Liars }

        public class Suspect
        {
            public DailyText.Person Who;
            /// <summary>What is written on his card. Empty when there is nothing to know about him but his name.</summary>
            public string[] Facts = Array.Empty<string>();
            /// <summary>What he says, on the days when they all say something.</summary>
            public string Says;
            internal int Room, Thing, Hour;
        }

        public DateTime Date;
        /// <summary>1 on the first of January 2027.</summary>
        public int Number;
        public Kinds Kind;
        public DailyText.Incident What;
        public Suspect[] Suspects;
        public string[] Clues = Array.Empty<string>();
        /// <summary>How much of it to believe.</summary>
        public string Rule;
        /// <summary>The line above the cards.</summary>
        public string Setting;
        public string Question;
        public int Answer;
        public string Excuse;

        /// <summary>Why it cannot have been him. Never asked about the answer.</summary>
        public Func<int, string> Why;

        public string Title => What.Title;

        private static readonly DateTime First = new DateTime(2027, 1, 1);

        public static int NumberOf(DateTime day) => (day.Date - First).Days + 1;
        public static DateTime DayOf(int number) => First.AddDays(number - 1);

        // ------------------------------------------------------------ dice

        /// <summary>
        /// Our own, because System.Random is allowed to change between one
        /// version of .NET and the next, and yesterday's case is not.
        /// </summary>
        private class Dice
        {
            private ulong _s;
            public Dice(long seed)
            {
                _s = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL);
                for (int i = 0; i < 4; i++) Next();
            }

            private ulong Next()
            {
                unchecked
                {
                    ulong z = _s += 0x9E3779B97F4A7C15UL;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }

            public int Of(int n) => (int)(Next() % (ulong)n);
            public T One<T>(IReadOnlyList<T> from) => from[Of(from.Count)];

            public List<T> Shuffled<T>(IEnumerable<T> things)
            {
                var l = things.ToList();
                for (int i = l.Count - 1; i > 0; i--) { int j = Of(i + 1); (l[i], l[j]) = (l[j], l[i]); }
                return l;
            }
        }

        /// <summary>
        /// The nth card off a pack that is shuffled again each time it runs
        /// out, and never deals the same one twice running across the join.
        /// </summary>
        private static int Dealt(int n, int cards, int salt)
        {
            int round = Div(n, cards), at = n - round * cards;
            List<int> Pack(int r) => new Dice(salt * 1000003L + r).Shuffled(Enumerable.Range(0, cards));
            List<int> now = Pack(round), before = Pack(round - 1);
            // Whatever came up in the last quarter of the old pack goes to the back half of the new one.
            var recent = new HashSet<int>(before.Skip(cards - cards / 4));
            now = now.Where(c => !recent.Contains(c)).Take(cards / 4).Concat(now.Except(now.Where(c => !recent.Contains(c)).Take(cards / 4))).ToList();
            return now[at];
        }

        /// <summary>Who did each of them and what he said about it, one pack of crimes after another.</summary>
        private static readonly List<(int who, int excuse)[]> Rounds = new List<(int, int)[]>();
        private static readonly List<int[]> Packs = new List<int[]>();

        /// <summary>
        /// Whose turn it is to have done it.
        ///
        /// Nobody does it twice in the same few days, no crime goes back to
        /// anybody who has done it lately, and nobody gives an excuse again
        /// until he has been through all of his. That takes knowing what came
        /// before, so it is dealt in order from the first of January.
        /// </summary>
        private static (int who, int excuse) Turn(int number)
        {
            int people = DailyText.Cast.Length, crimes = DailyText.Incidents.Length, round = number / crimes;
            while (Rounds.Count <= round)
            {
                int r = Rounds.Count;
                var dice = new Dice(23 * 1000003L + r);
                int[] crime = Enumerable.Range(0, crimes).Select(i => Dealt(r * crimes + i, crimes, 11)).ToArray();
                Packs.Add(crime);
                // Who has done each of these, the last five times it came up.
                HashSet<int>[] lately = crime.Select(c => new HashSet<int>(Enumerable.Range(Math.Max(0, r - 5), Math.Min(5, r))
                    .Select(b => Rounds[b][Array.IndexOf(Packs[b], c)].who))).ToArray();
                var turns = new (int who, int excuse)[crimes];
                Rounds.Add(turns);
                for (int i = 0; i < crimes; i++)
                {
                    int at = r * crimes + i;
                    int Since(int p) { for (int b = 1; b <= Math.Min(at, 8); b++) if (Rounds[(at - b) / crimes][(at - b) % crimes].who == p) return b; return 9; }
                    string[] not = DailyText.Incidents[crime[i]].Not;
                    List<int> may = dice.Shuffled(Enumerable.Range(0, people).Where(p => !not.Contains(DailyText.Cast[p].Key)));
                    int who = may.OrderByDescending(p => Math.Min(Since(p), 5) + (lately[i].Contains(p) ? -20 : 0)).First();
                    int nth = Rounds.Sum(t => t.Take(t == turns ? i : crimes).Count(x => x.who == who));
                    turns[i] = (who, nth);
                }
            }
            return Rounds[round][number % crimes];
        }

        /// <summary>All eight of his, in some order, before any of them comes round again.</summary>
        private static string ExcuseFor(int number)
        {
            (int who, int nth) = Turn(number);
            string[] his = DailyText.Cast[who].Excuses;
            return his[new Dice(31 * 1000003L + who).Shuffled(Enumerable.Range(0, his.Length))[nth % his.Length]];
        }

        private static int Div(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        // ------------------------------------------------------------ making one

        public static DailyCase For(DateTime day)
        {
            day = day.Date;
            var c = new DailyCase { Date = day, Number = NumberOf(day) };
            var dice = new Dice(c.Number * 7919L + 40507);
            c.What = DailyText.Special(day) ?? DailyText.Incidents[Dealt(c.Number, DailyText.Incidents.Length, 11)];
            bool first = c.Number == 1;
            DailyText.Person culprit = first ? DailyText.Cast.First(p => p.Key == "freddie") : DailyText.Cast[Turn(c.Number).who];
c.Excuse = first ? DailyText.FirstExcuse : ExcuseFor(c.Number);

            bool fool = day.Month == 4 && day.Day == 1;
            DayOfWeek w = day.DayOfWeek;
            c.Kind = fool || first ? Kinds.Facts : w == DayOfWeek.Tuesday || w == DayOfWeek.Friday ? Kinds.Order
                   : w == DayOfWeek.Wednesday || w == DayOfWeek.Saturday ? Kinds.Liars : Kinds.Facts;

            for (int go = 0; go < 4000; go++)
            {
                bool made = c.Kind switch
                {
                    Kinds.Order => c.MakeOrder(dice, culprit, w == DayOfWeek.Friday ? 5 : 4),
                    Kinds.Liars => c.MakeLiars(dice, culprit, w == DayOfWeek.Saturday),
                    _ => fool ? c.MakeFacts(dice, culprit, 5, 3, 4, Lies.All)
                       : w == DayOfWeek.Monday || first ? c.MakeFacts(dice, culprit, 4, 2, 3, Lies.None)
                       : w == DayOfWeek.Sunday ? c.MakeFacts(dice, culprit, 6, 4, 4, Lies.One)
                       : c.MakeFacts(dice, culprit, 5, 3, 4, Lies.None)
                };
                if (made) return c;
            }
            throw new InvalidOperationException($"DailyCase: could not make one for {day:yyyy-MM-dd}.");
        }

        private static List<DailyText.Person> Line(Dice dice, DailyText.Person culprit, int n, int mostDogs = 2)
        {
            var others = dice.Shuffled(DailyText.Cast.Where(p => p != culprit));
            var l = new List<DailyText.Person> { culprit };
            foreach (DailyText.Person p in others)
                if (l.Count < n && (!p.Dog || l.Count(x => x.Dog) < mostDogs)) l.Add(p);
            return dice.Shuffled(l);
        }

        private static string Hour(int h) => $"{h} o'clock";
        private static readonly string[] Words = { "none", "one", "two", "three", "four", "five", "six" };
        private static readonly string[] Nth = { "first", "second", "third", "fourth", "fifth", "sixth" };
        private static readonly string[] HalfPast = { "", "", "", "", "half past four", "half past five", "half past six", "half past seven", "half past eight", "half past nine", "half past ten" };

        // ------------------------------------------------------------ a table, and some clues about whoever did it

        private enum Lies { None, One, All }

        private class Clue
        {
            public string Sort, Text;
            public bool[] Fits;         // for each suspect: is this true, if it was him?
        }

        private bool MakeFacts(Dice dice, DailyText.Person culprit, int n, int fewest, int most, Lies lies)
        {
            var people = Line(dice, culprit, n);
            int[] rooms = dice.Shuffled(Enumerable.Range(0, DailyText.Rooms.Length)).Take(3).ToArray();
            int[] things = dice.Shuffled(Enumerable.Range(0, DailyText.Things.Length)).Take(3).ToArray();
            int[] hours = dice.Shuffled(Enumerable.Range(n == 4 ? 6 : 5, n == 6 ? 6 : 5)).Take(n).ToArray();
            Suspect[] s = people.Select((p, i) => new Suspect { Who = p, Room = dice.One(rooms), Thing = dice.One(things), Hour = hours[i] }).ToArray();
            if (rooms.Any(r => s.All(x => x.Room != r)) || things.Any(t => s.All(x => x.Thing != t))) return false;
            int who = people.IndexOf(culprit);

            List<Clue> all = dice.Shuffled(FactClues(s, rooms, things));
            if (n == 4) all = all.Where(k => k.Sort != "unless" && k.Sort != "either" && k.Sort != "behind").ToList();

            var picked = new List<Clue>();
            if (lies == Lies.One)
            {
                // Try handfuls until only one person makes exactly one of them a lie.
                foreach (Clue k in all)
                {
                    if (picked.Count == most) break;
                    if (picked.Any(p => p.Sort == k.Sort)) continue;
                    if (!k.Fits[who] && picked.Any(p => !p.Fits[who])) continue;
                    if (k.Fits.All(f => f) || k.Fits.All(f => !f)) continue;
                    picked.Add(k);
                }
                if (picked.Count < fewest || picked.Count(p => !p.Fits[who]) != 1) return false;
                int[] wrong = Enumerable.Range(0, n).Select(i => picked.Count(p => !p.Fits[i])).ToArray();
                if (wrong.Count(x => x == 1) != 1) return false;
                // Somebody all four of them point at, and it isn't him.
                if (wrong.Count(x => x == 0) != 1) return false;
                Why = i => wrong[i] == 0
                    ? $"Not {people[i].Name}. That fits every one of the clues, and one of them is a lie."
                    : $"Not {people[i].Name}. That would make {Words[wrong[i]]} of the clues lies, and there's only one.";
            }
            else
            {
                bool truth = lies == Lies.None;
                bool Ok(Clue k, int i) => k.Fits[i] == truth;
                var left = Enumerable.Range(0, n).ToList();
                foreach (Clue k in all)
                {
                    if (left.Count == 1) break;
                    if (!Ok(k, who) || picked.Any(p => p.Sort == k.Sort)) continue;
                    int gone = left.Count(i => !Ok(k, i));
                    if (gone == 0 || gone > (n == 4 ? 2 : 1 + left.Count / 3)) continue;
                    picked.Add(k);
                    left.RemoveAll(i => !Ok(k, i));
                }
                if (left.Count != 1) return false;
                for (int j = picked.Count - 1; j >= 0; j--)
                {
                    var rest = picked.Where((_, x) => x != j).ToList();
                    if (Enumerable.Range(0, n).Count(i => rest.All(k => Ok(k, i))) == 1) picked = rest;
                }
                if (picked.Count < fewest || picked.Count > most) return false;
                picked = dice.Shuffled(picked);
                Why = i =>
                {
                    int k = picked.FindIndex(p => !Ok(p, i));
                    return truth ? $"Not {people[i].Name}. Have another look at the {Nth[k]} clue."
                                 : $"Not {people[i].Name}. That would make the {Nth[k]} clue true, and today they're all lies.";
                };
            }

            foreach (Suspect x in s) x.Facts = new[] { DailyText.Rooms[x.Room].name, DailyText.Things[x.Thing].name, Hour(x.Hour) };
            Suspects = s;
            Clues = picked.Select(k => k.Text).ToArray();
            Answer = who;
            Setting = "Where they'd been, what they had with them, and when they went past.";
            Rule = lies == Lies.None ? "Every clue is true." : lies == Lies.One ? "Exactly one of these clues is a lie." : "Every one of these clues is a lie.";
            Question = "Who did it?";
            return true;
        }

        private List<Clue> FactClues(Suspect[] s, int[] rooms, int[] things)
        {
            var l = new List<Clue>();
            void Add(string sort, string text, Func<Suspect, bool> fits) => l.Add(new Clue { Sort = sort, Text = text, Fits = s.Select(fits).ToArray() });
            string Room(int r) => DailyText.Rooms[r].name;
            string From(int r) => Room(r) == "backstage" ? "backstage" : "from " + Room(r);
            string Thing(int t) => DailyText.Things[t].name;
            string The(int t) => "the " + Thing(t).Substring(Thing(t).IndexOf(' ') + 1);

            foreach (int r in rooms)
            {
                Add("notroom", $"There's no {DailyText.Rooms[r].trace} anywhere, so it wasn't anybody {From(r)}.", x => x.Room != r);
                foreach (int q in rooms)
                    if (q > r) Add("room", $"There's a trace of {DailyText.Rooms[r].trace}, or possibly {DailyText.Rooms[q].trace}. It was somebody {From(r)} or {From(q)}.", x => x.Room == r || x.Room == q);
                foreach (int t in things)
                {
                    Add("unless", $"If it was somebody {From(r)}, then it was somebody with {Thing(t)}.", x => x.Room != r || x.Thing == t);
                    Add("either", $"Either they'd been {(Room(r) == "backstage" ? "" : "in ")}{Room(r)} or they had {Thing(t)}. Not both.", x => x.Room == r != (x.Thing == t));
                }
            }
            foreach (int t in things)
            {
                Add("notthing", $"There's no sign of {DailyText.Things[t].trace}, so it wasn't anybody with {Thing(t)}.", x => x.Thing != t);
                foreach (int u in things)
                    if (u > t) Add("thing", $"There's {DailyText.Things[t].trace}, unless it's {DailyText.Things[u].trace}. It was somebody with {Thing(t)} or {Thing(u)}.", x => x.Thing == t || x.Thing == u);
            }
            for (int h = 5; h < 10; h++)
            {
                int at = h;
                Add("after", $"At {HalfPast[h]}, {What.Before}. It was somebody who went past after that.", x => x.Hour > at);
                Add("before", $"By {HalfPast[h]}, {What.After}. It was somebody who'd already been past.", x => x.Hour <= at);
            }
            Add("company", "Whoever it was, somebody else had been in the same room.", x => s.Any(y => y != x && y.Room == x.Room));
            Add("company", "Whoever it was had a room to themselves. Nobody else had been in it.", x => s.All(y => y == x || y.Room != x.Room));
            Add("shared", "Whoever it was, somebody else was carrying the same thing.", x => s.Any(y => y != x && y.Thing == x.Thing));
            Add("shared", "Nobody else was carrying what they were carrying.", x => s.All(y => y == x || y.Thing != x.Thing));
            foreach (int t in things)
                Add("behind", $"The last person to go past before them had {Thing(t)}.", x =>
                {
                    Suspect last = s.Where(y => y.Hour < x.Hour).OrderByDescending(y => y.Hour).FirstOrDefault();
                    return last != null && last.Thing == t;
                });
            foreach (Suspect y in s)
            {
                Suspect than = y;
                Add("than", $"Whoever did it went past later than {y.Who.Name} did.", x => x.Hour > than.Hour);
                Add("than", $"Whoever did it went past earlier than {y.Who.Name} did.", x => x.Hour < than.Hour);
            }
            return l;
        }

        // ------------------------------------------------------------ who came down when

        private static List<int[]> Orders(int n)
        {
            var l = new List<int[]>();
            void Go(int[] so, int k)
            {
                if (k == n) { l.Add((int[])so.Clone()); return; }
                for (int i = k; i < n; i++) { (so[k], so[i]) = (so[i], so[k]); Go(so, k + 1); (so[k], so[i]) = (so[i], so[k]); }
            }
            Go(Enumerable.Range(0, n).ToArray(), 0);
            return l;
        }

        private bool MakeOrder(Dice dice, DailyText.Person culprit, int n)
        {
            var people = Line(dice, culprit, n);
            int who = people.IndexOf(culprit);
            // place[i] is when person i came down, from nought.
            int[] place = dice.Shuffled(Enumerable.Range(0, n)).ToArray();
            string N(int i) => people[i].Name;
            string C(int i) => people[i].Start;

            var all = new List<(string sort, string text, Func<int[], bool> fits)>();
            void Add(string sort, string text, Func<int[], bool> fits) { if (fits(place)) all.Add((sort, text, fits)); }
            for (int a = 0; a < n; a++)
            {
                int i = a;
                for (int k = 0; k < n; k++) { int at = k; Add("not", $"{C(i)} wasn't {(k == n - 1 ? "last" : Nth[k])}.", p => p[i] != at); }
                Add("ends", $"{C(i)} was either first or last.", p => p[i] == 0 || p[i] == n - 1);
                for (int b = 0; b < n; b++)
                {
                    int j = b;
                    if (j == i) continue;
                    Add("before", $"{C(i)} came down before {N(j)}.", p => p[i] < p[j]);
                    Add("right", $"{C(i)} came down right behind {N(j)}.", p => p[i] == p[j] + 1);
                    if (j < i) continue;
                    Add("apart", $"{C(i)} and {N(j)} didn't come down one after the other.", p => Math.Abs(p[i] - p[j]) != 1);
                    Add("one", $"Exactly one person came down between {N(i)} and {N(j)}.", p => Math.Abs(p[i] - p[j]) == 2);
                    if (n > 4) Add("two", $"Exactly two people came down between {N(i)} and {N(j)}.", p => Math.Abs(p[i] - p[j]) == 3);
                    for (int m = 0; m < n; m++)
                    {
                        int c = m;
                        if (c != i && c != j) Add("among", $"{C(c)} came down after one of {N(i)} and {N(j)}, and before the other.", p => p[c] > Math.Min(p[i], p[j]) && p[c] < Math.Max(p[i], p[j]));
                    }
                }
            }

            var orders = Orders(n);
            var left = orders;
            var picked = new List<(string sort, string text, Func<int[], bool> fits)>();
            foreach (var k in dice.Shuffled(all))
            {
                if (left.Count == 1) break;
                if (picked.Count(p => p.sort == k.sort) >= (k.sort == "not" || k.sort == "before" ? 2 : 1)) continue;
                var next = left.Where(k.fits).ToList();
                if (next.Count == left.Count) continue;
                picked.Add(k);
                left = next;
            }
            if (left.Count != 1) return false;
            for (int j = picked.Count - 1; j >= 0; j--)
            {
                var rest = picked.Where((_, x) => x != j).ToList();
                if (orders.Count(o => rest.All(k => k.fits(o))) == 1) picked = rest;
            }
            int sorts = picked.Select(k => k.sort).Distinct().Count();
            if (picked.Count < (n == 4 ? 3 : 4) || picked.Count > (n == 4 ? 4 : 5) || sorts < 3) return false;
            picked = dice.Shuffled(picked);

            Suspects = people.Select(p => new Suspect { Who = p }).ToArray();
            Clues = picked.Select(k => k.text).ToArray();
            Answer = who;
            int when = place[who];
            Setting = "They came down one at a time. " + (when == 0
                ? $"By the time the second one got there, {What.After}."
                : when == n - 1
                    ? $"When the {Nth[n - 2]} one left, {What.Before}."
                    : $"When the {Nth[when]} one got there, {What.Before}. By the time the {Nth[when + 1]} one did, {What.After}.");
            Rule = "Every clue is true.";
            Question = when == n - 1 ? "So who came down last?" : $"So who came down {Nth[when]}?";
            Why = i => $"Not {N(i)}. {C(i)} came down {(place[i] == n - 1 ? "last" : Nth[place[i]])}.";
            return true;
        }

        // ------------------------------------------------------------ what they all say

        private bool MakeLiars(Dice dice, DailyText.Person culprit, bool two)
        {
            int n = two ? 5 : 4;
            var people = Line(dice, culprit, n, 1);
            int who = people.IndexOf(culprit);
            string N(int i) => people[i].Name;

            var says = new (string sort, string text, Func<int, bool> fits)[n];
            for (int a = 0; a < n; a++)
            {
                int i = a;
                var can = new List<(string sort, string text, Func<int, bool> fits)> { ("me", "It wasn't me.", c => c != i) };
                for (int b = 0; b < n; b++)
                {
                    int j = b;
                    if (j == i) continue;
                    can.Add(("was", $"It was {N(j)}.", c => c == j));
                    can.Add(("wasnt", $"It wasn't {N(j)}.", c => c != j));
                    if (!two && !people[i].Dog)
                    {
                        can.Add(("liar", $"{people[j].Start} is lying.", c => c == j));
                        can.Add(("honest", $"{people[j].Start} is telling the truth.", c => c != j));
                    }
                    for (int m = j + 1; m < n; m++)
                    {
                        int k = m;
                        if (k != i && !people[i].Dog) can.Add(("or", $"It was {N(j)} or {N(k)}.", c => c == j || c == k));
                    }
                }
                says[i] = dice.One(can.GroupBy(k => k.sort).ToList()[dice.Of(can.Select(k => k.sort).Distinct().Count())].ToList());
            }

            foreach (var g in says.GroupBy(k => k.sort)) if (g.Count() > 2) return false;
            if (says.Select(k => k.text).Distinct().Count() < n) return false;
            if (says.Count(k => k.sort == "me") > 1) return false;

            int[] lying = Enumerable.Range(0, n).Select(c => Enumerable.Range(0, n).Count(i => !says[i].fits(c))).ToArray();
            bool Works(int c) => two ? lying[c] == 2 : lying[c] == 1 && !says[c].fits(c);
            for (int c = 0; c < n; c++) if (Works(c) != (c == who)) return false;
            // On a Saturday, not both of them somebody who only said so to be difficult.
            if (two && Enumerable.Range(0, n).Any(i => says[i].sort == "was" && Enumerable.Range(0, n).Count(j => says[j].text == says[i].text) > 1)) return false;

            Suspects = people.Select((p, i) => new Suspect { Who = p, Says = p.Dog ? Silently(says[i].sort, says[i].text.Replace("It wasn't ", "").Replace("It was ", "").TrimEnd('.'), says[i].text) : $"\"{says[i].text}\"" }).ToArray();
            Clues = Array.Empty<string>();
            Answer = who;
            Setting = "You asked all of them. This is what they said.";
            Rule = two ? "Exactly two of them are lying. Whoever did it might not be one of them." : "Only the one who did it is lying.";
            Question = "Who did it?";
            Why = i =>
            {
                if (two) return $"Not {N(i)}. Then there'd be {(lying[i] == 0 ? "nobody" : Words[lying[i]])} lying, and there are two.";
                if (says[i].fits(i)) return $"Not {N(i)}. Then what {N(i)} said would be true, and whoever did it is lying.";
                int other = Enumerable.Range(0, n).First(j => j != i && !says[j].fits(i));
                return $"Not {N(i)}. Then {N(other)} would be lying as well, and only one of them is.";
            };
            return true;
        }

        /// <summary>The dogs are witnesses too. It is only that they do it with their eyebrows.</summary>
        private static string Silently(string sort, string whom, string text) =>
            sort == "me" ? $"Looks at the ceiling. (\"{text}\")"
            : sort == "was" ? $"Stares hard at {whom}. (\"{text}\")"
            : $"Sits on {whom}'s foot. (\"{text}\")";
    }
}
