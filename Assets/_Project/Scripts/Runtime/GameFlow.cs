using System;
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

        public static void StartGame() => SceneManager.LoadScene(PrologueScene);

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
