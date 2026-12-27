using System.Collections.Generic;
using System.IO;
using PerfectPuzzle.Cases;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds Case 6's scene: Aha's lecture room, Aha in it, and the builder.
    ///
    /// Separate from CaseSceneBuilder because Case 6 is not a case in the
    /// sense the other five are. There are no clues to place, no notebook, no
    /// hint timer and no CaseRunner - the player is not finding anything out.
    /// Trying to express that through the CaseScene machinery would have
    /// meant five special cases inside a builder that currently has none.
    ///
    /// Perfect Puzzle > Build Case 6 Playable Scene
    /// </summary>
    public static class Case06SceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Case06_Playable.unity";
        private const string BoxPath =
            "Assets/_Project/Data/Cases/Case06/Case06_TheAha.asset";

        private static readonly Color Ink = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color Dim = new Color(0.72f, 0.74f, 0.80f);

        [MenuItem("Perfect Puzzle/Build Case 6 Playable Scene")]
        public static void Build()
        {
            var box = AssetDatabase.LoadAssetAtPath<CaseDefinition>(BoxPath);
            if (box == null)
            {
                Debug.LogError("Case 6 is not authored. Run Perfect Puzzle > " +
                               "Author Case 6 (The Aha) first.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = CaseSceneBuilder.BuildCase6Room(box, out PlayerController player);
            if (root == null) return;

            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);

            // One panel over the room rather than a full-screen takeover: the
            // room stays visible behind, because the player is standing in it
            // having a conversation, not reading a menu.
            // Seven hundred units tall, and a phone on its side has about six:
            // the button that moves the case on was over the edge.
            RectTransform table = UiKit.MakeGroup(canvas.transform, "BuilderGroup", 310f, 390f, 0.6f);
            RectTransform panel = UiKit.MakePanel(table, "BuilderPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(1180f, 700f),
                new Color(0.07f, 0.08f, 0.12f, 0.95f));
            UiKit.AddFrame(panel);

            // Case 6 builds its puzzle on a 1180-wide board, which is wider
            // than a phone's canvas - so without this the choices run off the
            // sides, in the one case the player cannot skip.
            panel.gameObject.AddComponent<FitToCanvas>();
            panel.pivot = new Vector2(0.5f, 0.5f);

            Text header = UiKit.MakeText(panel, "Header", "", font, 26, FontStyle.Bold, Ink);
            Place(header.rectTransform, new Vector2(0f, 300f), new Vector2(1100f, 40f));

            Text prompt = UiKit.MakeText(panel, "Prompt", "", font, 23, FontStyle.Normal, Ink);
            Place(prompt.rectTransform, new Vector2(0f, 215f), new Vector2(1100f, 130f));
            prompt.alignment = TextAnchor.UpperLeft;
            SmallerIfItMust(prompt, 16);

            // Seven, because the clue tray is seven and every option must be
            // reachable. The builder logs an error if it is ever handed more
            // labels than buttons, which is the kind of thing that otherwise
            // silently hides the last choice.
            var options = new List<Button>();
            for (int i = 0; i < 7; i++)
            {
                Button b = UiKit.MakeButton(panel, $"Option{i}", font, out Text label);
                label.fontSize = 19;
                SmallerIfItMust(label, 13);
                // The board was kept inside a phone and its buttons were not,
                // so upright they ran off both sides of it.
                b.gameObject.AddComponent<FitToCanvas>().margin = 48f;
                // 56 apart rather than 62: seven rows at the old pitch ran
                // under the Ready button, which only shows up on the clue
                // step - where there are exactly seven rows.
                Place(b.GetComponent<RectTransform>(),
                      new Vector2(0f, 120f - i * 56f), new Vector2(1080f, 52f));
                options.Add(b);
            }

            Button ready = UiKit.MakeButton(panel, "Ready", font, out Text readyLabel);
            readyLabel.alignment = TextAnchor.MiddleCenter;
            Place(ready.GetComponent<RectTransform>(),
                  new Vector2(0f, -300f), new Vector2(420f, 58f));
            ready.GetComponent<Image>().color = new Color(0.20f, 0.42f, 0.30f);

            // The walk-up prompt, at the foot of the screen rather than on
            // the panel: it belongs to the room, and the panel is what it
            // hides behind.
            Text walkUp = UiKit.MakeText(canvas.transform, "NearbyPrompt", "", font, 22,
                                         FontStyle.Normal, Ink);
            var walkUpRt = walkUp.rectTransform;
            walkUpRt.anchorMin = new Vector2(0.5f, 0f);
            walkUpRt.anchorMax = new Vector2(0.5f, 0f);
            walkUpRt.pivot = new Vector2(0.5f, 0f);
            walkUpRt.anchoredPosition = new Vector2(0f, 48f);
            walkUpRt.sizeDelta = new Vector2(900f, 40f);

            // A caption, not a control. 900 units wide is wider than a
            // phone's whole canvas, so left as a raycast target it lies
            // across the bottom of the screen and eats presses meant for
            // what is under it - the Menu button among them.
            UiKit.SetDecoration(walkUpRt);
            walkUp.alignment = TextAnchor.MiddleCenter;

            var nearby = root.AddComponent<NearbyPrompt>();
            nearby.player = player;
            nearby.label = walkUp;
            nearby.hideWhileOpen = panel.gameObject;

            PauseMenu pause = UiKit.MakePauseMenu(canvas.transform, font);
            pause.caseDefinition = box;

            var builder = root.AddComponent<CaseBuilderScreen>();
            builder.ingredientBox = box;
            builder.proofClueId = Case06Authoring.ProofClueId;
            builder.player = player;
            builder.panel = panel.gameObject;
            builder.headerText = header;
            builder.promptText = prompt;
            builder.optionButtons = options.ToArray();
            builder.readyButton = ready;
            builder.readyLabel = readyLabel;

            CaseSceneBuilder.ThinkInCase6(root, player, panel.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"Case 6 scene built at {ScenePath}. Walk up to Aha and press E.");
        }

        /// <summary>As drawn wherever there is room, and no smaller than this where there isn't.</summary>
        private static void SmallerIfItMust(Text words, int smallest)
        {
            words.resizeTextMaxSize = words.fontSize;
            words.resizeTextMinSize = smallest;
            words.resizeTextForBestFit = true;
            words.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
