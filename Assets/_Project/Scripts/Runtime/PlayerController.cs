using UnityEngine;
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

        [Header("Interaction")]
        public CaseRunner caseRunner;
        [Tooltip("How close the detective must be to examine something.")]
        public float examineRadius = 1.3f;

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

        private CharacterController _controller;
        private float _frameTimer;
        private int _frameIndex;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            Vector2 input = ReadMoveInput();
            Move(input);
            Animate(input);
            FindNearestInteractable();
            HandleExamine();
        }

        private static Vector2 ReadMoveInput()
        {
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

            float best = examineRadius * examineRadius;

            foreach (ClueObject candidate in FindObjectsByType<ClueObject>(FindObjectsSortMode.None))
            {
                if (candidate.Collected) continue;

                float d = FloorDistanceSquared(candidate.transform.position);
                if (d > best) continue;

                best = d;
                NearestClue = candidate;
            }

            foreach (NpcController npc in FindObjectsByType<NpcController>(FindObjectsSortMode.None))
            {
                float d = FloorDistanceSquared(npc.transform.position);
                if (d > best) continue;

                best = d;
                NearestNpc = npc;
                NearestClue = null;   // the character is closer, so he is the target
            }
        }

        private float FloorDistanceSquared(Vector3 worldPosition)
        {
            Vector3 here = transform.position;
            float dx = worldPosition.x - here.x;
            float dz = worldPosition.z - here.z;
            return dx * dx + dz * dz;
        }

        private void HandleExamine()
        {
            if (NearestClue == null && NearestNpc == null) return;

            Keyboard k = Keyboard.current;
            bool pressed = (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame));
            if (!pressed) return;

            if (NearestNpc != null)
            {
                Talked?.Invoke(NearestNpc);
                if (caseRunner != null) caseRunner.TalkTo(NearestNpc);
            }
            else if (caseRunner != null)
            {
                caseRunner.TryCollect(NearestClue);
            }
        }
    }
}
