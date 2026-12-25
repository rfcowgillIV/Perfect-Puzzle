using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Three things about the game that ought to be up to whoever is playing it.
    ///
    /// Nobody should have to say why they want any of them, so nothing here is
    /// called "accessibility" where the player can see it. And nobody should
    /// have to say it twice: somebody who has asked their iPad for less motion
    /// has asked this as well, until they tell it otherwise.
    ///
    /// "?big=1", "?calm=1" and "?whole=1" on the address do the same for one
    /// visit, without being remembered, so any of it can be looked at.
    /// </summary>
    public static class Comfort
    {
        public static event Action Changed;

        private static int _big = -1, _calm = -1, _whole = -1;

        /// <summary>Everything on the glass a quarter as big again. See ScreenFit.</summary>
        public static bool BigText { get => Read(ref _big, "big", false); set => Write(ref _big, "big", value); }

        /// <summary>
        /// Nothing swoops, nothing flickers, and nothing goes off like a
        /// flashbulb. Rooms are there when he walks into them, and the camera
        /// on the title stays where it is.
        /// </summary>
        public static bool Calm { get => Read(ref _calm, "calm", Asked()); set => Write(ref _calm, "calm", value); }

        /// <summary>A line is there all at once, not a letter at a time.</summary>
        public static bool WholeLines { get => Read(ref _whole, "whole", false); set => Write(ref _whole, "whole", value); }

        private static bool Read(ref int kept, string key, bool otherwise)
        {
            if (kept >= 0) return kept == 1;
            string url = Application.absoluteURL ?? "";
            if (url.Contains(key + "=1")) kept = 1;
            else if (url.Contains(key + "=0")) kept = 0;
            else
                try { kept = PlayerPrefs.GetInt("comfort." + key, otherwise ? 1 : 0); }
                catch (Exception) { kept = otherwise ? 1 : 0; }
            return kept == 1;
        }

        private static void Write(ref int kept, string key, bool on)
        {
            kept = on ? 1 : 0;
            try { PlayerPrefs.SetInt("comfort." + key, kept); PlayerPrefs.Save(); }
            catch (Exception) { /* it is still true until the page is closed */ }
            Debug.Log($"Comfort: {key} is {(on ? "on" : "off")}.");
            Changed?.Invoke();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int PrefersCalm();
        private static bool Asked() { try { return PrefersCalm() == 1; } catch (Exception) { return false; } }
#else
        private static bool Asked() => false;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            SceneManager.sceneLoaded += (scene, how) => Snow();
            Changed += Snow;
            if (Calm || BigText || WholeLines) Debug.Log($"Comfort: big {BigText}, calm {Calm}, whole {WholeLines}.");
        }

        /// <summary>It still snows. It has just stopped being in a hurry.</summary>
        private static void Snow()
        {
            foreach (ParticleSystem p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (p.name != "Snow") continue;
                ParticleSystem.MainModule main = p.main;
                main.simulationSpeed = Calm ? 0.4f : 1f;
            }
        }
    }
}
