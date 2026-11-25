using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds the audio rig every scene needs, so the title and the cases load
    /// the same effects from the same place.
    /// </summary>
    internal static class AudioKit
    {
        private const string Folder = "Assets/_Project/Audio";

        /// <summary>
        /// Creates the scene's AudioManager. It is deliberately a ROOT object:
        /// DontDestroyOnLoad only works on roots, and parenting it under the
        /// case root would quietly kill the music the moment a scene changed.
        /// </summary>
        public static AudioManager Build(string musicClipName)
        {
            var go = new GameObject("Audio");

            var music = go.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0f;

            var sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.loop = false;
            sfx.spatialBlend = 0f;

            var manager = go.AddComponent<AudioManager>();
            manager.musicSource = music;
            manager.sfxSource = sfx;

            manager.music = Load(musicClipName);
            manager.clueFound = Load("sfx_clue");
            manager.talk = Load("sfx_talk");
            manager.wrong = Load("sfx_wrong");
            manager.solved = Load("sfx_solved");
            manager.click = Load("sfx_click");
            manager.swap = Load("sfx_swap");

            return manager;
        }

        /// <summary>
        /// Attaches a typewriter to a label, with its own AudioSource.
        ///
        /// Its own, not the shared effects source: a line types dozens of blips
        /// in a second and each one sets the pitch, so sharing a source with the
        /// sound effects would detune every clue chime that happened to overlap
        /// a line of dialogue.
        /// </summary>
        public static Typewriter AddTypewriter(Text target)
        {
            var writer = target.gameObject.AddComponent<Typewriter>();
            writer.target = target;

            var source = target.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            writer.voiceSource = source;

            return writer;
        }

        /// <summary>Loads one clip by name, or null with a warning.</summary>
        public static AudioClip LoadClip(string clipName) => Load(clipName);

        private static AudioClip Load(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{clipName}.wav");
            if (clip == null)
                Debug.LogWarning($"Audio: no clip at {Folder}/{clipName}.wav. " +
                                 "Run Tools/gen_audio.py.");
            return clip;
        }
    }
}
