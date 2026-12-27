using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Reveals a line of dialogue a letter at a time, blipping in the speaker's
    /// voice as it goes.
    ///
    /// This is the layer that makes written dialogue feel spoken. The blip is not
    /// speech and is not pretending to be: it is a short tone per few letters, in
    /// a register and timbre that belongs to one character, and the player's ear
    /// does the rest. Animal Crossing and Undertale both work this way.
    ///
    /// Two rules learned from games that get this wrong:
    ///   - It must always be skippable. A player who reads faster than the
    ///     typewriter, or who has read the line already, should never be made to
    ///     wait. Any key or click completes the line instantly.
    ///   - Spaces and punctuation do not blip. Blipping on every character makes
    ///     an even mechanical buzz; skipping the gaps gives it the rhythm of
    ///     someone talking.
    /// </summary>
    public class Typewriter : MonoBehaviour
    {
        [Tooltip("The label this typewriter writes into.")]
        public Text target;

        [Tooltip("Letters per second. Around 45 reads as brisk speech.")]
        public float charactersPerSecond = 45f;

        [Tooltip("A blip every this many spoken letters.")]
        public int lettersPerBlip = 3;

        [Tooltip("How much the pitch wanders, so it does not sound like a metronome.")]
        public float pitchJitter = 0.07f;

        public AudioSource voiceSource;

        public bool IsTyping { get; private set; }

        private Coroutine _running;
        private string _full = string.Empty;

        /// <summary>
        /// Types out a line. A null clip types silently, which is what system
        /// messages want - "Added to the notebook" is not someone speaking.
        /// </summary>
        /// <param name="voiceKey">
        /// The words to look a recording up by, when they are not the words on
        /// screen. A witness's testimony is displayed as "Name: what they say"
        /// but recorded and tabled as what they say, so the speaker's name has
        /// to come off before the lookup. Defaults to the displayed line.
        /// </param>
        public void Show(string line, AudioClip voice, float basePitch = 1f, string voiceKey = null)
        {
            if (target == null) return;

            Stop();
            _full = line ?? string.Empty;

            // A recording, if this line has one. It replaces the blip rather
            // than playing over it, and the letters are then paced to the audio
            // so the line finishes being written as it finishes being said.
            float spoken = VoicePlayer.Speak(string.IsNullOrEmpty(voiceKey) ? _full : voiceKey);
            if (spoken <= 0f) VoicePlayer.Settle();

            if (!isActiveAndEnabled || Comfort.WholeLines)
            {
                // Cannot run a coroutine on a disabled object, and a line that
                // never appears is worse than one that appears all at once. And
                // some people would sooner have it all at once anyway.
                target.text = _full;
                return;
            }

            _running = StartCoroutine(Type(voice, basePitch, spoken));
        }

        /// <summary>Shows a line with no typing at all, for prompts and labels.</summary>
        public void ShowInstantly(string line)
        {
            Stop();
            _full = line ?? string.Empty;
            if (target != null) target.text = _full;

            // Clue descriptions arrive this way - they have no speaker, so they
            // never typed out - and they are the detective's largest set of
            // lines. If one is recorded it still gets spoken.
            //
            // If it isn't, whoever is speaking carries on. This was where the
            // voices cut out: picking something up puts "Added to the notebook"
            // on the screen, and that used to stop a witness in mid-sentence.
            VoicePlayer.Speak(_full);
        }

        /// <summary>Finishes the current line immediately.</summary>
        public void CompleteNow()
        {
            if (!IsTyping) return;
            Stop();
            if (target != null) target.text = _full;
        }

        private void Stop()
        {
            if (_running != null) StopCoroutine(_running);
            _running = null;
            IsTyping = false;
        }

        private IEnumerator Type(AudioClip voice, float basePitch, float voicedSeconds = 0f)
        {
            IsTyping = true;
            target.text = string.Empty;

            // Voiced lines are paced by the recording: spread the letters across
            // it, finishing a little early so the last word is read before it is
            // heard rather than after. The punctuation pauses below are switched
            // off for the same reason - the performance already has them, and
            // adding more would walk the text off the end of the audio.
            bool voiced = voicedSeconds > 0f && _full.Length > 0;

            float perCharacter = voiced
                ? voicedSeconds * 0.92f / _full.Length
                : 1f / Mathf.Max(1f, charactersPerSecond);

            int spokenLetters = 0;

            // Kept against the clock, not counted in waits. A wait always ends
            // on a frame, so one letter could never take less than one, and on
            // a slow phone a line fell further behind its own recording with
            // every letter.
            float due = Time.time;

            for (int i = 0; i < _full.Length; i++)
            {
                char c = _full[i];
                target.text = _full.Substring(0, i + 1);

                bool audible = !char.IsWhiteSpace(c) && !char.IsPunctuation(c);
                if (audible && !voiced)
                {
                    spokenLetters++;
                    if (voice != null && voiceSource != null && spokenLetters % lettersPerBlip == 0)
                    {
                        voiceSource.pitch = basePitch + Random.Range(-pitchJitter, pitchJitter);
                        voiceSource.PlayOneShot(voice);
                    }
                }

                // A short pause on sentence endings, so a line breathes where a
                // person reading it aloud would.
                float wait = perCharacter;
                if (!voiced)
                {
                    if (c == '.' || c == '?' || c == '!') wait += 0.16f;
                    else if (c == ',' || c == '-') wait += 0.07f;
                }

                due += wait;
                while (Time.time < due) yield return null;
            }

            target.text = _full;
            IsTyping = false;
            _running = null;
        }
    }
}
