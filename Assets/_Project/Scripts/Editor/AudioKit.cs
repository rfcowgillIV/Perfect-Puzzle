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
        public static AudioManager Build(string theme, string original)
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

            manager.music = Load(theme);
            manager.original = Load(original);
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
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/Music/{clipName}.ogg");
            if (clip == null)
                Debug.LogWarning($"Audio: no clip at {Folder}/{clipName}.wav. " +
                                 "Run Tools/gen_audio.py, or Tools/soundtrack/install.py for the music.");
            return clip;
        }
    }

    /// <summary>
    /// The soundtrack is six minutes of stereo. At the default quality that is
    /// a third of the whole download again, for a bed that sits under speech.
    /// </summary>
    public class SoundtrackImportSettings : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Audio/Music/") || !assetImporter.importSettingsMissing) return;

            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;   // the only kind a browser loops without a gap
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.2f;   // 0.55 came out at 160 kbps, seven megabytes for ten tunes
            importer.defaultSampleSettings = settings;
        }
    }

    /// <summary>
    /// Three hundred lines of one man talking. Nothing about that needs what a
    /// default import gives it: that came to twenty megabytes of download, and
    /// a decoded copy of all of it in memory from the first screen on, which is
    /// about two hundred more and more than a phone's browser will stand for.
    ///
    /// So they are small, and none of them is loaded until it is said.
    /// VoicePlayer does that part.
    /// </summary>
    public class VoiceImportSettings : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Audio/Voice/")) return;

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.preloadAudioData = false;

            // The ones he read are 44 kHz. The ones made from them only ever had 24.
            string id = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool made = id.Contains("_x") || id.StartsWith("freddie_") || id.StartsWith("think_") || id.StartsWith("wait_");
            settings.quality = made ? 0.3f : 0.45f;
            settings.sampleRateSetting = made ? AudioSampleRateSetting.OverrideSampleRate : AudioSampleRateSetting.PreserveSampleRate;
            if (made) settings.sampleRateOverride = 24000;
            importer.defaultSampleSettings = settings;
        }
    }
}
