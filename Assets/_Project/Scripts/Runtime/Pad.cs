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

        /// <summary>The things there are to do with one. Which button each is on is up to him: see PadMapPanel.</summary>
        public enum Do { Act, Back, Ask, Notebook, Menu }
        public const int Jobs = 5;

        // South, east, west, north, the shoulders, the triggers, start, select, and the sticks pushed in.
        private static readonly string[] Xbox = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Menu", "View", "Left stick click", "Right stick click" };
        private static readonly string[] Play = { "Cross", "Circle", "Square", "Triangle", "L1", "R1", "L2", "R2", "Options", "Create", "L3", "R3" };
        private static readonly int[] Usual = { 0, 1, 2, 3, 8 };
        private const int Select = 9;
        private const string Saved = "pad.map";
        private static int[] _map;
        private static bool _right;

        private static int[] Map
        {
            get
            {
                if (_map != null) return _map;
                _map = (int[])Usual.Clone();
                string s = "";
                try { s = PlayerPrefs.GetString(Saved, ""); } catch (System.Exception) { /* then as usual */ }
                string[] p = s.Split(',');
                if (p.Length != Jobs + 1) return _map;
                var read = new int[Jobs];
                for (int i = 0; i < Jobs; i++) if (!int.TryParse(p[i], out read[i]) || read[i] < 0 || read[i] >= Xbox.Length || System.Array.IndexOf(read, read[i]) < i) return _map;
                _map = read;
                _right = p[Jobs] == "1";
                return _map;
            }
        }

        private static void Keep() { try { PlayerPrefs.SetString(Saved, string.Join(",", Map) + (_right ? ",1" : ",0")); PlayerPrefs.Save(); } catch (System.Exception) { /* until the page is closed */ } }

        /// <summary>He walks with the right stick.</summary>
        public static bool RightHanded { get { _ = Map; return _right; } set { _ = Map; _right = value; Keep(); } }

        public static void Give(Do job, int button)
        {
            int had = System.Array.IndexOf(Map, button);
            if (had >= 0) Map[had] = Map[(int)job];
            Map[(int)job] = button;
            Keep();
            Debug.Log($"Pad: {job} is on {Xbox[button]}.");
        }

        public static void PutBack() { _ = Map; _map = (int[])Usual.Clone(); _right = false; Keep(); }

        /// <summary>The next press is an answer to "which button?", and not a press.</summary>
        public static bool Listening;

        private static UnityEngine.InputSystem.Controls.ButtonControl Button(int i) => i switch
        {
            0 => G.buttonSouth, 1 => G.buttonEast, 2 => G.buttonWest, 3 => G.buttonNorth, 4 => G.leftShoulder, 5 => G.rightShoulder,
            6 => G.leftTrigger, 7 => G.rightTrigger, 8 => G.startButton, 9 => G.selectButton, 10 => G.leftStickButton, _ => G.rightStickButton
        };

        public static int JustPressed { get { if (G != null) for (int i = 0; i < Xbox.Length; i++) if (Button(i).wasPressedThisFrame) return i; return -1; } }
        public static bool AnyHeld { get { if (G != null) for (int i = 0; i < Xbox.Length; i++) if (Button(i).isPressed) return true; return false; } }
        private static bool Went(Do job) => G != null && !Listening && Button(Map[(int)job]).wasPressedThisFrame;

        public static bool Any => G != null && (JustPressed >= 0 ||
            G.dpad.up.wasPressedThisFrame || G.dpad.down.wasPressedThisFrame || G.dpad.left.wasPressedThisFrame || G.dpad.right.wasPressedThisFrame);

        private static Vector2 Stick => RightHanded ? G.rightStick.ReadValue() : G.leftStick.ReadValue();

        /// <summary>A stick at rest is never quite at nought, and a drifting one is not somebody playing.</summary>
        public static bool Pushed => G != null && Stick.magnitude > 0.5f;

        public static bool Press => Went(Do.Act);

        /// <summary>In the room, that is. While something is being chosen it belongs to the choice.</summary>
        public static bool Act => Press && !PadFocus.HasIt;
        public static bool Back => Went(Do.Back) && !PadFocus.Carrying;
        /// <summary>The little one on the other side does it too, unless he has given that one something else to do.</summary>
        public static bool Menu => Went(Do.Menu) || (G != null && !Listening && System.Array.IndexOf(Map, Select) < 0 && G.selectButton.wasPressedThisFrame);
        public static bool Notebook => Went(Do.Notebook);
        public static bool Ask => Went(Do.Ask);

        /// <summary>Walking about. Nothing while there is something to choose from: see PadFocus.</summary>
        public static Vector2 Walk => G == null || PadFocus.HasIt ? Vector2.zero : Lean;

        /// <summary>Whichever of the stick and the cross he is leaning on.</summary>
        public static Vector2 Lean
        {
            get
            {
                if (G == null || Listening) return Vector2.zero;
                Vector2 cross = G.dpad.ReadValue();
                if (cross.sqrMagnitude > 0.1f) return cross.normalized;
                Vector2 stick = Stick;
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

        public static string NameOf(Do job) => (Sony ? Play : Xbox)[Map[(int)job]];

        /// <summary>What it says on the button that does what A does, or B, X, Y or Menu, before anybody has moved them about.</summary>
        public static string Name(string usual) => NameOf(usual switch { "A" => Do.Act, "B" => Do.Back, "X" => Do.Ask, "Y" => Do.Notebook, _ => Do.Menu });

        /// <summary>The same words for any sort, with {A}, {B}, {X}, {Y} and {Menu} where a button's name goes, and {Stick}.</summary>
        public static string Words(string about)
        {
            foreach (string b in new[] { "A", "B", "X", "Y", "Menu" }) about = about.Replace("{" + b + "}", Name(b));
            return about.Replace("{Stick}", RightHanded ? "Right stick" : "Left stick").Replace("{stick}", RightHanded ? "right stick" : "left stick");
        }
    }
}
