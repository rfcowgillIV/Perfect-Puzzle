using System;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// How far the last chapter has got.
    ///
    /// Kept apart from House, whose thirty-two bits are full, and because it is
    /// allowed to be started again without anybody having to find the jigsaw a
    /// second time.
    /// </summary>
    public static class Woods
    {
        /// <summary>What has been noticed on the way. None of it is needed to finish. All of it is needed to be sure.</summary>
        public enum Clue { Sign, Prints, Thread, Cog, Bark, Owl, Chairs, Napkin }

        private static readonly Clue[] Every = (Clue[])Enum.GetValues(typeof(Clue));
        private const string Saved = "woods.v1";
        private const int LanternBit = 0, SetOutBit = 1, KeyBit = 2, WoundBit = 3, RuleBit = 4, StairsBit = 5, PlateBit = 6, ClueBit = 8, VisitBit = 20;

        private static int _state;
        private static bool _loaded;

        /// <summary>The present that said NEXT YEAR has been opened.</summary>
        public static bool Lantern => Bit(LanternBit);
        public static bool SetOut => Bit(SetOutBit);
        public static bool KeyFound => Bit(KeyBit);
        public static bool StairsClimbed => Bit(StairsBit);
        /// <summary>He has seen the shadow swing round once, and doesn't need telling again.</summary>
        public static bool RuleSeen => Bit(RuleBit);
        /// <summary>He has read what it says on the needle, so he knows there are three of them and what they are.</summary>
        public static bool PlateRead => Bit(PlateBit);
        /// <summary>It is after midnight.</summary>
        public static bool Wound => Bit(WoundBit);

        /// <summary>It really is New Year's Eve, or later. Nobody has to open it a week early any more.</summary>
        public static bool Due => DateTime.Now >= new DateTime(2026, 12, 31);

        public static void OpenPresent() => Set(LanternBit);
        public static void Begin() => Set(SetOutBit);
        public static void FindKey() => Set(KeyBit);
        public static void ClimbStairs() => Set(StairsBit);
        public static void SeeRule() => Set(RuleBit);
        public static void ReadPlate() => Set(PlateBit);
        public static void Wind() => Set(WoundBit);

        public static bool Has(Clue c) => Bit(ClueBit + (int)c);
        public static void Notice(Clue c) => Set(ClueBit + (int)c);

        public static bool Knows
        {
            get { return PlateRead || Noticed > 0; }
        }

        /// <summary>How many of them he has. Going up is as good as saying he isn't stuck.</summary>
        public static int Noticed
        {
            get { int n = 0; foreach (Clue c in Every) if (Has(c)) n++; return n; }
        }

        public static bool Been(House.Place p) => Bit(VisitBit + (p - House.Place.Eve));
        /// <summary>The furthest out he has been, for picking it up again from the title.</summary>
        public static House.Place Furthest => Been(House.Place.Clock) ? House.Place.Clock : Been(House.Place.Ring) ? House.Place.Ring
            : Been(House.Place.Woods) ? House.Place.Woods : House.Place.Eve;
        public static void Visit(House.Place p) => Set(VisitBit + (p - House.Place.Eve));

        public static void StartAgain() { _state = 0; _loaded = true; Save(); }

        /// <summary>For looking at the far end of it without walking there. See GameFlow.</summary>
        public static void Pretend(int far)
        {
            _loaded = true;
            _state = 0;
            if (far > 0) _state |= 1 << LanternBit;
            if (far > 1)
            {
                _state |= 1 << SetOutBit;
                foreach (Clue c in new[] { Clue.Sign, Clue.Prints, Clue.Thread, Clue.Cog, Clue.Bark }) _state |= 1 << (ClueBit + (int)c);
            }
            if (far > 2) _state |= 1 << KeyBit | 1 << RuleBit | 1 << PlateBit;
            if (far > 3) _state |= 1 << StairsBit | 1 << (ClueBit + (int)Clue.Chairs);
            if (far > 4) _state |= 1 << WoundBit;
        }

        private static bool Bit(int i)
        {
            if (!_loaded)
            {
                _loaded = true;
                try { _state = PlayerPrefs.GetInt(Saved, 0); } catch (Exception) { _state = 0; }
            }
            return (_state & (1 << i)) != 0;
        }

        private static void Set(int i)
        {
            if (Bit(i)) return;
            _state |= 1 << i;
            Save();
        }

        private static void Save()
        {
            try { PlayerPrefs.SetInt(Saved, _state); PlayerPrefs.Save(); }
            catch (Exception) { /* it is still true until the page is closed */ }
        }
    }
}
