using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Keeps the diorama framing while following the detective: the camera holds
    /// its angle and distance and only slides, so the room never spins.
    /// Movement is damped so small steps don't jitter the whole view.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 7f, -6.5f);
        public float smoothTime = 0.22f;

        [Header("Bounds")]
        [Tooltip("Keeps the camera inside the room so it never shows past the walls.")]
        public bool clampToBounds = true;
        public Vector2 minXZ = new Vector2(2f, -3f);
        public Vector2 maxXZ = new Vector2(9f, 3f);

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;

            if (clampToBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minXZ.x, maxXZ.x);
                desired.z = Mathf.Clamp(desired.z, minXZ.y, maxXZ.y);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired,
                                                    ref _velocity, smoothTime);
        }
    }
}
