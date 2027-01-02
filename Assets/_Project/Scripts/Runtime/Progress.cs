using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// How much of it he has done, and what is left.
    ///
    /// Nothing here is a new thing to keep except which cases have been
    /// solved. What he has done stays done: starting the hunt again puts the
    /// pieces back, and it does not take them off this page.
    /// </summary>
    public static class Progress
    {
        private const string CasesKey = "cases.v1", EverKey = "done.v1";
        private const int LetterBit = 7, YearBit = 8;

        private static int Get(string key) { try { return PlayerPrefs.GetInt(key, 0); } catch (Exception) { return 0; } }
        private static void Put(string key, int v) { try { PlayerPrefs.SetInt(key, v); PlayerPrefs.Save(); } catch (Exception) { /* true until the page is closed */ } }

        public static void Solve(string scene)
        {
            int n = GameFlow.CaseNumber(scene);
            if (n > 0) Put(CasesKey, Get(CasesKey) | 1 << (n - 1));
        }

        /// <summary>Anybody who was playing before this was counted gets what he must have done to be where he is.</summary>
        private static int Cases
        {
            get
            {
                int mask = Get(CasesKey), before = House.GameFinished || GameFlow.Reached == GameFlow.HomeScene ? GameFlow.CaseCount : Mathf.Max(0, GameFlow.CaseNumber(GameFlow.Reached ?? "") - 1);
                return mask | (1 << before) - 1;
            }
        }

        /// <summary>Called before anything is put back, and whenever the page is opened.</summary>
        public static int Ever()
        {
            int was = Get(EverKey), now = was;
            for (int i = 0; i < House.Pieces; i++) if (House.Has((House.Place)i)) now |= 1 << i;
            if (House.LetterRead) now |= 1 << LetterBit;
            if (Woods.Wound) now |= 1 << YearBit;
            if (now != was) Put(EverKey, now);
            return now;
        }

        private static int Count(int mask, int of) { int n = 0; for (int i = 0; i < of; i++) if ((mask & 1 << i) != 0) n++; return n; }

        public static int Percent
        {
            get
            {
                int ever = Ever();
                return 10 * Count(Cases, 6) + (House.GameFinished ? 5 : 0) + 2 * Count(ever, 7) + ((ever & 1 << LetterBit) != 0 ? 6 : 0)
                     + ((ever & 1 << YearBit) != 0 ? 6 : 0) + GalleryPanel.Seen;
            }
        }

        /// <summary>What there is, and how far along it is. Nothing he has not got to yet is given away.</summary>
        public static IEnumerable<(string what, string howFar, bool done)> Rows()
        {
            int ever = Ever(), cases = Count(Cases, 6), pieces = Count(ever, 7), seen = GalleryPanel.Seen, all = GalleryText.Pictures.Length;
            bool home = House.GameFinished, letter = (ever & 1 << LetterBit) != 0, year = (ever & 1 << YearBit) != 0;
            const string Later = "? ? ?";
            yield return ("The six cases", $"{cases} of 6", cases == 6);
            yield return (cases == 6 ? "Bringing it home" : Later, home ? "Done" : "Not yet", home);
            yield return (home ? "Christmas morning: the jigsaw" : Later, home ? $"{pieces} of 7 pieces" : "Not yet", pieces == 7);
            yield return (pieces == 7 ? "What's behind the bookcase" : Later, letter ? "Found" : "Not yet", letter);
            yield return (letter ? "The last present" : Later, year ? "Done" : letter && Woods.Lantern ? "Opened" : "Not yet", year);
            yield return (letter ? "The gallery" : Later, letter ? $"{seen} of {all} pictures" : "Not yet", seen == all);
            if (Daily.Open) yield return ("The desk: a case a day, all year", $"{Daily.Count} solved", false);
        }

        /// <summary>The one line he opened the page for.</summary>
        public static string Next()
        {
            int cases = Cases;
            for (int i = 0; i < 6; i++) if ((cases & 1 << i) == 0) return $"Next: Case {i + 1}.";
            if (!House.GameFinished) return "Next: take the puzzle home.";
            int ever = Ever();
            if ((ever & 1 << LetterBit) == 0)
            {
                string[] left = Enumerable.Range(0, House.Pieces).Where(i => !House.Has((House.Place)i)).Select(i => House.NameOf((House.Place)i)).ToArray();
                if (left.Length > 0) return "Next: there's a jigsaw piece in every room. Still to find: " + string.Join(", ", left) + ".";
                if (!House.Built) return "Next: put the jigsaw together, on the table at home.";
                return House.BookcaseOpen ? "Next: go through the bookcase, at home." : "Next: tap the bookcase, at home.";
            }
            if ((ever & 1 << YearBit) == 0) return Woods.Lantern ? "Next: out through the garden gate, and wind the clock." : "Next: there's one present left, on the sledge in the garden.";
            if (GalleryPanel.Seen < GalleryText.Pictures.Length) return "Next: the gallery. It's off the library, behind the bookcase.";
            return "That's everything. There's a new case on the desk every day.";
        }
    }
}
