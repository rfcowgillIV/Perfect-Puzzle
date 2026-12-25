using UnityEngine;
using UnityEngine.InputSystem;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A game controller, as the few things this game wants to know about one.
    ///
    /// South is the button nearest the player, whatever is printed on it, and
    /// so on round. Anything that puts the name of a button on the screen asks
    /// for it here, because half the controllers in the world say X where the
    /// other half say A.
    /// </summary>
    public static class Pad
    {
        private const float Dead = 0.24f;

        private static Gamepad G => Gamepad.current;

        /// <summary>It is the thing he used last, not just a thing that is plugged in.</summary>
        public static bool Used => InputStyle.Pad && G != null;

        public static bool Any => G != null && (G.buttonSouth.wasPressedThisFrame || G.buttonEast.wasPressedThisFrame ||
            G.buttonWest.wasPressedThisFrame || G.buttonNorth.wasPressedThisFrame || G.startButton.wasPressedThisFrame || G.selectButton.wasPressedThisFrame ||
            G.dpad.up.wasPressedThisFrame || G.dpad.down.wasPressedThisFrame || G.dpad.left.wasPressedThisFrame || G.dpad.right.wasPressedThisFrame);

        /// <summary>A stick at rest is never quite at nought, and a drifting one is not somebody playing.</summary>
        public static bool Pushed => G != null && G.leftStick.ReadValue().magnitude > 0.5f;

        public static bool Press => G != null && G.buttonSouth.wasPressedThisFrame;

        /// <summary>In the room, that is. While something is being chosen it belongs to the choice.</summary>
        public static bool Act => Press && !PadFocus.HasIt;
        public static bool Back => G != null && G.buttonEast.wasPressedThisFrame && !PadFocus.Carrying;
        public static bool Menu => G != null && (G.startButton.wasPressedThisFrame || G.selectButton.wasPressedThisFrame);
        public static bool Notebook => G != null && G.buttonNorth.wasPressedThisFrame;
        public static bool Ask => G != null && G.buttonWest.wasPressedThisFrame;

        /// <summary>Walking about. Nothing while there is something to choose from: see PadFocus.</summary>
        public static Vector2 Walk => G == null || PadFocus.HasIt ? Vector2.zero : Lean;

        /// <summary>Whichever of the stick and the cross he is leaning on.</summary>
        public static Vector2 Lean
        {
            get
            {
                if (G == null) return Vector2.zero;
                Vector2 cross = G.dpad.ReadValue();
                if (cross.sqrMagnitude > 0.1f) return cross.normalized;
                Vector2 stick = G.leftStick.ReadValue();
                float far = stick.magnitude;
                return far < Dead ? Vector2.zero : stick / far * Mathf.Clamp01((far - Dead) / (0.95f - Dead));
            }
        }

        private static bool Sony
        {
            get
            {
                if (G == null) return false;
                string what = $"{G.description.product} {G.name} {G.displayName}".ToLowerInvariant();
                return what.Contains("054c") || what.Contains("dualshock") || what.Contains("dualsense") || what.Contains("playstation") ||
                       (what.Contains("wireless controller") && !what.Contains("xbox"));
            }
        }

        /// <summary>What it says on the button, given what it says on an Xbox one.</summary>
        public static string Name(string xbox) => !Sony ? xbox : xbox switch { "A" => "Cross", "B" => "Circle", "X" => "Square", "Y" => "Triangle", "Menu" => "Options", _ => xbox };

        /// <summary>The same words for either sort, with {A}, {B}, {X}, {Y} and {Menu} where a button's name goes.</summary>
        public static string Words(string about)
        {
            foreach (string b in new[] { "A", "B", "X", "Y", "Menu" }) about = about.Replace("{" + b + "}", Name(b));
            return about;
        }
    }
}
