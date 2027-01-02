using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The very spot he had got to: which room, where he was standing, and in
    /// a case, what was in the notebook and which round it was.
    ///
    /// It is kept by itself every few seconds, and when the menu is opened,
    /// and by the button that says so. One for the cases and one for the
    /// house, so that playing one again does not lose the place in the other.
    /// </summary>
    public static class Spot
    {
        private const string CaseKey = "spot.case", HouseKey = "spot.house";

        public class Place { public string Scene; public Vector3 At; public int Round; public string[] Clues = Array.Empty<string>(); }

        /// <summary>Set by "Carry on". A case begun any other way is begun from the beginning.</summary>
        private static bool _resume;
        public static DateTime? KeptAt { get; private set; }
        private static string _last;

        /// <summary>Filled in by a case, which is the only thing that knows.</summary>
        public static Func<(int round, IEnumerable<string> clues)> Notes;

        private static string KeyFor(string scene) =>
            scene.StartsWith(House.ScenePrefix) ? HouseKey : Array.IndexOf(GameFlow.CaseScenes, scene) >= 0 ? CaseKey : null;

        public static bool CanKeep => KeyFor(SceneManager.GetActiveScene().name) != null;

        public static bool Keep(PlayerController player)
        {
            string scene = SceneManager.GetActiveScene().name, key = KeyFor(scene);
            if (key == null) return false;
            Vector3 at = player != null ? player.transform.position : Vector3.zero;
            var (round, clues) = Notes != null ? Notes() : (0, Enumerable.Empty<string>());
            string says = string.Format(CultureInfo.InvariantCulture, "{0};{1:0.0};{2:0.0};{3:0.0};{4};{5}", scene, at.x, at.y, at.z, round, string.Join("|", clues));
            KeptAt = DateTime.Now;
            if (says == _last) return true;
            try { PlayerPrefs.SetString(key, says); PlayerPrefs.Save(); _last = says; return true; }
            catch (Exception) { KeptAt = null; return false; }
        }

        private static Place Read(string key)
        {
            string s;
            try { s = PlayerPrefs.GetString(key, ""); } catch (Exception) { return null; }
            string[] p = s.Split(';');
            if (p.Length < 6 || KeyFor(p[0]) != key) return null;
            float F(int i) => float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
            int.TryParse(p[4], out int round);
            return new Place { Scene = p[0], At = new Vector3(F(1), F(2), F(3)), Round = round, Clues = p[5].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries) };
        }

        /// <summary>The room of the house he was last in, if he has been in one.</summary>
        public static House.Place? Room
        {
            get
            {
                Place p = Read(HouseKey);
                return p != null && Enum.TryParse(p.Scene.Substring(House.ScenePrefix.Length), out House.Place room) ? room : (House.Place?)null;
            }
        }

        public static void CarryOn(string scene)
        {
            _resume = true;
            House.From = null;
            SceneManager.LoadScene(scene);
        }

        /// <summary>Once, for the scene that asks first. Null if he has not come here by carrying on.</summary>
        public static Place TakeUp()
        {
            if (!_resume) return null;
            _resume = false;
            string scene = SceneManager.GetActiveScene().name, key = KeyFor(scene);
            Place p = key == null ? null : Read(key);
            return p != null && p.Scene == scene ? p : null;
        }

        /// <summary>He was standing there when it was written down, so there is nothing in the way.</summary>
        public static void Stand(PlayerController player, Place p)
        {
            if (player == null || p == null || p.At == Vector3.zero) return;
            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            player.transform.position = p.At;
            if (body != null) body.enabled = true;
            Debug.Log($"Spot: back at {p.At.x:0.0},{p.At.z:0.0}, round {p.Round + 1}, {p.Clues.Length} clues.");
        }

        public static void Forget(bool house)
        {
            _last = null;
            try { PlayerPrefs.DeleteKey(house ? HouseKey : CaseKey); PlayerPrefs.Save(); } catch (Exception) { /* then it is an old one */ }
        }
    }
}
