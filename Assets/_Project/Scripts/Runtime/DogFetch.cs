using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PerfectPuzzle.Runtime
{
    /// <summary>What a dog does about a stick. Fetch has the stick; this is only his half.</summary>
    public partial class Dog
    {
        /// <summary>Where something he is carrying would be.</summary>
        public Vector3 Mouth => transform.position + new Vector3(_facingRight ? 0.27f : -0.27f, 0.02f - (transform.position.y - _floorY - _lift), -0.07f);

        /// <param name="landed">It has come down.</param>
        /// <param name="take">True if he was the first to it.</param>
        /// <param name="whereTo">Where he is taking it. Asked again as he goes, because people move.</param>
        /// <param name="gave">He has put it down.</param>
        public void Chase(Vector3 at, Func<bool> landed, Func<Dog, bool> take, Func<Dog, Vector3> whereTo, Action<Dog> gave)
        {
            if (_petting || _settled) return;
            _asleep = false;
            Begin(Chasing(at, landed, take, whereTo, gave));
        }

        private IEnumerator Chasing(Vector3 at, Func<bool> landed, Func<Dog, bool> take, Func<Dog, Vector3> whereTo, Action<Dog> gave)
        {
            _taken = true;       // walking past him now is not coming to pet him
            Face(at);
            if (Random.value < 0.5f) Yap(0.8f);
            yield return Wait(Random.Range(0.02f, 0.3f));
            yield return GoRound(at, topSpeed * Random.Range(0.72f, 0.95f), () => Flat(at - transform.position).magnitude < 0.3f);

            Face(at);
            while (!landed()) { Do("bow", 9f); yield return null; }

            if (take(this))
            {
                Do("sniff", 9f);
                yield return Wait(0.22f);
                // Beside him if there is room, but his brother is very often
                // standing exactly there, and near enough is near enough.
                bool There(float close) => Flat(whereTo(this) - transform.position).magnitude < close;
                float since = Time.time;
                for (int tries = 0; tries < 6 && !There(0.45f) && !(tries > 0 && There(0.95f)) && Time.time - since < 7f; tries++)
                {
                    Vector3 to = whereTo(this);
                    yield return GoRound(to, topSpeed * 0.62f, () => Flat(whereTo(this) - to).magnitude > 0.8f || Time.time - since > 7f);
                }
                if (_player != null) Face(_player.transform.position);
                gave(this);
                StartCoroutine(Hop());
                Do("bow", 8f);
                yield return Wait(0.5f);
                if (Random.value < 0.4f) Heart();
                yield return Bark(1);
                Do("wag", 12f);
                yield return Wait(1.4f);
            }
            else
            {
                // Second is also a very good position to be in.
                Do("bow", 9f);
                yield return Bark(Random.Range(1, 3));
                Vector3 to = _player.transform.position + new Vector3(transform.position.x < _player.transform.position.x ? -1.35f : 1.35f, 0f, -0.45f);
                yield return GoRound(to, topSpeed * 0.6f);
                Face(_player.transform.position);
                Do("wag", 11f);
                yield return Wait(1.6f);
            }

            _taken = false;
            _energy = Mathf.Max(0.12f, _energy - 0.03f);
            _noticeAgain = Time.time + 6f;
            yield return Potter();
        }
    }
}
