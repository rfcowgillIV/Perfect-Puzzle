using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// Goes round and round the tree. Nobody has been able to bring themselves
    /// to switch it off.
    ///
    /// The track is drawn by Tools/gen_house_kit.py (TRACK), which has to agree
    /// with the numbers here.
    /// </summary>
    public class LittleTrain : MonoBehaviour
    {
        public Transform[] cars;
        public Vector2 middle = new Vector2(7.95f, 4.62f);
        public Vector2 reach = new Vector2(1.78f, 1.70f);
        public float speed = 0.85f;          // units of track a second
        public float gap = 0.31f;

        private float _at;

        private void Update()
        {
            _at += speed * Time.deltaTime;
            float round = (reach.x + reach.y) / 2f;
            for (int i = 0; i < cars.Length; i++)
            {
                float a = -(_at - i * gap) / round;
                var on = new Vector3(Mathf.Cos(a) * reach.x, 0f, Mathf.Sin(a) * reach.y);
                Vector3 way = new Vector3(Mathf.Sin(a) * reach.x, 0f, -Mathf.Cos(a) * reach.y);
                cars[i].localPosition = new Vector3(middle.x + on.x, cars[i].localPosition.y, middle.y + on.z);

                // Drawn with the engine's funnel to its left, so left is forwards.
                cars[i].localRotation = Quaternion.LookRotation(Vector3.Cross(way.normalized, Vector3.up) * -1f, Vector3.up);
            }
        }
    }
}
