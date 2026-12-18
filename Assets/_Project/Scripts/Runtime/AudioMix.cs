using System;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// How loud each kind of sound is, and the one rule that matters: the
    /// music gets out of the way while somebody is speaking.
    ///
    /// Until now the levels were baked into the files by Tools/gen_audio.py,
    /// which keeps the balance in one place but leaves no way to change it
    /// afterwards. On a phone, with the speaker a few inches away, the music
    /// sat on top of the recorded voices and Freddie could barely hear his own
    /// performance - which is the part of this game that cost the most to make.
    ///
    /// Three levels rather than one, because they are different problems: the
    /// music is a bed you set once and forget, the effects are feedback, and
    /// the voices are the content. They are remembered between sessions.
    /// </summary>
    public static class AudioMix
    {
        private const string MusicKey = "pp-vol-music";
        private const string EffectsKey = "pp-vol-effects";
        private const string VoiceKey = "pp-vol-voice";

        /// <summary>
        /// Where the music sits while a line is playing, as a fraction of its
        /// own level. Ducking rather than a lower bed everywhere: the room
        /// should still feel scored when nobody is talking.
        /// </summary>
        public const float DuckTo = 0.28f;

        /// <summary>How fast the music moves in and out of the duck.</summary>
        public const float DuckSeconds = 0.25f;

        // Music starts low on purpose. The old baked balance was roughly even
        // with the voices, and even is too loud: speech loses to a bed at the
        // same level, especially through a phone.
        private static float _music = 0.40f;
        private static float _effects = 0.85f;
        private static float _voice = 1.00f;

        private static bool _loaded;

        /// <summary>Raised when any level changes, so open sliders can follow.</summary>
        public static event Action Changed;

        /// <summary>True while a recorded line is playing.</summary>
        public static bool Speaking { get; set; }

        public static float Music { get { Load(); return _music; } }
        public static float Effects { get { Load(); return _effects; } }
        public static float Voice { get { Load(); return _voice; } }

        /// <summary>The music level to actually use right now.</summary>
        public static float MusicNow => Music * (Speaking ? DuckTo : 1f);

        public static void SetMusic(float v) => Set(ref _music, MusicKey, v);
        public static void SetEffects(float v) => Set(ref _effects, EffectsKey, v);
        public static void SetVoice(float v) => Set(ref _voice, VoiceKey, v);

        private static void Set(ref float field, string key, float v)
        {
            Load();

            v = Mathf.Clamp01(v);
            if (Mathf.Approximately(field, v)) return;

            field = v;

            // Wrapped: a browser can refuse local storage outright, and a
            // volume slider is not worth an exception.
            try
            {
                PlayerPrefs.SetFloat(key, v);
                PlayerPrefs.Save();
            }
            catch (Exception) { }

            Changed?.Invoke();
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;

            try
            {
                _music = PlayerPrefs.GetFloat(MusicKey, _music);
                _effects = PlayerPrefs.GetFloat(EffectsKey, _effects);
                _voice = PlayerPrefs.GetFloat(VoiceKey, _voice);
            }
            catch (Exception) { }
        }
    }
}
