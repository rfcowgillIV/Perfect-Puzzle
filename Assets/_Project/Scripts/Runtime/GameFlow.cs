using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The order the game is played in, and the only place that knows it.
    ///
    /// Scene names rather than build indices: indices silently change meaning
    /// when a scene is added to the middle of the build list, and the resulting
    /// bug is "case 2 now starts case 3" rather than anything that looks like a
    /// mistake. Names break loudly instead.
    ///
    /// Every scene named here has to be in Build Settings, which is what
    /// "Perfect Puzzle > Build All Scenes" exists to guarantee.
    /// </summary>
    public static class GameFlow
    {
        public const string TitleScene = "Title";

        /// <summary>
        /// The morning the case starts, in the same room as the ending. The
        /// game leaves from the place it comes back to.
        /// </summary>
        public const string PrologueScene = "Prologue";

        /// <summary>
        /// Where the last case leads. Not the epilogue: the detective goes
        /// home and gives the puzzle away, and THAT is the ending. The
        /// epilogue is the card that comes after it.
        /// </summary>
        public const string HomeScene = "Home";

        public const string EpilogueScene = "Epilogue";

        public static readonly string[] CaseScenes =
        {
            "Case01_Playable",
            "Case02_Playable",
            "Case03_Playable",
            "Case04_Playable",
            "Case05_Playable",
            "Case06_Playable",
        };

        /// <summary>
        /// Jump straight to a scene from the address bar: "?case=4" for the
        /// fourth case, or "?scene=home" / "prologue" / "epilogue" / "title".
        ///
        /// This exists because play-testing the back half otherwise means
        /// replaying the front half, every time, and a test that is expensive
        /// to run is a test that stops being run.
        ///
        /// It only ever loads a name from the lists above - an unknown value is
        /// ignored rather than passed to the scene loader, so a link cannot ask
        /// the game to load something that isn't part of the game. A plain link
        /// with no query string is unaffected, which is the one Brandon gets.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void JumpFromUrl()
        {
            if (_jumped) return;
            _jumped = true;

            // "?scene=title&day=12" is what the title says on the twelfth.
            if (Application.absoluteURL.Contains("day=")) PretendFrom(Application.absoluteURL);

            string wanted = SceneFromUrl(Application.absoluteURL);
            if (wanted == null) return;
            if (SceneManager.GetActiveScene().name == wanted) return;

            Debug.Log($"GameFlow: the address bar asked for {wanted}.");
            if (wanted.StartsWith(House.ScenePrefix)) PretendFrom(Application.absoluteURL);
            SceneManager.LoadScene(wanted);
        }

        private static bool _jumped;

        /// <summary>
        /// The scene a URL is asking for, or null for "no opinion". Public so a
        /// test can check the parsing without a browser.
        /// </summary>
        public static string SceneFromUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;

            int q = url.IndexOf('?');
            if (q < 0) return null;

            foreach (string pair in url.Substring(q + 1).Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;

                string key = pair.Substring(0, eq).Trim().ToLowerInvariant();
                string value = pair.Substring(eq + 1).Trim();

                if (key == "case")
                {
                    // One-based, the way the pause menu counts them.
                    if (int.TryParse(value, out int n) && n >= 1 && n <= CaseScenes.Length)
                        return CaseScenes[n - 1];
                    continue;
                }

                // "?room=study" is that room of the house, on Christmas
                // morning. "&found=6" and "&built=1" say how far along it is,
                // and "&built=2" that he has read the letter as well. "&eve=3"
                // is how far he has got on New Year's Eve: see Woods.Pretend.
                if (key == "room")
                {
                    foreach (House.Place p in Enum.GetValues(typeof(House.Place)))
                        if (string.Equals(p.ToString(), value, StringComparison.OrdinalIgnoreCase))
                            return House.SceneFor(p);
                    continue;
                }

                if (key != "scene") continue;

                switch (value.ToLowerInvariant())
                {
                    case "house": return House.SceneFor(House.Place.Home);
                    case "title": return TitleScene;
                    case "prologue": return PrologueScene;
                    case "home": return HomeScene;
                    case "epilogue": return EpilogueScene;
                }

                // A case scene may also be named outright.
                foreach (string scene in CaseScenes)
                    if (string.Equals(scene, value, StringComparison.OrdinalIgnoreCase))
                        return scene;
            }

            return null;
        }

        private static void PretendFrom(string url)
        {
            int Number(string key)
            {
                int at = url.IndexOf(key + "=", StringComparison.Ordinal);
                at += key.Length + 1;
                return at > key.Length && at < url.Length && char.IsDigit(url[at]) ? url[at] - '0' : -1;
            }

            int found = Number("found");
            if (found >= 0) House.Pretend(found, Number("built"));
            if (Number("eve") >= 0) Woods.Pretend(Number("eve"));

            // "?room=home&day=12&solved=11&desk=1" is the twelfth of January, at the desk.
            int Whole(string key)
            {
                foreach (string pair in url.Substring(url.IndexOf('?') + 1).Split('&'))
                    if (pair.StartsWith(key + "=", StringComparison.Ordinal) && int.TryParse(pair.Substring(key.Length + 1), out int n)) return n;
                return 0;
            }
            if (Whole("day") > 0) Daily.Pretend(Whole("day"), Whole("solved"));
            Daily.Straight = Whole("desk") > 0;
        }

        public static void StartGame() => SceneManager.LoadScene(PrologueScene);

        // ------------------------------------------------------------ coming back to it

        private const string ReachedKey = "game.reached";

        /// <summary>
        /// Remembers which case he had got to. Half an hour is one sitting on a
        /// sofa and four on a phone, and a phone throws a page away the moment
        /// something else wants the room.
        ///
        /// Only the case, not what had been found in it: a case is five
        /// minutes, and half a notebook is harder to come back to than none.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void KeepMyPlace()
        {
            SceneManager.sceneLoaded += (scene, _) =>
            {
                if (scene.name != HomeScene && Array.IndexOf(CaseScenes, scene.name) < 0) return;
                try { PlayerPrefs.SetString(ReachedKey, scene.name); PlayerPrefs.Save(); }
                catch (Exception) { /* a browser that keeps nothing starts from the beginning, as before */ }
            };
        }

        /// <summary>Where "Carry on" goes, or null when there is nothing to carry on with.</summary>
        public static string Reached
        {
            get
            {
                string scene;
                try { scene = PlayerPrefs.GetString(ReachedKey, ""); } catch (Exception) { return null; }
                return scene == HomeScene || Array.IndexOf(CaseScenes, scene) >= 0 ? scene : null;
            }
        }

        public static void CarryOn() => Spot.CarryOn(Reached ?? PrologueScene);

        /// <summary>A case is solved. Closing the page before pressing the button is not a reason to do it twice.</summary>
        public static void Solved(string scene)
        {
            Progress.Solve(scene);
            Spot.Forget(false);
            try { PlayerPrefs.SetString(ReachedKey, NextAfter(scene)); PlayerPrefs.Save(); } catch (Exception) { /* as below */ }
        }

        /// <summary>
        /// "...Have you got another one?" Every room of the house, joined up,
        /// the morning after. Picks up wherever it was left.
        /// </summary>
        public static void GoToHouse()
        {
            House.From = null;
            SceneManager.LoadScene(House.SceneFor(House.Place.Home));
        }

        /// <summary>To the last present, or to wherever he had got to with it.</summary>
        public static void GoToTonight()
        {
            House.From = null;
            if (Woods.Lantern && Spot.Room is House.Place at && House.IsLate(at)) { Spot.CarryOn(House.SceneFor(at)); return; }
            SceneManager.LoadScene(House.SceneFor(Woods.Lantern ? Woods.Furthest : House.HasBeenIn(House.Place.Garden) ? House.Place.Garden : House.Place.Home));
        }

        /// <summary>Home, and straight into the chair.</summary>
        public static void GoToDesk()
        {
            Daily.Straight = true;
            GoToHouse();
        }

        /// <summary>From the credits. Nobody has walked there, so there is no door for him to have come in by.</summary>
        public static void GoToGallery()
        {
            House.From = null;
            SceneManager.LoadScene(House.SceneFor(House.Place.Gallery));
        }

        public static IEnumerable<string> HouseScenes
        {
            get { foreach (House.Place p in Enum.GetValues(typeof(House.Place))) yield return House.SceneFor(p); }
        }

        public static void GoToTitle() => SceneManager.LoadScene(TitleScene);

        public static void GoToEpilogue() => SceneManager.LoadScene(EpilogueScene);

        /// <summary>
        /// The scene to move to once the given case is solved: the next case,
        /// or home after the last one. An unrecognised scene falls back to
        /// the title rather than stranding the player on a finished case.
        /// </summary>
        public static string NextAfter(string currentScene)
        {
            int index = Array.IndexOf(CaseScenes, currentScene);
            if (index < 0) return TitleScene;
            return index + 1 < CaseScenes.Length ? CaseScenes[index + 1] : HomeScene;
        }

        /// <summary>How many cases there are, for "Case 3 of 6".</summary>
        public static int CaseCount => CaseScenes.Length;

        /// <summary>
        /// Which case a scene is, counting from one. Zero for the title, the
        /// prologue, home and the epilogue, which are not cases.
        /// </summary>
        public static int CaseNumber(string sceneName) =>
            Array.IndexOf(CaseScenes, sceneName) + 1;

        /// <summary>True when this is the last case, so the button can say so.</summary>
        public static bool IsFinalCase(string currentScene) =>
            Array.IndexOf(CaseScenes, currentScene) == CaseScenes.Length - 1;

        public static void ContinueFrom(string currentScene) =>
            SceneManager.LoadScene(NextAfter(currentScene));
    }
}
