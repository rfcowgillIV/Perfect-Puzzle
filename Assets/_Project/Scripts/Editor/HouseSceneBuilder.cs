using System;
using System.Collections.Generic;
using System.Linq;
using PerfectPuzzle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Place = PerfectPuzzle.Runtime.House.Place;

namespace PerfectPuzzle.EditorTools
{
    /// <summary>
    /// The house on Christmas morning: a scene to a room.
    ///
    /// Part of CaseSceneBuilder because it is made out of the same things: the
    /// same rooms, lamps, cast and camera. The rooms themselves come out of
    /// Tools/gen_house_kit.py, which is also where the doors are, so a door
    /// moved there has to be moved in Rooms below.
    /// </summary>
    public static partial class CaseSceneBuilder
    {
        private sealed class HouseSpec
        {
            public Place Place;
            public string Kit, Folder, Music;
            public (Place to, Vector3 at, Vector3 inward)[] Ways;
            public NpcSpec[] People = Array.Empty<NpcSpec>();
        }

        private const string Rooms = "Assets/_Project/Art/Rooms/";
        private const string JigsawArt = "Assets/_Project/Art/Jigsaw/";

        // A side door is at the wall; one in the back wall is where he can get to in front of it.
        private static (Place, Vector3, Vector3) Left(Place to, float z) => (to, new Vector3(0f, 0f, z), Vector3.right);
        private static (Place, Vector3, Vector3) Right(Place to, float z) => (to, new Vector3(10f, 0f, z), Vector3.left);
        private static (Place, Vector3, Vector3) Back(Place to, float x) => (to, new Vector3(x, 0f, 6.75f), Vector3.back);

        private static (Place, Vector3, Vector3) Front(Place to, float x) => (to, new Vector3(x, 0f, -0.45f), Vector3.forward);

        private static NpcSpec Hatted(string name, string who, string voice, float pitch, float x, float z) => new NpcSpec
        {
            Name = name, SheetPath = $"{CastFolder}/cast_xmas_{who}", VoiceClip = voice, VoicePitch = pitch, Position = new Vector3(x, 0.5f, z)
        };

        /// <summary>He has kept his own hat on.</summary>
        private static NpcSpec FreddieAt(float x, float z) => new NpcSpec
        {
            Name = "Freddie", SheetPath = $"{CastFolder}/cast_detective", VoiceClip = "voice_narrator", VoicePitch = 0.94f, Position = new Vector3(x, 0.5f, z)
        };

