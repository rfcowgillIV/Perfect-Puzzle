using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds the VoiceBank asset from the reviewed line table and whatever
    /// recordings are in the project.
    ///
    /// Run it after dropping new .wav files in. It is safe to run with no
    /// recordings at all - the bank is then empty and every line falls back to
    /// the synthesised blip, which is the game as it shipped before any of this.
    ///
    /// Drop files in as Assets/_Project/Audio/Voice/&lt;line id&gt;.wav. The id is
    /// the one in the recording script, so gola_01.wav, n_c1_card.wav.
    /// </summary>
    public static class VoiceBankBuilder
    {
        private const string Table = "Assets/_Project/Data/Voice/voice_lines.tsv";
        private const string ClipFolder = "Assets/_Project/Audio/Voice";
        private const string BankAsset = "Assets/_Project/Resources/VoiceBank.asset";

        [MenuItem("Perfect Puzzle/Build Voice Bank")]
        public static void BuildMenu()
        {
            Build();
        }

        public static void Build()
        {
            if (!File.Exists(Table))
            {
                Debug.LogError($"Voice: no line table at {Table}.");
                return;
            }

            Dictionary<string, AudioClip> clips = FindClips();

            List<VoiceBank.Entry> entries = new List<VoiceBank.Entry>();
            List<string> recorded = new List<string>();
            List<string> orphans = new List<string>();
            int rows = 0, ids = 0;

            foreach (string raw in File.ReadAllLines(Table))
            {
                if (raw.Length == 0 || raw.StartsWith("#")) continue;

                string[] cell = raw.Split('\t');
                if (cell.Length < 3) continue;

                rows++;

                string[] lineIds = cell[0].Split(',');
                string status = cell[1];

                // The table writes newlines escaped, because a row is one line
                // of the file but a story beat is several paragraphs.
                string displayed = cell[2].Replace("\\n", "\n");

                ids += lineIds.Length;

                AudioClip[] row = new AudioClip[lineIds.Length];
                bool any = false;
                for (int i = 0; i < lineIds.Length; i++)
                {
                    string id = lineIds[i].Trim();
                    if (!clips.TryGetValue(id, out row[i])) continue;

                    any = true;
                    recorded.Add(id);

                    // A clip recorded against a line the game does not have
                    // yet. Worth saying out loud rather than discarding: it
                    // means the game needs the line, not that the take is bad.
                    if (status == "MISSING") orphans.Add(id);
                }

                if (!any) continue;

                entries.Add(new VoiceBank.Entry
                {
                    key = VoiceBank.Normalise(displayed),
                    ids = lineIds.Select(s => s.Trim()).ToArray(),
                    clips = row,
                });
            }

            VoiceBank bank = AssetDatabase.LoadAssetAtPath<VoiceBank>(BankAsset);
            if (bank == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BankAsset));

                // Unity will refuse to create an asset in a folder it has not
                // imported yet, and Resources/ does not exist until the first
                // time this runs.
                AssetDatabase.Refresh();

                bank = ScriptableObject.CreateInstance<VoiceBank>();
                bank.entries = entries.ToArray();
                AssetDatabase.CreateAsset(bank, BankAsset);
            }
            else
            {
                bank.entries = entries.ToArray();
                EditorUtility.SetDirty(bank);
            }

            AssetDatabase.SaveAssets();

            // A clip whose id is in no row at all - a typo in a filename, most
            // likely, and otherwise completely silent.
            HashSet<string> known = new HashSet<string>(recorded);
            List<string> unused = clips.Keys.Where(k => !known.Contains(k)).ToList();

            Debug.Log($"Voice: {rows} lines in the table, {ids} ids, " +
                      $"{recorded.Count} recorded, {entries.Count} playable blocks.");

            if (orphans.Count > 0)
                Debug.LogWarning("Voice: recorded but the game has no such line yet - " +
                                 string.Join(", ", orphans));

            if (unused.Count > 0)
                Debug.LogWarning("Voice: clip files matching no line id (check the " +
                                 "filename against the script) - " + string.Join(", ", unused));
        }

        private static Dictionary<string, AudioClip> FindClips()
        {
            Dictionary<string, AudioClip> found = new Dictionary<string, AudioClip>();
            if (!Directory.Exists(ClipFolder)) return found;

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ClipFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                string id = Path.GetFileNameWithoutExtension(path);
                if (!found.ContainsKey(id)) found[id] = clip;
            }

            return found;
        }
    }
}
