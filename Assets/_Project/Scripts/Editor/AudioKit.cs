using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEngine;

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

        private static AudioClip Load(string clipName)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{clipName}.wav");
            if (clip == null)
                Debug.LogWarning($"Audio: no clip at {Folder}/{clipName}.wav. " +
                                 "Run Tools/gen_audio.py.");
            return clip;
        }
    }
}