        private static HouseSpec[] HouseRooms() => new[]
        {
            new HouseSpec { Place = Place.Home, Kit = "home", Folder = "HouseHome", Music = "music_09_home",
                Ways = new[] { Left(Place.Hall, 3.05f), Right(Place.Study, 3.72f), Back(Place.Library, 4.12f) },
                People = new[] { FreddieAt(7.0f, 4.35f) } },
            new HouseSpec { Place = Place.Hall, Kit = "hall", Folder = "HouseCases", Music = "music_04_the_rules",
                Ways = new[] { Left(Place.Greenhouse, 2.20f), Right(Place.Home, 2.20f), Back(Place.Backstage, 4.10f) },
                People = new[] { Hatted("Captain Constraint", "captain", "voice_captain", 0.96f, 6.8f, 3.7f) } },
            new HouseSpec { Place = Place.Greenhouse, Kit = "greenhouse", Folder = "HouseCases", Music = "music_05_the_clues",
                Ways = new[] { Right(Place.Hall, 2.48f), Left(Place.Garden, 1.75f) },
                People = new[] { Hatted("Clue", "clue", "voice_clue", 1f, 2.75f, 4.3f), Hatted("Clue-ette", "clue_ette", "voice_clue_ette", 1.04f, 8.0f, 4.3f) } },
            new HouseSpec { Place = Place.Study, Kit = "study", Folder = "HouseStudy", Music = "music_03_the_goal",
                Ways = new[] { Left(Place.Home, 1.30f), Back(Place.Workshop, 7.00f) },
                People = new[] { Hatted("Gola Goalsworth", "gola", "voice_gola", 1.06f, 6.75f, 4.0f) } },
            new HouseSpec { Place = Place.Backstage, Kit = "backstage", Folder = "HouseCases", Music = "music_06_red_herrings",
                Ways = new[] { Left(Place.Hall, 1.95f), Right(Place.Lecture, 1.50f) },
                People = new[] { Hatted("Madame Misdirection", "misdirection", "voice_misdirection", 1f, 6.6f, 3.3f) } },
            new HouseSpec { Place = Place.Lecture, Kit = "lecture", Folder = "HouseCases", Music = "music_08_the_aha",
                Ways = new[] { Left(Place.Backstage, 2.12f), Right(Place.Workshop, 1.52f) },
                People = new[] { Hatted("Professor Aha", "aha", "voice_aha", 1.08f, 6.6f, 4.6f) } },
            new HouseSpec { Place = Place.Workshop, Kit = "workshop", Folder = "HouseCases", Music = "music_07_the_curve",
                Ways = new[] { Left(Place.Lecture, 2.15f), Right(Place.Study, 3.42f) },
                People = new[] { Hatted("Dial", "dial", "voice_dial", 0.92f, 6.5f, 2.6f) } },
            new HouseSpec { Place = Place.Garden, Kit = "garden", Folder = "HouseCases", Music = "music_02_prologue",
                Ways = new[] { Left(Place.Greenhouse, 2.60f), Back(Place.Eve, 5.00f) },
                People = new[] { FreddieAt(5.55f, 6.0f) } },
            // A week later. See WoodsSceneBuilder for what these four have that the others don't.
            new HouseSpec { Place = Place.Eve, Kit = "eve", Folder = "HouseWoods", Music = "music_02_prologue",
                Ways = new[] { Left(Place.Greenhouse, 2.60f), Back(Place.Woods, 5.00f) } },
            new HouseSpec { Place = Place.Woods, Kit = "woods", Folder = "HouseWoods", Music = "music_05_the_clues",
                Ways = new[] { Front(Place.Eve, 5.00f), Back(Place.Ring, 8.20f) },
                People = new[] { Hatted("Dial", "dial", "voice_dial", 0.92f, 3.30f, 5.75f) } },
            new HouseSpec { Place = Place.Ring, Kit = "ring", Folder = "HouseWoods", Music = "music_07_the_curve",
                Ways = new[] { Left(Place.Woods, 3.00f), Right(Place.Clock, 3.40f) } },
            new HouseSpec { Place = Place.Clock, Kit = "clock", Folder = "HouseWoods", Music = "music_10_epilogue",
                Ways = new[] { Front(Place.Ring, 5.00f) } },
            new HouseSpec { Place = Place.Library, Kit = "library", Folder = "HouseHome", Music = "music_10_epilogue",
                Ways = new[] { (Place.Home, new Vector3(5f, 0f, -0.45f), Vector3.forward), Right(Place.Gallery, 1.95f) },
                People = new[]
                {
                    FreddieAt(5.75f, 4.1f),
                    Hatted("Gola Goalsworth", "gola", "voice_gola", 1.06f, 3.3f, 5.0f),
                    Hatted("Captain Constraint", "captain", "voice_captain", 0.96f, 1.35f, 5.9f),
                    Hatted("Clue", "clue", "voice_clue", 1f, 2.55f, 6.3f),
                    Hatted("Clue-ette", "clue_ette", "voice_clue_ette", 1.04f, 3.65f, 6.3f),
                    Hatted("Madame Misdirection", "misdirection", "voice_misdirection", 1f, 1.2f, 2.6f),
                    Hatted("Dial", "dial", "voice_dial", 0.92f, 4.55f, 5.5f),
                    Hatted("Professor Aha", "aha", "voice_aha", 1.08f, 8.45f, 0.75f)
                } },
            // Straight on from the library, or straight in from the title by anybody who wants to know how it was done.
            new HouseSpec { Place = Place.Gallery, Kit = "gallery", Folder = "HouseGallery", Music = "music_03_the_goal",
                Ways = new[] { Left(Place.Library, 1.95f) },
                People = new[] { FreddieAt(2.75f, 5.35f) } },
        };

        [MenuItem("Perfect Puzzle/Build The House")]
        public static void BuildHouse()
        {
            foreach (HouseSpec h in HouseRooms()) BuildHouseRoom(h);
        }

        /// <summary>For every room there is, which door out of this one is on the way to it. The shortest way, by counting doors.</summary>
        private static Place[] FirstDoors(Place from)
        {
            var ways = HouseRooms().ToDictionary(r => r.Place, r => r.Ways.Select(w => w.to).ToArray());
            var first = Enumerable.Repeat(from, Enum.GetValues(typeof(Place)).Length).ToArray();
            var seen = new HashSet<Place> { from };
            var line = new Queue<Place>(seen);
            while (line.Count > 0)
            {
                Place at = line.Dequeue();
                foreach (Place to in ways[at])
                {
                    if (!seen.Add(to)) continue;
                    first[(int)to] = at == from ? to : first[(int)at];
                    line.Enqueue(to);
                }
            }
            return first;
        }

