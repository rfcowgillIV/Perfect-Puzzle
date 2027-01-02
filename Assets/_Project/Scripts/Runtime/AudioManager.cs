using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// One place that owns the music and the sound effects.
    ///
    /// It survives scene loads, and when the next scene's manager wakes up it
    /// hands its own music over and destroys itself, so one scene's tune can
    /// fade into the next one's instead of being cut off by the loading screen.
    ///
    /// Every scene has two tunes: its own theme, and the original track the
    /// game had before there was a soundtrack. A theme is half a minute long
    /// and a case can take ten, so they take turns - the theme twice, the
    /// original twice, and round again.
    ///
    /// Levels are baked into the files by Tools/gen_audio.py and
    /// Tools/soundtrack/install.py rather than set here, so the balance lives
    /// in one place and survives a reimport.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Sources")]
        public AudioSource musicSource;
        public AudioSource sfxSource;

        [Header("Music for this scene")]
        [Tooltip("This scene's own theme. It plays first.")]
        public AudioClip music;

        [Tooltip("The original track, which takes turns with it.")]
        public AudioClip original;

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
                // playing. Give it this scene's tunes - it will keep going if
                // nothing changed - and step aside.
                Instance.SetScene(music, original);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            PlayMusic(music);
        }

        private const int TimesRound = 2;
        private const float FadeSeconds = 1.6f;   // from full volume; from the usual level it is over half a second

        private AudioClip _next;      // waiting for the old tune to get out of the way
        private int _rounds;
        private float _lastTime;

        private void SetScene(AudioClip theme, AudioClip first)
        {
            if (theme == music && first == original) return;
            music = theme;
            original = first;

            if (musicSource == null || !musicSource.isPlaying) PlayMusic(theme);
            else _next = theme;
        }

        /// <summary>
        /// Whose turn it is. The last time round is played without looping, so
        /// a tune always gets to its final bar before the other one starts.
        ///
        /// Counted by watching the playhead go back to the start rather than
        /// by the clock: a browser holds all sound until the first tap, and a
        /// clock would have used the first tune up before anybody heard it.
        /// </summary>
        private void TakeTurns()
        {
            if (_next != null || music == null || original == null || musicSource.clip == null) return;

            if (musicSource.loop)
            {
                float now = musicSource.time;
                if (now < _lastTime - 1f) _rounds++;
                _lastTime = now;
                if (_rounds >= TimesRound - 1) musicSource.loop = false;
            }
            else if (!musicSource.isPlaying)
            {
                PlayMusic(musicSource.clip == music ? original : music);
            }
        }

        private void Update()
        {
            // Applied every frame rather than on a change event, because the
            // duck has to glide: cutting the music to a third the instant a
            // line starts is more distracting than the music was.
            if (musicSource != null)
            {
                float want = _next != null ? 0f : AudioMix.MusicNow;
                float over = _next != null ? FadeSeconds : AudioMix.DuckSeconds;
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume, want, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / over);   // loading a room is one long frame

                if (_next != null && musicSource.volume <= 0.001f) PlayMusic(_next);
                TakeTurns();
            }

            if (sfxSource != null) sfxSource.volume = AudioMix.Effects;
            if (Time.unscaledTime >= _listenAgain) { _listenAgain = Time.unscaledTime + 1f; Listen(); }
        }

        private float _listenAgain, _deaf;
        private int _cameBack;

        /// <summary>
        /// There is always music, so if the browser says nothing has come out
        /// for five seconds while it ought to be playing, it isn't. Started
        /// again from where it was. Twice running is enough to know that it is
        /// not that, and then it waits a minute.
        /// </summary>
        private void Listen()
        {
            if (musicSource == null || musicSource.clip == null || _next != null) return;
            int back = SoundCheck.CameBack;
            if (back != _cameBack) { _cameBack = back; _listenAgain = Time.unscaledTime + 2f; return; }
            if (AudioMix.MusicNow < 0.03f || Time.unscaledTime < _deaf || !SoundCheck.Silent) return;
            _deaf = Time.unscaledTime + (++_tries % 3 == 0 ? 60f : 8f);
            StartAgain("silent");
        }

        private int _tries;

        public void StartAgain(string why)
        {
            if (musicSource == null || musicSource.clip == null) return;
            float at = musicSource.time;
            bool round = musicSource.loop;
            musicSource.Stop();
            musicSource.loop = round;
            musicSource.Play();
            if (at > 0.1f && at < musicSource.clip.length - 1f) musicSource.time = at;
            Debug.Log($"Music: {musicSource.clip.name} again, {why}, from {at:0.0}.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayMusic(AudioClip clip)
        {
            _next = null;
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            _rounds = 0;
            _lastTime = 0f;

            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = AudioMix.MusicNow;   // start at level, do not fade up
            musicSource.Play();
            Debug.Log($"Music: {clip.name}.");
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
