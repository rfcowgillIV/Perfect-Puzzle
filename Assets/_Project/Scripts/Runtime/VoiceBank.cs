using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Recorded voice lines, found by the words on screen.
    ///
    /// The obvious design is an id on every line of dialogue, but the lines live
    /// in six ScriptableObject case files and in four scripts' string literals,
    /// so adding an id to each would be a migration across the whole game. The
    /// text itself is already a unique key, and the bank is generated from a
    /// reviewed table, so the lookup is the displayed line.
    ///
    /// The cost of that choice is that reworded dialogue silently loses its
    /// voice. Tools/voice/verify.py is the guard: it fails CI when a line in the
    /// table no longer exists in the game.
    ///
    /// A row holds more than one clip because one block on screen can carry more
    /// than one voice. The prologue's second beat is the detective noticing his
    /// husband finish the jigsaw, and then his husband speaking. They play in
    /// the order they are written.
    /// </summary>
    public class VoiceBank : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            [Tooltip("The displayed line, normalised. Generated - do not edit by hand.")]
            public string key;

            [Tooltip("Line ids, in the order they are heard.")]
            public string[] ids;

            [Tooltip("The recordings, one per id. A null means that one is not recorded yet.")]
            public AudioClip[] clips;
        }

        public Entry[] entries = new Entry[0];

        private Dictionary<string, AudioClip[]> _byKey;

        /// <summary>
        /// The one normalisation, matched character for character by
        /// Tools/voice/emit_tsv.py. If these two ever disagree, every lookup
        /// fails quietly, so keep them boring and keep them identical:
        /// compatibility-compose, flatten the typographic dashes and quotes that
        /// differ between the script and the source files, squeeze runs of
        /// spaces and tabs, and trim. Newlines are left alone - they separate
        /// the paragraphs of a story beat.
        /// </summary>
        public static string Normalise(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;

            s = s.Normalize(NormalizationForm.FormKC);

            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '—': case '–': sb.Append('-'); break;
                    case '‘': case '’': sb.Append('\''); break;
                    case '“': case '”': sb.Append('"'); break;
                    default: sb.Append(c); break;
                }
            }

            return Regex.Replace(sb.ToString(), "[ \t]+", " ").Trim();
        }

        /// <summary>
        /// The clips for a displayed line, or null. Only clips that are actually
        /// recorded come back, so a half-recorded block plays what exists.
        /// </summary>
        public AudioClip[] Find(string displayed)
        {
            if (_byKey == null) Index();

            string key = Normalise(displayed);
            return _byKey.TryGetValue(key, out AudioClip[] clips) ? clips : null;
        }

        private void Index()
        {
            _byKey = new Dictionary<string, AudioClip[]>();
            foreach (Entry e in entries)
            {
                if (e == null || string.IsNullOrEmpty(e.key) || e.clips == null) continue;

                List<AudioClip> present = new List<AudioClip>();
                foreach (AudioClip c in e.clips)
                    if (c != null) present.Add(c);

                if (present.Count == 0) continue;

                // Generated keys are unique, but a duplicate would otherwise
                // throw on load and take the whole scene with it.
                _byKey[e.key] = present.ToArray();
            }
        }

        /// <summary>How many lines in this bank actually have audio.</summary>
        public int RecordedCount()
        {
            if (_byKey == null) Index();
            return _byKey.Count;
        }
    }
}