        private static void BuildHouseRoom(HouseSpec h)
        {
            string scenePath = $"Assets/_Project/Scenes/{House.SceneFor(h.Place)}.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!LoadSprites()) return;

            RoomStyle style = FromKit(h.Kit, House.NameOf(h.Place), Rooms + h.Folder);
            var spec = new CaseScene { Label = House.SceneFor(h.Place), Room = style, ProfilePath = $"Assets/_Project/Scenes/{House.SceneFor(h.Place)}_PostProcess.asset" };

            var root = new GameObject(House.SceneFor(h.Place));
            AudioKit.Build(h.Music, h.Place == Place.Home || h.Place == Place.Library ? "music_title" : "music_case");
            BuildRoom(root.transform, style);
            BuildLighting(root.transform, style);
            if (h.Place == Place.Garden || House.IsLate(h.Place) && h.Place != Place.Clock)
                MansionBuilder.Snow(root.transform, new Vector3(5f, 9f, h.Place == Place.Garden ? 6f : 8.5f), new Vector3(26f, h.Place == Place.Garden ? 18f : 15f, 0.1f));
            else BuildDust(root.transform);
            BuildCollision(root.transform);

            // Brandon, this time.
            PlayerController player = BuildPlayer(root.transform, style);
            Sprite[] him = LoadCharacterFrames($"{CastFolder}/cast_partner", "Brandon");
            if (player == null || him == null) return;
            player.name = "Brandon";
            player.spriteRenderer.sprite = him[0];
            player.downFrames = Row(him, 0); player.leftFrames = Row(him, 1); player.rightFrames = Row(him, 2); player.upFrames = Row(him, 3);
            player.kneelLeft = DogFrames("partner", "kneel_l"); player.kneelRight = DogFrames("partner", "kneel_r");
            player.kneelLowLeft = DogFrames("partner", "kneel_low_l"); player.kneelLowRight = DogFrames("partner", "kneel_low_r");

            var people = new List<NpcController>();
            foreach (NpcSpec who in h.People)
            {
                NpcController n = BuildNpc(root.transform, who, null, spec.Label);
                if (n == null) continue;
                people.Add(n);

                // Sixteen lamps is the most the web renderer will draw, and the
                // library has eight people and a Christmas tree in it.
                Transform glow = n.transform.Find("PresenceLight");
                if (h.Place == Place.Library && glow != null) UnityEngine.Object.DestroyImmediate(glow.gameObject);
            }

            var dogs = new List<Dog>();
            foreach (NpcSpec pet in HomeCast.Skip(1))
            {
                NpcController n = BuildNpc(root.transform, pet, null, spec.Label);
                if (n == null) continue;
                n.isPet = true;
                BringToLife(n.gameObject, pet.Name.ToLowerInvariant(), Dog.Room.House);
                var dog = n.GetComponent<Dog>();
                if (h.Place != Place.Home) dog.napSpots = Array.Empty<Vector3>();     // wherever he happens to be, then
                dogs.Add(dog);
            }

            Camera cam = BuildCamera(root.transform, spec);
            AttachFollow(cam, player);

            var room = root.AddComponent<HouseRoom>();
            room.place = h.Place;
            room.player = player;
            room.follow = cam.GetComponent<CameraFollow>();
            room.ways = h.Ways.Select(w => new HouseRoom.Way { to = w.to, at = w.at, inward = w.inward }).ToArray();
            room.firstDoor = FirstDoors(h.Place);
            room.dogs = dogs.ToArray();
            room.people = people.ToArray();
            room.pieceSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_piece.png");
            room.spriteMaterial = RenderPipelineSetup.SpriteMaterial;
            room.doorSound = AudioKit.LoadClip("sfx_door");
            room.shelfSound = AudioKit.LoadClip("sfx_shelf");

            if (h.Place == Place.Home)
            {
                Transform furniture = root.transform.Find("Room");
                room.bookcase = new[] { furniture.Find("Bookcase"), furniture.Find("OnTop") };
                if (room.bookcase.Any(b => b == null)) Debug.LogError("House: there is no bookcase to push at home.");

                // Lying on the table once he has done it.
                var done = new GameObject("Finished");
                done.transform.SetParent(root.transform, false);
                done.transform.localPosition = new Vector3(4f, 0.835f, 4.42f);
                done.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var flat = done.AddComponent<SpriteRenderer>();
                flat.sprite = Cut("table_done");
                flat.sharedMaterial = RenderPipelineSetup.SpriteMaterial;
                flat.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                room.finished = done;

                // Not there until January. Nor is what you would walk into.
                Transform desk = furniture.Find("Desk");
                if (desk == null) Debug.LogError("House: there is no desk at home. Run Tools/gen_house_kit.py home.");
                else room.deskItself = desk.gameObject;
                room.envelope = Note(root.transform, new Vector3(1.72f, 0.98f, 6.78f), 0.42f);
                room.envelope.name = "Envelope";
            }

            if (h.Place == Place.Library)
            {
                Transform furniture = root.transform.Find("Room");
                var train = root.AddComponent<LittleTrain>();
                train.cars = Enumerable.Range(0, 4).Select(i => furniture.Find($"Car_{i}")).ToArray();
                if (train.cars.Any(c => c == null)) Debug.LogError("House: the train has lost a carriage.");
            }

            if (h.Place == Place.Garden)
            {
                var fetch = root.AddComponent<Fetch>();
                fetch.player = player;
                fetch.dogs = room.dogs;
                fetch.stick = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_fx_stick.png");
                if (fetch.stick == null) Debug.LogError("House: cast_fx_stick.png is missing. Run Tools/gen_jigsaw.py.");
                fetch.puff = room.dogs[0].puff;
                fetch.material = RenderPipelineSetup.SpriteMaterial;
                room.fetch = fetch;
            }

            if (h.Place == Place.Garden || House.IsLate(h.Place)) NewYearsEve(root, room, h.Place, cam);

            if (HouseText.NoteAt(h.Place) is Vector3 at) room.note = Note(root.transform, at, h.Place == Place.Library ? 0.5f : 0.78f);
            foreach (HouseText.Thing t in HouseText.ThingsIn(h.Place))
                if (t.Name.Length > 26) Debug.LogError($"House: '{t.Name}' is too long for the line it goes on.");

            HouseGlass(root, room, player);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[CI] House: {House.NameOf(h.Place)} built, {h.Ways.Length} ways out, {people.Count} people, " +
                      $"{HouseText.ThingsIn(h.Place).Count} things to look at, {style.Lamps.Length} lamps.");
        }

