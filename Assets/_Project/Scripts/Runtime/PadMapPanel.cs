using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Which button does what. Pick a line, press a button. If something else
    /// was on that button, the two of them change places, so nothing can ever
    /// be left without one.
    /// </summary>
    public class PadMapPanel : MonoBehaviour
    {
        public GameObject page;
        public Button open, close, reset;
        public Button[] rows;       // in the order of Pad.Do, and then the stick
        public Text[] says;
        public Text note;

        private const string Pick = "Choose a line, then press the button you want for it.";
        private Coroutine _waiting;

        public bool Open => page != null && page.activeSelf;

        private void Start()
        {
            page.SetActive(false);
            open.onClick.AddListener(() => { AudioManager.Click(); Show(true); });
            close.onClick.AddListener(() => { AudioManager.Click(); Show(false); });
            reset.onClick.AddListener(() => { AudioManager.Click(); Stop(); Pad.PutBack(); Say("Back to how they were."); });
            for (int i = 0; i < rows.Length; i++)
            {
                int which = i;
                rows[i].onClick.AddListener(() => { AudioManager.Click(); Choose(which); });
            }
        }

        public void Show(bool on)
        {
            Stop();
            if (on) { Say(Pick); page.transform.SetAsLastSibling(); }
            page.SetActive(on);
        }

        /// <summary>True if it was in the middle of asking, and now it isn't.</summary>
        public bool Cancel()
        {
            if (_waiting == null) return false;
            Stop();
            Say(Pick);
            return true;
        }

        private void Stop()
        {
            if (_waiting != null) StopCoroutine(_waiting);
            _waiting = null;
            Pad.Listening = false;
        }

        private void OnDisable() => Stop();

        /// <summary>Somebody reading "connect one" connects one, and the line ought to notice.</summary>
        private void Update()
        {
            if (!Open || _waiting != null || _there == (Gamepad.current != null)) return;
            Say(Pick);
        }

        private bool _there;

        private void Say(string line)
        {
            for (int i = 0; i < says.Length; i++) says[i].text = i < Pad.Jobs ? Pad.NameOf((Pad.Do)i) : Pad.RightHanded ? "Right stick" : "Left stick";
            _there = Gamepad.current != null;
            note.text = !_there ? "No controller yet. Connect one, and press any button on it." : line;
        }

        private void Choose(int which)
        {
            Stop();
            if (which >= Pad.Jobs) { Pad.RightHanded = !Pad.RightHanded; Say("The arrows on the controller always work too."); return; }
            Say(Pick);
            if (Gamepad.current == null) return;
            _waiting = StartCoroutine(Wait(which));
        }

        private IEnumerator Wait(int which)
        {
            Pad.Listening = true;
            says[which].text = "press a button...";
            note.text = "Now press the button you want. Wait, and it stays as it was.";
            yield return null;
            while (Pad.AnyHeld) yield return null;        // the press that chose the line is not the answer

            int got = -1;
            for (float t = 0f; t < 6f && got < 0; t += Time.unscaledDeltaTime) { got = Pad.JustPressed; yield return null; }
            if (got >= 0) Pad.Give((Pad.Do)which, got);
            while (Pad.AnyHeld) yield return null;
            yield return null;
            Pad.Listening = false;
            _waiting = null;
            Say(got >= 0 ? "Done. It's remembered." : Pick);
        }
    }
}
