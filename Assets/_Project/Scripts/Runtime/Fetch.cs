using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The stick. He picks one up, taps where it is to go, and both dogs go
    /// after it. One of them brings it back and it is in his hand again, so it
    /// is one tap a throw for as long as anybody likes.
    ///
    /// Nothing is counted out loud and nothing is won. Now and then what comes
    /// back is not the stick.
    /// </summary>
    public class Fetch : MonoBehaviour
    {
        public PlayerController player;
        public Dog[] dogs;
        public Sprite stick;
        public Sprite[] puff;
        public Material material;
        public Button putDown;
        public NearbyPrompt nearby;

        [Tooltip("Where Ollie takes it when he has decided it should go to somebody who will appreciate it.")]
        public Vector3 admirer = new Vector3(2.95f, 0f, 5.0f);

        /// <summary>Something worth stopping for. The room says it.</summary>
        public Action<string> Say;

        private enum Where { Pile, Hand, Air, Snow, Mouth, Admired }

        private const float FlightTime = 0.8f, Height = 1.9f, Furthest = 6.4f, Nearest = 1.3f, GivenUp = 14f;

        private Where _is = Where.Pile;
        private Transform _stick;
        private Vector3 _from, _to;
        private float _t;
        private int _returned;
        private float _callAgain, _thrownAt;
        private Dog _carrier;

        public bool Held => _is == Where.Hand;

        /// <summary>What to say at the foot of the screen while there is nothing nearer to say.</summary>
        public string Remark => _is == Where.Admired ? "Ollie has given it to the snowman." : _returned == 0 ? "The dogs have seen the sticks." : "";

        private void Awake()
        {
            _stick = new GameObject("Stick").transform;
            _stick.SetParent(transform, false);
            // The picture stands on its bottom edge, as everybody's does, and
            // a stick turns about its middle.
            var picture = new GameObject("Picture").transform;
            picture.SetParent(_stick, false);
            var sr = picture.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = stick;
            sr.sharedMaterial = material;
            if (stick != null) picture.localPosition = -stick.bounds.center;
            _stick.gameObject.SetActive(false);

            if (putDown != null)
            {
                putDown.onClick.AddListener(() => { AudioManager.Click(); PutDown(); });
                putDown.gameObject.SetActive(false);
            }
        }

        private void OnDestroy() => Listen(false);

        private void Listen(bool on)
        {
            if (player == null) return;
            player.TapTaken = on ? Throw : (Func<Vector3, bool>)null;
            player.PressTaken = on ? ThrowAhead : (Func<bool>)null;
        }

        public void PickUp()
        {
            if (_is == Where.Hand || _is == Where.Air || _is == Where.Snow || _is == Where.Mouth) return;
            InHand();
            foreach (Dog d in dogs) d.WellDone();     // they know what this is
        }

        public void PutDown()
        {
            _is = Where.Pile;
            _stick.gameObject.SetActive(false);
            Settle();
        }

        private void InHand()
        {
            _is = Where.Hand;
            _carrier = null;
            _stick.gameObject.SetActive(true);
            Settle();
        }

        private void Settle()
        {
            Listen(Held);
            if (putDown != null) putDown.gameObject.SetActive(Held);
        }

        // ------------------------------------------------------------ throwing it

        private bool ThrowAhead()
        {
            Vector3 way = player.CurrentFacing switch
            {
                PlayerController.Facing.Left => Vector3.left,
                PlayerController.Facing.Right => Vector3.right,
                PlayerController.Facing.Up => Vector3.forward,
                _ => Vector3.back
            };
            return Throw(player.transform.position + way * 3.8f);
        }

        /// <summary>Always true: while there is a stick in his hand, a tap is a throw and not a walk.</summary>
        private bool Throw(Vector3 at)
        {
            if (!Held || !player.enabled) return true;

            Vector3 him = player.transform.position, way = at - him;
            way.y = 0f;
            if (way.magnitude < 0.05f) return true;
            float far = Mathf.Clamp(way.magnitude, Nearest, Furthest);

            // As near to where he pointed as it will lie, coming back towards him.
            for (float d = far; d >= Nearest * 0.8f; d -= 0.2f)
            {
                Vector3 p = him + way.normalized * d;
                p.x = Mathf.Clamp(p.x, 0.5f, 9.5f);
                p.z = Mathf.Clamp(p.z, 0.2f, 6.6f);
                if (!FloorRoute.Fits(p, 0.3f, null)) continue;
                Go(p);
                return true;
            }
            return true;
        }

        private void Go(Vector3 to)
        {
            _is = Where.Air;
            _from = _stick.position;
            _to = new Vector3(to.x, 0.07f, to.z);
            _t = 0f;
            _thrownAt = Time.time;
            Settle();
            AudioManager.Swap();
            Debug.Log($"House: threw the stick to {to.x:0.0},{to.z:0.0}.");
            SendThem();
        }

        private void SendThem()
        {
            foreach (Dog d in dogs) d.Chase(new Vector3(_to.x, 0f, _to.z), () => _is != Where.Air, Take, WhereTo, Gave);
        }

        private void Land()
        {
            _is = Where.Snow;
            _t = 0f;
            _callAgain = 4.5f;
            if (puff == null || puff.Length == 0) return;
            var go = new GameObject("Puff");
            go.transform.position = _to;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = material;
            sr.receiveShadows = false;
            go.AddComponent<DriftAway>().Begin(sr, puff, 0.15f, 0.5f, 1.1f);
        }

        // ------------------------------------------------------------ getting it back

        /// <summary>Whoever asks first.</summary>
        private bool Take(Dog who)
        {
            if (_is != Where.Snow) return false;
            _is = Where.Mouth;
            _t = 0f;
            _carrier = who;
            return true;
        }

        private bool ToTheSnowman(Dog who) => _returned > 2 && _returned % 4 == 2 && who.name == "Ollie";

        private Vector3 WhereTo(Dog who)
        {
            if (ToTheSnowman(who)) return admirer;
            Vector3 him = player.transform.position;
            float side = who.transform.position.x < him.x ? -0.75f : 0.75f;
            return new Vector3(him.x + side, 0f, him.z - 0.1f);
        }

        private void Gave(Dog who)
        {
            if (_carrier != who) return;
            bool elsewhere = ToTheSnowman(who);
            _returned++;
            Debug.Log($"House: {who.name} brought it back after {Time.time - _thrownAt:0.0} s, {_returned}{(elsewhere ? ", to the snowman" : "")}.");
            if (elsewhere)
            {
                _carrier = null;
                _is = Where.Admired;
                _stick.SetPositionAndRotation(new Vector3(admirer.x - 0.35f, 0.07f, admirer.z), Quaternion.Euler(0f, 0f, 8f));
                return;
            }
            InHand();

            string worthSaying = HouseText.Fetched(_returned, who.name);
            if (worthSaying != null) Say?.Invoke(worthSaying);
        }

        private void Update()
        {
            _t += Time.deltaTime;
            switch (_is)
            {
                case Where.Hand:
                    bool left = player.CurrentFacing == PlayerController.Facing.Left;
                    bool behind = player.CurrentFacing == PlayerController.Facing.Up;
                    _stick.position = player.transform.position + new Vector3(left ? -0.27f : 0.27f, -0.02f, behind ? 0.05f : -0.08f);
                    _stick.rotation = Quaternion.Euler(0f, 0f, left ? -62f : 62f);
                    break;

                case Where.Air:
                    float k = Mathf.Clamp01(_t / FlightTime);
                    Vector3 p = Vector3.Lerp(_from, _to, k);
                    p.y += 4f * Height * k * (1f - k);
                    _stick.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, 1080f * k * (_to.x < _from.x ? 1f : -1f)));
                    if (k >= 1f) Land();
                    break;

                case Where.Snow:
                    // Somebody was being petted, or had found a smell. They
                    // are told again, and in the end one of them just has it:
                    // nobody should have to go looking for a stick.
                    if (_t > GivenUp) { _carrier = dogs[_returned % dogs.Length]; Gave(_carrier); }
                    else if (_t > _callAgain) { _callAgain += 4.5f; SendThem(); }
                    break;

                case Where.Mouth:
                    if (_carrier == null) { PutDown(); break; }
                    // Whatever has kept him, he has had long enough.
                    if (_t > GivenUp * 0.6f) { Gave(_carrier); break; }
                    _stick.SetPositionAndRotation(_carrier.Mouth, Quaternion.identity);
                    break;
            }
            if (nearby != null) nearby.instead = Held && player.enabled ? (Pad.Used ? $"Face where you want to throw it.   [{Pad.Name("A")}]" : Pointer.current is Touchscreen ? "Tap where you want to throw it." : "Click where you want to throw it.   [E]") : null;
        }

        /// <summary>For Escape, which should put a stick down before it is the menu.</summary>
        public bool Drop()
        {
            if (!Held) return false;
            PutDown();
            return true;
        }

#if UNITY_EDITOR
        private void Reset() => player = FindFirstObjectByType<PlayerController>();
#endif
    }
}
