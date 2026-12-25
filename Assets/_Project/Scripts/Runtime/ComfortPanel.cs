using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The page with the three switches on it. The pause menu has one and so
    /// has the title, because somebody who needs bigger letters needs them
    /// before the first word and not after the first room.
    /// </summary>
    public class ComfortPanel : MonoBehaviour
    {
        public GameObject page;
        public Button open, close, text, motion, lines;
        public Text textLabel, motionLabel, linesLabel;

        public bool Open => page != null && page.activeSelf;

        private void Start()
        {
            if (page != null) page.SetActive(false);
            open.onClick.AddListener(() => { AudioManager.Click(); Show(true); });
            close.onClick.AddListener(() => { AudioManager.Click(); Show(false); });
            text.onClick.AddListener(() => { AudioManager.Click(); Comfort.BigText = !Comfort.BigText; Say(); });
            motion.onClick.AddListener(() => { AudioManager.Click(); Comfort.Calm = !Comfort.Calm; Say(); });
            lines.onClick.AddListener(() => { AudioManager.Click(); Comfort.WholeLines = !Comfort.WholeLines; Say(); });
        }

        public void Show(bool on)
        {
            if (page == null) return;
            if (on) { Say(); page.transform.SetAsLastSibling(); }
            page.SetActive(on);
        }

        private void Say()
        {
            textLabel.text = Comfort.BigText ? "Text: larger" : "Text: regular";
            motionLabel.text = Comfort.Calm ? "Motion: calm" : "Motion: full";
            linesLabel.text = Comfort.WholeLines ? "Lines: all at once" : "Lines: typed out";
        }
    }
}
