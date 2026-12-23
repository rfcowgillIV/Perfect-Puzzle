using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A box at the foot of the screen that says things a page at a time.
    ///
    /// The ending has one of its own (StoryBeats), written for a scene that
    /// plays once from start to finish. This one is for a house you walk about
    /// in: anybody can open it, as often as they like, and it says when it has
    /// finished.
    /// </summary>
    public class TalkBox : MonoBehaviour
    {
        public struct Page
        {
            public string text, button;
            public AudioClip voice;
            public float pitch;

            public Page(string text, string button = null, AudioClip voice = null, float pitch = 1f)
            {
                this.text = text; this.button = button; this.voice = voice; this.pitch = pitch;
            }
        }

        public PlayerController player;
        public GameObject panel;
        public Text body;
        public Typewriter writer;
        public Button next;
        public Text nextLabel;

        public bool Open => panel != null && panel.activeSelf;

        private readonly Queue<Page> _pages = new Queue<Page>();
        private Action _then;
        private string _full = "";
        private float _openedAt, _closedAt = -1f;
        private float _floor = float.NaN;

        /// <summary>
        /// Just shut. The press that shut it, or one more from somebody in a
        /// hurry, is not a wish to read the whole thing again.
        /// </summary>
        public bool JustShut => Time.unscaledTime - _closedAt < 0.35f;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (next != null) next.onClick.AddListener(Press);
        }

        public void Say(IEnumerable<Page> pages, Action then = null)
        {
            foreach (Page p in pages) _pages.Enqueue(p);
            _then += then;
            if (Open || _pages.Count == 0) return;

            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            if (player != null) player.enabled = false;   // no walking mid-sentence
            _openedAt = Time.unscaledTime;
            Turn();
        }

        /// <summary>The first press finishes the sentence. The second turns the page.</summary>
        private void Press()
        {
            if (writer != null && writer.IsTyping) { writer.CompleteNow(); return; }
            AudioManager.Click();
            Turn();
        }

        private void Turn()
        {
            if (_pages.Count == 0) { Close(); return; }

            Page p = _pages.Dequeue();
            _full = p.text;
            if (nextLabel != null)
                nextLabel.text = !string.IsNullOrEmpty(p.button) ? p.button : _pages.Count > 0 ? "Go on" : "All right";
            Fit();
            if (writer != null) writer.Show(p.text, p.voice, p.pitch <= 0f ? 1f : p.pitch);
            else body.text = p.text;
        }

        private void Close()
        {
            panel.SetActive(false);
            _closedAt = Time.unscaledTime;
            VoicePlayer.Silence();
            if (player != null) player.enabled = true;

            Action then = _then;
            _then = null;
            then?.Invoke();
        }

        private void Update()
        {
            if (!Open) return;
            Fit();

            // The press that opened it is still going down.
            Keyboard k = Keyboard.current;
            if (k == null || Time.unscaledTime - _openedAt < 0.25f || Time.timeScale == 0f) return;
            if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Press();
        }

        /// <summary>
        /// As tall as the whole page needs, from the first letter of it, so the
        /// box does not climb the screen while it is being typed into. It grows
        /// upwards from where its foot was drawn.
        /// </summary>
        private void Fit()
        {
            const float Above = 32f, Between = 24f, Below = 28f;

            var box = (RectTransform)panel.transform;
            var button = (RectTransform)next.transform;
            RectTransform words = body.rectTransform;
            if (float.IsNaN(_floor)) _floor = box.anchoredPosition.y - box.sizeDelta.y / 2f;

            float width = Mathf.Max(100f, words.rect.width);
            TextGenerationSettings how = body.GetGenerationSettings(new Vector2(width, 0f));
            float text = body.cachedTextGeneratorForLayout.GetPreferredHeight(_full, how) / body.pixelsPerUnit;
            float tall = Above + text + Between + button.sizeDelta.y + Below;
            float floor = Mathf.Max(_floor, -((RectTransform)box.parent).rect.height / 2f + 20f);

            box.sizeDelta = new Vector2(box.sizeDelta.x, tall);
            box.anchoredPosition = new Vector2(box.anchoredPosition.x, floor + tall / 2f);
            words.sizeDelta = new Vector2(words.sizeDelta.x, text);
            words.anchoredPosition = new Vector2(words.anchoredPosition.x, tall / 2f - Above - text / 2f);
            button.anchoredPosition = new Vector2(button.anchoredPosition.x, -tall / 2f + Below + button.sizeDelta.y / 2f);
        }
    }
}
