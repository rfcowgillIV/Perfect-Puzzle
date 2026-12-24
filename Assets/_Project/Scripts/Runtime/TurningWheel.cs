using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Turns a wheel. The workshop's machine is made of these, and each one's
    /// speed is set by its teeth, so meshed wheels stay meshed.
    /// </summary>
    public class TurningWheel : MonoBehaviour
    {
        public float degreesPerSecond = 20f;

        private void Update() =>
            transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * degreesPerSecond % 360f);
    }
}
