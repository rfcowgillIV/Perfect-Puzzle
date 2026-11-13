using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    public enum FrameRateMode
    {
        Fps30 = 0,
        Fps60 = 1,
        Uncapped = 2
    }

    /// <summary>
    /// Frame rate and resolution handling.
    ///
    /// Why the reference resolution is 320x180: it divides into every common
    /// display size by a whole number, so pixels stay perfectly square with no
    /// blurring and no uneven pixel sizes.
    ///
    ///   320x180  x6  = 1920x1080  (1080p)
    ///   320x180  x8  = 2560x1440  (1440p)
    ///   320x180  x12 = 3840x2160  (4K)
    ///
    /// 4K output therefore costs nothing and looks exactly right. What it does
    /// NOT do is add detail: a 16x16 tile is still 16x16 pixels, just drawn
    /// larger and cleaner. Detail comes from the tile size of the art, not the
    /// output resolution.
    /// </summary>
    public static class DisplaySettings
    {
        private const string FrameRateKey = "settings.framerate";

        /// <summary>Reference resolution. 4K is exactly 12x this.</summary>
        public static readonly Vector2Int ReferenceResolution = new Vector2Int(320, 180);

        public static FrameRateMode CurrentFrameRateMode { get; private set; }

        public static void Apply(FrameRateMode mode)
        {
            CurrentFrameRateMode = mode;

            // vSync is switched off so targetFrameRate is actually honoured.
            // With vSync on, Unity ignores targetFrameRate and locks to a whole
            // fraction of the display's refresh rate, which gives the wrong
            // number on 120Hz and 144Hz panels.
            QualitySettings.vSyncCount = 0;

            Application.targetFrameRate = mode switch
            {
                FrameRateMode.Fps30 => 30,
                FrameRateMode.Fps60 => 60,
                _ => -1
            };

            PlayerPrefs.SetInt(FrameRateKey, (int)mode);
            PlayerPrefs.Save();
        }

        public static FrameRateMode LoadSavedMode()
        {
            int saved = PlayerPrefs.GetInt(FrameRateKey, (int)FrameRateMode.Fps60);
            return (FrameRateMode)Mathf.Clamp(saved, 0, 2);
        }

        /// <summary>
        /// The largest whole-number scale of the reference resolution that fits
        /// the current display. Used only for reporting; the Pixel Perfect Camera
        /// does the actual scaling.
        /// </summary>
        public static int IntegerScaleForDisplay()
        {
            int scaleX = Screen.width / ReferenceResolution.x;
            int scaleY = Screen.height / ReferenceResolution.y;
            return Mathf.Max(1, Mathf.Min(scaleX, scaleY));
        }
    }

    /// <summary>
    /// Applies the saved display settings at startup. Put this on one object in
    /// the first scene.
    /// </summary>
    public class DisplayBootstrap : MonoBehaviour
    {
        [SerializeField] private bool logOnStart = true;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            DisplaySettings.Apply(DisplaySettings.LoadSavedMode());
        }

        private void Start()
        {
            if (!logOnStart) return;

            Debug.Log(
                $"Display: {Screen.width}x{Screen.height}, " +
                $"integer scale {DisplaySettings.IntegerScaleForDisplay()}x, " +
                $"mode {DisplaySettings.CurrentFrameRateMode}");
        }
    }
}