        private static SpriteRenderer Note(Transform root, Vector3 at, float size)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Rooms}HouseCases/clue_note_his.png");
            if (sprite == null) Debug.LogError("House: clue_note_his.png is missing. Run Tools/gen_jigsaw.py.");
            var go = new GameObject("HisNote");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            Dress(sr, false);
            return sr;
        }

        // ------------------------------------------------------------ on the glass

        private static readonly Color HouseInk = new Color(0.96f, 0.92f, 0.86f);

        private static Sprite Cut(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{JigsawArt}{name}.png");
            if (s == null) Debug.LogError($"House: {JigsawArt}{name}.png is missing. Run Tools/gen_jigsaw.py.");
            return s;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            Middle((RectTransform)go.transform, at, size);
            return image;
        }

        private static void Middle(RectTransform rt, Vector2 at, Vector2 size) => Pin(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size);

        private static void Pin(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = at;
            rt.sizeDelta = size;
        }

        private static void Edge(Text t, float a = 0.9f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.03f, 0.03f, 0.06f, a);
            o.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>One line, however narrow the screen: it gets smaller rather than breaking.</summary>
        private static Text Headline(Transform parent, string name, string words, int size, Vector2 at, Color ink)
        {
            Text t = UiKit.MakeText(parent, name, words, UiKit.HeadingFont, size, FontStyle.Normal, ink);
            UnityEngine.Object.DestroyImmediate(t.GetComponent<ContentSizeFitter>());
            t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 34;
            t.resizeTextMaxSize = size;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            Middle(t.rectTransform, at, new Vector2(1200f, size * 1.25f));
            Edge(t);
            return t;
        }

        private static Button SmallButton(Transform parent, string name, string label, Font font, Vector2 at, Vector2 size, Color? face = null)
        {
            Button b = UiKit.MakeButton(parent, name, font, out Text l);
            l.text = label;
            l.alignment = TextAnchor.MiddleCenter;
            Middle(b.GetComponent<RectTransform>(), at, size);
            if (face.HasValue) b.GetComponent<Image>().color = face.Value;
            return b;
        }

        private static void HouseGlass(GameObject root, HouseRoom room, PlayerController player)
        {
            Canvas canvas = UiKit.MakeCanvas(root.transform, out Font font);
            var warm = new Color(0.42f, 0.27f, 0.24f);

            // Behind everything else on the glass: what a room fades up from.
            RectTransform dark = UiKit.MakePanel(canvas.transform, "Curtain", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(600f, 600f), Color.black);
            room.curtain = dark.GetComponent<Image>();
            room.curtain.raycastTarget = false;

            // ---- the line at the foot of the screen
            Text prompt = UiKit.MakeText(canvas.transform, "NearbyPrompt", "", font, 24, FontStyle.Normal, HouseInk);
            Pin(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(900f, 40f));
            prompt.alignment = TextAnchor.MiddleCenter;
            Edge(prompt);
            UiKit.SetDecoration(prompt.rectTransform);

            // ---- the seven
            var hud = root.AddComponent<HouseHud>();
            room.hud = hud;
            bool late = House.IsLate(room.place);           // no pieces to count, and no plan of a wood
            hud.pieces = Array.Empty<Image>();
            hud.rooms = Array.Empty<HouseHud.PlanRoom>();
            if (!late)
            {
                Button count = UiKit.MakeButton(canvas.transform, "Pieces", font, out Text none);
                none.text = "";
                Pin(count.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(350f, 64f));
                hud.piecesButton = count;
                Sprite one = Cut("counter");
                hud.pieces = Enumerable.Range(0, House.Pieces)
                    .Select(i => Picture(count.transform, $"Piece_{i}", one, new Vector2((i - 3) * 46f, 0f), new Vector2(40f, 40f))).ToArray();
            }

            Button note = UiKit.MakeButton(canvas.transform, "NoteButton", font, out Text noteLabel);
            noteLabel.text = "";
            Pin(note.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, late ? -20f : -94f), new Vector2(72f, 72f));
            Picture(note.transform, "His note", Cut("note"), Vector2.zero, new Vector2(44f, 50f));
            hud.noteButton = note;

            hud.roomName = Headline(canvas.transform, "RoomName", "", 72, new Vector2(0f, 190f), HouseInk);
            hud.banner = Headline(canvas.transform, "Banner", "", 104, new Vector2(0f, room.place == Place.Clock ? 415f : 230f), new Color(1f, 0.88f, 0.56f));
            foreach (Text t in new[] { hud.roomName, hud.banner }) t.color = new Color(t.color.r, t.color.g, t.color.b, 0f);

            if (!late) Plan(canvas.transform, hud, font);

            // ---- somebody talking
            RectTransform panel = UiKit.MakePanel(canvas.transform, "TalkPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                  new Vector2(0f, -330f), new Vector2(1020f, 330f), new Color(0.10f, 0.07f, 0.07f, 0.94f));
            panel.pivot = new Vector2(0.5f, 0.5f);
            UiKit.AddFrame(panel);
            panel.gameObject.AddComponent<FitToCanvas>();
            Text body = UiKit.MakeText(panel, "Body", "", font, 25, FontStyle.Normal, HouseInk);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<ContentSizeFitter>());   // TalkBox measures it
            Middle(body.rectTransform, new Vector2(0f, 40f), new Vector2(940f, 200f));
            body.alignment = TextAnchor.UpperLeft;
            body.lineSpacing = 1.12f;
            Button go = SmallButton(panel, "Next", "", font, new Vector2(0f, -120f), new Vector2(360f, 58f), warm);

            var talk = root.AddComponent<TalkBox>();
            talk.player = player;
            talk.panel = panel.gameObject;
            talk.body = body;
            talk.writer = AudioKit.AddTypewriter(body);
            talk.writer.charactersPerSecond = 58f;
            talk.next = go;
            talk.nextLabel = go.GetComponentInChildren<Text>();
            room.talk = talk;

            var nearby = root.AddComponent<NearbyPrompt>();
            nearby.player = player;
            nearby.label = prompt;
            nearby.hideWhileOpen = panel.gameObject;
            room.nearby = nearby;

            if (room.chapter != null)
            {
                room.chapter.choices = Choices(root, canvas.transform, player, font, warm);
                nearby.orThis = room.chapter.choices.panel;
            }

            if (room.fetch != null)
            {
                room.fetch.nearby = nearby;
                room.fetch.putDown = UiKit.MakeButton(canvas.transform, "PutDown", font, out Text put);
                put.text = "Put it down";
                put.alignment = TextAnchor.MiddleCenter;
                Pin(room.fetch.putDown.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(190f, 64f));
            }

            if (room.place == Place.Home) room.jigsaw = JigsawPanel(root, canvas.transform, player, font, warm);
            if (room.place == Place.Home) room.desk = DeskPanel(root, canvas.transform, player, font, warm);
            if (room.place == Place.Library) Letter(canvas.transform, room, font);
            if (room.place == Place.Gallery) room.gallery = GalleryScreen(root, canvas.transform, player, font, warm);

            PauseMenu pause = UiKit.MakePauseMenu(canvas.transform, font);
            pause.sceneLabel = late ? "New Year's Eve" : room.place == Place.Gallery ? "The gallery" : "Christmas morning";
        }

        /// <summary>
        /// The house from the front, the way the title screen draws it with the
        /// wall off: three rooms up, four down, and one behind.
        /// </summary>
        private static void Plan(Transform canvas, HouseHud hud, Font font)
        {
            RectTransform scrim = UiKit.MakePanel(canvas, "Plan", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.08f, 0.96f));
            UiKit.StretchToParent(scrim, 0f);
            // Drawn large, for a wide screen. A phone held upright has it come down to fit.
            const float K = 1.3f;
            RectTransform g = UiKit.MakeGroup(scrim, "Rooms", 420f, 450f, 0.45f);
            g.GetComponent<KeepInside>().across = 412f * K;
            Headline(g, "Heading", "The house", 84, new Vector2(0f, 360f), HouseInk);

            var at = new (Place place, float x, float y)[]
            {
                (Place.Backstage, -103f, 150f), (Place.Lecture, 103f, 150f), (Place.Workshop, 309f, 150f),
                (Place.Greenhouse, -309f, 10f), (Place.Hall, -103f, 10f), (Place.Home, 103f, 10f), (Place.Study, 309f, 10f),
                (Place.Library, 103f, -130f), (Place.Gallery, 309f, -130f), (Place.Garden, -309f, -130f)
            };
            hud.rooms = at.Select(r =>
            {
                Button b = SmallButton(g, $"Room_{r.place}", "", font, new Vector2(r.x, r.y) * K, new Vector2(202f, 136f) * K);
                // One he cannot go to is not one he cannot see.
                ColorBlock c = b.colors;
                c.disabledColor = Color.white;
                b.colors = c;
                Image picture = Picture(b.transform, "Picture", Cut($"room_{r.place.ToString().ToLowerInvariant()}"), new Vector2(0f, 14f) * K, new Vector2(186f, 88.5f) * K);
                Text title = b.GetComponentInChildren<Text>();
                title.fontSize = 25;
                title.alignment = TextAnchor.MiddleCenter;
                UnityEngine.Object.DestroyImmediate(title.GetComponent<ContentSizeFitter>());
                Middle(title.rectTransform, new Vector2(0f, -46f) * K, new Vector2(196f, 30f) * K);
                Edge(title, 0.7f);
                Text small = UiKit.MakeText(b.transform, "Note", "", UiKit.HeadingFont, 78, FontStyle.Normal, new Color(0.42f, 0.46f, 0.60f));
                UnityEngine.Object.DestroyImmediate(small.GetComponent<ContentSizeFitter>());
                small.alignment = TextAnchor.MiddleCenter;
                Middle(small.rectTransform, new Vector2(0f, 14f) * K, new Vector2(186f, 88f) * K);
                Image piece = Picture(b.transform, "Found", Cut("counter"), new Vector2(76f, 40f) * K, new Vector2(48f, 48f));
                Shadow under = piece.gameObject.AddComponent<Shadow>();
                under.effectColor = new Color(0f, 0f, 0f, 0.7f);
                under.effectDistance = new Vector2(2f, -3f);
                return new HouseHud.PlanRoom
                {
                    place = r.place, button = b, title = title, note = small, face = b.GetComponent<Image>(), picture = picture, piece = piece.gameObject
                };
            }).ToArray();

            Text how = UiKit.MakeText(g, "How", "Tap a room you have been in to go straight there.", font, 24, FontStyle.Italic, new Color(0.68f, 0.68f, 0.72f));
            how.alignment = TextAnchor.MiddleCenter;
            Middle(how.rectTransform, new Vector2(0f, -300f), new Vector2(900f, 44f));
            hud.planBack = SmallButton(g, "Back", "Back", font, new Vector2(0f, -392f), new Vector2(360f, 76f));
            hud.plan = scrim.gameObject;
        }

        /// <summary>Which seven are missing. Tools/gen_jigsaw.py has the same list, and says why.</summary>
        private static readonly (int c, int r)[] Loose = { (1, 0), (2, 0), (0, 1), (1, 1), (3, 1), (1, 2), (2, 2) };

        private static Jigsaw JigsawPanel(GameObject root, Transform canvas, PlayerController player, Font font, Color warm)
        {
            RectTransform scrim = UiKit.MakePanel(canvas, "Jigsaw", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.13f, 0.08f, 0.06f, 0.97f));
            UiKit.StretchToParent(scrim, 0f);

            var boardGo = new GameObject("Board", typeof(RectTransform));
            boardGo.transform.SetParent(scrim, false);
            var board = (RectTransform)boardGo.transform;
            Middle(board, Vector2.zero, new Vector2(4f * Jigsaw.Cell, 3f * Jigsaw.Cell));
            Picture(board, "Edge", null, Vector2.zero, board.sizeDelta + new Vector2(20f, 20f)).color = new Color(0.45f, 0.28f, 0.16f);
            Picture(board, "Felt", Cut("board"), Vector2.zero, board.sizeDelta);

            // The finished picture lies under the pieces from the start, and
            // is only shown by the pieces fading off the top of it.
            Image whole = Picture(board, "Picture", Cut("picture"), Vector2.zero, board.sizeDelta);
            var pieces = new GameObject("Pieces", typeof(RectTransform), typeof(CanvasGroup));
            pieces.transform.SetParent(board, false);
            Middle((RectTransform)pieces.transform, Vector2.zero, board.sizeDelta);
            whole.gameObject.SetActive(false);

            // Drawn at two to a pixel, tabs and all: 120 pixels for a cell of 80.
            var size = Vector2.one * (Jigsaw.Cell * 120f / 80f);
            var loose = new List<JigsawPiece>();
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    Image p = Picture(pieces.transform, $"Piece_{c}_{r}", Cut($"piece_{c}_{r}"), Jigsaw.HomeOf(c, r), size);
                    if (!Loose.Contains((c, r))) continue;
                    p.raycastTarget = true;
                    p.raycastPadding = Vector4.one * 26f;       // the middle of it, not the air round its tabs
                    var piece = p.gameObject.AddComponent<JigsawPiece>();
                    piece.column = c;
                    piece.row = r;
                    loose.Add(piece);
                }

            Text heading = Headline(scrim, "Heading", "Drag the pieces into place", 56, Vector2.zero, HouseInk);
            Pin(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(1100f, 70f));
            Button back = SmallButton(scrim, "Back", "Leave it for now", font, Vector2.zero, new Vector2(300f, 58f), warm);
            Pin(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(300f, 58f));

            var j = root.AddComponent<Jigsaw>();
            j.panel = scrim.gameObject;
            j.board = board;
            j.loose = loose.ToArray();
            j.back = back;
            j.heading = heading;
            j.whole = whole.gameObject;
            j.seams = pieces.GetComponent<CanvasGroup>();
            j.player = player;
            return j;
        }

        /// <summary>
        /// The desk, from the chair. Only what is on it: where everything goes
        /// depends on the screen and on how much there is to say today, so
        /// DailyDesk does that itself.
        /// </summary>
        /// <summary>One picture, twice, and the story of it. GalleryPanel decides where everything goes.</summary>
        private static GalleryPanel GalleryScreen(GameObject root, Transform canvas, PlayerController player, Font font, Color warm)
        {
            RectTransform scrim = UiKit.MakePanel(canvas, "GalleryPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.125f, 0.045f, 0.055f, 0.985f));
            UiKit.StretchToParent(scrim, 0f);
            var g = root.AddComponent<GalleryPanel>();
            g.player = player;
            g.panel = scrim.gameObject;
            var gilt = new Color(0.87f, 0.66f, 0.27f);

            Text Words(Transform parent, string name, int size, Color ink, TextAnchor where, bool heading = false)
            {
                Text t = UiKit.MakeText(parent, name, "", heading ? UiKit.HeadingFont : font, size, FontStyle.Normal, ink);
                UnityEngine.Object.DestroyImmediate(t.GetComponent<ContentSizeFitter>());
                t.alignment = where;
                t.raycastTarget = false;
                t.lineSpacing = heading ? 0.9f : 1.14f;
                return t;
            }
            Button Push(string name, string label, Color face)
            {
                Button b = SmallButton(scrim, name, label, font, Vector2.zero, new Vector2(78f, 70f), face);
                b.GetComponentInChildren<Text>().fontSize = 27;
                return b;
            }

            g.title = Words(scrim, "Title", 66, HouseInk, TextAnchor.UpperLeft, true);
            g.count = Words(scrim, "Count", 23, gilt, TextAnchor.UpperLeft);
            g.story = Words(scrim, "Story", 30, HouseInk, TextAnchor.UpperLeft);

            g.frame = UiKit.MakePanel(scrim, "Frame", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(960f, 600f), gilt);
            g.frame.GetComponent<Image>().raycastTarget = false;
            RawImage Raw(string name)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(g.frame, false);
                var r = go.GetComponent<RawImage>();
                r.raycastTarget = false;
                return r;
            }
            g.now = Raw("Now");
            g.then = Raw("Then");

            (Image, Text) Plate(string name)
            {
                Image plate = Picture(g.frame, name, null, Vector2.zero, new Vector2(200f, 40f));
                plate.color = new Color(0.05f, 0.03f, 0.05f, 0.82f);
                plate.raycastTarget = false;
                Text t = Words(plate.transform, "Words", 24, HouseInk, TextAnchor.MiddleCenter);
                UiKit.StretchToParent(t.rectTransform, 0f);
                return (plate, t);
            }
            (g.thenPlate, g.thenLabel) = Plate("ThenPlate");
            (g.nowPlate, g.nowLabel) = Plate("NowPlate");

            Image line = Picture(g.frame, "Edge", null, Vector2.zero, new Vector2(8f, 600f));
            line.color = new Color(1f, 0.93f, 0.74f);
            line.raycastTarget = false;
            g.edge = line.rectTransform;
            // Something to get hold of. Two arrows, because it goes two ways.
            Image grip = Picture(line.transform, "Grip", null, Vector2.zero, new Vector2(64f, 64f));
            grip.color = new Color(1f, 0.93f, 0.74f);
            grip.raycastTarget = false;
            Text arrows = Words(grip.transform, "Arrows", 34, new Color(0.30f, 0.10f, 0.10f), TextAnchor.MiddleCenter);
            arrows.text = "< >";
            UiKit.StretchToParent(arrows.rectTransform, 0f);

            // The whole frame can be touched, and the gilt is a bit extra for a thumb.
            var feel = new GameObject("Slide", typeof(RectTransform), typeof(Image), typeof(GallerySlide));
            feel.transform.SetParent(g.frame, false);
            feel.GetComponent<Image>().color = Color.clear;
            g.slide = feel.GetComponent<GallerySlide>();
            g.slide.across = g.now.rectTransform;

            g.older = Push("Older", "<", new Color(0.36f, 0.20f, 0.20f));
            g.newer = Push("Newer", ">", new Color(0.36f, 0.20f, 0.20f));
            g.leave = Push("Leave", "Step back", warm);

            TextAsset Hung(string key, string which)
            {
                var t = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/_Project/Art/Gallery/{key}_{which}.bytes");
                if (t == null) Debug.LogError($"House: {key}_{which}.bytes is missing. Run Tools/gen_gallery.py.");
                return t;
            }
            g.thens = GalleryText.Pictures.Select(p => Hung(p.Key, "then")).ToArray();
            g.nows = GalleryText.Pictures.Select(p => Hung(p.Key, "now")).ToArray();
            for (int i = 0; i < GalleryText.Pictures.Length; i++)
                if (GalleryText.Find(HouseText.ThingsIn(Place.Gallery)[i].Key) != i) Debug.LogError($"House: picture {i} on the wall is not picture {i} in GalleryText.");
            return g;
        }

        private static DailyDesk DeskPanel(GameObject root, Transform canvas, PlayerController player, Font font, Color warm)
        {
            RectTransform scrim = UiKit.MakePanel(canvas, "DeskPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.115f, 0.075f, 0.062f, 0.985f));
            UiKit.StretchToParent(scrim, 0f);
            var least = scrim.gameObject.AddComponent<AtLeast>();
            least.wide = 640f;
            least.high = 690f;
            var desk = root.AddComponent<DailyDesk>();
            desk.player = player;
            desk.panel = scrim.gameObject;

            Text Words(Transform parent, string name, int size, Color ink, TextAnchor where, bool heading = false)
            {
                Text t = UiKit.MakeText(parent, name, "", heading ? UiKit.HeadingFont : font, size, FontStyle.Normal, ink);
                UnityEngine.Object.DestroyImmediate(t.GetComponent<ContentSizeFitter>());
                t.alignment = where;
                t.raycastTarget = false;
                t.lineSpacing = heading ? 1f : 1.08f;
                return t;
            }
            Button Push(string name, string label, Color face)
            {
                Button b = SmallButton(scrim, name, label, font, Vector2.zero, new Vector2(300f, 66f), face);
                b.GetComponentInChildren<Text>().fontSize = 25;
                return b;
            }

            desk.title = Words(scrim, "Title", 64, HouseInk, TextAnchor.MiddleLeft, true);
            desk.title.resizeTextForBestFit = true;
            desk.title.resizeTextMinSize = 34;
            desk.title.resizeTextMaxSize = 64;
            desk.title.verticalOverflow = VerticalWrapMode.Truncate;
            desk.date = Words(scrim, "Date", 24, new Color(0.86f, 0.78f, 0.62f), TextAnchor.MiddleCenter);
            desk.story = Words(scrim, "Story", 25, HouseInk, TextAnchor.UpperLeft);
            desk.message = Words(scrim, "Message", 24, HouseInk, TextAnchor.MiddleLeft);

            RectTransform page = UiKit.MakePanel(scrim, "Page", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(400f, 400f), new Color(0.95f, 0.91f, 0.80f));
            UiKit.AddFrame(page);
            desk.page = page.GetComponent<Image>();
            desk.clues = Words(page, "Clues", 26, new Color(0.09f, 0.05f, 0.05f), TextAnchor.UpperLeft);

            var paper = new Color(0.62f, 0.16f, 0.14f);
            desk.cards = Enumerable.Range(0, 6).Select(i =>
            {
                Button b = SmallButton(scrim, $"Card_{i}", "", font, Vector2.zero, new Vector2(300f, 200f));
                UnityEngine.Object.DestroyImmediate(b.GetComponentInChildren<Text>().gameObject);
                var card = new DailyDesk.Card { button = b, face = b.GetComponent<Image>() };
                card.portrait = Picture(b.transform, "Portrait", null, Vector2.zero, new Vector2(96f, 120f));
                card.who = Words(b.transform, "Who", 25, HouseInk, TextAnchor.UpperLeft);
                card.words = Words(b.transform, "Words", 24, HouseInk, TextAnchor.UpperLeft);
                card.mark = Words(b.transform, "Mark", 84, new Color(1f, 0.84f, 0.44f), TextAnchor.MiddleCenter, true);
                Edge(card.mark);

                // Two strokes of the red pencil.
                var cross = new GameObject("Cross", typeof(RectTransform));
                cross.transform.SetParent(b.transform, false);
                foreach (float turn in new[] { 52f, -52f })
                    Picture(cross.transform, "Stroke", null, Vector2.zero, new Vector2(112f, 11f)).color = paper;
                int k = 0;
                foreach (Transform stroke in cross.transform) stroke.localRotation = Quaternion.Euler(0f, 0f, k++ == 0 ? 52f : -52f);
                card.cross = cross;
                return card;
            }).ToArray();

            desk.older = Push("Older", "<", new Color(0.36f, 0.27f, 0.24f));
            desk.newer = Push("Newer", ">", new Color(0.36f, 0.27f, 0.24f));
            desk.accuse = Push("Accuse", "I know who it was", new Color(0.62f, 0.44f, 0.16f));
            desk.ask = Push("Ask", "Ask the Professor", new Color(0.27f, 0.36f, 0.33f));
            desk.look = Push("Look", "The picture", new Color(0.27f, 0.31f, 0.42f));
            desk.leave = Push("Leave", "Leave it for now", warm);

            desk.culprit = Picture(scrim, "Culprit", null, Vector2.zero, new Vector2(192f, 240f));
            desk.verdict = Words(scrim, "Verdict", 28, HouseInk, TextAnchor.UpperLeft);

            RectTransform frame = UiKit.MakePanel(scrim, "Frame", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(884f, 468f), new Color(0.45f, 0.28f, 0.16f));
            desk.frame = frame;
            RawImage Raw(string name, Texture what)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(frame, false);
                var r = go.GetComponent<RawImage>();
                r.texture = what;
                r.raycastTarget = false;
                return r;
            }
            Sprite year = Cut("year");
            desk.picture = Raw("Picture", year != null ? year.texture : null);
            desk.cover = Raw("Lid", null);
            desk.cut = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Daily/year_cut.bytes");
            if (desk.cut == null) Debug.LogError("House: year_cut.bytes is missing. Run Tools/gen_daily.py.");
            desk.tally = Words(scrim, "Tally", 25, new Color(0.94f, 0.84f, 0.60f), TextAnchor.MiddleCenter);

            desk.portraits = DailyText.Cast.Select(p =>
            {
                string who = p.Key == "freddie" ? "detective" : p.Key;
                var face = AssetDatabase.LoadAssetAtPath<Sprite>($"{CastFolder}/cast_{who}_0_0.png");
                if (face == null) Debug.LogError($"House: there is no picture of {p.Name} for the desk.");
                return face;
            }).ToArray();
            return desk;
        }

        private static void Letter(Transform canvas, HouseRoom room, Font font)
        {
            RectTransform scrim = UiKit.MakePanel(canvas, "Letter", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.03f, 0.80f));
            UiKit.StretchToParent(scrim, 0f);

            RectTransform card = UiKit.MakePanel(scrim, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f), new Color(0.96f, 0.92f, 0.82f));
            card.pivot = new Vector2(0.5f, 0.5f);
            Image paper = card.GetComponent<Image>();
            paper.sprite = Cut("letter_paper");
            paper.type = Image.Type.Sliced;
            paper.color = Color.white;
            card.gameObject.AddComponent<FitToCanvas>();
            Text words = UiKit.MakeText(card, "Words", HouseText.Letter, UiKit.HeadingFont, 40, FontStyle.Normal, new Color(0.24f, 0.16f, 0.20f));
            words.alignment = TextAnchor.UpperLeft;
            words.lineSpacing = 1.05f;
            Button close = SmallButton(card, "Close", "Fold it up again", font, Vector2.zero, new Vector2(320f, 58f), new Color(0.46f, 0.20f, 0.20f));

            var fit = card.gameObject.AddComponent<LetterFit>();
            fit.words = words;
            fit.close = close.GetComponent<RectTransform>();
            fit.paws = Picture(card, "Paws", Cut("paws"), Vector2.zero, new Vector2(104f, 64f)).rectTransform;
            room.letter = scrim.gameObject;
            room.letterText = words;
            room.letterClose = close;
        }
    }
}
