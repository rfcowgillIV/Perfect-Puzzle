using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Makes a card the size of what is written on it. A longer letter gets a
    /// taller card, and if the screen runs out first, smaller writing.
    /// </summary>
    public class LetterFit : MonoBehaviour
    {
        public Text words;
        public RectTransform close;
        public RectTransform paws;          // the other two have signed it, down in the corner

        private const int Largest = 40, Smallest = 20;
        private const float Side = 68f, Top = 60f, Between = 30f, Below = 44f;
        private Vector2 _fittedTo;
        private string _fittedWords;

        private void LateUpdate()
        {
            var card = (RectTransform)transform;
            Vector2 room = ((RectTransform)card.parent).rect.size;
            if (room == _fittedTo && _fittedWords == words.text) return;
            _fittedTo = room;
            _fittedWords = words.text;

            float wide = Mathf.Min(780f, room.x - 40f), tallest = room.y - 40f, inside = wide - Side * 2f, h = 0f;
            for (int size = Largest; size >= Smallest; size -= 2)
            {
                words.fontSize = size;
                TextGenerationSettings how = words.GetGenerationSettings(new Vector2(inside, 0f));
                h = words.cachedTextGeneratorForLayout.GetPreferredHeight(words.text, how) / words.pixelsPerUnit;
                if (Top + h + Between + close.sizeDelta.y + Below <= tallest) break;
            }

            float tall = Top + h + Between + close.sizeDelta.y + Below;
            card.sizeDelta = new Vector2(wide, tall);
            words.rectTransform.sizeDelta = new Vector2(inside, h);
            words.rectTransform.anchoredPosition = new Vector2(0f, tall / 2f - Top - h / 2f);
            close.anchoredPosition = new Vector2(0f, -tall / 2f + Below + close.sizeDelta.y / 2f);
            if (paws != null)
                paws.anchoredPosition = new Vector2(wide / 2f - Side - paws.sizeDelta.x / 2f, -tall / 2f + Below + close.sizeDelta.y + Between + paws.sizeDelta.y / 2f - 12f);
        }
    }
}
