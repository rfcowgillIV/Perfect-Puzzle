using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// A member of the cast standing somewhere in the room, waiting to be talked to.
    ///
    /// Deliberately not a wanderer. These characters each personify one ingredient
    /// of a good puzzle, and the player needs to be able to find the same person in
    /// the same place twice - a character who strolls off mid-case reads as a bug,
    /// not as life. The life comes from turning to watch you instead.
    ///
    /// Frames come from a sheet in the same layout as the player's.
    /// </summary>
    public class NpcController : MonoBehaviour
    {
        [Header("Identity")]
        public string displayName = "Gola Goalsworth";
        [Tooltip("Shown when the player is close enough to talk.")]
        public string examineVerb = "Talk to";

        [Header("Role")]
        [Tooltip("Handed to the player the first time they talk to this character. " +
                 "Leave empty for a character who only talks.")]
        public Cases.Clue givesClue;

        [Tooltip("True for the character who puts this case's puzzle to the player.")]
        public bool asksTheQuestion;

        [Tooltip("A dog. It moves itself, it is petted rather than talked to, and it never " +
                 "gets between the player and somebody with something to say.")]
        public bool isPet;

        [Tooltip("Not a person at all: something in the room to look at, or a door. It has no picture " +
                 "of its own, so a tap is measured against where the thing it stands for is.")]
        public bool isThing;
        [HideInInspector] public Vector3 seenAt;

        [Tooltip("He comes along. Companion moves him, and he never gets between the player and anything else.")]
        public bool tagsAlong;

        [Tooltip("How close is close enough. Zero means as close as for anybody.")]
        public float reach;

        [Tooltip("How far off a tap still does it without walking over there first.")]
        public float tapReach;

        [Header("Voice")]
        [Tooltip("The blip played as this character's lines type out.")]
        public AudioClip voice;

        [Tooltip("Pitch multiplier on the blip. Lets one clip serve a range of registers.")]
        public float voicePitch = 1f;

        [Header("Animation")]
        public SpriteRenderer spriteRenderer;
        public Sprite[] downFrames;
        public Sprite[] leftFrames;
        public Sprite[] rightFrames;
        public Sprite[] upFrames;

        [Header("Presence")]
        [Tooltip("How close the player must be before he turns to face them.")]
        public float noticeRadius = 3.5f;
        [Tooltip("Height of the idle bob, in world units. Small is better.")]
        public float bobHeight = 0.045f;
        public float bobSpeed = 2.2f;

        private Transform _player;
        private Vector3 _restPosition;
        private float _phase;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _restPosition = transform.localPosition;

            // Randomised so two characters in one room never breathe in lockstep.
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Start()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) _player = player.transform;
        }

        private void Update()
        {
            if (isPet || isThing || tagsAlong) return;   // Dog has him, or there is nobody there

            Bob();
            FacePlayer();
        }

        private void Bob()
        {
            _phase += Time.deltaTime * bobSpeed;
            transform.localPosition = _restPosition + new Vector3(0f, Mathf.Sin(_phase) * bobHeight, 0f);
        }

        private void FacePlayer()
        {
            if (spriteRenderer == null) return;

            Sprite[] set = downFrames;

            if (_player != null)
            {
                Vector3 to = _player.position - transform.position;
                if (to.sqrMagnitude <= noticeRadius * noticeRadius)
                {
                    // Horizontal wins ties, matching how the player's own facing
                    // is chosen, so the two characters never disagree about which
                    // way "beside each other" is.
                    if (Mathf.Abs(to.x) >= Mathf.Abs(to.z))
                        set = to.x < 0f ? leftFrames : rightFrames;
                    else
                        set = to.z > 0f ? upFrames : downFrames;
                }
            }

            if (set != null && set.Length > 0) spriteRenderer.sprite = set[0];
        }

        /// <summary>What the prompt reads when the player is in range.</summary>
        public string Prompt => $"{examineVerb} {displayName}   {InputStyle.ExamineHint}";
    }
}
