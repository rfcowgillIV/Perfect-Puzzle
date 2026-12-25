using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A question with several answers. TalkBox only ever has the one button,
    /// because most of the time in this house there is only one thing to say.
    /// </summary>
    public class ChoicePanel : MonoBehaviour
    {
        public PlayerController player;
        public GameObject panel;
        public Text question;
        public Button[] answers;

        public bool Open => panel != null && panel.activeSelf;

        private Action<int> _then;
        private float _openedAt;
        private int _count;

        private void Awake()
        {
            for (int i = 0; i < answers.Length; i++)
            {
                int n = i;
                answers[i].onClick.AddListener(() => Choose(n));
            }
            if (panel != null) panel.SetActive(false);
        }

        public void Ask(string words, IReadOnlyList<string> choices, Action<int> then)
        {
            _then = then;
            _count = Mathf.Min(choices.Count, answers.Length);
            question.text = words;
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i].gameObject.SetActive(i < _count);
                if (i < _count) answers[i].GetComponentInChildren<Text>().text = choices[i];
            }
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            if (player != null) player.enabled = false;
            _openedAt = Time.unscaledTime;
            Lay();
        }

        private void Choose(int n)
        {
            // The tap that opened it is still going down.
            if (!Open || n >= _count || Time.unscaledTime - _openedAt < 0.2f) return;
            AudioManager.Click();
            panel.SetActive(false);
            if (player != null) player.enabled = true;
            Action<int> then = _then;
            _then = null;
            then?.Invoke(n);
        }

        private void Update()
        {
            if (!Open || Time.timeScale == 0f) return;
            Keyboard k = Keyboard.current;
            if (k == null) return;
            for (int i = 0; i < _count; i++)
                if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Choose(i); return; }
        }

        /// <summary>As tall as the question and the answers there are.</summary>
        private void Lay()
        {
            const float Above = 26f, Between = 20f, Gap = 12f, Below = 30f;
            var box = (RectTransform)panel.transform;
            float text = question.rectTransform.sizeDelta.y, one = ((RectTransform)answers[0].transform).sizeDelta.y;
            float tall = Above + text + Between + _count * one + (_count - 1) * Gap + Below;
            box.sizeDelta = new Vector2(box.sizeDelta.x, tall);
            question.rectTransform.anchoredPosition = new Vector2(0f, tall / 2f - Above - text / 2f);
            for (int i = 0; i < _count; i++)
                ((RectTransform)answers[i].transform).anchoredPosition = new Vector2(0f, tall / 2f - Above - text - Between - one / 2f - i * (one + Gap));
        }
    }
}
