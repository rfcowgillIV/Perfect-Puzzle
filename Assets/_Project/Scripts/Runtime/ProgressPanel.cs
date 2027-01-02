using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>The page that says how far he has got. On the title and in the pause menu.</summary>
    public class ProgressPanel : MonoBehaviour
    {
        public GameObject page;
        public Button open, close;
        public Text percent, next;
        public RectTransform bar;
        public Text[] whats, hows;

        public bool Open => page != null && page.activeSelf;

        private void Start()
        {
            page.SetActive(false);
            open.onClick.AddListener(() => { AudioManager.Click(); Show(true); });
            close.onClick.AddListener(() => { AudioManager.Click(); Show(false); });
        }

        public void Show(bool on)
        {
            if (on)
            {
                int n = Progress.Percent;
                percent.text = $"{n}% complete";
                bar.anchorMax = new Vector2(n / 100f, 1f);
                next.text = Progress.Next();
                var rows = Progress.Rows().ToArray();
                for (int i = 0; i < whats.Length; i++)
                {
                    bool there = i < rows.Length;
                    whats[i].text = there ? rows[i].what : "";
                    hows[i].text = there ? rows[i].howFar : "";
                    hows[i].color = there && rows[i].done ? new Color(0.62f, 0.86f, 0.58f) : new Color(0.90f, 0.82f, 0.60f);
                }
                Debug.Log($"Progress: {n}%. {next.text}");
                page.transform.SetAsLastSibling();
            }
            page.SetActive(on);
        }
    }
}
