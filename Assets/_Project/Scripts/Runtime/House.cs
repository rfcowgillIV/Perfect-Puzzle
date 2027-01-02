using System;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Where the jigsaw has got to, whichever room you happen to be in.
    ///
    /// The ending finishes on "...Have you got another one?" This is the other
    /// one. It is the next morning, the player is the husband rather than the
    /// detective, and every room a case was played in turns out to have been a
    /// room in the house.
    ///
    /// Kept in PlayerPrefs, so a phone put down half way through a hunt is
    /// still half way through it. Losing that costs a walk round the house and
    /// nothing else, so every read and write is allowed to fail.
    /// </summary>
    public static class House
    {
        public enum Place { Home, Hall, Greenhouse, Study, Backstage, Lecture, Workshop, Library, Garden, Eve, Woods, Ring, Clock, Gallery }

        /// <summary>How many rooms have a piece in them. The library has the reason for them.</summary>
        public const int Pieces = 7;

        public const string ScenePrefix = "House_";
        private const string Saved = "house.v1";
        private const string Ending = "game.finished";

        private const int NoteBit = 8, VisitBit = 16, BuiltBit = 24, OpenBit = 25, LetterBit = 26, BegunBit = 27, PartyBit = 28, GardenBit = 29, GalleryBit = 30;

        // The garden was built last, and the eight bits for visits were full. Then the gallery was.
        private static int VisitOf(Place p) => p == Place.Garden ? GardenBit : p == Place.Gallery ? GalleryBit : VisitBit + (int)p;

        private static int _state;
        private static bool _loaded;

        /// <summary>The room he has just walked out of, for knowing which door he comes in by.</summary>
        public static Place? From;

        public static string SceneFor(Place p) => ScenePrefix + p;

        /// <summary>A week later. Out of the garden gate, where there are no pieces and no notes: see Woods.</summary>
        public static bool IsLate(Place p) => p >= Place.Eve && p <= Place.Clock;

        public static string NameOf(Place p) => p switch
        {
            Place.Home => "Home",
            Place.Hall => "The drill hall",
            Place.Greenhouse => "The greenhouse",
            Place.Study => "The study",
            Place.Backstage => "Backstage",
            Place.Lecture => "The lecture room",
            Place.Workshop => "The workshop",
            Place.Garden => "The garden",
            Place.Eve => "New Year's Eve",
            Place.Woods => "The woods",
            Place.Ring => "The ring",
            Place.Clock => "The clock",
            Place.Gallery => "The gallery",
            _ => "The library"
        };

        // ------------------------------------------------------------ what has happened

        public static bool Has(Place p) => p < Place.Library && Bit((int)p);
        public static bool HasRead(Place p) => p < Place.Library && Bit(NoteBit + (int)p);
        public static bool HasBeenIn(Place p) => IsLate(p) ? Woods.Been(p) : Bit(VisitOf(p));
        public static bool Built => Bit(BuiltBit);
        public static bool BookcaseOpen => Bit(OpenBit);
        public static bool LetterRead => Bit(LetterBit);
        public static bool Begun => Bit(BegunBit);
        public static bool PartySeen => Bit(PartyBit);

        public static void Find(Place p) => Set((int)p);
        public static void Read(Place p) => Set(NoteBit + (int)p);
        public static void Visit(Place p) { if (IsLate(p)) Woods.Visit(p); else Set(VisitOf(p)); }
        public static void Build() => Set(BuiltBit);
        public static void OpenBookcase() => Set(OpenBit);
        public static void ReadLetter() => Set(LetterBit);
        public static void Begin() => Set(BegunBit);
        public static void SeeParty() => Set(PartyBit);

        public static int Found
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Pieces; i++) if (Bit(i)) n++;
                return n;
            }
        }

        /// <summary>True once the ending has been seen, which is what the title goes by.</summary>
        public static bool GameFinished
        {
            get { try { return PlayerPrefs.GetInt(Ending, 0) == 1; } catch (Exception) { return false; } }
        }

        public static void FinishGame()
        {
            try { PlayerPrefs.SetInt(Ending, 1); PlayerPrefs.Save(); }
            catch (Exception) { /* a browser that keeps nothing still gets the button on the last card */ }

            // Played right through a second time, he gets to look for them a
            // second time. Half way through looking is left as it is.
            if (LetterRead) StartAgain();
        }

        /// <summary>Puts everything back where he hid it.</summary>
        public static void StartAgain()
        {
            Progress.Ever();      // he has still done it
            Spot.Forget(true);
            _state = 0;
            _loaded = true;
            From = null;
            Save();
            Woods.StartAgain();
        }

        /// <summary>For looking at the far end of it without walking there. See GameFlow.</summary>
        public static void Pretend(int found, int built)
        {
            _loaded = true;
            _state = 1 << BegunBit;
            for (int i = 0; i < Pieces; i++) if (i < found) _state |= 1 << ((i + 1) % Pieces);   // home's is always the last
            if (built > 0) _state |= 1 << BuiltBit;
            if (built > 1) _state |= 1 << OpenBit | 1 << LetterBit | 1 << PartyBit;      // and read the letter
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
