using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerfectPuzzle.Cases;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// Builds a case's playable scene: the room, its clickable clues, the member
    /// of the cast who asks the question, and the notebook and dialogue UI.
    ///
    /// Built by script for the same reason the look tests are - so it can be
    /// rebuilt after a change rather than nursed by hand, and so the setup is
    /// visible in a diff.
    ///
    /// Everything that differs between cases lives in a CaseScene below; the
    /// rest is shared. Cases 2 onward currently borrow Case 1's study as a
    /// placeholder room - the props are the next thing to pull into the spec.
    ///
    /// Perfect Puzzle > Build Case N Playable Scene
    /// </summary>
    public static partial class CaseSceneBuilder
    {
        /// <summary>Everything that makes one case's scene different from another's.</summary>
        private sealed class CaseScene
        {
            public string Label;

            /// <summary>Its own theme, without the extension. The original track comes with it.</summary>
            public string Music;

            public string CaseFolder;
            public string CasePath;
            public string ScenePath;
            public string ProfilePath;

            /// <summary>Where each clue id sits in the room, and what it looks like.</summary>
            public Dictionary<string, (string sprite, Vector3 pos)> Placements;

            public NpcSpec[] Npcs;

            public System.Action Author;

            /// <summary>
            /// The place this case happens in. Defaults to the study, which is
            /// where every case used to happen regardless of what its script
            /// said - Case 4's theatre murder included.
            /// </summary>
            public RoomStyle Room = Study;
        }

        /// <summary>One lamp in a room. See AddPoint for why intensities are high.</summary>
        private sealed class Lamp
        {
            public string Name;
            public Vector3 Pos;
            public Color Color;
            public float Intensity;
            public float Range;
            public bool Shadows;
            public LightMood.Mood Mood = LightMood.Mood.Steady;
        }

        /// <summary>
        /// Everything that makes one case's room a different place.
        ///
        /// Every case used to share one hard-coded study, which was fine while
        /// we were proving the puzzle logic and became a real problem the
        /// moment the scripts started describing somewhere else. Case 4 talks
        /// about a foyer ticket stub, an usher, and a latch you can only reach
        /// from backstage, and rendered it all in a panelled study with a
        /// crackling fire. The words and the picture told different stories.
        ///
        /// Light is part of the place, not a layer on top of it, so a style
        /// carries its own lamps, ambient, fog and key direction. A drill hall
        /// is not the study with different furniture; it is cold, high and
        /// evenly lit, and that is most of what makes it feel like a drill hall.
        /// </summary>
        private sealed class RoomStyle
        {
            public string Name;

            /// <summary>
            /// The floor tile itself, not just its colour. Tint multiplies the
            /// texture, so it can darken or warm a surface but cannot change
            /// what the surface is made of: a grey tint over wooden boards is
            /// just darker boards, which is exactly how the drill hall ended up
            /// reading as a parlour with the lights up.
            /// </summary>
            public string FloorSprite = Floor;

            public Color FloorTint, WallTint, TrimTint;
            public Color AmbientSky, AmbientEquator, AmbientGround;
            public Color FogColor;
            public float FogStart, FogEnd;

            public Color KeyColor;
            public float KeyIntensity;
            public Vector3 KeyEuler;
            public float KeyShadowStrength;

            public Lamp[] Lamps = System.Array.Empty<Lamp>();

            /// <summary>Furniture and fittings, placed into the Room object.</summary>
            public System.Action<Transform> Props;

            /// <summary>
            /// Set on a room that has been rebuilt as geometry: the kit's name,
            /// as in [name]_kit.json. Null means the room is still tiles, and
            /// nothing about it changes.
            /// </summary>
            public string Kit;
            public string KitFolder;
            public System.Action<Transform> KitExtras;
            public Grade Finish;

            /// <summary>What is beyond the walls.</summary>
            public Color Background = new Color(0.055f, 0.06f, 0.09f);
        }

        /// <summary>
        /// How the picture is finished. Rooms without one keep the settings
        /// every room shared before.
        /// </summary>
        internal sealed class Grade
        {
            public float Exposure = 0.30f, Contrast = 8f, Saturation = 10f;
            public float Bloom = 1.3f, BloomThreshold = 0.85f;
            public float Vignette = 0.30f;
            public Color Shadows = new Color(0.46f, 0.49f, 0.58f);
            public Color Highlights = new Color(0.55f, 0.50f, 0.44f);
        }

        /// <summary>
        /// One member of the cast standing in a case's room. A character can hand
        /// over a clue, put the puzzle, or both - Clue-ette in Case 3 gives her
        /// testimony the first time you talk to her and asks the question the
        /// second.
        /// </summary>
        private sealed class NpcSpec
        {
            public string Name;
            public string SheetPath;
            public Vector3 Position;

            /// <summary>Clue id handed over on first talking. Null for none.</summary>
            public string GivesClueId;

            public bool Asks;

            /// <summary>
            /// What the walk-up prompt says. "Talk to" for people, "Pet" for
            /// the two who would rather that.
            /// </summary>
            public string ExamineVerb;

            /// <summary>Blip clip name in Assets/_Project/Audio, without .wav.</summary>
            public string VoiceClip;
            public float VoicePitch;

            /// <summary>
            /// Drawn as big as a person so there is room for a face, then
            /// shrunk to the size of a dog. The feet are half a unit below the
            /// position at full size, so the height has to come down with it.
            /// </summary>
            public float Scale = 1f;
        }

        private const float SmallDog = 0.8f;

        private static readonly CaseScene Case01 = new CaseScene
        {
            Label = "Case 1",
            Music = "music_03_the_goal",
            CaseFolder = "Assets/_Project/Data/Cases/Case01",
            CasePath = "Assets/_Project/Data/Cases/Case01/Case01_TheGoal.asset",
            ScenePath = "Assets/_Project/Scenes/Case01_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case01_PostProcess.asset",
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["birthday_card"] = ($"{StudyFolder}/clue_card.png", new Vector3(5f, 1.33f, 4.55f)),   // on the desk
                ["lidless_box"] = ($"{StudyFolder}/clue_box.png", new Vector3(3.2f, 0.5f, 1.4f)),   // left on the floor
                // Eye level, not ceiling level. Every wall-mounted clue used to
                // hang at 2.4 - above the detective's head, which made them
                // read as architecture rather than as something to walk up to
                // and read. Reach is measured on the floor plane and ignores
                // height, so this changes how they look, not how they play.
                ["partner_note"] = ($"{StudyFolder}/clue_note.png", new Vector3(7f, 1.62f, 7.36f))  // on the back wall
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Gola Goalsworth",
                    VoiceClip = "voice_gola",
                    VoicePitch = 1.06f,
                    SheetPath = $"{CastFolder}/cast_gola",
                    Position = new Vector3(6.75f, 0.5f, 4.0f),
                    Asks = true
                }
            },
            Author = () => Case01Authoring.Author()   // returns the asset; discarded here
        };

        private static readonly CaseScene Case02 = new CaseScene
        {
            Label = "Case 2",
            Music = "music_04_the_rules",
            CaseFolder = "Assets/_Project/Data/Cases/Case02",
            CasePath = "Assets/_Project/Data/Cases/Case02/Case02_TheRules.asset",
            ScenePath = "Assets/_Project/Scenes/Case02_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case02_PostProcess.asset",
            Room = DrillHall,
            // The four rule cards are spread so the player has to cross the room
            // for them; the Captain withholds nothing the player cannot reach.
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["rule_count"] = ($"{CasesFolder}/clue_rule1.png", new Vector3(4f, 1.42f, 7.40f)),
                ["rule_red_blue"] = ($"{CasesFolder}/clue_rule2.png", new Vector3(8.3f, 1.42f, 5.22f)),
                ["rule_green_end"] = ($"{CasesFolder}/clue_rule3.png", new Vector3(2.4f, 0.5f, 2.14f)),
                ["rule_yellow"] = ($"{CasesFolder}/clue_rule4.png", new Vector3(5f, 1.42f, 4.62f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Captain Constraint",
                    VoiceClip = "voice_captain",
                    VoicePitch = 0.96f,
                    SheetPath = $"{CastFolder}/cast_captain",
                    Position = new Vector3(6.8f, 0.5f, 4.3f),
                    Asks = true
                }
            },
            Author = Case02Authoring.Author
        };

        private const string SheetPath =
            "Assets/_Project/Art/Kenney_RoguelikeRPG/Spritesheet/roguelikeSheet_transparent.png";
        private const string DetectiveSheetPath =
            "Assets/_Project/Art/Characters/detective_walk.png";

        // Tiles, for a room with no kit. Every room has one now; these stay for
        // the look tests, which are the before picture. Cell keys are col_row.
        private const string Floor = "6_4";          // wooden boards
        private const string Wall = "14_12";
        private const string WallTrim = "13_12";
        private const string RugC = "11_14";
        private const string Desk = "20_6";
        private const string Chair = "21_3";
        private const string Fireplace = "54_7";
        private const string CandleTall = "20_7";
        private const string Corkboard = "24_7";   // a framed MIRROR, despite the name
        private const string Papers = "31_2";      // the birthday card
        // Rendered and looked at, not guessed. 27_0 is a chest of drawers - it
        // was called Crate and used as "the lidless jigsaw box" for weeks, and
        // the name was the only evidence anyone had for what it was.
        private const string Drawers = "27_0";     // a chest of drawers
        
        private const string FlowersWarm = "29_9";
        private const string FlowersPale = "31_9";

        // Character props: the ones doing the work of making a room feel like
        // somebody's rather than a set. Each implies a habit.
        // Every one of these was read off a rendered contact sheet of the
        // spritesheet rather than guessed from its grid position. The four
        // that used to live here - 12_2, 13_2, 12_1 and 15_7 - were guesses,
        // and all four were wrong: the first two are green cloth banners, the
        // third an orange panel and the fourth a floor grate. They had been
        // scattered through three rooms as "books", "a barrel" and "a shelf"
        // for days, which is how a study ends up decorated with green
        // rectangles. Look at the tile.
        private const string BookRed    = "46_15";
        private const string BooksOpen  = "50_15";  // open, face up
        private const string Shelf      = "41_14";  // short wall shelf, full
        private const string Thistle    = "15_5";

        // Quirky by intention. A room is made personal by the things nobody
        // would have bothered to put in it: the clock somebody wound, the pen
        // somebody left open, the letter somebody never finished.
        private const string CuckooClock = "26_8";

        // Small clutter. The point of these is that nobody looks at them
        // directly: they are the difference between a room and a set.
        private const string TableBottle = "12_5";   // bottle on a side table
        private const string TablePlate  = "11_4";   // plate, half eaten
        private const string SmallCrate  = "13_7";

        private const int RoomWidth = 11;
        private const int RoomDepth = 8;
        private const int WallHeight = 4;
        private const int FloorOverhang = 4;

        /// <summary>How far forward the player may walk. See BuildCollision.</summary>
        private const float WalkableFrontZ = -1f;

        private static Dictionary<string, Sprite> _sprites;

        private static readonly CaseScene Case03 = new CaseScene
        {
            Label = "Case 3",
            Music = "music_05_the_clues",
            CaseFolder = "Assets/_Project/Data/Cases/Case03",
            CasePath = "Assets/_Project/Data/Cases/Case03/Case03_TheClues.asset",
            ScenePath = "Assets/_Project/Scenes/Case03_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case03_PostProcess.asset",
            Room = Greenhouse,
            // Only the physical clues are placed. The two testimonies are carried
            // by Clue and Clue-ette and reach the notebook by talking to them,
            // which is what their "found where" already says.
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["bootprint"] = ($"{CasesFolder}/clue_flat_bootprint.png", new Vector3(2.6f, 0.03f, 1.8f)),
                ["soil"] = ($"{CasesFolder}/clue_soil.png", new Vector3(8f, 1.42f, 7.20f)),
                ["apron_string"] = ($"{CasesFolder}/clue_apron.png", new Vector3(4.2f, 0.5f, 4.26f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Clue",
                    VoiceClip = "voice_clue",
                    VoicePitch = 1f,
                    SheetPath = $"{CastFolder}/cast_clue",
                    Position = new Vector3(3f, 0.5f, 4.6f),
                    GivesClueId = "testimony_window"
                },
                new NpcSpec
                {
                    Name = "Clue-ette",
                    VoiceClip = "voice_clue_ette",
                    VoicePitch = 1.04f,
                    SheetPath = $"{CastFolder}/cast_clue_ette",
                    Position = new Vector3(8.6f, 0.5f, 3.2f),
                    GivesClueId = "testimony_hands",
                    Asks = true
                }
            },
            Author = Case03Authoring.Author
        };

        private static readonly CaseScene Case04 = new CaseScene
        {
            Label = "Case 4",
            Music = "music_06_red_herrings",
            CaseFolder = "Assets/_Project/Data/Cases/Case04",
            CasePath = "Assets/_Project/Data/Cases/Case04/Case04_RedHerrings.asset",
            ScenePath = "Assets/_Project/Scenes/Case04_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case04_PostProcess.asset",
            Room = Backstage,
            // Four physical clues in the room. Both testimonies come from Madame
            // herself - including the one that exposes her own planted stub, which
            // is the joke: she tells you the truth if you bother to ask twice.
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["back_latch"] = ($"{CasesFolder}/clue_latch.png", new Vector3(6f, 1.45f, 7.40f)),
                ["glove_fibre"] = ($"{CasesFolder}/clue_silk.png", new Vector3(8.4f, 1.40f, 5.24f)),
                ["scuffs"] = ($"{CasesFolder}/clue_flat_scuffs.png", new Vector3(2.6f, 0.03f, 2.2f)),
                ["ticket_stub"] = ($"{CasesFolder}/clue_stub.png", new Vector3(4.6f, 1.42f, 4.62f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Madame Misdirection",
                    VoiceClip = "voice_misdirection",
                    VoicePitch = 1f,
                    SheetPath = $"{CastFolder}/cast_misdirection",
                    Position = new Vector3(7.2f, 0.5f, 3.0f),
                    GivesClueId = "overture"
                },
                // She is in the room twice on purpose: one of her is the witness
                // you talk to, the other is the version of her that admits the
                // stub was planted. Mechanically it is two characters; in the
                // fiction it is her mirror, which suits a case about appearances.
                new NpcSpec
                {
                    Name = "Madame Misdirection (in the mirror)",
                    VoiceClip = "voice_misdirection",
                    VoicePitch = 0.94f,
                    SheetPath = $"{CastFolder}/cast_misdirection",
                    Position = new Vector3(3.4f, 0.5f, 5.6f),
                    GivesClueId = "madame_pocket",
                    Asks = true
                }
            },
            Author = Case04Authoring.Author
        };

        private static readonly CaseScene Case05 = new CaseScene
        {
            Label = "Case 5",
            Music = "music_07_the_curve",
            CaseFolder = "Assets/_Project/Data/Cases/Case05",
            CasePath = "Assets/_Project/Data/Cases/Case05/Case05_TheCurve.asset",
            ScenePath = "Assets/_Project/Scenes/Case05_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case05_PostProcess.asset",
            Room = Workshop,
            // Six findable clues, more than any other case, because this one is
            // played in three rounds and the player is in here far longer. Two of
            // them - the tray and the welded box - are the objects round one asks
            // about, so the first question is answered by things the player has
            // already picked up and turned over.
            //
            // The case's other two clues are not here on purpose: the_box and
            // the_setting are awarded by solving rounds 1 and 2, and are what make
            // round 3 need them.
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["empty_tray"] = ($"{CasesFolder}/clue_tray.png", new Vector3(3.4f, 1.41f, 5.4f)),
                ["welded_box"] = ($"{CasesFolder}/clue_welded.png", new Vector3(6.6f, 1.41f, 5.4f)),
                ["logbook"] = ($"{CasesFolder}/clue_log.png", new Vector3(4.6f, 1.41f, 5.2f)),
                ["bench_note"] = ($"{CasesFolder}/clue_margin.png", new Vector3(5.6f, 1.41f, 5.2f)),
                ["tool_rack"] = ($"{CasesFolder}/clue_rack.png", new Vector3(2.6f, 1.45f, 7.40f)),
                ["shavings"] = ($"{CasesFolder}/clue_shavings.png", new Vector3(2.2f, 0.5f, 2.6f))
            },
            Npcs = new[]
            {
                // Dial hands over nothing. Every clue in this case is in the room
                // or earned by solving a round, which suits him: he is not a
                // witness, he is the person setting the test.
                new NpcSpec
                {
                    Name = "Dial",
                    VoiceClip = "voice_dial",
                    VoicePitch = 0.92f,
                    SheetPath = $"{CastFolder}/cast_dial",
                    // Clear of the right-hand stool. At (7.4, 2.8) he stood close
                    // enough to it that the layout checker flagged him as hideable,
                    // and an NPC behind a stool is a conversation the player cannot
                    // find.
                    Position = new Vector3(6.8f, 0.5f, 2.4f),
                    Asks = true
                }
            },
            Author = Case05Authoring.Author
        };

        /// <summary>
        /// Case 6's scene. The case asset does not exist yet - this is here so
        /// the room can be previewed and the layout checker can see it.
        /// </summary>
        private static readonly CaseScene Case06 = new CaseScene
        {
            Label = "Case 6",
            Music = "music_08_the_aha",
            CaseFolder = "Assets/_Project/Data/Cases/Case06",
            CasePath = "Assets/_Project/Data/Cases/Case06/Case06_TheAha.asset",
            ScenePath = "Assets/_Project/Scenes/Case06_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case06_PostProcess.asset",
            Room = Lecture,
            Placements = new Dictionary<string, (string, Vector3)>(),
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Professor Aha",
                    VoiceClip = "voice_aha",
                    VoicePitch = 1.08f,
                    SheetPath = $"{CastFolder}/cast_aha",
                    Position = new Vector3(6.6f, 0.5f, 4.6f),
                    Asks = true
                }
            }
        };

        /// <summary>
        /// Builds a room on its own, with the player in it and nothing else.
        ///
        /// A room is worth looking at before there is a case to put in it, and
        /// until now the only way to see one was to author a whole case first.
        /// Two rooms in a row have had something wrong that no amount of
        /// reading the code would have shown - a mirror standing in for a
        /// gauge, a letter blacking out a window - so the cheap way to look
        /// earns its place.
        /// </summary>
        [MenuItem("Perfect Puzzle/Preview Room (Aha's lecture room)")]
        public static void PreviewLectureRoom() => PreviewRoom(Case06);

        /// <summary>The last case's furniture, to think about. Its canvas is built after its room.</summary>
        public static void ThinkInCase6(GameObject root, PlayerController player, GameObject panel) =>
            MusingBuilder.Add(root.transform, Case06.Room.KitFolder, Case06.Room.Kit, player, null, panel);

        /// <summary>
        /// Builds Case 6's room, its lighting and its cast into the open
        /// scene, and hands back the player so the builder screen can switch
        /// them off mid-conversation.
        ///
        /// Case 6 has no clues, no notebook and no CaseRunner, so it cannot
        /// use Build(CaseScene). It does want everything else this builder
        /// knows how to make, which is why this is here rather than a second
        /// copy of the room code in Case06SceneBuilder.
        /// </summary>
        public static GameObject BuildCase6Room(CaseDefinition box, out PlayerController player)
        {
            player = null;
            if (!LoadSprites()) return null;

            var root = new GameObject("Case6");
            AudioKit.Build(Case06.Music, "music_case");

            BuildRoom(root.transform, Case06.Room);
            BuildLighting(root.transform, Case06.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            player = BuildPlayer(root.transform, Case06.Room);
            BuildNpcs(root.transform, Case06, box);
            AttachFollow(BuildCamera(root.transform, Case06), player);
            return root;
        }

        /// <summary>
        /// Home, with the detective at the door and his partner at the table.
        ///
        /// No case, no clues, nobody marked as asking a question - which is
        /// why this does not go through Build(): that path exists to put a
        /// puzzle in a room, and there is no puzzle left. The player has
        /// already made the last one.
        /// </summary>
        public static GameObject BuildHomeRoom(out PlayerController player,
                                               out NpcController partner,
                                               bool prologue = false)
        {
            player = null;
            partner = null;
            if (!LoadSprites()) return null;

            CaseScene spec = prologue ? PrologueScene : HomeScene;

            var root = new GameObject(prologue ? "Prologue" : "Home");
            AudioKit.Build(spec.Music, "music_title");

            BuildRoom(root.transform, spec.Room);
            BuildLighting(root.transform, spec.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            player = BuildPlayer(root.transform, spec.Room);

            // Built directly rather than through BuildNpcs, which logs an
            // error when nobody asks the question. Here nobody should.
            partner = BuildNpc(root.transform, spec.Npcs[0], null, spec.Label);

            // Ollie and Rufus, by the fire. Built after the partner and never
            // marked as asking anything: the ending is keyed to the partner
            // specifically, so these two can be talked to without starting it.
            for (int i = 1; i < spec.Npcs.Length; i++)
            {
                NpcController pet = BuildNpc(root.transform, spec.Npcs[i], null, spec.Label);
                if (pet == null) continue;
                pet.isPet = true;
                BringToLife(pet.gameObject, spec.Npcs[i].Name.ToLowerInvariant(),
                            prologue ? Dog.Room.Morning : Dog.Room.Evening);
            }

            player.kneelLeft = DogFrames("detective", "kneel_l");
            player.kneelRight = DogFrames("detective", "kneel_r");
            player.kneelLowLeft = DogFrames("detective", "kneel_low_l");
            player.kneelLowRight = DogFrames("detective", "kneel_low_r");

            Camera cam = BuildCamera(root.transform, spec);
            AttachFollow(cam, player);

            // The camera stays back in this room. Following him to the table
            // slid the table down behind the words, and Brandon with it.
            var follow = cam.GetComponent<CameraFollow>();
            follow.maxXZ = new Vector2(follow.maxXZ.x, -6f);
            return root;
        }

        /// <summary>
        /// The last picture: the four of them in their own library, from the
        /// photograph. Nobody walks and nobody talks, so there is no player,
        /// no collision and nothing to press.
        ///
        /// The camera is lower and further back than a room's, which leaves
        /// the top third of the screen dark for the words. They used to sit
        /// across the bookshelves.
        /// </summary>
        public static void BuildLibraryCard(Transform root)
        {
            BuildRoom(root, Library);
            BuildLighting(root, Library);
            BuildDust(root);

            StandStill(root, "detective", new Vector3(4.40f, 0.5f, 3.1f));
            StandStill(root, "partner", new Vector3(5.55f, 0.5f, 3.1f));
            BringToLife(StandStill(root, "ollie", new Vector3(3.50f, 0.4f, 2.6f), SmallDog), "ollie", Dog.Room.Card);
            BringToLife(StandStill(root, "rufus", new Vector3(6.40f, 0.4f, 2.6f), SmallDog), "rufus", Dog.Room.Card);

            Camera cam = BuildCamera(root, LibraryCard);
            cam.transform.localPosition = new Vector3(5f, 6.6f, -8.8f);
            cam.transform.localRotation = Quaternion.Euler(17f, 0f, 0f);
            cam.GetComponent<CameraFraming>().widestFieldOfView = 72f;
        }

        /// <summary>One of Tools/gen_dogs_hd.py's sets, in order: cast_who_what0, 1, 2...</summary>
        private static Sprite[] DogFrames(string who, string what)
        {
            var frames = new List<Sprite>();
            while (true)
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_{who}_{what}{frames.Count}.png");
                if (s == null) break;
                frames.Add(s);
            }
            if (frames.Count == 0) Debug.LogError($"Scene builder: nothing drawn for {who} {what}. Run Tools/gen_dogs_hd.py.");
            return frames.ToArray();
        }

        /// <summary>Turns a picture of a dog into a dog.</summary>
        private static void BringToLife(GameObject go, string who, Dog.Room room)
        {
            if (go == null) return;
            bool ollie = who == "ollie";
            Sprite[] sheet = LoadCharacterFrames($"{CastFolder}/cast_{who}", who);
            if (sheet == null) return;

            var dog = go.AddComponent<Dog>();
            dog.spriteRenderer = go.GetComponent<SpriteRenderer>();
            dog.room = room;
            dog.sitting = Row(sheet, 0);
            dog.walkLeft = Row(sheet, 1);
            dog.walkRight = Row(sheet, 2);

            var acts = new List<Dog.Act>();
            foreach (string what in new[] { "run", "wag", "bark", "bow", "petted", "nap", "sniff", "lick", "tug", "snug" })
                acts.Add(new Dog.Act { name = what, left = DogFrames(who, what + "_l"), right = DogFrames(who, what + "_r") });
            if (!ollie) acts.Add(new Dog.Act { name = "belly", left = DogFrames(who, "belly_l"), right = DogFrames(who, "belly_r") });
            foreach (string what in new[] { "trot_f", "trot_b", "pant_f" })
            {
                Sprite[] same = DogFrames(who, what);
                acts.Add(new Dog.Act { name = what, left = same, right = same });
            }
            dog.acts = acts.ToArray();

            dog.heart = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_heart.png");
            dog.zed = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_zed.png");
            dog.puff = new[] { 0, 1, 2 }.Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_puff_{i}.png")).ToArray();

            dog.rope = new[] { 0, 1 }.Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_rope_{i}.png")).ToArray();

            dog.barks = new[] { 1, 2, 3, 4 }.Take(ollie ? 4 : 3).Select(i => AudioKit.LoadClip($"dog_{who}_{i}")).ToArray();
            dog.pant = AudioKit.LoadClip("dog_pant");

            // Everybody carries a little light, so they can be found in a dark
            // corner. On a dog it sat on the end of his nose, and followed him
            // about shining in people's faces. Home has eight lamps; they can
            // do without.
            Transform glow = go.transform.Find("PresenceLight");
            if (glow != null) Object.DestroyImmediate(glow.gameObject);

            // Ollie has the basket. Rufus has everywhere else.
            dog.firstSpotIsBed = ollie;
            dog.napSpots = ollie
                ? new[] { new Vector3(9.70f, 0f, 4.70f), new Vector3(8.2f, 0f, 5.0f), new Vector3(6.6f, 0f, 2.6f) }
                : new[] { new Vector3(8.5f, 0f, 4.5f), new Vector3(2.9f, 0f, 2.4f), new Vector3(6.3f, 0f, 3.2f), new Vector3(2.4f, 0f, 5.0f) };
            dog.storySpot = ollie ? new Vector3(6.55f, 0f, 4.35f) : new Vector3(7.75f, 0f, 4.30f);
            dog.topSpeed = ollie ? 6.6f : 5.9f;
        }

        private static GameObject StandStill(Transform parent, string who, Vector3 at, float scale = 1f)
        {
            Sprite[] frames = LoadCharacterFrames($"{CastFolder}/cast_{who}", who);
            if (frames == null) return null;

            var go = new GameObject(who);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            Dress(sr);
            return go;
        }

        /// <summary>
        /// Who is at home: the partner at the table, and the two dogs by the
        /// fire. ONE array shared by the prologue and the ending, not a copy
        /// in each - they are the same room on the same morning and evening,
        /// and two literal lists would drift the first time one of them moved.
        ///
        /// Declared ABOVE both specs, and it has to stay there: C# runs static
        /// field initialisers in declaration order, so moving this below them
        /// hands both scenes a null cast and empties the room without a word.
        /// That is the same trap the room styles avoid by being lazy
        /// properties rather than fields.
        /// </summary>
        private static readonly NpcSpec[] HomeCast =
        {
            new NpcSpec
            {
                Name = "Brandon",
                VoiceClip = "voice_gola",
                VoicePitch = 0.92f,
                SheetPath = $"{CastFolder}/cast_partner",

                // At the end of the table, not behind it. See the Home room's
                // table comment: the straight walk from the door has to
                // arrive at him, not at a solid prop.
                Position = new Vector3(5.6f, 0.5f, 4.6f),
                Asks = false
            },
            new NpcSpec
            {
                Name = "Ollie",
                ExamineVerb = "Pet",
                VoiceClip = "voice_clue",
                VoicePitch = 1.35f,
                SheetPath = $"{CastFolder}/cast_ollie",
                Position = new Vector3(8.4f, 0.4f, 5.2f),
                Scale = SmallDog,
                Asks = false
            },
            new NpcSpec
            {
                Name = "Rufus",
                ExamineVerb = "Pet",
                VoiceClip = "voice_clue",
                VoicePitch = 1.18f,
                SheetPath = $"{CastFolder}/cast_rufus",
                Position = new Vector3(8.9f, 0.4f, 4.2f),
                Scale = SmallDog,
                Asks = false
            },
        };

        /// <summary>
        /// The same room as the ending, with its own scene and post-process
        /// asset so the two do not overwrite each other's files.
        /// </summary>
        private static readonly CaseScene PrologueScene = new CaseScene
        {
            Label = "Prologue",
            Music = "music_02_prologue",
            ScenePath = "Assets/_Project/Scenes/Prologue.unity",
            ProfilePath = "Assets/_Project/Scenes/Prologue_PostProcess.asset",
            Room = HomeMorning,
            Placements = new Dictionary<string, (string, Vector3)>(),
            Npcs = HomeCast
        };

        private static readonly CaseScene LibraryCard = new CaseScene
        {
            Label = "Epilogue",
            ProfilePath = "Assets/_Project/Scenes/Epilogue_PostProcess.asset",
            Room = Library
        };

        private static readonly CaseScene HomeScene = new CaseScene
        {
            Label = "Home",
            Music = "music_09_home",
            ScenePath = "Assets/_Project/Scenes/Home.unity",
            ProfilePath = "Assets/_Project/Scenes/Home_PostProcess.asset",
            Room = Home,
            Placements = new Dictionary<string, (string, Vector3)>(),
            Npcs = HomeCast
        };

        private static void PreviewRoom(CaseScene spec)
        {
            string path = spec.ScenePath.Replace(".unity", "_RoomPreview.unity");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!LoadSprites()) return;

            var root = new GameObject("RoomPreview");
            BuildRoom(root.transform, spec.Room);
            BuildLighting(root.transform, spec.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            BuildPlayer(root.transform, spec.Room);
            BuildCamera(root.transform, spec);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log($"Room preview built at {path}. Press Play and walk around.");
        }

        [MenuItem("Perfect Puzzle/Build Case 1 Playable Scene")]
        /// <summary>
        /// Every character who hands a clue over by speaking, with the case
        /// they are in. Exposed so a build step can check that what they say
        /// can actually be heard - see CheckWitnessesCanBeHeard.
        /// </summary>
        public static IEnumerable<(string Label, string CasePath, string Speaker, string ClueId)> SpokenClues()
        {
            foreach (CaseScene spec in new[] { Case01, Case02, Case03, Case04, Case05, Case06 })
            {
                if (spec?.Npcs == null) continue;

                foreach (NpcSpec npc in spec.Npcs)
                {
                    if (npc == null || string.IsNullOrEmpty(npc.GivesClueId)) continue;
                    yield return (spec.Label, spec.CasePath, npc.Name, npc.GivesClueId);
                }
            }
        }

        public static void BuildCase1() => Build(Case01);

        [MenuItem("Perfect Puzzle/Build Case 2 Playable Scene")]
        public static void BuildCase2() => Build(Case02);

        [MenuItem("Perfect Puzzle/Build Case 3 Playable Scene")]
        public static void BuildCase3() => Build(Case03);

        [MenuItem("Perfect Puzzle/Build Case 4 Playable Scene")]
        public static void BuildCase4() => Build(Case04);

        [MenuItem("Perfect Puzzle/Build Case 5 Playable Scene")]
        public static void BuildCase5() => Build(Case05);

        private static void Build(CaseScene spec)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(spec.ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Everything is loaded AFTER the new scene exists, and the order is
            // load-bearing. Opening a scene unloads assets nothing references any
            // more, and a Clue or Sprite loaded a moment earlier is exactly that -
            // nothing in a scene points at it yet. Loading first left this method
            // holding destroyed objects, which in Unity compare equal to null, so
            // the clue loop skipped all three and saved an empty study. The case
            // asset on disk was correct the whole time, which is what made this
            // look like a data bug for so long. Load after, not before.
            CaseDefinition caseDef = LoadCase(spec);
            if (caseDef == null) return;
            if (!LoadSprites()) return;

            var root = new GameObject(spec.Label.Replace(" ", ""));
            AudioKit.Build(spec.Music, "music_case");

            BuildRoom(root.transform, spec.Room);
            Dictionary<string, ClueObject> clueObjects = BuildClues(root.transform, caseDef, spec);
            BuildLighting(root.transform, spec.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            PlayerController player = BuildPlayer(root.transform, spec.Room);
            NpcController npc = BuildNpcs(root.transform, spec, caseDef);
            Camera cam = BuildCamera(root.transform, spec);

            // The room assembles itself when the case begins. Attached here
            // rather than inside BuildRoom because it needs the cast, which
            // does not exist until the player, the clues and the NPCs are
            // built - and the set has to be finished before anyone stands on
            // it.
            Transform roomT = root.transform.Find("Room");
            if (roomT != null)
            {
                var unfold = roomT.gameObject.AddComponent<DioramaUnfold>();
                unfold.cast = new List<Transform>();

                Transform clues = root.transform.Find("Clues");
                if (clues != null) unfold.cast.Add(clues);
                if (player != null) unfold.cast.Add(player.transform);
                foreach (NpcController n in root.GetComponentsInChildren<NpcController>())
                    unfold.cast.Add(n.transform);
            }
            else
            {
                Debug.LogError("Scene builder: no Room to attach the unfold to.");
            }

            AttachFollow(cam, player);

            // --- systems ---
            var systems = new GameObject("Systems");
            systems.transform.SetParent(root.transform, false);
            var notebook = systems.AddComponent<Notebook>();
            var hintTimer = systems.AddComponent<HintTimer>();
            var runner = systems.AddComponent<CaseRunner>();

            // Assigned BEFORE the UI is built. The pause screen reads the
            // case's own title off this, and building the UI first handed it
            // a null and a blank pause screen.
            runner.caseDefinition = caseDef;

            BuildUI(root.transform, runner);
            runner.roomName = spec.Room.Name;
            runner.caseNpc = npc;
            runner.notebook = notebook;
            runner.hintTimer = hintTimer;
            runner.gameCamera = cam;
            runner.player = player;
            if (player != null) player.caseRunner = runner;
            MusingBuilder.Add(root.transform, spec.Room.KitFolder, spec.Room.Kit, player, runner);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, spec.ScenePath);
            AssetDatabase.Refresh();

            if (clueObjects.Count == 0)
                Debug.LogError($"{spec.Label} playable scene saved to {spec.ScenePath} but placed " +
                               "NO clue objects. The scene is not playable - do not trust it.");
            else
                Debug.Log($"{spec.Label} playable scene built at {spec.ScenePath} with " +
                          $"{clueObjects.Count} clue objects" +
                          $"{(npc != null ? $" and {npc.displayName}" : ", but with NOBODY to ask")}. " +
                          "Press Play.");
        }

        /// <summary>
        /// Loads the case and guarantees its clue references have actually resolved.
        ///
        /// The failure this exists to prevent: the case asset comes back with every
        /// clue reference null even though the YAML on disk is correct and each clue
        /// asset loads fine on its own. It happens when the case is read before the
        /// importer has finished with the clue assets it points at - the GUIDs do
        /// not resolve, and Unity caches that broken result for the session, so
        /// every later load returns the same empty array.
        ///
        /// The fix is ordering: push the clues through the importer synchronously
        /// FIRST, then the case that references them, then read. The old version of
        /// this method imported the case first, which is why it never worked.
        /// </summary>
        private static CaseDefinition LoadCase(CaseScene spec)
        {
            var def = AssetDatabase.LoadAssetAtPath<CaseDefinition>(spec.CasePath);
            if (def == null)
            {
                Debug.LogError($"No case at {spec.CasePath}. " +
                               $"Author {spec.Label} first.");
                return null;
            }

            if (CluesResolved(def)) return def;

            Debug.Log($"{spec.Label} scene: clue references did not resolve, reimporting in order.");
            ReimportCaseFolder(spec);
            def = AssetDatabase.LoadAssetAtPath<CaseDefinition>(spec.CasePath);

            if (def == null || !CluesResolved(def))
            {
                Debug.LogError(
                    $"{spec.Label} scene: clue references are still unresolved after a forced " +
                    "reimport, so the scene would build empty. Author the case again, then " +
                    "build as a separate action.");
                return null;
            }

            return def;
        }

        /// <summary>
        /// Clues first, then the case that points at them. Order is the whole point.
        /// </summary>
        private static void ReimportCaseFolder(CaseScene spec)
        {
            const ImportAssetOptions Force =
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate;

            foreach (string guid in AssetDatabase.FindAssets("t:Clue", new[] { spec.CaseFolder }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), Force);

            AssetDatabase.ImportAsset(spec.CasePath, Force);
        }

        /// <summary>
        /// True only when there is at least one clue and every entry survived
        /// deserialisation. A single null means the scene would be missing a clue,
        /// which for a deduction puzzle makes it unsolvable - so it is not a warning.
        /// </summary>
        private static bool CluesResolved(CaseDefinition def)
        {
            if (def.clues == null || def.clues.Length == 0) return false;
            foreach (Clue c in def.clues)
                if (c == null) return false;
            return true;
        }

        /// <summary>
        /// Re-authors the data and then builds, with the import barrier between the
        /// two. Equivalent to running the two menu items by hand.
        /// </summary>
        [MenuItem("Perfect Puzzle/Author and Build Case 1")]
        public static void AuthorAndBuildCase1() => AuthorAndBuild(Case01);

        [MenuItem("Perfect Puzzle/Author and Build Case 2")]
        public static void AuthorAndBuildCase2() => AuthorAndBuild(Case02);

        [MenuItem("Perfect Puzzle/Author and Build Case 3")]
        public static void AuthorAndBuildCase3() => AuthorAndBuild(Case03);

        [MenuItem("Perfect Puzzle/Author and Build Case 4")]
        public static void AuthorAndBuildCase4() => AuthorAndBuild(Case04);

        [MenuItem("Perfect Puzzle/Author and Build Case 5")]
        public static void AuthorAndBuildCase5() => AuthorAndBuild(Case05);

        private static void AuthorAndBuild(CaseScene spec)
        {
            spec.Author();
            ReimportCaseFolder(spec);
            Build(spec);
        }

        // ---------- sprites ----------

        private static bool LoadSprites()
        {
            _sprites = new Dictionary<string, Sprite>();
            foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath))
                if (o is Sprite s)
                    _sprites[s.name.Replace("roguelikeSheet_transparent_", "")] = s;

            if (_sprites.Count != 0) return true;
            Debug.LogError("Scene builder: no sprites. Run the slicer first.");
            return false;
        }

        private static Sprite Get(string key)
        {
            // A path is a picture of its own rather than a cell of the sheet.
            if (key.EndsWith(".png"))
            {
                var own = AssetDatabase.LoadAssetAtPath<Sprite>(key);
                if (own == null) Debug.LogError($"Scene builder: no sprite at {key}.");
                return own;
            }

            string[] p = key.Split('_');
            string lookup = p.Length == 2 ? $"{p[1]}_{p[0]}" : key;
            if (_sprites.TryGetValue(lookup, out Sprite s)) return s;
            Debug.LogWarning($"Scene builder: sprite '{lookup}' missing.");
            return null;
        }

        /// <summary>
        /// Puts a sprite into the 3D lighting. Every SpriteRenderer in the game
        /// goes through here.
        ///
        /// A SpriteRenderer defaults to an unlit material that neither casts
        /// nor receives shadows, so on the 3D renderer it would render as a
        /// flat sticker floating in a lit room - the exact "2D-looking" problem
        /// this migration exists to fix. The shared HD2D material makes it take
        /// part properly.
        ///
        /// Shadow casting is TwoSided because a billboard is a single plane: a
        /// one-sided caster vanishes from the shadow map whenever the light
        /// happens to be behind it, and characters would flicker in and out of
        /// having a shadow as they walked around a lamp.
        /// </summary>
        private static void Dress(SpriteRenderer sr, bool castsShadows = true)
        {
            Material shared = RenderPipelineSetup.SpriteMaterial;
            if (shared != null)
            {
                sr.sharedMaterial = shared;
            }
            else
            {
                // Loud, because the symptom (everything flat and unlit) looks
                // like an art problem rather than a missing asset.
                Debug.LogError("Scene builder: the HD2D sprite material is missing. " +
                               "Run Perfect Puzzle > Rendering > Switch to 3D Renderer (HD-2D) first, " +
                               "or every sprite will render unlit.");
            }

            sr.shadowCastingMode = castsShadows
                ? UnityEngine.Rendering.ShadowCastingMode.TwoSided
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = true;
        }

        private static GameObject PlaceFlat(Transform parent, string key, float x, float z, string name)
        {
            Sprite sprite = Get(key);
            if (sprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, z);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            // The floor receives shadows but must not cast them: a flat plane
            // lying on the ground casts a shadow onto itself and the whole
            // floor goes black in bands.
            Dress(sr, castsShadows: false);
            return go;
        }

        private static GameObject PlaceUpright(Transform parent, string key, float x, float z,
                                               float baseY, string name)
        {
            Sprite sprite = Get(key);
            if (sprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, baseY + 0.5f, z);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            Dress(sr);
            return go;
        }

        // ---------- world ----------

        /// <summary>
        /// The walls and floor ship as near-white tiles, which is why the room
        /// read as a clean grey box no matter how warm the lamps were: a white
        /// surface reflects whatever hits it, and there is a lot of cool
        /// ambient hitting it. Tinting the surfaces themselves means the room
        /// has a colour of its own that the lamps warm up, rather than a
        /// neutral one the lamps have to fight.
        ///
        /// Walls go darker than the floor. The floor is what the lamps pool on
        /// and the eye should travel across; the walls are what the room
        /// recedes into, and a wall brighter than the floor it meets reads as
        /// a studio backdrop.
        /// </summary>
        private static void Tint(GameObject go, Color c)
        {
            if (go == null) return;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = c;
        }

        private static void BuildRoom(Transform parent, RoomStyle style)
        {
            var room = new GameObject("Room");
            room.transform.SetParent(parent, false);

            if (!string.IsNullOrEmpty(style.Kit))
            {
                var shell = new GameObject("RoomShell");
                shell.transform.SetParent(parent, false);
                if (RoomKit.Build(room.transform, shell.transform, style.KitFolder, style.Kit))
                    style.KitExtras?.Invoke(shell.transform);
                return;
            }

            for (int x = 0; x < RoomWidth; x++)
                for (int z = -FloorOverhang; z < RoomDepth; z++)
                    Tint(PlaceFlat(room.transform, style.FloorSprite, x, z, $"floor_{x}_{z}"),
                         style.FloorTint);

            float backZ = RoomDepth - 0.5f;
            for (int x = 0; x < RoomWidth; x++)
                for (int y = 0; y < WallHeight; y++)
                {
                    bool isTrim = y == WallHeight - 1;
                    Tint(PlaceUpright(room.transform, isTrim ? WallTrim : Wall,
                                      x, backZ, y, $"wall_{x}_{y}"),
                         isTrim ? style.TrimTint : style.WallTint);
                }

            for (int z = -FloorOverhang; z < RoomDepth; z++)
                for (int y = 0; y < WallHeight; y++)
                {
                    GameObject l = PlaceUpright(room.transform, Wall, -0.5f, z, y, $"wallL_{z}_{y}");
                    if (l != null) l.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    Tint(l, style.WallTint);
                    GameObject r = PlaceUpright(room.transform, Wall, RoomWidth - 0.5f, z, y,
                                                $"wallR_{z}_{y}");
                    if (r != null) r.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    Tint(r, style.WallTint);
                }

            style.Props?.Invoke(room.transform);
            MakePropsSolid(room.transform);
        }

        /// <summary>
        /// Gives the furniture collision, so the detective walks around the
        /// desk instead of through it.
        ///
        /// Only the four outer walls were solid before, which made every room
        /// a bare box with pictures of furniture painted on the floor.
        ///
        /// Floor tiles and wall panels are skipped - the floor would trap the
        /// player, and the walls already have their own collision. So is
        /// anything mounted up a wall: a banner, a curtain or a window hangs
        /// above head height and should not be a post in the middle of the
        /// room.
        ///
        /// The box is deliberately narrower than the sprite. A collider that
        /// matches the art exactly feels sticky, because the player catches on
        /// corners they can see past; a little under plays better.
        /// </summary>
        /// <summary>The rotation PlaceFlat uses. A tile wearing it is floor.</summary>
        private static readonly Quaternion FlatOnGround = Quaternion.Euler(90f, 0f, 0f);

        private static void MakePropsSolid(Transform room)
        {
            int solid = 0;

            foreach (Transform child in room)
            {
                // Anything LAID FLAT is floor, whatever it happens to be
                // called. This used to be a name check for "floor_", and the
                // rugs are called "rug_" - so every rug tile in the game was a
                // solid box 1.1 tall, and a rug was a grid of invisible
                // pillars with 0.38 between them. The detective is 0.60 wide.
                // He could not pass between two tiles of a rug, and the four
                // corners where seams cross are pockets he cannot get out of.
                //
                // Found by the stuck watchdog in Case 1, which reported him
                // pressed against the chair - the nearest prop, and not the
                // one holding him. The rule was always "the floor must not
                // trap the player"; it was just written against a name.
                if (Quaternion.Angle(child.localRotation, FlatOnGround) < 1f) continue;

                if (child.name.StartsWith("floor_") || child.name.StartsWith("wall")) continue;
                if (child.localPosition.y > 0.9f) continue;   // hung on a wall

                var box = child.gameObject.AddComponent<BoxCollider>();
                // 0.52, not 0.62. Props sit on a one-unit grid, so a 0.62
                // box leaves 0.38 between neighbours and the detective is
                // 0.60 wide - he does not fit. Even where he does, the slack
                // was 0.18 and he caught on it constantly: the chair by the
                // desk in Case 1 pinned him at the same coordinates on three
                // separate days. 0.52 leaves 0.48, which is nearly three
                // times the clearance, and a box half the width of its own
                // tile still reads as solid.
                box.size = new Vector3(0.52f, 1.1f, 0.52f);
                box.center = new Vector3(0f, 0.05f, 0f);
                solid++;
            }

            // Shipped with the fix, because this bug was invisible for weeks
            // and the thing that hid it was that nobody had a number. A room
            // of furniture is a dozen or two; a room whose floor has gone
            // solid is sixty or more, and the jump is obvious in the log.
            Debug.Log($"[CI] Props: {room.name} has {solid} solid of {room.childCount}.");
        }

        // ---------- the places ----------

        /// <summary>
        /// Case 1's study, and the look the other rooms are measured against:
        /// warm, cluttered, fire-lit, somewhere a person actually sits.
        /// </summary>
        // Declared as lazy properties, not fields, and that is load-bearing.
        // The CaseScene specs above are static field initialisers, and C# runs
        // those in declaration order - so a plain `static readonly RoomStyle
        // Study` declared down here would still be null when Case01 captured
        // it, and every room would throw at build time. A property defers the
        // construction to first use, which is after everything is loaded.
        private const string CastFolder = "Assets/_Project/Art/Rooms/Cast";
        private const string StudyFolder = "Assets/_Project/Art/Rooms/Study";
        private static RoomStyle _study;
        private static RoomStyle Study => _study ??= new RoomStyle
        {
            Name = "the study",
            Kit = "study",
            KitFolder = StudyFolder,

            AmbientSky     = new Color(0.23f, 0.27f, 0.43f),
            AmbientEquator = new Color(0.19f, 0.19f, 0.28f),
            AmbientGround  = new Color(0.15f, 0.12f, 0.13f),
            FogColor = new Color(0.05f, 0.06f, 0.11f),
            FogStart = 10f, FogEnd = 26f,

            KeyColor = new Color(0.55f, 0.62f, 0.90f),
            KeyIntensity = 0.42f,
            KeyEuler = new Vector3(52f, 45f, 0f),
            KeyShadowStrength = 0.85f,

            // Two lights argue in this room: the fire on the right and the
            // moon on the left. Everything else is there so that the desk, the
            // note and the detective can be read, and is kept well back from
            // whatever it lights - a lamp a hand's width from a page is a
            // white rectangle.
            Lamps = new[]
            {
                new Lamp { Name = "Light_Fireplace", Pos = new Vector3(9f, 0.95f, 6.1f),
                           Color = new Color(1f, 0.50f, 0.20f), Intensity = 7.5f, Range = 8.5f,
                           Shadows = true, Mood = LightMood.Mood.Fire },
                new Lamp { Name = "Light_Window", Pos = new Vector3(2f, 2.3f, 6.3f),
                           Color = new Color(0.45f, 0.65f, 1f), Intensity = 4.5f, Range = 7f,
                           Shadows = true, Mood = LightMood.Mood.Daylight },
                new Lamp { Name = "Light_Desk", Pos = new Vector3(5.72f, 2.1f, 4.0f),
                           Color = new Color(1f, 0.78f, 0.48f), Intensity = 2.4f, Range = 5f },
                new Lamp { Name = "Light_Sconces", Pos = new Vector3(7f, 2.5f, 6.0f),
                           Color = new Color(1f, 0.70f, 0.38f), Intensity = 1.5f, Range = 4f,
                           Mood = LightMood.Mood.Candle },
                new Lamp { Name = "Light_PuzzleTable", Pos = new Vector3(2.2f, 1.6f, 4.3f),
                           Color = new Color(1f, 0.68f, 0.34f), Intensity = 1.7f, Range = 4f,
                           Mood = LightMood.Mood.Candle },
                new Lamp { Name = "Light_Sideboard", Pos = new Vector3(9.4f, 1.6f, 2.0f),
                           Color = new Color(1f, 0.68f, 0.34f), Intensity = 1.8f, Range = 4f,
                           Mood = LightMood.Mood.Candle },
                new Lamp { Name = "Light_LanternLeft", Pos = new Vector3(2.95f, 2.75f, 4.7f),
                           Color = new Color(1f, 0.70f, 0.36f), Intensity = 1.2f, Range = 3.6f,
                           Mood = LightMood.Mood.Candle },
                new Lamp { Name = "Light_LanternRight", Pos = new Vector3(7.9f, 2.65f, 4.7f),
                           Color = new Color(1f, 0.70f, 0.36f), Intensity = 1.2f, Range = 3.6f,
                           Mood = LightMood.Mood.Candle },
                new Lamp { Name = "Light_Doorway", Pos = new Vector3(4.6f, 2.6f, -0.6f),
                           Color = new Color(1f, 0.80f, 0.58f), Intensity = 1.2f, Range = 6f }
            },

            Finish = new Grade(),

            KitExtras = shell =>
            {
                RoomKit.AddStrip(shell, StudyFolder, "flames", new Vector3(9f, 0.52f, 6.98f), new Vector2(1f, 0.875f), 8, 9f);
                RoomKit.AddStrip(shell, StudyFolder, "view", new Vector3(2f, 2.145f, 7.44f), new Vector2(1.5f, 2.25f), 16, 6f);
                RoomKit.AddShaft(shell, StudyFolder, new Color(0.45f, 0.65f, 1f), 0.26f, new[]
                {
                    new Vector3(2.0f, 0.02f, 4.0f), new Vector3(3.9f, 0.02f, 4.0f),
                    new Vector3(2.7f, 3.2f, 7.3f), new Vector3(1.3f, 3.2f, 7.3f)
                });
                RoomKit.AddMoonPool(shell, StudyFolder, new Color(0.40f, 0.60f, 1f), 0.10f, new[]
                {
                    new Vector3(2.75f, 0.02f, 3.7f), new Vector3(3.95f, 0.02f, 3.7f),
                    new Vector3(3.15f, 0.02f, 6.3f), new Vector3(1.95f, 0.02f, 6.3f)
                }, 3, 4);
                RoomKit.AddSparks(shell, new Vector3(9f, 0.35f, 6.95f), DustMaterial());
            }
        };

        /// <summary>
        /// The rooms of Cases 2 to 6. What each one is for, and everything in
        /// it, is in Tools/gen_case_rooms.py.
        ///
        /// Their lamps, weather and finish are read out of the kit rather than
        /// written here, because the browser preview reads the same numbers. A
        /// room that is lit in one file and built in another drifts.
        /// </summary>
        private const string CasesFolder = "Assets/_Project/Art/Rooms/Cases";
        private static RoomStyle _drillHall, _greenhouse, _backstage, _workshop, _lecture;
        private static RoomStyle DrillHall  => _drillHall  ??= FromKit("hall", "the drill hall");
        private static RoomStyle Greenhouse => _greenhouse ??= FromKit("greenhouse", "the greenhouse");
        private static RoomStyle Backstage  => _backstage  ??= FromKit("backstage", "backstage");
        private static RoomStyle Workshop   => _workshop   ??= FromKit("workshop", "the workshop");
        private static RoomStyle Lecture    => _lecture    ??= FromKit("lecture", "the lecture room");

        private static RoomStyle FromKit(string kit, string name, string folder = CasesFolder)
        {
            var style = new RoomStyle { Name = name, Kit = kit, KitFolder = folder, Finish = new Grade() };
            RoomKit.Look look = RoomKit.ReadLook(folder, kit);
            if (look == null) return style;

            style.AmbientSky = C(look.sky); style.AmbientEquator = C(look.equator); style.AmbientGround = C(look.ground);
            style.FogColor = C(look.fog); style.FogStart = look.fogFrom; style.FogEnd = look.fogTo;
            style.KeyColor = C(look.key); style.KeyIntensity = look.keyPower; style.KeyShadowStrength = look.keyShadow;
            style.KeyEuler = new Vector3(look.keyEuler[0], look.keyEuler[1], look.keyEuler[2]);
            style.Background = C(look.bg);
            style.Finish = new Grade
            {
                Exposure = look.exposure, Contrast = look.contrast, Saturation = look.saturation,
                Bloom = look.bloom, BloomThreshold = look.threshold, Vignette = look.vignette,
                Shadows = C(look.shadowTint), Highlights = C(look.lightTint)
            };
            style.Lamps = System.Array.ConvertAll(look.lamps, l => new Lamp
            {
                Name = l.name, Pos = new Vector3(l.x, l.y, l.z), Color = new Color(l.r, l.g, l.b),
                Intensity = l.power, Range = l.reach, Shadows = l.shadows,
                Mood = (LightMood.Mood)System.Enum.Parse(typeof(LightMood.Mood), l.mood)
            });
            style.KitExtras = shell => RoomKit.AddWeather(shell, folder, kit, look, DustMaterial());
            return style;
        }

        private static Color C(float[] rgb) => new Color(rgb[0], rgb[1], rgb[2]);

        /// <summary>
        /// Home, twice. Tools/gen_home_kit.py says what is in it.
        ///
        /// Every other room in this game is somewhere the detective went to
        /// find something out. This is the one he comes back to, and in the
        /// evening it is the only one with no cold light in it at all.
        ///
        /// It is one room at two times of day because the ending talks about
        /// the difference: "a cleared space in front of him, which there was
        /// not this morning, and two chairs pulled out". The player stood here
        /// this morning, so those have to be things he could have seen.
        /// </summary>
        private const string HomeFolder = "Assets/_Project/Art/Rooms/Home";
        private static RoomStyle _home, _homeMorning, _library;
        private static RoomStyle Home        => _home        ??= FromKit("home", "home", HomeFolder);
        private static RoomStyle HomeMorning => _homeMorning ??= FromKit("home_morning", "home", HomeFolder);
        private static RoomStyle Library     => _library     ??= FromKit("library", "the library", HomeFolder);

        /// <summary>
        /// A mark on the floor lies on the floor instead of standing up to face
        /// the camera: a bootprint seen edge-on is a brown slab hovering in the
        /// air. Said by the picture's own name, so a new one gets it for free.
        /// </summary>
        private static bool LiesFlat(string sprite) => sprite.Contains("/clue_flat_");

        /// <summary>The clues that are lying about the room, each clickable.</summary>
        private static Dictionary<string, ClueObject> BuildClues(Transform parent, CaseDefinition def, CaseScene spec)
        {
            var holder = new GameObject("Clues");
            holder.transform.SetParent(parent, false);

            Dictionary<string, (string sprite, Vector3 pos)> placements = spec.Placements;

            var made = new Dictionary<string, ClueObject>();


            foreach (Clue clue in def.clues)
            {
                // Never skip a clue quietly. A study missing one clue is an
                // unsolvable case, and a silent `continue` here is what hid the
                // empty-scene bug through several rounds of looking in the wrong
                // place. If a reference died, say so.
                if (clue == null)
                {
                    Debug.LogError($"{spec.Label} scene: a clue reference was null at build time. " +
                                   "The case asset was loaded before the scene was created, so " +
                                   "the clue was unloaded out from under it.");
                    continue;
                }

                if (!placements.TryGetValue(clue.clueId, out var p))
                {
                    // A clue carried by a character has no place in the room, and
                    // that is deliberate rather than an omission.
                    bool carried = spec.Npcs != null &&
                                   spec.Npcs.Any(n => n != null && n.GivesClueId == clue.clueId);
                    // An awarded clue is handed over by solving an earlier round.
                    // It has no place in the room by design, and warning about it
                    // every build would train us to ignore this warning.
                    if (!carried && !clue.awardedOnSolve)
                        Debug.LogWarning($"{spec.Label} scene: no placement for clue '{clue.clueId}'.");
                    continue;
                }

                Sprite sprite = Get(p.sprite);
                if (sprite == null) continue;

                bool onTheGround = LiesFlat(p.sprite);

                // A floor mark parked at chest height is a placement mistake,
                // not a style choice. Say so at build time rather than shipping
                // a bootprint floating against the back wall.
                if (onTheGround && p.pos.y > 0.3f)
                {
                    Debug.LogError($"{spec.Label} scene: clue '{clue.clueId}' uses the floor mark " +
                                   $"'{p.sprite}' but sits at y={p.pos.y}. Floor marks lie on the floor; " +
                                   "put it at y=0.03 or give it a picture that stands up.");
                }

                var go = new GameObject($"Clue_{clue.clueId}");
                go.transform.SetParent(holder.transform, false);
                go.transform.localPosition = p.pos;

                // Face up, not at the camera.
                if (onTheGround) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var clueSr = go.AddComponent<SpriteRenderer>();
                clueSr.sprite = sprite;
                // A mark in the dust casts no shadow of its own.
                Dress(clueSr, castsShadows: !onTheGround);

                // Generous hit box - hunting for pixels is not the puzzle.
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(1.3f, 1.3f, 0.4f);

                // The box turns with the object, so a flat clue ends up as a
                // slab lying on the floor. Walk over a bootprint, do not bump
                // into it; a raycast still finds a trigger, so clicking works.
                if (onTheGround) box.isTrigger = true;

                var clueObject = go.AddComponent<ClueObject>();
                clueObject.clue = clue;

                made[clue.clueId] = clueObject;
            }

            return made;
        }

        /// <summary>
        /// Four thin walls rather than a collider per tile: hundreds of colliders
        /// would cost more and achieve the same thing in a rectangular room.
        /// </summary>
        private static void BuildCollision(Transform parent)
        {
            var bounds = new GameObject("Collision");
            bounds.transform.SetParent(parent, false);

            float t = 0.5f;
            float midZ = (RoomDepth - FloorOverhang) / 2f - 0.5f;
            float depth = RoomDepth + FloorOverhang;

            MakeWall(bounds.transform, "Wall_Back",
                     new Vector3(RoomWidth / 2f - 0.5f, 1f, RoomDepth - 0.5f),
                     new Vector3(RoomWidth, 3f, t));
            // NOT at the floor's front edge, which is FloorOverhang tiles
            // further forward. That overhang is a visual lip: it exists so the
            // floor runs off the bottom of the frame instead of ending in a
            // hard line, and the camera is never meant to see a player
            // standing on it.
            //
            // Walling only the floor's edge let the detective walk four tiles
            // past the point the camera can follow him to - the follow clamps
            // at z -6.5 because that is its own offset, so he closed the gap
            // himself and dropped off the bottom of the screen. The fix is
            // not a looser clamp (that frames the room from the carpet); it
            // is to stop him entering a strip there was never any reason to
            // stand in. The nearest clue in any case sits at z 1.2.
            MakeWall(bounds.transform, "Wall_Front",
                     new Vector3(RoomWidth / 2f - 0.5f, 1f, WalkableFrontZ),
                     new Vector3(RoomWidth, 3f, t));
            MakeWall(bounds.transform, "Wall_Left",
                     new Vector3(-0.75f, 1f, midZ), new Vector3(t, 3f, depth));
            MakeWall(bounds.transform, "Wall_Right",
                     new Vector3(RoomWidth - 0.25f, 1f, midZ), new Vector3(t, 3f, depth));
        }

        /// <summary>
        /// An invisible slab that keeps the player inside the room.
        ///
        /// On the Ignore Raycast layer, which is not optional. Wall_Back spans
        /// z 7.25 to 7.75, and every case pins a clue to the back wall at
        /// z 7.48 - inside it. Clicking that clue cast a ray that hit the
        /// collision slab first, found no ClueObject on it and silently did
        /// nothing, in all five cases: the corkboard note in the study, the
        /// Captain's rule card, the soil, the stage-door latch, the tool rack.
        /// Each case has exactly one clue that cannot be clicked.
        ///
        /// It was invisible twice over - the slab has no renderer, and the
        /// failure has no symptom. Nothing logs, the cursor does not change,
        /// the clue just does not respond, so it reads as a misclick and the
        /// natural response is to click again. The clues were still reachable
        /// by walking up and pressing E, which is why four cases shipped like
        /// this: the bug costs you the mouse, not the case.
        ///
        /// Ignore Raycast changes nothing about physical collision - a
        /// CharacterController still stops dead against these - because layer
        /// masks on Physics.Raycast and the collision matrix are separate
        /// things. It only takes the slab out of the default raycast mask,
        /// which is exactly what is wanted.
        /// </summary>
        private static void MakeWall(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            var go = new GameObject(name) { layer = 2 };   // 2 = Ignore Raycast
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static PlayerController BuildPlayer(Transform parent, RoomStyle room = null)
        {
            bool rebuilt = room != null && !string.IsNullOrEmpty(room.Kit);
            Sprite[] frames = LoadCharacterFrames(rebuilt ? $"{CastFolder}/cast_detective" : DetectiveSheetPath,
                                                  "the detective");
            if (frames == null) return null;

            var go = new GameObject("Detective");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(RoomWidth / 2f - 0.5f, 0.5f, 0.5f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            Dress(sr);

            // A small warm light carried by the detective.
            //
            // The room is deliberately dark, which is most of why it reads as
            // cozy and mysterious - but the player character must stay legible
            // wherever they walk, including the corners no lamp reaches. The
            // alternative is raising ambient until the whole room is readable,
            // which flattens it and throws away the mood we just bought.
            //
            // Short range, low intensity, no shadows: it should feel like the
            // detective is simply present, not like he is holding a torch.
            var glowGo = new GameObject("PresenceLight");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.35f, -0.35f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.92f, 0.80f);
            // Dim and wide, not bright and tight. At 1.5/2.6 this read as a
            // spotlight following him around: his face blew out white and the
            // floorboards under him had a visible hot spot. Spreading the same
            // idea over a larger radius at a third the strength lifts him off
            // the dark floor without announcing itself as a light at all.
            // A rebuilt room lights him with its own lamps, and at full
            // strength his face went white under them.
            glow.intensity = rebuilt ? 0.14f : 0.55f;
            glow.range = 3.4f;
            glow.shadows = LightShadows.None;

            var controller = go.AddComponent<CharacterController>();
            controller.radius = 0.28f;
            controller.height = 0.9f;
            controller.center = new Vector3(0f, 0f, 0f);
            controller.skinWidth = 0.02f;

            var player = go.AddComponent<PlayerController>();
            player.spriteRenderer = sr;
            // sheet rows: 0 down, 1 left, 2 right, 3 up - four frames each
            player.downFrames  = Row(frames, 0);
            player.leftFrames  = Row(frames, 1);
            player.rightFrames = Row(frames, 2);
            player.upFrames    = Row(frames, 3);
            return player;
        }


        /// <summary>
        /// Stands Gola beside the desk, inside the desk lamp's pool of light.
        ///
        /// Two constraints pin him here. He has to be on screen in the opening
        /// frame, because he is the one who tells the player what they are doing
        /// in this room. And he has to be clear of the candle at (7.5, 2.5) - put
        /// any closer, its glow blows out his red waistcoat and its sprite cuts
        /// across his flag, so he stops reading as a person at all.
        /// </summary>
        /// <summary>
        /// Builds every character in the room and returns the one who puts the
        /// puzzle, which is the one the runner names in its prompts. Returns null
        /// if nobody asks - a case with no one to answer to would strand the
        /// player, so that is an error worth seeing.
        /// </summary>
        private static NpcController BuildNpcs(Transform parent, CaseScene spec, CaseDefinition def)
        {
            NpcController asker = null;

            foreach (NpcSpec entry in spec.Npcs ?? System.Array.Empty<NpcSpec>())
            {
                NpcController built = BuildNpc(parent, entry, def, spec.Label);
                if (built != null && entry.Asks) asker = built;
            }

            if (asker == null)
                Debug.LogError($"{spec.Label} scene: no character is marked as asking the " +
                               "question, so the puzzle can never be opened.");

            return asker;
        }

        private static NpcController BuildNpc(Transform parent, NpcSpec entry,
                                              CaseDefinition def, string label)
        {
            Sprite[] frames = LoadCharacterFrames(entry.SheetPath, entry.Name);
            if (frames == null) return null;

            var go = new GameObject(entry.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = entry.Position;
            go.transform.localScale = Vector3.one * entry.Scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            Dress(sr);

            // A trigger, not a solid: he is something to walk up to, and a short
            // round man you can get wedged behind is not charming.
            // The same presence light the detective carries, at two thirds the
            // strength.
            //
            // Only the player had one, which was fine while every character
            // happened to stand near a lamp. Dial does not: his spot in the
            // workshop is between the front lamp and the brazier and is about
            // the darkest floor in the room, so the character you have to talk
            // to was the hardest one to see - his new face included, which is
            // how a sprite that reads perfectly at 16x can still look like a
            // smudge in the game.
            //
            // Two thirds rather than equal: the player should still be the
            // brightest thing on screen, because the player is who you are
            // looking for when the screen gets busy.
            var npcGlow = new GameObject("PresenceLight");
            npcGlow.transform.SetParent(go.transform, false);
            npcGlow.transform.localPosition = new Vector3(0f, 0.35f, -0.35f);
            var ng = npcGlow.AddComponent<Light>();
            ng.type = LightType.Point;
            ng.color = new Color(1f, 0.92f, 0.80f);
            ng.intensity = entry.SheetPath.StartsWith(CastFolder) ? 0.10f : 0.36f;
            ng.range = 3.0f;
            ng.shadows = LightShadows.None;

            var trigger = go.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.3f;
            trigger.height = 0.9f;

            var npc = go.AddComponent<NpcController>();
            npc.spriteRenderer = sr;
                        npc.displayName = entry.Name;
            if (!string.IsNullOrEmpty(entry.ExamineVerb)) npc.examineVerb = entry.ExamineVerb;
            npc.asksTheQuestion = entry.Asks;
            npc.voice = AudioKit.LoadClip(entry.VoiceClip);
            npc.voicePitch = entry.VoicePitch > 0f ? entry.VoicePitch : 1f;

            if (!string.IsNullOrEmpty(entry.GivesClueId))
            {
                npc.givesClue = def.clues?.FirstOrDefault(
                    c => c != null && c.clueId == entry.GivesClueId);

                if (npc.givesClue == null)
                    Debug.LogError($"{label} scene: {entry.Name} is set to hand over clue " +
                                   $"'{entry.GivesClueId}' but the case has no such clue.");
            }

            npc.downFrames  = Row(frames, 0);
            npc.leftFrames  = Row(frames, 1);
            npc.rightFrames = Row(frames, 2);
            npc.upFrames    = Row(frames, 3);
            return npc;
        }

        private static Sprite[] Row(Sprite[] all, int row)
        {
            var result = new List<Sprite>();
            for (int col = 0; col < 4; col++)
            {
                Sprite s = System.Array.Find(all, sp => sp.name.EndsWith($"_{row}_{col}"));
                if (s != null) result.Add(s);
            }
            return result.ToArray();
        }

        /// <summary>
        /// Loads one character's 16 walk frames. Returns null and says which sheet
        /// is at fault rather than handing back a half-filled set, because a
        /// character missing two frames is far harder to diagnose in the scene
        /// than one that refused to spawn.
        /// </summary>
        private static Sprite[] LoadCharacterFrames(string path, string who)
        {
            var frames = new List<Sprite>();

            // The redrawn cast are one file to a frame, in the same order.
            if (path.StartsWith(CastFolder))
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        var frame = AssetDatabase.LoadAssetAtPath<Sprite>($"{path}_{row}_{col}.png");
                        if (frame != null) frames.Add(frame);
                    }
            else
            foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                if (o is Sprite s) frames.Add(s);

            if (frames.Count >= 16) return frames.ToArray();

            Debug.LogError($"Scene builder: {who} needs 16 frames but {path} gave {frames.Count}. " +
                           "Run Perfect Puzzle > Slice Character Sheets.");
            return null;
        }

        private static void BuildLighting(Transform parent, RoomStyle style)
        {
            var lights = new GameObject("Lighting");
            lights.transform.SetParent(parent, false);

            // The key light. This is the one that casts the shadows which put
            // characters ON the floor instead of in front of it - the single
            // biggest difference between this and the old 2D-renderer look.
            // Angled from the front-left and well off vertical, because a
            // shadow directly under a sprite reads as a smudge, while one
            // thrown sideways reads as a body standing in a room.
            var keyGo = new GameObject("Light_Key");
            keyGo.transform.SetParent(lights.transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(style.KeyEuler);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = style.KeyColor;
            key.intensity = style.KeyIntensity;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = style.KeyShadowStrength;   // suggestion, not a hard black hole
            key.shadowBias = 0.02f;
            key.shadowNormalBias = 0.12f;

            // Ambient fills the shadow side. Cool, so the warm lamps below read
            // as warm by contrast - the room is doing the colour work, not a
            // colour-grade filter.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = style.AmbientSky;
            RenderSettings.ambientEquatorColor = style.AmbientEquator;
            RenderSettings.ambientGroundColor  = style.AmbientGround;

            // Light fog pushes the back of the diorama away from the front and
            // is most of why a miniature reads as having depth.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = style.FogColor;
            RenderSettings.fogStartDistance = style.FogStart;
            RenderSettings.fogEndDistance = style.FogEnd;

            foreach (Lamp lamp in style.Lamps)
                AddPoint(lights.transform, lamp.Name, lamp.Pos, lamp.Color,
                         lamp.Intensity, lamp.Range, lamp.Shadows, lamp.Mood);
        }

        /// <summary>
        /// Slow dust drifting through the room.
        ///
        /// This is the other half of "alive", and it does something the
        /// flicker cannot: it makes the air itself visible. A room where only
        /// solid objects exist reads as a diagram of a room. A few dozen motes
        /// catching the light tell you there is atmosphere between the camera
        /// and the back wall, which is most of what "cozy" means in a picture.
        ///
        /// Deliberately few and deliberately slow. Dust you notice is snow -
        /// and the first pass was snow: 90 motes at half alpha, clearly
        /// visible as a field of white specks drifting across the room. These
        /// numbers are roughly a quarter of that, and the test is whether you
        /// can see them without looking for them. You should not be able to.
        /// </summary>
        private static void BuildDust(Transform parent)
        {
            var go = new GameObject("DustMotes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(RoomWidth / 2f - 0.5f, 1.6f, RoomDepth / 2f);

            var ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.012f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.026f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.93f, 0.78f, 0.16f), new Color(1f, 0.86f, 0.66f, 0.05f));
            main.maxParticles = 32;
            main.gravityModifier = -0.004f;   // the faintest rise, as warm air does
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = true;

            // Prewarm, or the player walks into a room where the dust has not
            // arrived yet and watches it fade in - which reads as a bug.
            main.prewarm = true;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 1.3f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RoomWidth - 1.5f, 2.8f, RoomDepth - 1f);

            // Drift, so motes wander instead of falling in straight lines.
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.09f;
            noise.frequency = 0.22f;
            noise.scrollSpeed = 0.06f;
            noise.damping = true;

            // Fade in and out at the ends of life, so nothing pops.
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f),
                    new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f)
                });
            fade.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 50;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Additive and unlit: a mote is a speck catching light, not a
            // surface being lit. Lighting them would make them grey smudges.
            renderer.sharedMaterial = DustMaterial();
        }

        private const string DustMaterialPath = "Assets/_Project/Art/Shaders/DustMote.mat";

        /// <summary>
        /// One shared dust material for every scene. Creating it per scene
        /// would fail on the second one, because the asset path is already
        /// taken - and five identical materials is five things to keep in step.
        /// </summary>
        internal static Material DustMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(DustMaterialPath);
            if (existing != null) return existing;

            // Additive and unlit: a mote is a speck catching light, not a
            // surface being lit. Lighting them would make them grey smudges.
            Shader add = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (add == null)
            {
                Debug.LogWarning("Scene builder: no URP particle shader found; dust will use " +
                                 "the default particle material and may look wrong.");
                return null;
            }

            var mat = new Material(add) { name = "DustMote" };
            mat.SetFloat("_Surface", 1f);   // transparent
            mat.SetFloat("_Blend", 1f);     // additive
            mat.renderQueue = 3000;
            Directory.CreateDirectory(Path.GetDirectoryName(DustMaterialPath));
            AssetDatabase.CreateAsset(mat, DustMaterialPath);
            return mat;
        }

        /// <summary>
        /// A room lamp. Intensities are much higher than the Light2D values
        /// they replaced because real point lights fall off with the square of
        /// distance, where a Light2D simply faded to its outer radius.
        /// Only a couple of these cast shadows: each shadow-casting light costs
        /// a shadow map, and four overlapping sets of sprite shadows reads as
        /// mess rather than richness.
        /// </summary>
        private static void AddPoint(Transform parent, string name, Vector3 pos, Color color,
                                     float intensity, float radius, bool shadows = false,
                                     LightMood.Mood mood = LightMood.Mood.Steady)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = radius;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.6f;
            light.shadowNormalBias = 0.2f;

            if (mood != LightMood.Mood.Steady)
            {
                var m = go.AddComponent<LightMood>();
                m.mood = mood;
                // Daylight through a window comes from a fixed hole in a wall,
                // so it must not wander; flame may.
                m.driftRadius = mood == LightMood.Mood.Daylight ? 0f : 0.06f;
            }
        }

        /// <summary>
        /// The follow camera, identical in every scene that has a player.
        ///
        /// It holds its angle and distance and only slides, so the room never
        /// spins and each one still reads as a lit diorama rather than a
        /// third-person stage.
        /// </summary>
        private static void AttachFollow(Camera cam, PlayerController player)
        {
            if (cam == null || player == null) return;

            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.offset = new Vector3(0f, 7f, -6.5f);

            // The near clamp has to let the camera pull back as far as its own
            // offset wants, or the player walks off the BOTTOM of the screen.
            // The detective starts at z 0.5 and the offset is -6.5, so the
            // camera wants z -6; clamped at -4 it eased forward and left him
            // below the view entirely.
            //
            // This was always broken. It stayed hidden because the editor does
            // not run while it is in the background, so every screenshot
            // caught the camera still parked at its authored position with the
            // detective correctly in shot.
            //
            // Set from the walkable front rather than guessed, so the clamp and
            // the wall can never drift apart again: wherever the player may
            // stand, the camera may sit a full offset behind him.
            follow.minXZ = new Vector2(2f, WalkableFrontZ - 6.5f);

            // The far clamp stops the camera following the detective all the
            // way to the back wall. Without it, walking to the corkboard
            // carries the view up past the top of the room and half the screen
            // becomes empty black - which reads as the room having fallen out
            // of the frame rather than as a camera that went too far.
            //
            // Measured from the back wall rather than guessed: the camera sits
            // its own offset behind the detective, and needs roughly another
            // four and a half units of room beyond that before the wall's top
            // edge climbs into shot.
            const float BackWallZ = RoomDepth - 0.5f;
            const float BackMargin = 4.5f;

            follow.maxXZ = new Vector2(RoomWidth - 3f,
                                       BackWallZ + follow.offset.z - BackMargin);

            // A clamp that can never engage is worse than no clamp, because it
            // reads as protection. The previous value was RoomDepth - 4, which
            // the camera could never reach - the detective would have had to
            // stand two and a half units behind the back wall to push it there
            // - so the comment above it described a behaviour nothing
            // performed. That is the third time in this project that a limit
            // was declared and never produced, so it is checked here.
            float furthestBack = BackWallZ - 0.5f + follow.offset.z;
            if (furthestBack <= follow.maxXZ.y)
                Debug.LogError(
                    $"Camera: the far clamp at z {follow.maxXZ.y:0.00} can never " +
                    $"engage - the camera cannot get past z {furthestBack:0.00} " +
                    "with the detective against the back wall. Either the clamp " +
                    "is wrong or the room changed shape.");
        }

        private static Camera BuildCamera(Transform parent, CaseScene spec)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(parent, false);
            camGo.transform.localPosition = new Vector3(RoomWidth / 2f - 0.5f, 7f, -6.5f);
            camGo.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 34f;

            // Holds the room's width when the window is taller than it is
            // wide, which is how a phone is held by default.
            var framing = camGo.AddComponent<CameraFraming>();
            framing.designFieldOfView = 34f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = spec.Room.Background;
            cam.transparencySortMode = TransparencySortMode.Perspective;

            // Rebuilt rooms only. Effects never ran before the visual overhaul
            // (see RenderPipelineSetup.Configure), so every older room was lit
            // by eye without them; switching them on there would change six
            // finished rooms nobody has looked at that way.
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = spec.Room.Finish != null;

            // Every scene needs exactly one of these or nothing is audible.
            camGo.AddComponent<AudioListener>();

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, spec.ProfilePath);

            if (spec.Room.Finish != null) Finish(profile, spec.Room.Finish);
            else
            {
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(1.0f);
                bloom.threshold.Override(0.78f);
                bloom.tint.Override(new Color(1f, 0.92f, 0.78f));

                // Depth of field. This is the signature HD-2D effect and the reason
                // the whole renderer migration happened: the 2D Renderer had no
                // depth buffer, so this silently did nothing and got written off as
                // "dropped" weeks ago.
                //
                // Bokeh, not Gaussian, because Gaussian only blurs beyond a far
                // plane and cannot soften the foreground. Tuned so the player and
                // the clues stay sharp while the back wall goes soft - that near-
                // sharp/far-soft gradient is exactly what makes the eye read a
                // scene as a lit miniature rather than a flat picture. The camera
                // sits 6.5 units back and the room is 8 deep, so focus lands a
                // little in front of the room's middle.
                var dof = profile.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(9.5f);
                dof.focalLength.Override(38f);
                dof.aperture.Override(7.5f);   // higher = gentler; a tiny f-number
                                               // here turns the room to soup
                dof.bladeCount.Override(6);

                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.46f);
                vignette.smoothness.Override(0.62f);

                var grade = profile.Add<ColorAdjustments>(true);
                grade.postExposure.Override(0.16f);
                grade.contrast.Override(12f);
            }
            Keep(profile, spec.Label);

            var volumeGo = new GameObject("Global Volume");
            volumeGo.transform.SetParent(parent, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            return cam;
        }

        /// <summary>Saves a profile with its effects inside it.</summary>
        internal static void Keep(VolumeProfile profile, string who)
        {
            // Each effect is an object of its own, and one that has not been put
            // inside the profile's file lives only as long as this session.
            // The profile then reopens holding a list of nothing, and the
            // scene renders with no bloom, no focus and no complaint.
            int adopted = 0;
            foreach (VolumeComponent effect in profile.components)
            {
                if (effect == null || AssetDatabase.Contains(effect)) continue;
                effect.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(effect, profile);
                adopted++;
            }
            Debug.Log($"[CI] Finish: {who} has {profile.components.Count} effects, {adopted} saved into the profile here.");
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// The finish for a rebuilt room. Tonemapping is the important one:
        /// without it a fire clips to flat yellow, and with it the middle can
        /// be hot while the edges are still orange. Neutral, not ACES - ACES
        /// brings its own contrast, and it swallowed a whole bookcase. The split
        /// tone leans shadows blue and highlights amber, which is most of what
        /// people mean when they say a picture looks "graded".
        /// </summary>
        internal static void Finish(VolumeProfile profile, Grade g)
        {
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(g.Bloom);
            bloom.threshold.Override(g.BloomThreshold);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));

            // No depth of field. The first time it ever ran it laid grey haze
            // over everything far out of focus - the dark beyond the walls,
            // the near floor on a phone - and in the shots where it behaved
            // nobody could have said it was on. It is also the one effect a
            // phone cannot afford.

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(g.Vignette);
            vignette.smoothness.Override(0.55f);

            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(g.Exposure);
            grade.contrast.Override(g.Contrast);
            grade.saturation.Override(g.Saturation);

            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(g.Shadows);
            split.highlights.Override(g.Highlights);
            split.balance.Override(0f);
        }

        // ---------- UI ----------

        private static void BuildUI(Transform parent, CaseRunner runner)
        {
            // The new Input System needs its own UI module; StandaloneInputModule
            // throws when the project is set to the new backend only.
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem),
                                             typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler),
                                          typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // Legible letters on a narrow screen, and out from under the
            // notch on a phone. Added here so every screen gets it.
            canvasGo.AddComponent<ScreenFit>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            runner.uiFont = font;

            // Escape to pause, and to be told which case this is. The scrim
            // puts itself last in the canvas, so it covers the notebook and
            // the boards however early it is built.
            PauseMenu pause = UiKit.MakePauseMenu(canvasGo.transform, font);
            pause.caseDefinition = runner.caseDefinition;

            // --- notebook ---
            RectTransform notebookPanel = MakePanel(canvasGo.transform, "NotebookPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f),
                new Vector2(430f, 620f), new Color(0.93f, 0.89f, 0.80f, 0.97f));

            var layout = notebookPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(34, 22, 18, 20);
            layout.spacing = 6;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            // The page itself: a 9-sliced sprite with a spine, an edge and a
            // little shading, instead of a flat rectangle that reads as a
            // floating sheet of paper.
            Image pageImage = notebookPanel.GetComponent<Image>();
            Sprite pageSprite =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/notebook_page.png");

            if (pageSprite == null)
            {
                // A warning rather than an error on purpose. The panel still
                // works with its flat fill, the build still deploys, and a
                // missing page is loudly visible the moment anyone looks at
                // it - so failing the whole build here would cost more than it
                // catches.
                Debug.LogWarning("Notebook: Art/UI/notebook_page.png did not load; " +
                                 "falling back to a flat panel. Run Tools/gen_notebook.py.");
            }
            else
            {
                pageImage.sprite = pageSprite;
                pageImage.type = Image.Type.Sliced;
                pageImage.color = Color.white;
            }

            // Stitching down the fold. It cannot live in the sprite: the left
            // column of a 9-slice stretches vertically, which would smear any
            // rhythm in it into stripes.
            for (int st = 0; st < 9; st++)
            {
                RectTransform hole = MakePanel(notebookPanel, $"Stitch{st}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(9f, -54f - st * 62f), new Vector2(6f, 6f),
                    new Color(0.52f, 0.45f, 0.33f, 1f));

                hole.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }

            MakeText(notebookPanel, "Title", "Notebook", font, 30, FontStyle.Bold,
                     new Color(0.16f, 0.14f, 0.11f));

            // A rule under the title. This one DOES belong in the layout, so it
            // sits between the heading and the clues wherever they end up.
            RectTransform rule = MakePanel(notebookPanel, "Rule",
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero,
                new Vector2(0f, 2f), new Color(0.74f, 0.67f, 0.53f, 1f));

            LayoutElement ruleLayout = rule.gameObject.AddComponent<LayoutElement>();
            ruleLayout.minHeight = 2f;
            ruleLayout.preferredHeight = 2f;

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(notebookPanel, false);
            var listLayout = listGo.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 4;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandHeight = false;
            listLayout.childControlWidth = true;
            listLayout.childForceExpandWidth = true;
            runner.notebookList = listGo.GetComponent<RectTransform>();

            // Openable, closable and draggable. The page is 430 wide against a
            // 1920 reference: fine on a desktop, a third of an iPhone. On a
            // narrow screen it starts closed with only its tab showing, which
            // is the whole reason this exists.
            NotebookPanel book = notebookPanel.gameObject.AddComponent<NotebookPanel>();
            book.panel = notebookPanel;

            // The tab is a SIBLING of the page, not a child. The page folds
            // about its spine when it closes, and a tab inside it would fold
            // away with it - edge-on and unpressable, which is the one thing
            // that must never happen to the control that brings it back.
            // NotebookPanel keeps it parked against the page's visible edge.
            Button tabButton = MakeButton(canvasGo.transform, "NotebookTab", font,
                                          out Text tabLabel);
            RectTransform tabRt = tabButton.GetComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(0f, 1f);
            tabRt.pivot = new Vector2(0f, 1f);
            tabRt.sizeDelta = new Vector2(150f, 44f);

            tabLabel.alignment = TextAnchor.MiddleCenter;
            tabLabel.fontSize = 18;

            // Closed, the tab becomes a little notebook instead of a word.
            // A folded page leaves a skewed sliver hanging off the edge, which
            // on a phone reads as something broken rather than something shut
            // - and it eats a strip of a screen that has none to spare. Drawn
            // from plain rectangles rather than art, so it stays crisp at any
            // size and there is no sprite to keep in step.
            RectTransform icon = MakePanel(tabRt, "Icon",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(30f, 36f), new Color(0.93f, 0.90f, 0.80f, 1f));
            MakePanel(icon, "Spine", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(7f, 36f), new Color(0.42f, 0.36f, 0.25f, 1f));
            for (int line = 0; line < 3; line++)
            {
                MakePanel(icon, $"Rule{line}", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(12f, -9f - line * 8f), new Vector2(13f, 2f),
                    new Color(0.42f, 0.36f, 0.25f, 0.55f));
            }

            book.tab = tabRt;
            book.tabLabel = tabLabel;
            book.tabButton = tabButton;
            // Decoration only. Drawn on top of the tab's own button, so if any
            // part of it takes raycasts it eats the press that opens the
            // notebook - and the notebook can then only be opened with a key.
            foreach (Graphic part in icon.GetComponentsInChildren<Graphic>(true))
            {
                part.raycastTarget = false;
            }

            book.tabIcon = icon;

            // Shut, the page is gone and the tab is all there is, so the tab
            // has to be what you drag. This was briefly removed on the belief
            // that it was what stopped the tab being pressable; it was not -
            // the prompt bar above was eating the press. Restored, with the
            // slop in NotebookPanel.OnDrag so a tap stays a tap.
            var tabDrag = tabButton.gameObject.AddComponent<NotebookTabDrag>();
            tabDrag.book = book;

            // --- prompt ---
            // Nothing up here may take a press. These are captions, and they
            // sit across the top of the screen on top of the notebook tab -
            // which is why the tab could not be opened by touch at all: the
            // prompt bar is 900 units wide, a phone's canvas is about 820, so
            // it covered the whole top of the screen and swallowed every tap
            // meant for the notebook. See SetDecoration below.
            RectTransform promptHolder = MakePanel(canvasGo.transform, "Prompt",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(900f, 56f), new Color(0.03f, 0.04f, 0.08f, 0.78f));
            runner.promptText = MakeText(promptHolder, "PromptText", "", font, 24,
                                         FontStyle.Normal, Color.white);
            runner.promptTypewriter = AudioKit.AddTypewriter(runner.promptText);
            // The rooms behind this are busier than they were when a dim panel
            // was enough to read white letters on.
            var edge = runner.promptText.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.02f, 0.02f, 0.05f, 0.95f);
            edge.effectDistance = new Vector2(1.6f, -1.6f);
            StretchToParent(runner.promptText.rectTransform, 16f);
            runner.promptText.alignment = TextAnchor.MiddleCenter;
            promptHolder.gameObject.AddComponent<CaptionBacking>().caption = runner.promptText;

            // --- dialogue ---
            RectTransform dialogue = MakePanel(canvasGo.transform, "DialoguePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
                new Vector2(1180f, 380f), new Color(0.11f, 0.12f, 0.17f, 0.96f));
            UiKit.AddFrame(dialogue);
            runner.dialoguePanel = dialogue.gameObject;

            // 1180 across is right for a desktop and wider than a phone's whole
            // canvas, which pushed the answer buttons and their words off both
            // edges. ScreenFit brings it in on a narrow screen.
            dialogue.gameObject.AddComponent<FitToCanvas>();

            // Without this the panel keeps its authored height and the solved
            // message overlaps the rules list underneath it. Its pivot is at the
            // bottom, so it grows upward and stays anchored above the screen edge.
            var dialogueFitter = dialogue.gameObject.AddComponent<ContentSizeFitter>();
            dialogueFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var dialogueLayout = dialogue.gameObject.AddComponent<VerticalLayoutGroup>();
            dialogueLayout.padding = new RectOffset(28, 28, 24, 24);
            dialogueLayout.spacing = 12;
            dialogueLayout.childControlHeight = true;
            dialogueLayout.childForceExpandHeight = false;
            dialogueLayout.childControlWidth = true;
            dialogueLayout.childForceExpandWidth = true;

            runner.speakerText = MakeText(dialogue, "SpeakerText", "", font, 25,
                                          FontStyle.Normal, new Color(0.95f, 0.92f, 0.86f));
            runner.speakerTypewriter = AudioKit.AddTypewriter(runner.speakerText);
            runner.narratorVoice = AudioKit.LoadClip("voice_narrator");

            runner.arrangementBoard = BuildArrangementBoard(dialogue, font);
            runner.deductionBoard = BuildDeductionBoard(dialogue, font);

            var buttons = new List<Button>();
            var labels = new List<Text>();
            for (int i = 0; i < 3; i++)
            {
                Button b = MakeButton(dialogue, $"Option{i}", font, out Text label);
                buttons.Add(b);
                labels.Add(label);
            }
            runner.optionButtons = buttons.ToArray();
            runner.optionLabels = labels.ToArray();

            // --- hints ---
            RectTransform hintHolder = MakePanel(canvasGo.transform, "HintPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f),
                new Vector2(420f, 150f), new Color(0.15f, 0.26f, 0.26f, 0.9f));
            UiKit.AddFrame(hintHolder);

            // Narrower than the story panels, so it only bites on a really
            // small screen - but it is pinned to the right edge, which is the
            // worst place to overflow from.
            hintHolder.gameObject.AddComponent<FitToCanvas>();

            var hintLayout = hintHolder.gameObject.AddComponent<VerticalLayoutGroup>();
            hintLayout.padding = new RectOffset(18, 18, 14, 14);
            hintLayout.spacing = 8;
            hintLayout.childControlHeight = true;
            hintLayout.childForceExpandHeight = false;
            hintLayout.childControlWidth = true;
            hintLayout.childForceExpandWidth = true;

            runner.hintText = MakeText(hintHolder, "HintText", "", font, 19,
                                       FontStyle.Italic, new Color(0.86f, 0.95f, 0.94f));

            runner.hintButton = MakeButton(hintHolder, "HintButton", font, out Text hintLabel);
            hintLabel.text = "Ask for a hint";
            runner.hintPanel = hintHolder.gameObject;

            // --- the way onward, shown only once the case is solved ---
            // The way onward lives inside the dialogue panel, as its last row.
            // A case ends in this panel, so that is where the player is already
            // looking; a button floating in a screen corner is both easy to miss
            // and the first thing to fall outside a cropped viewport.
            runner.continueButton = MakeButton(dialogue, "ContinueButton", font,
                                               out Text continueLabel);
            runner.continueButton.image.color = new Color(0.18f, 0.36f, 0.28f, 0.98f);
            continueLabel.alignment = TextAnchor.MiddleCenter;
            runner.continueLabel = continueLabel;

            // Done last, once every caption exists. Both of these lie across
            // the top of the screen over the notebook tab; until now they took
            // the presses meant for it.
            UiKit.SetDecoration(promptHolder);
            UiKit.SetDecoration(hintHolder);
        }


        /// <summary>
        /// The tile row for arrangement puzzles, built into every case's dialogue
        /// panel whether that case needs it or not. It costs a handful of inactive
        /// objects and means any case can switch puzzle kind without a different
        /// scene builder.
        ///
        /// Seven tiles because that is ArrangementPuzzle's own ceiling; Show()
        /// hides the ones a given puzzle does not use.
        /// </summary>
        private static ArrangementBoard BuildArrangementBoard(Transform dialogue, Font font)
        {
            var boardGo = new GameObject("ArrangementBoard", typeof(RectTransform));
            boardGo.transform.SetParent(dialogue, false);

            var boardLayout = boardGo.AddComponent<VerticalLayoutGroup>();
            boardLayout.spacing = 10;
            boardLayout.childControlHeight = true;
            boardLayout.childForceExpandHeight = false;
            boardLayout.childControlWidth = true;
            boardLayout.childForceExpandWidth = true;

            var board = boardGo.AddComponent<ArrangementBoard>();

            board.rulesText = MakeText(boardGo.transform, "Rules", "", font, 19,
                                       FontStyle.Italic, new Color(0.78f, 0.80f, 0.86f));

            // --- the tiles ---
            var row = new GameObject("Tiles", typeof(RectTransform));
            row.transform.SetParent(boardGo.transform, false);
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            var rowElement = row.AddComponent<LayoutElement>();
            rowElement.minHeight = 92f;

            var tileButtons = new List<Button>();
            var tileLabels = new List<Text>();
            for (int i = 0; i < 7; i++)
            {
                Button tile = MakeButton(row.transform, $"Tile{i}", font, out Text tileLabel);
                var le = tile.GetComponent<LayoutElement>();
                le.minWidth = 118f;
                le.preferredWidth = 118f;
                le.minHeight = 84f;
                le.preferredHeight = 84f;
                // The row does not size its tiles, so the size is set on the tile
                // itself. "escapement" is the longest word it has to hold.
                tile.GetComponent<RectTransform>().sizeDelta = new Vector2(146f, 92f);
                tileLabel.alignment = TextAnchor.MiddleCenter;
                tileLabel.fontSize = 21;
                tileLabel.horizontalOverflow = HorizontalWrapMode.Overflow;   // never break a word
                tileButtons.Add(tile);
                tileLabels.Add(tileLabel);
            }
            board.tileButtons = tileButtons.ToArray();
            board.tileLabels = tileLabels.ToArray();

            board.feedbackText = MakeText(boardGo.transform, "Feedback", "", font, 21,
                                          FontStyle.Normal, new Color(0.95f, 0.88f, 0.72f));

            board.checkButton = MakeButton(boardGo.transform, "CheckButton", font,
                                           out Text checkLabel);
            checkLabel.text = "Check the row";
            checkLabel.alignment = TextAnchor.MiddleCenter;

            return board;
        }

        /// <summary>
        /// The accusation board for deduction cases. Each suspect is a card
        /// carrying their name and what is known about them, because the puzzle is
        /// holding several descriptions against several clues at once and hiding
        /// any of them behind a click turns deduction into memory work.
        ///
        /// The cards are built here rather than through MakeButton: that helper
        /// puts a ContentSizeFitter on its label, which is right for a one-word
        /// tile and wrong for a paragraph - the text grew straight out through the
        /// top and bottom of the card and collided with the question above it.
        /// </summary>
        private static DeductionBoard BuildDeductionBoard(Transform dialogue, Font font)
        {
            var boardGo = new GameObject("DeductionBoard", typeof(RectTransform));
            boardGo.transform.SetParent(dialogue, false);

            var boardLayout = boardGo.AddComponent<VerticalLayoutGroup>();
            boardLayout.spacing = 12;
            boardLayout.childControlHeight = true;
            boardLayout.childForceExpandHeight = false;
            boardLayout.childControlWidth = true;
            boardLayout.childForceExpandWidth = true;

            var board = boardGo.AddComponent<DeductionBoard>();

            var row = new GameObject("Suspects", typeof(RectTransform));
            row.transform.SetParent(boardGo.transform, false);
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 16;
            rowLayout.childAlignment = TextAnchor.UpperCenter;
            // These must be true, or the LayoutElement sizes below are ignored and
            // every card collapses to its default 100x100.
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            var rowElement = row.AddComponent<LayoutElement>();
            rowElement.minHeight = 190f;
            rowElement.preferredHeight = 190f;

            var buttons = new List<Button>();
            var labels = new List<Text>();
            for (int i = 0; i < 5; i++)
            {
                buttons.Add(MakeSuspectCard(row.transform, $"Suspect{i}", font, out Text label));
                labels.Add(label);
            }
            board.suspectButtons = buttons.ToArray();
            board.suspectLabels = labels.ToArray();

            board.feedbackText = MakeText(boardGo.transform, "Feedback", "", font, 21,
                                          FontStyle.Normal, new Color(0.95f, 0.88f, 0.72f));
            return board;
        }

        private static Button MakeSuspectCard(Transform parent, string name, Font font,
                                              out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.22f, 0.25f, 0.34f, 1f);

            var le = go.AddComponent<LayoutElement>();
            le.minWidth = 250f;
            le.preferredWidth = 250f;
            le.minHeight = 180f;
            le.preferredHeight = 180f;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);

            label = labelGo.AddComponent<Text>();
            label.font = font;
            label.fontSize = 18;
            label.color = new Color(0.95f, 0.93f, 0.88f);
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Truncate, not Overflow: a card is a fixed box and text that runs past
            // it should be cut off inside, never drawn over its neighbours.
            label.verticalOverflow = VerticalWrapMode.Truncate;
            StretchToParent(label.rectTransform, 14f);

            return go.GetComponent<Button>();
        }

        private static RectTransform MakePanel(Transform parent, string name, Vector2 anchorMin,
                                               Vector2 anchorMax, Vector2 anchoredPos,
                                               Vector2 size, Color color) =>
            UiKit.MakePanel(parent, name, anchorMin, anchorMax, anchoredPos, size, color);

        private static Text MakeText(Transform parent, string name, string content, Font font,
                                     int size, FontStyle style, Color color) =>
            UiKit.MakeText(parent, name, content, font, size, style, color);

        private static Button MakeButton(Transform parent, string name, Font font, out Text label) =>
            UiKit.MakeButton(parent, name, font, out label);

        private static void StretchToParent(RectTransform rt, float padding) =>
            UiKit.StretchToParent(rt, padding);
    }
}
