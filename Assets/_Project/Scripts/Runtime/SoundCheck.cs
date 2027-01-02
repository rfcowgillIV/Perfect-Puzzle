using System.Runtime.InteropServices;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Whether anything is really coming out.
    ///
    /// Brandon's sound went off now and then, and only a refresh brought it
    /// back. Unity had asked for the music and believed it was playing. So
    /// this does not ask Unity: the page listens to what is going to the
    /// speaker. See Sound.jslib and the page in WebGLTemplates.
    /// </summary>
    public static class SoundCheck
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int SoundKeepsOneOfEach();
        [DllImport("__Internal")] private static extern int SoundCameBack();
        [DllImport("__Internal")] private static extern int SoundHeard();
        [DllImport("__Internal")] private static extern void SoundAgain();
#else
        private static int SoundKeepsOneOfEach() => 0;
        private static int SoundCameBack() => 0;
        private static int SoundHeard() => -1;
        private static void SoundAgain() { }
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Tidy() => Debug.Log($"Sound: one of each {SoundKeepsOneOfEach()}.");

        public static int CameBack => SoundCameBack();

        /// <summary>The browser's sound is running, and nothing has come out of it for five seconds.</summary>
        public static bool Silent => SoundHeard() == 0;

        /// <summary>Switches the browser's sound off and on again, which is what a refresh was doing.</summary>
        public static void Again()
        {
            SoundAgain();
            if (AudioManager.Instance != null) AudioManager.Instance.StartAgain("asked");
        }
    }
}
