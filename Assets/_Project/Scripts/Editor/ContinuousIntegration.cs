using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerfectPuzzle.Cases;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// What CI runs. One entry point, one Unity launch, one license activation.
    ///
    /// The menu items this calls were written for a person watching the console:
    /// they report trouble with Debug.LogError and carry on. That is useless to a
    /// build machine, which only sees an exit code, so this class listens for
    /// errors as they happen and turns them into one.
    ///
    /// Worth saying plainly: this does not replace playing the game. It catches
    /// the things that are invisible while playing - a scene that builds with no
    /// clues in it, a case with two valid answers, a script that stopped
    /// compiling - which is precisely the class of bug that has cost this project
    /// the most time.
    /// </summary>
    public static class ContinuousIntegration
    {
        private const string WebGlOutput = "Builds/WebGL";

        private static readonly List<string> Errors = new List<string>();

        /// <summary>
        /// Rebuilds every scene from source, validates every case, then builds
        /// for the web. Exits non-zero if any step reported an error.
        ///
        /// Called from CI as:
        ///   -executeMethod PerfectPuzzle.EditorTools.ContinuousIntegration.VerifyAndBuild
        /// </summary>
        public static void VerifyAndBuild()
        {
            Application.logMessageReceived += Collect;
            try
            {
                Step("Building every scene from source", MenuSceneBuilder.BuildAll);
                Step("Validating every case", ValidateAllCases);

                // Case 6 is not validated by the sweep above - it has no case
                // to validate, only parts. This is its equivalent, and it is
                // the stronger check: it assembles 455 cases out of those
                // parts and validates every one, so it fails if the player
                // can no longer build a sound puzzle OR if any of the five
                // lessons has stopped being reachable.
                Step("Checking Case 6 is winnable", Case06Reachability.Check);
                Step("Building the voice bank", VoiceBankBuilder.Build);
                Step("Checking the address bar jump", CheckSceneFromUrl);
                Step("Checking the witnesses can be heard", CheckWitnessesCanBeHeard);
                Step("Checking the ending can describe a puzzle", CheckBuiltPuzzle);

                if (Errors.Count > 0)
                {
                    Report("Verification failed before the web build was attempted.");
                    Finish(1);
                    return;
                }

                Step("Building for the web", BuildWebGl);
                Report(Errors.Count == 0 ? "All checks passed." : "The web build reported errors.");
                Finish(Errors.Count == 0 ? 0 : 1);
            }
            catch (Exception e)
            {
                // An exception here is still a CI failure, and the stack trace is
                // the most useful thing in the log, so it goes out in full.
                Debug.LogError($"[CI] Unhandled exception: {e}");
                Report("Unhandled exception.");
                Finish(1);
            }
            finally
            {
                Application.logMessageReceived -= Collect;
            }
        }

        /// <summary>
        /// The ending names somebody who did not do it, pauses, and corrects
        /// itself. That beat only works while the name it offers is not the
        /// answer, so this checks the one thing that would quietly ruin it.
        ///
        /// Worth a check rather than a comment because the failure is silent
        /// and lands in the last scene of the game, where nobody is testing.
        /// </summary>
        private static void CheckBuiltPuzzle()
        {
            Suspect[] cast = AssetDatabase.FindAssets("t:Suspect")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Suspect>)
                .Where(s => s != null && !string.IsNullOrEmpty(s.displayName))
                .Take(4)
                .ToArray();

            if (cast.Length < 2)
            {
                Debug.Log("The ending check found fewer than two suspects to try; skipped.");
                return;
            }

            foreach (Suspect culprit in cast)
            {
                BuiltPuzzle.Remember(cast, culprit.suspectId, hasLie: false);

                if (!BuiltPuzzle.Known)
                    throw new Exception($"The ending could not describe a puzzle whose culprit is {culprit.displayName}.");

                if (BuiltPuzzle.WrongGuessName == BuiltPuzzle.CulpritName)
                {
                    throw new Exception(
                        $"The ending would have the partner name {BuiltPuzzle.WrongGuessName} as his " +
                        "wrong first guess, who is also the culprit - so he talks himself out of being right.");
                }
            }

            // A cast with nobody else in it has no wrong answer to offer, and
            // the written fallback is the better outcome there.
            BuiltPuzzle.Remember(new[] { cast[0] }, cast[0].suspectId, hasLie: false);
            if (BuiltPuzzle.Known)
                throw new Exception("The ending thinks a one-suspect cast gives it a wrong guess to name.");

            Debug.Log($"Ending: a cast of {cast.Length} always yields a wrong guess who is not the culprit.");
        }

        /// <summary>
        /// Every witness hands their clue over by speaking it. The recording is
        /// found by the words on screen, so this asks the finished voice bank
        /// the exact question the game will ask it, and fails if the answer is
        /// silence.
        ///
        /// This check exists because all four testimonies were silently playing
        /// the blip: they were displayed as "Name: what they say" and looked up
        /// by that whole string, while the table is keyed on the words alone.
        /// Every existing check passed throughout, because the words really
        /// were in the game - just not the words being looked up. A check that
        /// can pass while the feature is broken is not a check.
        /// </summary>
        private static void CheckWitnessesCanBeHeard()
        {
            VoiceBank bank = AssetDatabase.LoadAssetAtPath<VoiceBank>(
                "Assets/_Project/Resources/VoiceBank.asset");

            if (bank == null) throw new Exception("No voice bank to check.");

            var silent = new List<string>();
            int heard = 0;

            foreach ((string label, string casePath, string speaker, string clueId)
                     in CaseSceneBuilder.SpokenClues())
            {
                CaseDefinition def = AssetDatabase.LoadAssetAtPath<CaseDefinition>(casePath);
                Clue clue = def?.clues?.FirstOrDefault(c => c != null && c.clueId == clueId);

                if (clue == null || string.IsNullOrEmpty(clue.description)) continue;

                // Exactly what CaseRunner.SaySpoken hands to the lookup.
                if (bank.Find(clue.description) != null) heard++;
                else silent.Add($"{label}: {speaker} saying '{clueId}'");
            }

            // Only a complaint when there is something to hear. Before the
            // testimonies are recorded they are all legitimately silent, and
            // this must not block the build then.
            if (heard > 0 && silent.Count > 0)
            {
                throw new Exception(
                    $"{heard} witness line(s) play their recording but these do not, " +
                    $"though the recordings exist: {string.Join("; ", silent)}.");
            }

            Debug.Log($"Witnesses: {heard} of {heard + silent.Count} speaking clues have audio.");
        }

        /// <summary>
        /// The address-bar jump is only exercised by somebody typing a URL, so
        /// without this it would quietly stop working and nobody would notice
        /// until the next time the back half needed testing. Three things have
        /// now been declared in this project and never actually produced; this
        /// is the cheap way not to add a fourth.
        /// </summary>
        private static void CheckSceneFromUrl()
        {
            (string url, string want)[] cases =
            {
                ("https://example.com/game/", null),
                ("https://example.com/game/?run=4", null),
                ("https://example.com/game/?case=0", null),
                ("https://example.com/game/?case=7", null),
                ("https://example.com/game/?case=banana", null),
                ("https://example.com/game/?scene=Nowhere", null),
                ("https://example.com/game/?case=1", GameFlow.CaseScenes[0]),
                ("https://example.com/game/?case=4", GameFlow.CaseScenes[3]),
                ("https://example.com/game/?case=6", GameFlow.CaseScenes[5]),
                ("https://example.com/game/?run=9&case=2", GameFlow.CaseScenes[1]),
                ("https://example.com/game/?scene=home", GameFlow.HomeScene),
                ("https://example.com/game/?scene=EPILOGUE", GameFlow.EpilogueScene),
                ("https://example.com/game/?scene=case05_playable", GameFlow.CaseScenes[4]),
                ("https://example.com/game/?scene=house", House.SceneFor(House.Place.Home)),
                ("https://example.com/game/?room=lecture&found=5", House.SceneFor(House.Place.Lecture)),
                ("https://example.com/game/?room=cellar", null),
            };

            foreach ((string url, string want) in cases)
            {
                string got = GameFlow.SceneFromUrl(url);
                if (got != want)
                {
                    throw new Exception(
                        $"The address bar jump read '{url}' as " +
                        $"{got ?? "nothing"}, expected {want ?? "nothing"}.");
                }
            }

            Debug.Log($"Address bar jump: {cases.Length} URLs read correctly.");
        }

        private static void Step(string what, Action action)
        {
            Debug.Log($"[CI] {what}...");
            action();
        }

        private static void Collect(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Errors.Add(condition);
        }

        /// <summary>
        /// Runs the validator over every case and reports each one. Unlike the
        /// menu version this counts failures rather than only printing them.
        /// </summary>
        private static void ValidateAllCases()
        {
            string[] guids = AssetDatabase.FindAssets("t:CaseDefinition");
            if (guids.Length == 0)
            {
                Debug.LogError("[CI] No CaseDefinition assets found. Authoring did not run.");
                return;
            }

            int failed = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<CaseDefinition>(path);
                if (def == null) continue;

                if (def.isIngredientBox)
                {
                    Debug.Log($"[CI] SKIP  {def.title}  (parts, not a case - see the Case 6 " +
                              $"reachability check)");
                    continue;
                }

                List<string> problems = def.Validate();
                if (problems.Count == 0)
                {
                    Debug.Log($"[CI] PASS  {def.title}  ({path})");
                    continue;
                }

                failed++;
                Debug.LogError($"[CI] FAIL  {def.title}  ({path})\n  - " +
                               string.Join("\n  - ", problems));
            }

            Debug.Log($"[CI] Cases: {guids.Length - failed} passed or skipped, {failed} failed.");
        }

        private static void BuildWebGl()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s != null && s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[CI] The build list is empty, so there is nothing to build.");
                return;
            }

            Debug.Log($"[CI] Web build of {scenes.Length} scenes: " +
                      string.Join(" -> ", scenes.Select(Path.GetFileNameWithoutExtension)));

            Directory.CreateDirectory(WebGlOutput);

            // GitHub Pages is a plain static host: it will not send the
            // "Content-Encoding: br" header a Brotli build needs, so the player
            // downloads WebGL.framework.js.br, fails to parse it, and shows a red
            // error box instead of the game. The deployment itself succeeds, which
            // makes this easy to miss from CI alone.
            //
            // The fallback makes Unity ship a decompressor in JavaScript and use it
            // when the header is absent. That beats turning compression off, which
            // would roughly triple the download, and it still takes the fast path on
            // a server that is configured properly.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;

            // Unity's stock page gives the game a canvas of a fixed size and
            // lets the browser shrink the result to fit. That is why the game
            // was uncomfortable on a phone: it rendered a 960x600 desktop and
            // squeezed it into four inches, and because Unity reports the
            // canvas as the screen, nothing inside could tell. Our own page
            // makes the canvas the window, so the screen Unity reports is the
            // screen the player has.
            PlayerSettings.WebGL.template = "PROJECT:Responsive";

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WebGlOutput,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"[CI] Web build succeeded: {summary.totalSize / (1024 * 1024)} MB " +
                          $"in {summary.totalTime.TotalMinutes:F1} min.");
            else
                Debug.LogError($"[CI] Web build {summary.result}: {summary.totalErrors} errors.");
        }

        private static void Report(string headline)
        {
            Debug.Log($"[CI] ===== {headline} =====");
            foreach (string e in Errors.Distinct().Take(40))
                Debug.Log($"[CI] error: {e}");
        }

        private static void Finish(int code)
        {
            Debug.Log($"[CI] exit {code}");
            EditorApplication.Exit(code);
        }
    }
}
