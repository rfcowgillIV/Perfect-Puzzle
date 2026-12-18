using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// One place that owns the music and the sound effects.
    ///
    /// It survives scene loads, and when the next scene's manager wakes up it
    /// hands its own music over and destroys itself. That is what keeps the case
    /// loop running unbroken from Case 1 through Case 3 instead of restarting
    /// from the top every time a scene is swapped, while still letting the title
    /// and the cases have different tracks.
    ///
    /// Levels are baked into the files by Tools/gen_audio.py rather than set
    /// here, so the balance lives in one place and survives a reimport.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Sources")]
        public AudioSource musicSource;
        public AudioSource sfxSource;

        [Header("Music for this scene")]
        public AudioClip music;

        [Header("Effects")]
        public AudioClip clueFound;
        public AudioClip talk;
        public AudioClip wrong;
        public AudioClip solved;
        public AudioClip click;
        public AudioClip swap;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // The manager from the previous scene is still alive and still
                // playing. Give it this scene's track - it will keep going if
                // nothing changed - and step aside.
                Instance.PlayMusic(music);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            PlayMusic(music);
        }

        private void Update()
        {
            // Applied every frame rather than on a change event, because the
            // duck has to glide: cutting the music to a third the instant a
            // line starts is more distracting than the music was.
            if (musicSource != null)
            {
                float want = AudioMix.MusicNow;
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume, want, Time.unscaledDeltaTime / AudioMix.DuckSeconds);
            }

            if (sfxSource != null) sfxSource.volume = AudioMix.Effects;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = AudioMix.MusicNow;   // start at level, do not fade up
            musicSource.Play();
        }

        public void Play(AudioClip clip)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip);
        }

        // Named helpers so callers read as what happened rather than which file
        // gets played, and a missing clip is a quiet no-op rather than a crash.
        public static void ClueFound() => Instance?.Play(Instance.clueFound);
        public static void Talk() => Instance?.Play(Instance.talk);
        public static void Wrong() => Instance?.Play(Instance.wrong);
        public static void Solved() => Instance?.Play(Instance.solved);
        public static void Click() => Instance?.Play(Instance.click);
        public static void Swap() => Instance?.Play(Instance.swap);
    }
}
