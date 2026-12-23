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
    public static class CaseSceneBuilder
    {
        /// <summary>Everything that makes one case's scene different from another's.</summary>
        private sealed class CaseScene
        {
            public string Label;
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
            /// as in Tools/gen_[name]_kit.py. Null means the room is still
            /// tiles, and nothing about it changes.
            /// </summary>
            public string Kit;
            public string KitFolder;
            public System.Action<Transform> KitExtras;
            public Grade Finish;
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
            /// What the walk-up prompt says. "Talk to" for people; the dogs
            /// get "Say hello to", because you do not talk to a chihuahua,
            /// you address him.
            /// </summary>
            public string ExamineVerb;

            /// <summary>Blip clip name in Assets/_Project/Audio, without .wav.</summary>
            public string VoiceClip;
            public float VoicePitch;
        }

        private static readonly CaseScene Case01 = new CaseScene
        {
            Label = "Case 1",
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
            CaseFolder = "Assets/_Project/Data/Cases/Case02",
            CasePath = "Assets/_Project/Data/Cases/Case02/Case02_TheRules.asset",
            ScenePath = "Assets/_Project/Scenes/Case02_Playable.unity",
            ProfilePath = "Assets/_Project/Scenes/Case02_PostProcess.asset",
            Room = DrillHall,
            // The four rule cards are spread so the player has to cross the room
            // for them; the Captain withholds nothing the player cannot reach.
            Placements = new Dictionary<string, (string, Vector3)>
            {
                ["rule_count"] = (NoticeBoard, new Vector3(4f, 1.45f, 7.48f)),
                ["rule_red_blue"] = (Papers, new Vector3(8.3f, 1.4f, 5.2f)),
                ["rule_green_end"] = (Papers, new Vector3(2.4f, 0.5f, 2.1f)),
                ["rule_yellow"] = (Papers, new Vector3(5f, 1.4f, 4.5f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Captain Constraint",
                    VoiceClip = "voice_captain",
                    VoicePitch = 0.96f,
                    SheetPath = "Assets/_Project/Art/Characters/captain_walk.png",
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

        // cell keys written col_row
        private const string Floor = "6_4";          // wooden boards
        private const string FloorStone = "7_0";     // grey flagstone
        private const string FloorPale = "8_0";      // pale flagstone
        private const string Wall = "14_12";
        private const string WallTrim = "13_12";
        private const string RugC = "11_14";
        private const string Desk = "20_6";
        private const string Chair = "21_3";
        private const string Fireplace = "54_7";
        private const string Window = "46_2";
        private const string CandleTall = "20_7";
        private const string Corkboard = "24_7";   // a framed MIRROR, despite the name
        private const string Papers = "31_2";      // the birthday card
        // Rendered and looked at, not guessed. 27_0 is a chest of drawers - it
        // was called Crate and used as "the lidless jigsaw box" for weeks, and
        // the name was the only evidence anyone had for what it was.
        private const string Drawers = "27_0";     // a chest of drawers
        private const string OpenBox = "22_0";     // a box with no lid on it
        private const string NoticeBoard = "30_1"; // a board with papers pinned to it
        // Drawn as ground, not as a thing standing on it. A clue placed with
        // one of these is laid flat (see GroundTiles below), because a
        // bootprint seen edge-on is a brown slab hovering in the air.
        private const string Earth      = "9_7";   // a patch of loose earth
        private const string EarthScuff = "5_7";   // the same earth, disturbed
        private const string LatchDoor  = "46_7";  // a double door, latches showing
        private const string ToolRail   = "31_3";  // tools hanging from a wall rail

        // Backstage fittings. Picked by eye off a labelled contact sheet of the
        // Kenney grid rather than guessed: a wrong index here is a silently
        // wrong object in the room, which is the kind of thing nobody notices
        // until a screenshot looks odd for reasons they cannot name.
        private const string CurtainArch = "54_4";  // draped stage curtain
        private const string Drape = "49_2";        // hanging cloth
        private const string TallMirror = "25_8";   // full-length dressing mirror
        private const string Candelabra = "21_8";
        private const string WallTorch = "18_7";
        private const string Sack = "26_2";

        // Drill hall
        private const string Banner = "49_0";

        // Greenhouse
        private const string Planter = "19_10";     // long green trough
        private const string PottedTree = "18_11";  // dark conifer
        private const string Bush = "28_11";
        private const string FlowersWarm = "29_9";
        private const string FlowersCool = "30_9";
        private const string FlowersPale = "31_9";
        private const string FruitTree = "23_10";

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
        private const string BookGreen  = "48_15";
        private const string BookBlue   = "49_15";
        private const string BooksOpen  = "50_15";  // open, face up
        private const string Chest      = "14_7";
        private const string Anvil      = "15_0";
        private const string Shelf      = "41_14";  // short wall shelf, full
        private const string WallRack   = "46_13";  // the same shelf, empty
        private const string Thistle    = "15_5";

        // Quirky by intention. A room is made personal by the things nobody
        // would have bothered to put in it: the clock somebody wound, the pen
        // somebody left open, the letter somebody never finished.
        private const string Inkwell    = "45_15";  // quill still standing in it
        private const string SealedNote = "42_15";  // wax still on the corner
        private const string Scroll     = "44_15";
        private const string CuckooClock = "26_8";
        private const string Candlestand = "19_8";  // five-armed, unlit
        private const string RoundMirror = "24_8";
        private const string BottleShelf = "29_2";  // shelf with bottles on top

        // For Aha's lecture room. Read off a contact sheet, as always.
        private const string Blackboard  = "29_10"; // green chalkboard, framed
        private const string TallWindow  = "47_3";  // tall multi-pane, cold glass
        private const string RoundWindow = "46_1";  // porthole, cold glass
        private const string BannerCool  = "51_3";

        // Small clutter. The point of these is that nobody looks at them
        // directly: they are the difference between a room and a set.
        private const string TableBottle = "12_5";   // bottle on a side table
        private const string TablePlate  = "11_4";   // plate, half eaten
        private const string TablePapers = "11_6";   // papers left out
        private const string SmallCrate  = "13_7";
        private const string Brazier     = "15_8";   // standing fire bowl
        private const string DeadTwig    = "14_5";   // broom-ish; reads as swept-up
        // Was 10_4, a table drawn side-on. Billboarded upright and viewed from
        // this camera angle it showed its top surface edge-on and read as a
        // plank lying on the floor, in all three rooms that used it. The chair
        // tile has a tall back, so it still reads as furniture at this angle.
        private const string Bench       = "21_3";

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
                ["bootprint"] = (EarthScuff, new Vector3(2.6f, 0.03f, 1.8f)),
                ["soil"] = (Earth, new Vector3(8f, 0.03f, 6.8f)),
                ["apron_string"] = (Papers, new Vector3(4.2f, 1.4f, 4.5f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Clue",
                    VoiceClip = "voice_clue",
                    VoicePitch = 1f,
                    SheetPath = "Assets/_Project/Art/Characters/clue_walk.png",
                    Position = new Vector3(3f, 0.5f, 4.6f),
                    GivesClueId = "testimony_window"
                },
                new NpcSpec
                {
                    Name = "Clue-ette",
                    VoiceClip = "voice_clue_ette",
                    VoicePitch = 1.04f,
                    SheetPath = "Assets/_Project/Art/Characters/clue_ette_walk.png",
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
                ["back_latch"] = (LatchDoor, new Vector3(6f, 1.45f, 7.48f)),
                ["glove_fibre"] = (Papers, new Vector3(8.4f, 1.4f, 5.4f)),
                ["scuffs"] = (EarthScuff, new Vector3(2.6f, 0.03f, 2.2f)),
                ["ticket_stub"] = (Papers, new Vector3(4.6f, 1.4f, 4.5f))
            },
            Npcs = new[]
            {
                new NpcSpec
                {
                    Name = "Madame Misdirection",
                    VoiceClip = "voice_misdirection",
                    VoicePitch = 1f,
                    SheetPath = "Assets/_Project/Art/Characters/misdirection_walk.png",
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
                    SheetPath = "Assets/_Project/Art/Characters/misdirection_walk.png",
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
                ["empty_tray"] = (SmallCrate, new Vector3(3.4f, 1.4f, 5.6f)),
                ["welded_box"] = (Chest, new Vector3(6.6f, 1.4f, 5.6f)),
                ["logbook"] = (BooksOpen, new Vector3(4.6f, 1.4f, 5.2f)),
                ["bench_note"] = (SealedNote, new Vector3(5.6f, 1.4f, 5.2f)),
                ["tool_rack"] = (ToolRail, new Vector3(2.6f, 1.45f, 7.48f)),
                ["shavings"] = (Papers, new Vector3(2.2f, 0.5f, 2.6f))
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
                    SheetPath = "Assets/_Project/Art/Characters/dial_walk.png",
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
                    SheetPath = "Assets/_Project/Art/Characters/aha_walk.png",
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
            AudioKit.Build("music_case");

            BuildRoom(root.transform, Case06.Room);
            BuildLighting(root.transform, Case06.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            player = BuildPlayer(root.transform);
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
            AudioKit.Build("music_title");

            BuildRoom(root.transform, spec.Room);
            BuildLighting(root.transform, spec.Room);
            BuildDust(root.transform);
            BuildCollision(root.transform);
            player = BuildPlayer(root.transform);

            // Built directly rather than through BuildNpcs, which logs an
            // error when nobody asks the question. Here nobody should.
            partner = BuildNpc(root.transform, spec.Npcs[0], null, spec.Label);

            // Ollie and Rufus, by the fire. Built after the partner and never
            // marked as asking anything: the ending is keyed to the partner
            // specifically, so these two can be talked to without starting it.
            for (int i = 1; i < spec.Npcs.Length; i++)
                BuildNpc(root.transform, spec.Npcs[i], null, spec.Label);

            AttachFollow(BuildCamera(root.transform, spec), player);
            return root;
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
                SheetPath = "Assets/_Project/Art/Characters/partner_walk.png",

                // At the end of the table, not behind it. See the Home room's
                // table comment: the straight walk from the door has to
                // arrive at him, not at a solid prop.
                Position = new Vector3(5.6f, 0.5f, 4.6f),
                Asks = false
            },
            new NpcSpec
            {
                Name = "Ollie",
                ExamineVerb = "Say hello to",
                VoiceClip = "voice_clue",
                VoicePitch = 1.35f,
                SheetPath = "Assets/_Project/Art/Characters/ollie_walk.png",
                Position = new Vector3(8.4f, 0.5f, 5.2f),
                Asks = false
            },
            new NpcSpec
            {
                Name = "Rufus",
                ExamineVerb = "Say hello to",
                VoiceClip = "voice_clue",
                VoicePitch = 1.18f,
                SheetPath = "Assets/_Project/Art/Characters/rufus_walk.png",
                Position = new Vector3(8.9f, 0.5f, 4.2f),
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
            ScenePath = "Assets/_Project/Scenes/Prologue.unity",
            ProfilePath = "Assets/_Project/Scenes/Prologue_PostProcess.asset",
            Room = Home,
            Placements = new Dictionary<string, (string, Vector3)>(),
            Npcs = HomeCast
        };

        private static readonly CaseScene HomeScene = new CaseScene
        {
            Label = "Home",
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
            BuildPlayer(root.transform);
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
            AudioKit.Build("music_case");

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
        /// The Captain's drill hall, for Case 2 (The Rules).
        ///
        /// The room argues the case's point before a word is spoken. Case 2 is
        /// about constraints, so this room is the only one where everything is
        /// symmetrical and square on the grid: banners in matched pairs, crates
        /// at equal distances in all four corners, no clutter anywhere. It is
        /// the exact opposite of backstage, where nothing lines up, and the
        /// contrast is the point - you should feel the difference between a
        /// room that obeys rules and a room that does not.
        ///
        /// Cold, high and evenly lit. No hearth, no candles, nothing cosy:
        /// drill halls are not for sitting in.
        /// </summary>
        private static RoomStyle _drillHall;
        private static RoomStyle DrillHall => _drillHall ??= new RoomStyle
        {
            Name = "the drill hall",
            FloorSprite = FloorStone,
            FloorTint = new Color(0.82f, 0.83f, 0.86f),   // barely tinted; the tile is already stone
            WallTint  = new Color(0.40f, 0.41f, 0.46f),
            TrimTint  = new Color(0.48f, 0.49f, 0.54f),

            // Brighter and flatter than anywhere else. A drill hall has no
            // corners to hide in, which is itself a kind of statement.
            AmbientSky     = new Color(0.34f, 0.37f, 0.46f),
            AmbientEquator = new Color(0.28f, 0.29f, 0.35f),
            AmbientGround  = new Color(0.20f, 0.20f, 0.24f),
            FogColor = new Color(0.10f, 0.11f, 0.15f),
            FogStart = 14f, FogEnd = 30f,

            KeyColor = new Color(0.78f, 0.82f, 0.95f),
            KeyIntensity = 0.85f,
            KeyEuler = new Vector3(66f, -8f, 0f),   // near overhead, little drama
            KeyShadowStrength = 0.55f,

            Lamps = new[]
            {
                // A matched pair of high windows, because of course they are a
                // matched pair.
                new Lamp { Name = "Light_HighWindow_L", Pos = new Vector3(2.5f, 2.1f, RoomDepth - 1f),
                           Color = new Color(0.80f, 0.86f, 1f), Intensity = 7f, Range = 9f,
                           Shadows = true, Mood = LightMood.Mood.Daylight },
                new Lamp { Name = "Light_HighWindow_R", Pos = new Vector3(7.5f, 2.1f, RoomDepth - 1f),
                           Color = new Color(0.80f, 0.86f, 1f), Intensity = 7f, Range = 9f,
                           Mood = LightMood.Mood.Daylight },
                new Lamp { Name = "Light_Hall_Front", Pos = new Vector3(5f, 3.4f, 1.5f),
                           Color = new Color(0.84f, 0.88f, 1f), Intensity = 6f, Range = 9f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                PlaceUpright(room, Window, 2.5f, backZ - 0.01f, 1, "HighWindowL");
                PlaceUpright(room, Window, 7.5f, backZ - 0.01f, 1, "HighWindowR");

                // Matched banners. Mirrored about the room's centre line.
                PlaceUpright(room, Banner, 0.6f, backZ - 0.01f, 2, "BannerL");
                PlaceUpright(room, Banner, 9.4f, backZ - 0.01f, 2, "BannerR");

                // Crates at equal distances in all four corners. A sloppy
                // stack here would undercut the whole room.
                PlaceUpright(room, Drawers, 0.6f, 0.6f, 0, "Crate_FL");
                PlaceUpright(room, Drawers, 9.4f, 0.6f, 0, "Crate_FR");
                PlaceUpright(room, Drawers, 0.6f, 6.6f, 0, "Crate_BL");
                PlaceUpright(room, Drawers, 9.4f, 6.6f, 0, "Crate_BR");

                // "Lived in" here cannot mean mess, or the room stops making
                // its argument. It means USED - and used things in a drill
                // hall come in matched pairs, placed where a quartermaster
                // would put them. Everything below is mirrored about x = 4.5.
                PlaceUpright(room, Brazier, 1.6f, 5.4f, 0, "Brazier_L");
                PlaceUpright(room, Brazier, 8.4f, 5.4f, 0, "Brazier_R");
                PlaceUpright(room, Bench, 1.6f, 3.4f, 0, "Bench_L");
                PlaceUpright(room, Bench, 8.4f, 3.4f, 0, "Bench_R");
                PlaceUpright(room, SmallCrate, 2.6f, 6.6f, 0, "Kit_L");
                PlaceUpright(room, SmallCrate, 7.4f, 6.6f, 0, "Kit_R");

                // The joke of this room is that it is funny on purpose: the
                // Captain has an anvil placed exactly on the centre line,
                // because a thing that heavy could not possibly be permitted
                // to sit off-centre. Everything else arrives in pairs.
                PlaceUpright(room, Anvil, 4.5f, 6.5f, 0, "Anvil_dead_centre");
                PlaceUpright(room, Sack, 2.6f, 0.7f, 0, "Sandbag_L");
                PlaceUpright(room, Sack, 6.4f, 0.7f, 0, "Sandbag_R");
                PlaceUpright(room, WallRack, 0.5f, 4.4f, 1, "Rack_L");
                PlaceUpright(room, WallRack, 9.5f, 4.4f, 1, "Rack_R");
            }
        };

        /// <summary>
        /// The greenhouse, for Case 3 (The Clues).
        ///
        /// Case 3's evidence has been describing this room all along and
        /// nobody built it: soil, a bootprint, an apron string. Those are
        /// gardener's clues, and they make far more sense among potting
        /// benches than on a study carpet.
        ///
        /// It is also the only daylit room in the game, which gives the middle
        /// of the sequence somewhere to breathe before Case 4 goes dark. Light
        /// comes from above through glass, green-tinged from bouncing off
        /// leaves - the one room where the bounce colour does real work.
        /// </summary>
        private static RoomStyle _greenhouse;
        private static RoomStyle Greenhouse => _greenhouse ??= new RoomStyle
        {
            Name = "the greenhouse",
            FloorSprite = FloorPale,
            FloorTint = new Color(0.86f, 0.88f, 0.80f),   // pale flagstone, a touch green
            WallTint  = new Color(0.52f, 0.58f, 0.56f),   // glass and pale frame
            TrimTint  = new Color(0.62f, 0.68f, 0.66f),

            // Bright, and green from below: light bouncing off a room full of
            // leaves is the thing that makes a greenhouse feel like one.
            AmbientSky     = new Color(0.44f, 0.50f, 0.54f),
            AmbientEquator = new Color(0.32f, 0.38f, 0.34f),
            AmbientGround  = new Color(0.20f, 0.26f, 0.20f),
            FogColor = new Color(0.16f, 0.21f, 0.20f),
            FogStart = 15f, FogEnd = 32f,

            KeyColor = new Color(1f, 0.97f, 0.86f),
            KeyIntensity = 1.05f,
            KeyEuler = new Vector3(72f, -18f, 0f),   // sun almost overhead
            KeyShadowStrength = 0.5f,                // soft, diffused by glass

            Lamps = new[]
            {
                new Lamp { Name = "Light_Glass_Back", Pos = new Vector3(5f, 3.6f, RoomDepth - 1.2f),
                           Color = new Color(1f, 0.98f, 0.88f), Intensity = 8f, Range = 11f,
                           Shadows = true, Mood = LightMood.Mood.Daylight },
                new Lamp { Name = "Light_Glass_Front", Pos = new Vector3(5f, 3.4f, 1.8f),
                           Color = new Color(0.94f, 0.98f, 0.92f), Intensity = 6f, Range = 10f,
                           Mood = LightMood.Mood.Daylight },
                // A green uplight among the planters, so the leaves feel like
                // they are throwing colour around rather than just being green.
                // Foliage bounce. At 2.4 over 4.5 units this was a bright
                // green blob on the floor rather than light coming off leaves.
                // Bounce is weak and broad by nature: a third the strength
                // over nearly twice the radius reads as the room being green
                // rather than as a lamp someone left on.
                new Lamp { Name = "Light_Foliage", Pos = new Vector3(8.6f, 1.1f, 6f),
                           Color = new Color(0.62f, 0.88f, 0.60f), Intensity = 0.9f, Range = 7.5f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                PlaceUpright(room, Window, 3f, backZ - 0.01f, 1, "GlassBackL");
                PlaceUpright(room, Window, 6f, backZ - 0.01f, 1, "GlassBackR");

                // Potting benches down the right side, clear of the clue at
                // (8.0, 2.4, 7.48) and Clue's spot at (8.6, 0.5, 3.2).
                PlaceUpright(room, Planter, 9.7f, 6.6f, 0, "Planter_a");
                PlaceUpright(room, Planter, 9.7f, 5.2f, 0, "Planter_b");
                PlaceUpright(room, Planter, 0.5f, 6.2f, 0, "Planter_c");
                PlaceUpright(room, Planter, 0.5f, 5.2f, 0, "Planter_d");

                PlaceUpright(room, PottedTree, 1.1f, 7.0f, 0, "Tree_a");
                PlaceUpright(room, FruitTree, 8.3f, 7.2f, 0, "Tree_b");

                PlaceUpright(room, Bush, 0.6f, 1.2f, 0, "Bush_a");
                PlaceUpright(room, Bush, 10.1f, 1.4f, 0, "Bush_b");

                PlaceUpright(room, FlowersWarm, 1.6f, 5.9f, 0, "Flowers_a");
                PlaceUpright(room, FlowersCool, 10.2f, 7.4f, 0, "Flowers_b");
                PlaceUpright(room, FlowersPale, 0.9f, 2.4f, 0, "Flowers_c");

                // Somebody gardens here: a bench mid-job, a pot put down and
                // not picked up, swept cuttings in the corner. Clear of the
                // clues at (2.6,1.8) and (4.2,4.5) and of both Clues' spots.
                PlaceUpright(room, TablePapers, 6.6f, 6.8f, 0, "PottingBench");
                PlaceUpright(room, SmallCrate, 5.9f, 6.3f, 0, "SeedBox");
                PlaceUpright(room, DeadTwig, 0.6f, 4.0f, 0, "Cuttings");
                PlaceUpright(room, Bush, 9.5f, 2.6f, 0, "Bush_c");
                PlaceUpright(room, FlowersWarm, 10.2f, 4.0f, 0, "Flowers_d");

                // Somebody is losing to this greenhouse. A barrel catching
                // drips, a chest of bulbs nobody got round to planting, and a
                // bush that has decided the path is also the bed.
                PlaceUpright(room, Sack, 3.0f, 6.9f, 0, "SoilSack");
                PlaceUpright(room, BottleShelf, 9.5f, 4.4f, 1, "FeedShelf");
                PlaceUpright(room, Chest, 7.4f, 6.3f, 0, "BulbChest");
                PlaceUpright(room, Bush, 5.2f, 6.9f, 0, "Bush_escaped");
                PlaceUpright(room, Thistle, 2.0f, 6.9f, 0, "Thistle_dried");
            }
        };

        /// <summary>
        /// Backstage, for Case 4. The case has always been set here - a foyer
        /// ticket stub, an usher who never came back, scuffs in the dust behind
        /// the case, a latch reachable only from backstage - and until now it
        /// rendered in a cosy study with a fireplace.
        ///
        /// The look is the opposite of the study on purpose. Backstage is not
        /// cosy: it is a dark working space immediately behind somewhere
        /// glamorous. So the room is nearly black, the warm light comes from
        /// offstage rather than from anything in the room, and the only local
        /// light is a hard work lamp and a dressing mirror's candles. Clutter
        /// is crates and trunks, not armchairs.
        ///
        /// The dressing mirror earns its place twice: it dresses the room, and
        /// it is where Madame's reflection tells you she planted the stub.
        /// Until now she spoke from a mirror that was not there.
        /// </summary>
        private static RoomStyle _backstage;
        private static RoomStyle Backstage => _backstage ??= new RoomStyle
        {
            Name = "backstage",
            FloorTint = new Color(0.40f, 0.34f, 0.30f),   // scuffed boards
            WallTint  = new Color(0.17f, 0.16f, 0.20f),   // flats, nearly black
            TrimTint  = new Color(0.22f, 0.20f, 0.24f),

            // Colder and darker than the study, and the ground bounce is almost
            // nothing: there is no carpet back here to throw light around.
            AmbientSky     = new Color(0.19f, 0.20f, 0.28f),
            AmbientEquator = new Color(0.15f, 0.15f, 0.20f),
            AmbientGround  = new Color(0.10f, 0.09f, 0.11f),
            FogColor = new Color(0.04f, 0.04f, 0.06f),
            FogStart = 8f, FogEnd = 21f,

            KeyColor = new Color(0.36f, 0.42f, 0.62f),
            KeyIntensity = 0.22f,
            KeyEuler = new Vector3(58f, 22f, 0f),
            KeyShadowStrength = 0.92f,   // harder shadows than the study

            Lamps = new[]
            {
                // The stage, offstage left. Warm, bright, and the reason the
                // room has any glamour at all - it is spill, not illumination.
                new Lamp { Name = "Light_Stage", Pos = new Vector3(0.4f, 2.2f, 3.2f),
                           Color = new Color(1f, 0.78f, 0.42f), Intensity = 16f, Range = 13f,
                           Shadows = true, Mood = LightMood.Mood.Daylight },

                // A bare work lamp. Cold, unflattering, the light people
                // actually work by back here.
                new Lamp { Name = "Light_Work", Pos = new Vector3(8.6f, 2.6f, 6.4f),
                           Color = new Color(0.86f, 0.90f, 1f), Intensity = 9f, Range = 9f,
                           Shadows = true },

                // The dressing mirror's candles, where Madame holds court.
                new Lamp { Name = "Light_Mirror", Pos = new Vector3(3.2f, 1.3f, 5.4f),
                           Color = new Color(1f, 0.80f, 0.52f), Intensity = 4.5f, Range = 5f,
                           Mood = LightMood.Mood.Candle },

                // The near half of the room had no source at all, so the player
                // crossed a black band to reach anything. A second rigged lamp,
                // dimmer and further forward, without shadows so it does not
                // fight the work lamp's.
                new Lamp { Name = "Light_Work_Front", Pos = new Vector3(5.5f, 2.8f, 1.2f),
                           Color = new Color(0.80f, 0.84f, 0.96f), Intensity = 6f, Range = 8f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                // The back of the stage flats, hung across the rear wall.
                PlaceUpright(room, CurtainArch, 1.5f, backZ - 0.01f, 1, "StageCurtainL");
                PlaceUpright(room, CurtainArch, 1.5f, backZ - 0.01f, 2, "StageCurtainL_upper");
                PlaceUpright(room, Drape, 5f, backZ - 0.01f, 2, "DrapeC");
                PlaceUpright(room, Drape, 7f, backZ - 0.01f, 2, "DrapeR");

                // Madame's dressing mirror, full length, against the back wall.
                PlaceUpright(room, TallMirror, 3.2f, 5.9f, 0, "DressingMirror");
                PlaceUpright(room, Candelabra, 4.1f, 5.7f, 0, "MirrorCandles");

                // Crates and trunks: the clutter of a working space. Deliberately
                // off the grid and at mixed heights - a tidy row of boxes reads
                // as a shop display, a leaning stack reads as somewhere people
                // dump things between shows.
                PlaceUpright(room, Drawers, 8.7f, 6.4f, 0, "Crate_a");
                PlaceUpright(room, Drawers, 8.2f, 6.9f, 0, "Crate_b");
                PlaceUpright(room, Drawers, 8.75f, 6.5f, 1, "Crate_c");
                PlaceUpright(room, Drawers, 1.4f, 1.1f, 0, "Crate_d");
                PlaceUpright(room, Sack, 3.4f, 0.9f, 0, "Sack_a");
                PlaceUpright(room, Sack, 9.3f, 2.1f, 0, "Sack_b");

                // A wall torch by the stage door, because a corridor off a
                // stage always has one and it gives the right wall something.
                PlaceUpright(room, WallTorch, 10f, 4.4f, 1, "StageDoorTorch");

                // Backstage was the emptiest room in the game, which is the
                // wrong note: the space behind a stage is where everything
                // gets dumped between scenes. Clear of the four clues and both
                // Madames.
                PlaceUpright(room, TableBottle, 2.2f, 6.6f, 0, "DressingTable");
                PlaceUpright(room, TablePapers, 1.2f, 4.6f, 0, "CueSheets");
                PlaceUpright(room, SmallCrate, 0.6f, 3.2f, 0, "PropBox_a");
                PlaceUpright(room, SmallCrate, 7.2f, 6.9f, 0, "PropBox_b");
                PlaceUpright(room, Bench, 9.6f, 3.4f, 0, "WaitingBench");
                PlaceUpright(room, DeadTwig, 10.1f, 6.2f, 0, "Broom");
                PlaceUpright(room, Sack, 6.6f, 1.3f, 0, "Sack_c");
                PlaceUpright(room, Drawers, 0.8f, 6.1f, 0, "Crate_e");

                // A theatre's junk is more interesting than a house's: a
                // costume trunk left open, an anvil that is almost certainly a
                // painted prop, and a barrel that has been three different
                // things across three different productions.
                PlaceUpright(room, Chest, 5.6f, 6.4f, 0, "CostumeTrunk");
                PlaceUpright(room, Anvil, 9.4f, 1.1f, 0, "PropAnvil");
                PlaceUpright(room, Drawers, 1.6f, 2.7f, 0, "PropCrate");
                PlaceUpright(room, BookRed, 1.1f, 6.9f, 0, "PromptBook");
                PlaceUpright(room, Scroll, 4.2f, 1.6f, 0, "RolledScript");
                PlaceUpright(room, RoundMirror, 0.5f, 4.4f, 1, "GreenRoomMirror");
                PlaceUpright(room, Candlestand, 6.3f, 4.4f, 0, "Candlestand");
            }
        };

        /// <summary>
        /// Dial's workshop, for Case 5 (The Difficulty Curve).
        ///
        /// The first room designed for the diorama system rather than retrofitted
        /// into it, and the only one where the case is played in three rounds, so
        /// the player stands here far longer than anywhere else. That changes what
        /// the room has to do: it is not a backdrop for one conversation, it is
        /// somewhere to be for twenty minutes.
        ///
        /// It argues the case's point the way the others do. Case 5 is about a
        /// curve - each step needing the last - so this is a room full of
        /// mechanisms, every one of them a thing that only works in an order.
        /// Gauges on the wall, a bench of parts, a brazier for the brass. It is
        /// also the warmest room in the game after the study, because Dial is
        /// precise rather than cold and the room should say so before he does.
        /// </summary>
        /// <summary>
        /// Professor Aha's lecture room, for Case 6 (The Aha!).
        ///
        /// The last room, and the only cold one. Every other room in the game
        /// has a fire in it somewhere - a hearth, a brazier, footlights, a
        /// stove - because every other room is somewhere the detective is
        /// welcome. This one has a window and a single candle, and that is the
        /// point: it is where you take a thing you have made to find out
        /// whether it holds. You do not check your work by firelight.
        ///
        /// It is also the only room that is *about* the player rather than
        /// about a suspect. The benches face the board, and in Case 6 the
        /// player is the one standing at the front.
        /// </summary>
        private static RoomStyle _lecture;
        private static RoomStyle Lecture => _lecture ??= new RoomStyle
        {
            Name = "the lecture room",
            FloorSprite = FloorPale,
            FloorTint = new Color(0.50f, 0.52f, 0.58f),   // scrubbed, institutional
            WallTint  = new Color(0.17f, 0.19f, 0.26f),
            TrimTint  = new Color(0.26f, 0.28f, 0.34f),

            // Brighter than any other room, and colder than all of them.
            //
            // The first pass read "cold" as "dim" and made the near half of
            // the floor almost black, which is wrong twice: the player walks
            // in through it, and a room for checking your work should be the
            // best-lit in the game. Cold and dark is a cellar. Cold and CLEAR
            // is a place where nothing can hide, and that is the one this
            // room is - the only room where the detective is being examined
            // rather than examining.
            AmbientSky     = new Color(0.30f, 0.35f, 0.47f),
            AmbientEquator = new Color(0.23f, 0.26f, 0.33f),
            AmbientGround  = new Color(0.14f, 0.15f, 0.19f),
            FogColor = new Color(0.05f, 0.06f, 0.10f),
            FogStart = 12f, FogEnd = 26f,

            KeyColor = new Color(0.50f, 0.58f, 0.80f),
            KeyIntensity = 0.26f,
            KeyEuler = new Vector3(58f, -18f, 0f),
            KeyShadowStrength = 0.9f,

            Lamps = new[]
            {
                // The window does nearly all the work here, which no other room
                // allows. Cold, high and steady - the Daylight mood barely
                // moves, so the room feels still rather than alive. That is the
                // difference between somewhere you live and somewhere you think.
                new Lamp { Name = "Light_Window", Pos = new Vector3(1.9f, 2.4f, 6.4f),
                           Color = new Color(0.64f, 0.75f, 1f), Intensity = 19f, Range = 17f,
                           Shadows = true, Mood = LightMood.Mood.Daylight },

                // One candle on the lectern. The only warm thing in the room,
                // and it should read as outnumbered.
                new Lamp { Name = "Light_Candle", Pos = new Vector3(6.2f, 1.2f, 5.5f),
                           Color = new Color(1f, 0.70f, 0.40f), Intensity = 4.5f, Range = 5f,
                           Shadows = true, Mood = LightMood.Mood.Candle },

                new Lamp { Name = "Light_Front", Pos = new Vector3(5f, 2.8f, 1.2f),
                           Color = new Color(0.58f, 0.64f, 0.80f), Intensity = 8f, Range = 11f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                // A board four tiles wide, which is the biggest single object in
                // any room in the game. It should dominate: it is what everyone
                // in here is looking at.
                for (int i = 0; i < 4; i++)
                    PlaceUpright(room, Blackboard, 3.5f + i, backZ - 0.01f, 1.55f, $"Board_{i}");

                PlaceUpright(room, TallWindow, 1.5f, backZ - 0.01f, 1, "Window");
                PlaceUpright(room, RoundWindow, 9.4f, backZ - 0.01f, 2, "Porthole");
                PlaceUpright(room, BannerCool, 2.6f, backZ - 0.01f, 2.1f, "Banner_L");
                PlaceUpright(room, BannerCool, 8.2f, backZ - 0.01f, 2.1f, "Banner_R");

                // The lectern, and the one candle.
                PlaceUpright(room, Desk, 5f, 5.8f, 0, "Lectern");
                PlaceUpright(room, Candlestand, 6.3f, 5.8f, 0, "Candle");
                PlaceUpright(room, BooksOpen, 4.6f, 5.8f, 1, "OpenBook");
                PlaceUpright(room, Scroll, 5.5f, 5.8f, 1, "Notes");

                // Two rows of benches facing the board. Nothing else in the game
                // is arranged in a grid, which is the room saying what it is
                // before anybody speaks.
                for (int i = 0; i < 4; i++)
                {
                    PlaceUpright(room, Bench, 2.5f + i * 1.6f, 3.7f, 0, $"Bench_back_{i}");
                    PlaceUpright(room, Bench, 2.5f + i * 1.6f, 2.1f, 0, $"Bench_front_{i}");
                }

                // The edges: where the reading lives.
                PlaceUpright(room, Shelf, 0.5f, 4.4f, 1, "Shelf_L");
                PlaceUpright(room, Shelf, 9.5f, 4.4f, 1, "Shelf_R");
                PlaceUpright(room, Drawers, 0.7f, 6.5f, 0, "PaperCrate");
                PlaceUpright(room, Chest, 9.8f, 6.3f, 0, "SlideChest");
                PlaceUpright(room, BookBlue, 0.8f, 1.3f, 0, "DroppedBook");
                PlaceUpright(room, Papers, 9.7f, 1.4f, 0, "SweptPapers");
            }
        };

        private static RoomStyle _workshop;
        private static RoomStyle Workshop => _workshop ??= new RoomStyle
        {
            Name = "the workshop",
            FloorSprite = FloorStone,
            FloorTint = new Color(0.46f, 0.42f, 0.38f),   // warm grey flags
            WallTint  = new Color(0.20f, 0.21f, 0.26f),
            TrimTint  = new Color(0.30f, 0.26f, 0.22f),   // brass-ish trim

            AmbientSky     = new Color(0.22f, 0.23f, 0.30f),
            AmbientEquator = new Color(0.20f, 0.19f, 0.21f),
            AmbientGround  = new Color(0.14f, 0.12f, 0.11f),
            FogColor = new Color(0.05f, 0.05f, 0.07f),
            FogStart = 9f, FogEnd = 22f,

            KeyColor = new Color(0.44f, 0.48f, 0.64f),
            KeyIntensity = 0.24f,
            KeyEuler = new Vector3(54f, -28f, 0f),
            KeyShadowStrength = 0.86f,

            Lamps = new[]
            {
                // The bench lamp. Hard, white and close: this is the light the
                // work is actually done by, and it is the brightest thing in the
                // room by a long way because that is how a workbench looks.
                new Lamp { Name = "Light_Bench", Pos = new Vector3(5f, 2.3f, 5.4f),
                           Color = new Color(0.92f, 0.95f, 1f), Intensity = 13f, Range = 9f,
                           Shadows = true },

                // The brazier he heats brass over. Warm, alive, and the reason
                // the room reads as somebody's rather than a laboratory.
                new Lamp { Name = "Light_Brazier", Pos = new Vector3(9.2f, 1.1f, 6.2f),
                           Color = new Color(1f, 0.64f, 0.30f), Intensity = 7f, Range = 8f,
                           Shadows = true, Mood = LightMood.Mood.Fire },

                // Daylight through the one window, cool against all that brass.
                new Lamp { Name = "Light_Window", Pos = new Vector3(1.8f, 1.7f, 6.6f),
                           Color = new Color(0.68f, 0.78f, 1f), Intensity = 5f, Range = 8f,
                           Mood = LightMood.Mood.Daylight },

                // The near half again. Without this the player walks in through a
                // black band, which every room here has needed and none of them
                // wants to be reminded of.
                new Lamp { Name = "Light_Front", Pos = new Vector3(5f, 2.6f, 1.4f),
                           Color = new Color(0.86f, 0.84f, 0.88f), Intensity = 5.5f, Range = 8f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                PlaceUpright(room, Window, 1.8f, backZ - 0.01f, 1, "Window");

                // A wall of clocks, hung at slightly different heights so it
                // reads as a collection somebody added to rather than a row
                // somebody aligned. For a man whose job is calibration this is
                // the most characterising thing the room can own: a clock is the
                // one object in the set that is a mechanism AND gives a reading.
                //
                // This was two round mirrors and one clock, on the reasoning that
                // the round mirror is the only circular face in the tileset and
                // would read as a gauge at this size. Seen in the running game it
                // did not: it reads as an oval mirror with a diagonal shine on
                // it, because that is what it is, and a workshop wall hung with
                // two mirrors reads as a dressing room. Tiles do not become other
                // things by being put somewhere suggestive.
                PlaceUpright(room, CuckooClock, 3.4f, backZ - 0.01f, 2.05f, "Clock_a");
                PlaceUpright(room, CuckooClock, 5.2f, backZ - 0.01f, 1.85f, "Clock_b");
                PlaceUpright(room, CuckooClock, 7.6f, backZ - 0.01f, 2.1f, "Clock_c");

                // One mirror, kept and given its real job: a bench mirror for
                // seeing the back of a mechanism without taking it apart is a
                // tool, not decoration. Off the clock wall so it reads as one.
                PlaceUpright(room, RoundMirror, 10.2f, 4.4f, 1, "InspectionMirror");

                // The bench, running across the middle of the room. The clues of
                // round one sit on it, so nothing else may.
                PlaceUpright(room, Desk, 5f, 5.6f, 0, "Bench");
                PlaceUpright(room, Chair, 5f, 4.2f, 0, "Stool_centre");
                PlaceUpright(room, Bench, 2.2f, 3.6f, 0, "Stool_left");
                PlaceUpright(room, Bench, 7.8f, 3.6f, 0, "Stool_right");

                // The hot end. Brass is worked here, which is the reason there
                // are brass shavings under a stool for the player to find.
                PlaceUpright(room, Brazier, 9.2f, 6.2f, 0, "Brazier");
                PlaceUpright(room, Anvil, 8.4f, 4.8f, 0, "Anvil");
                PlaceUpright(room, SmallCrate, 9.8f, 3.4f, 0, "Offcuts");

                // Stock and storage down the cold side.
                PlaceUpright(room, WallRack, 0.5f, 4.4f, 1, "ToolShelf");
                PlaceUpright(room, BottleShelf, 0.5f, 2.6f, 1, "OilShelf");
                PlaceUpright(room, Drawers, 0.7f, 6.4f, 0, "StockCrate");
                PlaceUpright(room, Chest, 1.9f, 1.4f, 0, "PartsChest");

                // The things that make it his. A gauge-maker keeps notes, and a
                // man who calibrates for a living owns more than one timepiece.
                PlaceUpright(room, Inkwell, 4.2f, 5.6f, 1, "Inkwell");
                PlaceUpright(room, Scroll, 7.0f, 6.6f, 0, "RolledPlans");
                PlaceUpright(room, BookBlue, 8.8f, 1.2f, 0, "Manual");
                PlaceUpright(room, Candlestand, 3.2f, 1.2f, 0, "Candlestand");
                PlaceUpright(room, Thistle, 10.1f, 5.4f, 0, "DriedSprig");
            }
        };

        /// <summary>
        /// Home, for the ending.
        ///
        /// Every other room in this game is somewhere the detective went to
        /// find something out. This is the one he comes back to, and the
        /// whole style is built on one difference: it is the only room with
        /// no cold light in it at all.
        ///
        /// Every case room has a window lamp - the drill hall is lit by them,
        /// the lecture room is almost nothing else. Daylight is the game's
        /// colour for being out in the world and on the clock. Taking it out
        /// entirely is what makes this read as evening and as over, without a
        /// line of dialogue doing that work.
        ///
        /// It is also the only room arranged for two people. The study has a
        /// desk and one chair; this has a table and two, and both are pulled
        /// out. That is the whole argument of the ending stated in furniture
        /// before anybody speaks: the detective spent six rooms learning what
        /// a puzzle is made of, and the answer involves somebody else.
        /// </summary>
        private static RoomStyle _home;
        private static RoomStyle Home => _home ??= new RoomStyle
        {
            Name = "home",

            // Warmer and lighter than the study, which is the same wood. The
            // study is a warm room photographed at midnight; this one has the
            // fire properly going.
            FloorTint = new Color(0.86f, 0.70f, 0.53f),
            WallTint  = new Color(0.40f, 0.33f, 0.33f),
            TrimTint  = new Color(0.58f, 0.46f, 0.38f),

            AmbientSky     = new Color(0.26f, 0.21f, 0.21f),
            AmbientEquator = new Color(0.22f, 0.17f, 0.16f),
            AmbientGround  = new Color(0.15f, 0.11f, 0.10f),

            // Warm fog, close in. The far corners go soft rather than black,
            // so the room reads as small and held rather than as a lit patch
            // in a dark building - which is what every other room is.
            FogColor = new Color(0.10f, 0.07f, 0.06f),
            FogStart = 7f, FogEnd = 17f,

            // The key is warm here. In every other room it is blue - the cold
            // outside getting in. Nothing is getting in here.
            KeyColor = new Color(0.72f, 0.56f, 0.44f),
            KeyIntensity = 0.26f,
            KeyEuler = new Vector3(50f, -28f, 0f),
            KeyShadowStrength = 0.75f,

            Lamps = new[]
            {
                // The hearth does most of it, and it is the biggest fire in
                // the game: range 9 against the study's 7.
                new Lamp { Name = "Light_Hearth", Pos = new Vector3(9.2f, 1.2f, RoomDepth - 1.2f),
                           Color = new Color(1f, 0.56f, 0.24f), Intensity = 9.5f, Range = 9f,
                           Shadows = true, Mood = LightMood.Mood.Fire },

                // Over the table, where the puzzle is going to be solved. The
                // brightest small light in the room, because that is where
                // the player's eye has to end up.
                new Lamp { Name = "Light_Table", Pos = new Vector3(4.6f, 1.5f, 4.4f),
                           Color = new Color(1f, 0.86f, 0.62f), Intensity = 4.0f, Range = 4.6f,
                           Shadows = true, Mood = LightMood.Mood.Candle },

                new Lamp { Name = "Light_Mantel", Pos = new Vector3(7.4f, 1.6f, 6.6f),
                           Color = new Color(1f, 0.78f, 0.46f), Intensity = 2.4f, Range = 3.8f,
                           Mood = LightMood.Mood.Candle },

                // By the door the detective walks in through, so he is lit
                // from the moment the scene opens rather than stepping out of
                // a black patch.
                new Lamp { Name = "Light_Door", Pos = new Vector3(5f, 1.8f, 0.8f),
                           Color = new Color(1f, 0.80f, 0.54f), Intensity = 2.6f, Range = 4.2f }
            },

            Props = room =>
            {
                float backZ = RoomDepth - 0.5f;

                PlaceUpright(room, Fireplace, 9.2f, RoomDepth - 1.2f, 0, "Hearth");
                PlaceUpright(room, CandleTall, 7.4f, 6.6f, 0, "MantelCandle");
                PlaceUpright(room, Corkboard, 3f, backZ - 0.01f, 2, "FramedPicture");
                PlaceUpright(room, CuckooClock, 6.2f, backZ - 0.01f, 2, "Clock");

                // A rug four by three - bigger than the study's three by
                // three, and centred under the table rather than under a
                // desk. Rooms people sit down in have more floor covered.
                for (int x = 2; x <= 5; x++)
                    for (int z = 3; z <= 5; z++)
                    {
                        GameObject tile = PlaceFlat(room, RugC, x, z, $"rug_{x}_{z}");
                        if (tile != null) tile.transform.localPosition += new Vector3(0f, 0.01f, 0f);
                    }

                // The table and BOTH chairs, pulled out, facing each other.
                // This is the one piece of staging in the room that matters.
                //
                // Set LEFT of centre, which is not decoration. MakePropsSolid
                // puts a solid box on every floor prop, so a table between
                // the door and the partner is a wall. The first build had him
                // squarely behind it: still reachable - you can walk around
                // the end - but the straight walk from the door stops dead at
                // the table with the character 1.9 away and E doing nothing,
                // which is indistinguishable from a broken scene. In the last
                // room of the game the obvious walk has to arrive.
                //
                // The table sits at x 4 and he stands at the end of it, so it
                // does.
                PlaceUpright(room, Desk, 4.0f, 4.4f, 0, "Table");
                PlaceUpright(room, Chair, 4.0f, 5.7f, 0, "Chair_his");
                PlaceUpright(room, Chair, 4.0f, 3.1f, 0, "Chair_yours");

                // On and around the table: the lidless jigsaw box that has
                // been there since Case 1's study, and supper for two.
                PlaceUpright(room, Drawers, 2.8f, 4.4f, 0, "JigsawBox");
                PlaceUpright(room, TablePlate, 2.6f, 6.5f, 0, "Supper");
                PlaceUpright(room, TableBottle, 1.4f, 5.6f, 0, "SideTable");

                // Lived in, but tidier than the study. Someone here puts
                // books on the shelf.
                PlaceUpright(room, Shelf, 0.5f, 4.4f, 1, "Shelf");
                PlaceUpright(room, BookRed, 0.8f, 3.1f, 0, "Books_floor");
                PlaceUpright(room, BooksOpen, 1.4f, 5.6f, 1, "Books_open");
                PlaceUpright(room, FlowersWarm, 8.0f, 2.4f, 0, "Flowers");
                PlaceUpright(room, FlowersPale, 9.0f, 1.8f, 0, "Flowers_pale");
                PlaceUpright(room, Papers, 9.6f, 3.4f, 0, "TheCard");
                PlaceUpright(room, SmallCrate, 0.7f, 6.6f, 0, "Box");
                PlaceUpright(room, Thistle, 9.9f, 5.6f, 0, "DriedSprig");
            }
        };

        /// <summary>The three clues, each clickable.</summary>
        /// <summary>
        /// Tiles the artist drew as ground. A clue placed with one lies flat on
        /// the floor instead of standing up facing the camera. Keyed off the art
        /// rather than a list of clue ids, so a new floor mark gets this for
        /// free and a list cannot drift away from the placements.
        /// </summary>
        private static readonly HashSet<string> GroundTiles =
            new HashSet<string> { Earth, EarthScuff };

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

                bool onTheGround = GroundTiles.Contains(p.sprite);

                // A ground tile parked at chest height is a placement mistake,
                // not a style choice. Say so at build time rather than shipping
                // a patch of earth floating against the back wall.
                if (onTheGround && p.pos.y > 0.3f)
                {
                    Debug.LogError($"{spec.Label} scene: clue '{clue.clueId}' uses the ground tile " +
                                   $"'{p.sprite}' but sits at y={p.pos.y}. Ground tiles lie on the floor; " +
                                   "put it at y=0.03 or give it a tile that stands up.");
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
            cam.backgroundColor = new Color(0.055f, 0.06f, 0.09f);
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
                new Vector2(900f, 56f), new Color(0f, 0f, 0f, 0.42f));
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

            // --- dialogue ---
            RectTransform dialogue = MakePanel(canvasGo.transform, "DialoguePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
                new Vector2(1180f, 380f), new Color(0.11f, 0.12f, 0.17f, 0.96f));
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
                tileLabel.alignment = TextAnchor.MiddleCenter;
                tileLabel.fontSize = 24;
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
