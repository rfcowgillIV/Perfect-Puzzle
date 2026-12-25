using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Which of them have been solved.
    ///
    /// The desk turns up once he has read the letter and it is January, one way
    /// or the other: because the calendar says so, or because he has wound the
    /// clock. After that it is there for good, even if he starts the hunt again.
    /// </summary>
    public static class Daily
    {
        private const string Saved = "daily.v1", There = "daily.open", Met = "daily.met";

        /// <summary>Across and down. The same cut as Tools/gen_daily.py.</summary>
        public const int Across = 27, Down = 14, Days = 365;

        private static StringBuilder _goes;
        private static int _pretend;

        /// <summary>Set by the button on the title, which is for the desk and not for a walk round the house.</summary>
        public static bool Straight;

        public static int Today => _pretend > 0 ? _pretend : Mathf.Max(1, DailyCase.NumberOf(DateTime.Now));

        public static bool Open
        {
            get
            {
                if (_pretend > 0 || Flag(There)) return true;
                if (!House.LetterRead || !Woods.Wound && DailyCase.NumberOf(DateTime.Now) < 1) return false;
                Raise(There);
                return true;
            }
        }

        public static bool Welcomed => Flag(Met);
        public static void Welcome() => Raise(Met);

        /// <summary>How many goes it took, or nought for not yet.</summary>
        public static int Goes(int number)
        {
            Load();
            return number >= 1 && number <= _goes.Length ? _goes[number - 1] - '0' : 0;
        }

        public static bool Solved(int number) => Goes(number) > 0;

        public static void Solve(int number, int goes)
        {
            Load();
            if (number < 1 || Solved(number)) return;
            while (_goes.Length < number) _goes.Append('0');
            _goes[number - 1] = (char)('0' + Mathf.Clamp(goes, 1, 9));
            if (_pretend > 0) return;
            try { PlayerPrefs.SetString(Saved, _goes.ToString()); PlayerPrefs.Save(); }
            catch (Exception) { /* it is still true until the page is closed */ }
        }

        public static int Count
        {
            get { Load(); int n = 0; for (int i = 0; i < _goes.Length; i++) if (_goes[i] != '0') n++; return n; }
        }

        /// <summary>
        /// Days in a row, up to today, or up to yesterday if today's is still
        /// to do. Only ever mentioned when there is one. Nobody is told that
        /// they have broken anything.
        /// </summary>
        public static int Running
        {
            get
            {
                int n = 0;
                for (int d = Solved(Today) ? Today : Today - 1; d >= 1 && Solved(d); d--) n++;
                return n;
            }
        }

        // ------------------------------------------------------------ the picture

        private static int[] _piece;

        /// <summary>
        /// The piece that goes in for this one, or -1 when there are none
        /// left. The corners and what is next to them are in already.
        /// </summary>
        public static int PieceFor(int number)
        {
            if (_piece == null)
            {
                var kept = new HashSet<int>(Given.Concat(Last));
                _piece = Enumerable.Range(0, Across * Down).Where(i => !kept.Contains(i)).OrderBy(i => Scatter(i)).ThenBy(i => i).Concat(Last).ToArray();
            }
            return number >= 1 && number <= _piece.Length ? _piece[number - 1] : -1;
        }

        public static IEnumerable<int> Given
        {
            get
            {
                int right = Across - 1, foot = (Down - 1) * Across;
                return new[] { 0, 1, Across, right, right - 1, right + Across, foot, foot + 1, foot - Across, foot + right, foot + right - 1, foot + right - Across, foot + right - 2 };
            }
        }

        /// <summary>
        /// Who is standing on the path. Nobody finds that out until the last
        /// two weeks of December, from the outside in, and what goes in on the
        /// thirty-first is the piece in the middle.
        /// </summary>
        private static IEnumerable<int> Last =>
            new[] { (12, 11), (16, 11), (13, 11), (15, 11), (14, 11), (16, 13), (12, 13), (16, 12), (12, 12), (15, 13), (13, 13), (14, 13), (15, 12), (13, 12), (14, 12) }
                .Select(p => p.Item2 * Across + p.Item1);

        private static uint Scatter(int i)
        {
            unchecked { uint x = (uint)i * 2654435761u + 20270101u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; x *= 3266489917u; return x ^ (x >> 16); }
        }

        // ------------------------------------------------------------ keeping it

        /// <summary>For looking at a day without waiting for it. See GameFlow.</summary>
        public static void Pretend(int today, int solved)
        {
            _pretend = Mathf.Max(1, today);
            _goes = new StringBuilder(new string('1', Mathf.Max(0, solved)));
        }

        private static void Load()
        {
            if (_goes != null) return;
            string s = "";
            try { s = PlayerPrefs.GetString(Saved, ""); } catch (Exception) { /* then it is a clean page */ }
            _goes = new StringBuilder(new string(s.Where(c => c >= '0' && c <= '9').ToArray()));
        }

        private static readonly HashSet<string> Raised = new HashSet<string>();

        private static bool Flag(string key)
        {
            if (Raised.Contains(key)) return true;
            try { if (PlayerPrefs.GetInt(key, 0) != 1) return false; } catch (Exception) { return false; }
            Raised.Add(key);
            return true;
        }

        private static void Raise(string key)
        {
            Raised.Add(key);
            if (_pretend > 0) return;
            try { PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save(); } catch (Exception) { /* as above */ }
        }
    }
}
