using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Walks the detective around the room and animates him.
    ///
    /// The world is 3D (floor flat, sprites upright) but movement is flat: WASD
    /// moves on the XZ plane and there is no gravity, because the game never
    /// leaves the ground. A CharacterController is used only for the collision
    /// sliding it gives for free along walls.
    ///
    /// Frames come from the generated sheet, four per direction.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public enum Facing { Down = 0, Left = 1, Right = 2, Up = 3 }

        [Header("Movement")]
        public float moveSpeed = 3.2f;

        [Header("Animation")]
        public SpriteRenderer spriteRenderer;
        public Sprite[] downFrames;
        public Sprite[] leftFrames;
        public Sprite[] rightFrames;
        public Sprite[] upFrames;
        [Tooltip("Walk frames per second.")]
        public float frameRate = 8f;

        [Header("Down on one knee, for the dogs")]
        public Sprite[] kneelLeft;
        public Sprite[] kneelRight;
        public Sprite[] kneelLowLeft;
        public Sprite[] kneelLowRight;

        private Sprite[] _kneeling;
        private float _kneelTime;

        [Header("Interaction")]
        public CaseRunner caseRunner;
        [Tooltip("How close the detective must be to examine something.")]
        // 1.3 meant the prompt only lit when he was almost touching a thing,
        // so walking a room told you very little about what was in it. At 1.9
        // a normal walk past furniture names what is interactive as you go,
        // which is how a player learns a room is worth searching.
        public float examineRadius = 1.9f;

        public Facing CurrentFacing { get; private set; } = Facing.Down;

        /// <summary>
        /// The closest thing worth pressing E on. At most one of these is ever
        /// set at a time, so the prompt can never offer two things at once.
        /// </summary>
        public ClueObject NearestClue { get; private set; }
        public NpcController NearestNpc { get; private set; }

        /// <summary>
        /// Raised when the player presses examine beside someone.
        ///
        /// Cases 1 to 5 all run through a CaseRunner, and this controller has
        /// always called it directly. Case 6 has no CaseRunner - the player
        /// builds a puzzle rather than solving one - so it needs a way to hear
        /// the same press without a case in the scene. The CaseRunner path is
        /// untouched.
        /// </summary>
        public event System.Action<NpcController> Talked;

        /// <summary>
        /// A tap that was not for anybody: where it went, and the clue on the
        /// way there if there was one, with how far off that was.
        /// </summary>
        public event System.Action<Ray, ClueObject, float> LookedAt;

        /// <summary>The examine key, with nobody there and nothing to pick up.</summary>
        public event System.Action LookedAbout;

        private CharacterController _controller;
        private float _frameTimer;
        private int _frameIndex;

        /// <summary>Where a tap sent him, in world space. Null when not walking to anything.</summary>
        private Vector3? _walkingTo;

        /// <summary>The corners between here and there, and which he is on.</summary>
        private System.Collections.Generic.List<Vector3> _route = new System.Collections.Generic.List<Vector3>();
        private int _leg;

        /// <summary>
        /// Who he set off to talk to, when the tap was on a character rather
        /// than on the floor. Null when the walk was just a walk.
        /// </summary>
        // Tried in order when he stops making ground, one per SidestepSeconds.
        private static readonly float[] Sidesteps = { 35f, -35f, 70f, -70f, 110f, -110f };
        private const float SidestepSeconds = 0.4f;

        private NpcController _walkingToTalk;

        /// <summary>Who he is on his way over to, so that a dog can wait for him.</summary>
        public NpcController Approaching => _walkingToTalk;

        public bool Walking => _walkingTo != null;

        // Stuck watchdog. Being unable to move is the one failure that ends a
        // playthrough, and from a screenshot it looks identical to a player
        // who simply is not pressing anything. So the game says so itself.
        private float _wantedToMoveFor;
        private Vector3 _watchdogFrom;
        private bool _reportedStuck;
        private Vector3 _lastPosition;
        private float _stuckFor;

        /// Reused by the wedge check below, so it allocates nothing per frame.
        private readonly Collider[] _overlaps = new Collider[8];

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            InputStyle.Sample();

            Vector2 input = ReadMoveInput();

            // Any key or tap gets him up again. A pose nobody can leave is a
            // cutscene, and this is a man petting a dog.
            if (_kneeling != null)
            {
                if (input.sqrMagnitude > 0.0001f || TappedTheRoom()) GetUp();
                else { StrokeOnce(); return; }
            }

            // Keys win. A tap sets a destination and the detective walks to
            // it on his own; the moment a key goes down the player is driving
            // again and the destination is abandoned mid-stride. The iPad has
            // a Magic Keyboard that comes and goes, so both have to work in
            // the same session without a mode to switch.
            if (input.sqrMagnitude > 0.0001f)
            {
                _walkingTo = null;
                _walkingToTalk = null;
            }
            else input = ReadTapWalk();

            Move(input);
            Unwedge();
            WatchForStuck(input);
            Animate(input);
            FindNearestInteractable();
            HandleExamine();
            HandleTap();
        }

        public bool Kneeling => _kneeling != null;

        /// <summary>Gets down on one knee, a hand out to one side, high for a head or low for a belly.</summary>
        public void Kneel(bool toHisRight, bool low)
        {
            Sprite[] pose = toHisRight ? (low ? kneelLowRight : kneelRight) : (low ? kneelLowLeft : kneelLeft);
            if (pose == null || pose.Length == 0) return;
            _walkingTo = null;
            _walkingToTalk = null;
            _kneeling = pose;
            _kneelTime = 0f;
            CurrentFacing = toHisRight ? Facing.Right : Facing.Left;
            spriteRenderer.sprite = pose[0];
        }

        public void GetUp() => _kneeling = null;

        /// <summary>At something above him, while somebody else is doing the moving.</summary>
        public void LookUp() => Look(Facing.Up);
        public void Look(Facing way)
        {
            CurrentFacing = way;
            Sprite[] set = FramesFor(way);
            if (set != null && set.Length > 0) spriteRenderer.sprite = set[0];
        }

        private void StrokeOnce()
        {
            _kneelTime += Time.deltaTime;
            spriteRenderer.sprite = _kneeling[(int)(_kneelTime * 3.6f) % _kneeling.Length];
        }

        private static bool TappedTheRoom()
        {
            Pointer pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame &&
                   (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
        }

        /// <summary>A few steps to an exact spot. False if he does not fit there.</summary>
        public bool StepTo(Vector3 spot)
        {
            float r = _controller != null ? _controller.radius + 0.01f : 0.29f;
            if (!FloorRoute.Fits(new Vector3(spot.x, transform.position.y, spot.z), r, _controller)) return false;
            _walkingToTalk = null;
            GoTo(spot);
            return true;
        }

        /// <summary>
        /// Pushes him back out of anything he has ended up inside.
        ///
        /// A CharacterController slides along a collider it touches, but it has
        /// no way out of one it is already within. Walk into the narrow gap
        /// between two pieces of furniture at the wrong angle and he wedges
        /// there for good: no key moves him, no tap moves him, and because the
        /// pause menu still works the game looks fine while being unfinishable.
        /// Found in Case 5 with all six clues collected and the answer one step
        /// away, which is the worst possible moment and exactly the sort of
        /// thing that would end Brandon's playthrough on Christmas morning.
        ///
        /// So every frame he is measured against whatever he overlaps and moved
        /// the shortest way out of it. When he is not stuck - which is almost
        /// always - this finds nothing and does nothing.
        /// </summary>
        private void WatchForStuck(Vector2 input)
        {
            if (_controller == null) return;

            bool wants = input.sqrMagnitude > 0.0001f || _walkingTo != null;
            if (!wants)
            {
                _wantedToMoveFor = 0f;
                _reportedStuck = false;
                _watchdogFrom = transform.position;
                return;
            }

            if (Vector3.SqrMagnitude(transform.position - _watchdogFrom) > 0.04f)
            {
                _wantedToMoveFor = 0f;
                _reportedStuck = false;
                _watchdogFrom = transform.position;
                return;
            }

            _wantedToMoveFor += Time.deltaTime;
            if (_wantedToMoveFor < 2.5f || _reportedStuck) return;

            _reportedStuck = true;

            string pressing = "nothing";
            Collider[] touching = new Collider[8];
            Vector3 centre = transform.position + _controller.center;
            float radius = Mathf.Max(0.01f, _controller.radius) + 0.05f;
            float half = Mathf.Max(0f, _controller.height * 0.5f - radius);
            int n = Physics.OverlapCapsuleNonAlloc(
                centre - Vector3.up * half, centre + Vector3.up * half, radius,
                touching, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (touching[i] == null || touching[i].transform == transform) continue;
                NpcController who = touching[i].GetComponentInParent<NpcController>();
                pressing = who != null ? "character " + who.displayName
                                       : "prop " + touching[i].name;
                if (who != null) break;   // a character is the interesting case
            }

            Debug.LogWarning(
                $"STUCK: wanted to move for {_wantedToMoveFor:0.0}s at " +
                $"{transform.position} without moving; pressed against {pressing}.");
        }

        private void Unwedge()
        {
            if (_controller == null) return;

            Vector3 centre = transform.position + _controller.center;
            float radius = Mathf.Max(0.01f, _controller.radius);
            float half = Mathf.Max(0f, _controller.height * 0.5f - radius);
            Vector3 up = Vector3.up * half;

            int count = Physics.OverlapCapsuleNonAlloc(
                centre - up, centre + up, radius, _overlaps,
                ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = _overlaps[i];
                if (other == null || other.transform == transform) continue;

                if (!Physics.ComputePenetration(
                        _controller, transform.position, transform.rotation,
                        other, other.transform.position, other.transform.rotation,
                        out Vector3 direction, out float distance))
                {
                    continue;
                }

                // Sideways only. Pushing up out of the floor would have him hop
                // every frame he stood on it.
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.000001f) continue;

                Vector3 shove = direction.normalized * Mathf.Min(distance, 0.25f);

                // A character who has walked up to the detective must give way,
                // not the detective. Pushing him out instead lets the character
                // close the gap again next frame, and the two of them hold each
                // other in place: he cannot walk, cannot reach the person he is
                // standing next to, and the case cannot be finished. Moving the
                // character keeps everyone solid without the deadlock.
                NpcController blocker = other.GetComponentInParent<NpcController>();
                if (blocker != null)
                {
                    blocker.transform.position -= shove;
                    continue;
                }

                // A shove, not a teleport: whatever has gone wrong, being flung
                // across the room is not the better outcome.
                transform.position += shove;
            }
        }

        /// <summary>
        /// Tap to walk, for a phone with no keys at all.
        ///
        /// A virtual thumbstick was the obvious answer and the wrong one: it
        /// puts a control pad over the corner of a room the whole game is
        /// about looking at, to drive a character who walks slowly round a
        /// space the size of a parlour. Tapping where you want to stand suits
        /// a game about searching a room, and costs no screen.
        ///
        /// Returns a movement vector pointing at the destination, so the tap
        /// path and the key path feed the same Move and the same walk
        /// animation rather than being two ways to move.
        /// </summary>
        private Vector2 ReadTapWalk()
        {
            if (_walkingTo == null) return Vector2.zero;

            // Tapping somebody across the room means "go and talk to them",
            // not "go and stand near them and wait to be told again". He stops
            // as soon as he is close enough to speak - which is also before he
            // reaches their feet, and that matters: characters are solid, so
            // walking all the way to the tapped point would end in the
            // stuck-and-give-up path rather than in a conversation.
            if (_walkingToTalk != null &&
                FloorDistanceSquared(_walkingToTalk.transform.position)
                    <= Reach(_walkingToTalk) * Reach(_walkingToTalk))
            {
                NpcController talkTo = _walkingToTalk;
                _walkingToTalk = null;
                _walkingTo = null;
                Speak(talkTo);
                return Vector2.zero;
            }

            Vector3 here = transform.position;
            bool lastLeg = _leg >= _route.Count - 1;
            Vector3 to = (_leg < _route.Count ? _route[_leg] : _walkingTo.Value) - here;
            to.y = 0f;

            float distance = to.magnitude;
            if (distance < 0.12f && !lastLeg)
            {
                _leg++;   // round the corner; on to the next one
                to = _route[_leg] - here;
                to.y = 0f;
                distance = to.magnitude;
            }
            else if (distance < 0.12f)
            {
                _walkingTo = null;
                _walkingToTalk = null;
                return Vector2.zero;
            }

            Vector3 step = to.normalized;

            // Never further than the corner itself. A full stride on a slow
            // frame is longer than the distance left, so he stepped past the
            // corner, turned round, and stepped past it again for as long as
            // anybody cared to watch.
            float stride = moveSpeed * Time.deltaTime;
            if (stride > 0f && distance < stride) step *= distance / stride;

            // Walking straight at the destination is enough in an empty room
            // and not enough in this one. Every prop on the floor is solid, so
            // a detective told to cross to the fireplace walks into the side
            // of the table and pushes at it forever.
            //
            // FloorRoute now plans the way round before he sets off. This used
            // to be the whole answer, back when no prop was wider than he is,
            // and it stays as the fallback for anything the plan did not see
            // coming. When he stops making ground he tries
            // his heading turned aside - a narrow angle first, then wider -
            // committing to one side per attempt rather than jittering between
            // two, and gives up after about two and a half seconds, which is
            // roughly when a player would. The angles are in Sidesteps.
            bool blocked = Vector3.SqrMagnitude(here - _lastPosition) < 0.000004f;
            _lastPosition = here;

            if (blocked)
            {
                _stuckFor += Time.deltaTime;

                int slot = (int)(_stuckFor / SidestepSeconds);
                if (slot >= Sidesteps.Length)
                {
                    _walkingTo = null;
                    _walkingToTalk = null;
                    return Vector2.zero;
                }

                // Alternating sides, opening out. Sixty degrees each way for
                // half a second cleared a table corner and nothing else: on
                // Dec 16 the watchdog caught him stopped dead against a
                // CANDLESTAND - a prop barely wider than he is - because the
                // two angles it tried both still clipped it, and then it gave
                // up. He was not stuck; he had simply stopped, with no
                // feedback, halfway to where the player clicked.
                //
                // Picking a side from the geometry would need to know where
                // the obstacle is, and all that is known here is that he is
                // not moving. So he tries a narrow step first, which clears a
                // thin prop, then wider ones, which clear a table and then a
                // bench. Still no pathfinding, and still nothing that can
                // loop: the budget is fixed and runs out.
                step = Quaternion.AngleAxis(Sidesteps[slot], Vector3.up) * step;
            }
            else
            {
                _stuckFor = 0f;
            }

            return new Vector2(step.x, step.z);
        }

        /// <summary>
        /// Where a tap landed: a character to talk to, or a spot on the floor.
        ///
        /// Everything is resolved against the FLOOR POINT rather than against
        /// what the ray physically hit. A character's collider is a capsule
        /// around their feet, barely a third of the drawn sprite, so tapping
        /// somebody squarely on the chest sailed over the top of them and
        /// read as a tap on the floor behind - which looks, from the player's
        /// side, exactly like the game ignoring them.
        ///
        /// Working from the floor point also makes tapping NEAR a character
        /// walk to them, which is what a finger on a phone deserves.
        /// </summary>
        private void HandleTap()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            // Not through the UI - a tap on a dialogue button is not a request
            // to walk to whatever is behind it.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(pointer.position.ReadValue());

            // Against a mathematical plane at the detective's own height
            // rather than against geometry, because the floor tiles carry no
            // colliders - only the props and the walls do - so there is
            // nothing down there to hit.
            var ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (!ground.Raycast(ray, out float enter)) return;

            Vector3 point = ray.GetPoint(enter);
            if (TapTaken != null && TapTaken(point)) return;

            NpcController npc = TapMeant?.Invoke(ray);
            if (npc == null) npc = NpcNear(point, ray);
            if (npc != null)
            {
                float near = Mathf.Max(Reach(npc), npc.tapReach);
                if (FloorDistanceSquared(npc.transform.position) <= near * near)
                {
                    Speak(npc);
                    return;
                }

                _walkingToTalk = npc;
                GoTo(npc.transform.position);
                return;
            }

            _walkingToTalk = null;

            // A clue on a table is above the floor, so the floor behind the
            // finger is the floor behind the table - and that is where he used
            // to go, to peer at it over the back. He goes to the front of it.
            ClueObject clue = ClueUnder(ray, out float clueAway);
            LookedAt?.Invoke(ray, clue, clueAway);
            GoTo(clue != null && InFrontOf(clue, out Vector3 spot) ? spot : Standable(point));
        }

        /// <summary>The clue a tap collected. The same rule CaseRunner collects it by.</summary>
        private static ClueObject ClueUnder(Ray ray, out float best)
        {
            ClueObject nearest = null;
            best = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(ray, 100f))
            {
                if (h.distance >= best) continue;
                var clue = h.collider.GetComponent<ClueObject>();
                if (clue == null) continue;
                nearest = clue;
                best = h.distance;
            }
            return nearest;
        }

        /// <summary>
        /// The first place he fits, coming away from a clue toward the camera.
        /// False if there is none within reach of it.
        /// </summary>
        private bool InFrontOf(ClueObject clue, out Vector3 spot)
        {
            float r = _controller != null ? _controller.radius + _controller.skinWidth : 0.3f;
            Vector3 at = clue.transform.position;
            spot = new Vector3(at.x, transform.position.y, at.z);

            for (float back = 0.4f; back < examineRadius; back += 0.1f)
            {
                spot.z = at.z - back;
                bool free = true;
                foreach (Collider c in Physics.OverlapSphere(spot, r, ~0, QueryTriggerInteraction.Ignore))
                    if (c != _controller) { free = false; break; }
                if (free) return true;
            }
            return false;
        }

        /// <summary>
        /// The nearest spot to <paramref name="wanted"/> that he could
        /// actually stand in.
        ///
        /// Tapping a table used to send him at the middle of the table. He
        /// cannot go there, so he leaned on it for two and a half seconds and
        /// gave up, and from the player's side that is the game ignoring a
        /// tap. Tapping a table means "go to the table", so the destination
        /// slides out to its edge and he walks up to it instead.
        ///
        /// Every solid prop in the game is an axis-aligned box, so this works
        /// on bounds and pushes along whichever axis is the shorter way out -
        /// which keeps him on the side of the furniture he tapped from.
        /// </summary>
        private Vector3 Standable(Vector3 wanted)
        {
            float r = _controller != null
                ? _controller.radius + _controller.skinWidth
                : 0.3f;

            Vector3 p = wanted;

            // A few passes: stepping out of one table can step into a chair.
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;

                Collider[] hits = Physics.OverlapSphere(
                    p, r, ~0, QueryTriggerInteraction.Ignore);

                foreach (Collider c in hits)
                {
                    if (c == null || c == _controller) continue;

                    Bounds b = c.bounds;
                    float ex = b.extents.x + r;
                    float ez = b.extents.z + r;

                    float dx = p.x - b.center.x;
                    float dz = p.z - b.center.z;

                    float outX = ex - Mathf.Abs(dx);
                    float outZ = ez - Mathf.Abs(dz);
                    if (outX <= 0f || outZ <= 0f) continue;   // already clear

                    if (outX < outZ) p.x += (dx < 0f ? -1f : 1f) * outX;
                    else             p.z += (dz < 0f ? -1f : 1f) * outZ;

                    moved = true;
                }

                if (!moved) break;
            }

            p.y = wanted.y;
            return p;
        }

        /// <summary>The character a tap at this floor point was probably meant for.</summary>
        private NpcController NpcNear(Vector3 point, Ray ray)
        {
            const float reach = 0.7f;

            // A dog is a small thing that moves, and a finger is neither.
            const float petReach = 1.0f;

            // A thing hangs on a wall as often as it stands on the floor, so
            // the floor behind the finger says nothing about it. What counts
            // is how near the finger is to the thing itself.
            const float thingReach = 0.62f;

            NpcController best = null;
            float bestDistance = float.MaxValue;

            foreach (NpcController npc in FindObjectsByType<NpcController>(FindObjectsSortMode.None))
            {
                if (npc.isThing)
                {
                    float off = Vector3.Cross(ray.direction, npc.seenAt - ray.origin).magnitude;
                    float part = off * off / (thingReach * thingReach) * (reach * reach);
                    if (off > thingReach || part > bestDistance) continue;
                    bestDistance = part;
                    best = npc;
                    continue;
                }

                Vector3 at = npc.transform.position;
                float dx = at.x - point.x;
                float dz = at.z - point.z;
                float d = dx * dx + dz * dz;

                float within = npc.isPet ? petReach : reach;
                if (d > within * within || d > bestDistance) continue;
                bestDistance = d;
                best = npc;
            }

            return best;
        }

        private float Reach(NpcController npc) => npc.reach > 0f ? npc.reach : examineRadius;

        private void GoTo(Vector3 point)
        {
            _walkingTo = point;
            _leg = 0;
            _route = FloorRoute.Find(transform.position, point,
                                     _controller != null ? _controller.radius + 0.01f : 0.29f, _controller);
            _stuckFor = 0f;
            _lastPosition = transform.position + Vector3.one;   // not "arrived"
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 pad = Pad.Walk;
            if (pad.sqrMagnitude > 0.0001f) return pad;

            Keyboard k = Keyboard.current;
            if (k == null) return Vector2.zero;

            float x = 0f, y = 0f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;

            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        private void Move(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return;

            // Screen up is +Z in this arrangement, so the input maps straight across.
            var motion = new Vector3(input.x, 0f, input.y) * (moveSpeed * Time.deltaTime);
            _controller.Move(motion);
        }

        private void Animate(Vector2 input)
        {
            if (spriteRenderer == null) return;

            bool moving = input.sqrMagnitude > 0.0001f;

            if (moving)
            {
                // Horizontal wins ties, which stops the sprite flickering between
                // facings while walking diagonally.
                if (Mathf.Abs(input.x) >= Mathf.Abs(input.y))
                    CurrentFacing = input.x < 0f ? Facing.Left : Facing.Right;
                else
                    CurrentFacing = input.y > 0f ? Facing.Up : Facing.Down;

                _frameTimer += Time.deltaTime;
                if (_frameTimer >= 1f / Mathf.Max(1f, frameRate))
                {
                    _frameTimer = 0f;
                    _frameIndex++;
                }
            }
            else
            {
                _frameTimer = 0f;
                _frameIndex = 0;   // frame 0 of every direction is the standing pose
            }

            Sprite[] set = FramesFor(CurrentFacing);
            if (set != null && set.Length > 0)
                spriteRenderer.sprite = set[_frameIndex % set.Length];
        }

        private Sprite[] FramesFor(Facing facing) => facing switch
        {
            Facing.Left => leftFrames,
            Facing.Right => rightFrames,
            Facing.Up => upFrames,
            _ => downFrames
        };

        /// <summary>
        /// Picks the single nearest thing in reach - a clue or a character - and
        /// clears the other. Whichever is closer wins, so standing between Gola
        /// and the corkboard does something predictable.
        ///
        /// Distance is measured on the floor, ignoring height. A note pinned to
        /// the corkboard sits about two units up a wall, and measured in 3D that
        /// put it out of reach of a detective standing directly underneath it -
        /// wall-mounted clues could only be collected by clicking them. He cannot
        /// jump, so height should not be part of "can I reach this".
        /// </summary>
        private void FindNearestInteractable()
        {
            NearestClue = null;
            NearestNpc = null;

            float reach = examineRadius * examineRadius;

            float bestClue = reach;
            ClueObject clue = null;
            foreach (ClueObject candidate in FindObjectsByType<ClueObject>(FindObjectsSortMode.None))
            {
                if (candidate.Collected) continue;

                float d = FloorDistanceSquared(candidate.transform.position);
                if (d > bestClue) continue;

                bestClue = d;
                clue = candidate;
            }

            // People first. Two dogs at his heels must not come between him
            // and the one conversation this room is for, so a dog only counts
            // when there is nobody else in reach.
            //
            // Then things, if he is right up against one. A dog who has come
            // to see him outranks something he is only in the same corner as.
            float bestNpc = reach, bestScore = float.MaxValue;
            NpcController person = null;
            foreach (NpcController npc in FindObjectsByType<NpcController>(FindObjectsSortMode.None))
            {
                float d = FloorDistanceSquared(npc.transform.position), own = Reach(npc);
                if (d > own * own) continue;

                float away = Mathf.Sqrt(d);
                float score = npc.isPet || npc.tagsAlong ? away + 2f : npc.isThing ? (away < 1.15f ? away : away + 2.2f) : away - 0.5f;
                if (score >= bestScore) continue;

                bestScore = score;
                bestNpc = d;
                person = npc;
            }

            // Standing nearer normally makes the character the target. But a
            // character with nothing left to say must not stand in front of a
            // clue: the detective would press examine, hear "nothing else to
            // add", and have no way to pick the clue up from where he is.
            bool personWins = person != null && (clue == null || bestNpc <= bestClue);
            if (personWins && clue != null && caseRunner != null &&
                caseRunner.HasNothingLeft(person))
            {
                personWins = false;
            }

            if (personWins) NearestNpc = person;
            else NearestClue = clue;
        }

        private float FloorDistanceSquared(Vector3 worldPosition)
        {
            Vector3 here = transform.position;
            float dx = worldPosition.x - here.x;
            float dz = worldPosition.z - here.z;
            return dx * dx + dz * dz;
        }

        /// <summary>
        /// Talking, from either input. Pressing E and tapping somebody have to
        /// end up in the same place or they will drift the first time one of
        /// them gains a step the other does not.
        /// </summary>
        private void Speak(NpcController npc)
        {
            _walkingTo = null;
            Talked?.Invoke(npc);
            if (caseRunner != null) caseRunner.TalkTo(npc);
        }

        /// <summary>
        /// Whatever he is holding gets the tap, or the press, before the room
        /// does. They say whether they wanted it.
        /// </summary>
        public System.Func<Vector3, bool> TapTaken;

        /// <summary>Asked before anything else is measured: a tap on an arrow is a tap on what it is pointing at.</summary>
        public System.Func<Ray, NpcController> TapMeant;
        public System.Func<bool> PressTaken;

        private void HandleExamine()
        {
            Keyboard k = Keyboard.current;
            bool pressed = (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || Pad.Act;
            if (!pressed || (PressTaken != null && PressTaken())) return;

            if (NearestClue == null && NearestNpc == null)
            {
                // Space also hurries a line along, and that is all it is for then.
                if (Pad.Act || k.eKey.wasPressedThisFrame) LookedAbout?.Invoke();
                return;
            }

            if (NearestNpc != null)
            {
                Speak(NearestNpc);
            }
            else if (caseRunner != null)
            {
                caseRunner.TryCollect(NearestClue);
            }
        }
    }
}
