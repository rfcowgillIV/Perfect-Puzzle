using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The title screen: a house in the snow, looked at from a few places,
    /// that opens like a dollhouse when you take the case.
    ///
    /// Every case in the game is a room in it, and the one behind the front
    /// doors is home. Nothing says so. It is there to be noticed on the way
    /// back out.
    ///
    /// The opening is about seven seconds and any key or tap ends it, because
    /// the second time somebody presses play they want to play.
    /// </summary>
    public class MansionTitle : MonoBehaviour
    {
        [Serializable]
        public struct View
        {
            public Vector3 from, to;           // where the camera drifts
            public Vector3 lookFrom, lookTo;   // and what it watches meanwhile
            public float fieldOfView, seconds;
        }

        public Camera cam;
        public View[] tour;
        public View opened;                    // from: the whole front. to: pushing in on home
        public Transform doorLeft, doorRight, doorGlass;
        public float doorAngle = 112f;
        public Light[] rooms;                  // in the order the cases are played
        public Transform hourHand, minuteHand; // stopped at nine, until somebody winds it. See Woods
        public CanvasGroup words;
        public Image curtain;

        private const float Fade = 0.7f;
        private const float Settle = 1.7f, Swing = 2.4f, Hold = 1.3f, PushIn = 1.6f;

        private float[] _roomLight;
        private int _view;
        private float _clock;
        private bool _opening, _leaving;
        private Vector3 _startAt, _startLook, _look;
        private float _startFov;

        private void Start()
        {
            _roomLight = new float[rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                _roomLight[i] = rooms[i].intensity;
                rooms[i].intensity = 0f;       // shut up inside a closed house
            }
            Shade(1f);
        }

        /// <summary>Take the case.</summary>
        public void Open()
        {
            if (_opening) return;
            _opening = true;
            _clock = 0f;
            _startAt = cam.transform.position;
            _startLook = _look;
            _startFov = cam.fieldOfView;
            if (words != null) words.interactable = words.blocksRaycasts = false;
        }

        /// <summary>
        /// It has said nine since before anybody pressed play. If he has been
        /// up there and wound it, it is right, here as well.
        /// </summary>
        private void TellTheTime()
        {
            if (!Woods.Wound || hourHand == null || minuteHand == null) return;
            DateTime now = DateTime.Now;
            float hours = now.Hour % 12 + now.Minute / 60f;
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -30f * (hours - 9f));     // drawn pointing at the nine
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -360f * (hours % 1f));
        }

        private void Update()
        {
            TellTheTime();
            _clock += Time.deltaTime;
            if (_opening) Opening(); else Touring();
        }

        private void Touring()
        {
            if (tour == null || tour.Length == 0) return;

            // One view of it, and it keeps still.
            if (Comfort.Calm)
            {
                View still = tour[0];
                Aim(Vector3.Lerp(still.from, still.to, 0.5f), Vector3.Lerp(still.lookFrom, still.lookTo, 0.5f), still.fieldOfView);
                Shade(1f - Mathf.Clamp01(_clock / Fade));
                return;
            }
            View v = tour[_view];
            float t = Mathf.Clamp01(_clock / v.seconds);
            Aim(Vector3.Lerp(v.from, v.to, t), Vector3.Lerp(v.lookFrom, v.lookTo, t), v.fieldOfView);

            // Dark at both ends, so a cut to somewhere else is a blink.
            float edge = Mathf.Min(_clock, v.seconds - _clock) / Fade;
            Shade(1f - Mathf.Clamp01(edge));

            if (_clock < v.seconds) return;
            _clock = 0f;
            _view = (_view + 1) % tour.Length;
        }

        private void Opening()
        {
            if (_clock > 0.5f && Skipped()) { Leave(); return; }

            if (words != null) words.alpha = 1f - Mathf.Clamp01(_clock / 0.5f);

            // The doors, the lamps and the long way in are all one big move.
            if (Comfort.Calm)
            {
                Shade(Mathf.Clamp01(_clock / 1.1f));
                if (_clock > 1.2f) Leave();
                return;
            }

            // Back to the front of the house, unless it is far enough round
            // that flying there would go through a tree. Then blink instead.
            bool far = Vector3.Distance(_startAt, opened.from) > 9f;
            float settle = Ease(_clock / Settle);
            Vector3 at, look; float fov;
            if (far && _clock < Fade) { at = _startAt; look = _startLook; fov = _startFov; }
            else if (far) { at = opened.from; look = opened.lookFrom; fov = opened.fieldOfView; }
            else
            {
                at = Vector3.Lerp(_startAt, opened.from, settle);
                look = Vector3.Lerp(_startLook, opened.lookFrom, settle);
                fov = Mathf.Lerp(_startFov, opened.fieldOfView, settle);
            }

            float dark = far ? 1f - Mathf.Abs(Mathf.Clamp(_clock / Fade, 0f, 2f) - 1f) : 0f;

            float swing = Ease((_clock - Settle) / Swing);
            Turn(doorLeft, doorAngle * swing);
            Turn(doorRight, -doorAngle * swing);
            Turn(doorGlass, doorAngle * 0.9f * Ease((_clock - Settle - 0.5f) / Swing));

            // The lamps on the front face away once it is open, and their glow
            // is drawn a little proud of where they are - enough to show
            // through the back of the wall they hang on.
            if (swing > 0.3f) { Dim(doorLeft); Dim(doorRight); }

            // One room after another, in the order they are played.
            for (int i = 0; i < rooms.Length; i++)
            {
                float on = Mathf.Clamp01((_clock - Settle - 0.35f - i * 0.28f) / 0.35f);
                rooms[i].intensity = _roomLight[i] * on * (1f + 0.35f * Mathf.Sin(on * Mathf.PI));
            }

            float inward = (_clock - Settle - Swing - Hold) / PushIn;
            if (inward > 0f)
            {
                at = Vector3.Lerp(opened.from, opened.to, Ease(inward));
                look = Vector3.Lerp(opened.lookFrom, opened.lookTo, Ease(inward));
                dark = Mathf.Clamp01((inward - 0.55f) / 0.45f);
                if (inward >= 1f) { Leave(); return; }
            }

            Aim(at, look, fov);
            Shade(dark);
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            Shade(1f);
            GameFlow.StartGame();
        }

        private void Aim(Vector3 at, Vector3 look, float fov)
        {
            _look = look;
            cam.transform.position = at;
            cam.transform.LookAt(look);

            // Hold the width on a screen taller than it is wide, up to where
            // the house would start to bend.
            float narrow = Mathf.Min(1f, cam.aspect / (16f / 9f));
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            cam.fieldOfView = Mathf.Min(74f, 2f * Mathf.Atan(half / narrow) * Mathf.Rad2Deg);
        }

        private void Shade(float a)
        {
            if (curtain != null) curtain.color = new Color(0.02f, 0.03f, 0.06f, a);
        }

        private static void Dim(Transform door)
        {
            Transform halos = door != null ? door.Find("Halos") : null;
            if (halos != null) halos.gameObject.SetActive(false);
        }

        private static void Turn(Transform door, float angle)
        {
            if (door != null) door.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static bool Skipped()
        {
            Keyboard k = Keyboard.current;
            if (Pad.Any || (k != null && k.anyKey.wasPressedThisFrame)) return true;
            Pointer p = Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
        }
    }
}
