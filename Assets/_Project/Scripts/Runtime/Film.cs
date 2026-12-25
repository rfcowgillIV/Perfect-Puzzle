using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// "?film=30" makes every frame exactly a thirtieth of a second, however
    /// long it took to draw. For filming it on a machine that is too slow to
    /// play it on. Nothing else asks for this, and without it nothing changes.
    /// </summary>
    public static class Film
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            string url = Application.absoluteURL;
            int at = string.IsNullOrEmpty(url) ? -1 : url.IndexOf("film=", System.StringComparison.Ordinal);
            if (at < 0 || at + 7 > url.Length || !int.TryParse(url.Substring(at + 5, 2), out int rate) || rate < 10) return;
            Time.captureFramerate = rate;
            Debug.Log($"Film: {rate} frames to the second.");
        }
    }
}
