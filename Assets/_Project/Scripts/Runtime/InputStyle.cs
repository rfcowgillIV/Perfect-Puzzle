using UnityEngine.InputSystem;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Which input the player last actually used, so prompts can say the true
    /// thing rather than the thing the game was built on.
    ///
    /// "Say hello to Ollie   [E]" is a lie on a phone, and the lie is not
    /// cosmetic: the prompt is the only place the game ever explains how to
    /// interact with anything, so on a touch device it was instructions for a
    /// key that does not exist.
    ///
    /// Tracked by what was last pressed rather than by what hardware is
    /// attached, because the iPad this is being played on has a Magic
    /// Keyboard that comes and goes. Attached-but-unused should still read
    /// "Tap" if tapping is what they are doing.
    /// </summary>
    public static class InputStyle
    {
        /// <summary>True once the player has touched the screen, until they press a key.</summary>
        public static bool Touch { get; private set; }

        /// <summary>"[E]", "Tap", or whatever it says on the controller, for the end of a prompt line.</summary>
        public static string ExamineHint => Pad ? $"[{Runtime.Pad.Name("A")}]" : Touch ? "Tap" : "[E]";

        /// <summary>True once he has pressed something on a controller, until he goes back to anything else.</summary>
        public static bool Pad { get; private set; }

        /// <summary>
        /// Called once a frame, from PadFocus and from PlayerController. Deliberately only moves
        /// on a PRESS, not on any device activity: a trackpad reports motion
        /// constantly, and a cursor drifting one pixel should not relabel
        /// every prompt in the room.
        /// </summary>
        public static void Sample()
        {
            if (Runtime.Pad.Any || Runtime.Pad.Pushed)
            {
                Pad = true;
                Touch = false;
                return;
            }

            Keyboard k = Keyboard.current;
            if (k != null && k.anyKey.wasPressedThisFrame)
            {
                Touch = Pad = false;
                return;
            }

            Mouse m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) Pad = false;

            Touchscreen t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.wasPressedThisFrame) { Touch = true; Pad = false; }
        }
    }
}
