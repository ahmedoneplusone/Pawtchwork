using UnityEngine;
using UnityEngine.EventSystems;

namespace Pawtchwork
{
    // Squishy press feedback for every button: the face sinks onto its lip, the button squashes and springs back
    // with a little overshoot, plus its own little sound and a haptic tick. Buttons can also pop in (start small
    // and spring up after a moment) and the main one on a screen can breathe gently to say "tap me".
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Voice { Tap, Back, Go }

        public bool Sound = true;
        public Voice Kind = Voice.Tap;
        public int Note = -1;                // map patches: a kalimba note that climbs along the quilt
        public bool Breathe, Wiggle;
        public RectTransform Top;
        public float Lip;
        float _target = 1f, _scale = 1f, _vel, _press, _pressTarget, _hold = -1f, _holdScale = 1f;
        Vector3 _base = Vector3.one;
        bool _haveBase;

        void Awake() { Base(); }

        void Base()
        {
            if (_haveBase) return;
            _base = transform.localScale;
            _haveBase = true;
        }

        // start at `from` x its size, wait `delay` seconds, then spring up to full size with a bounce
        public void Pop(float from, float delay)
        {
            Base();
            _holdScale = from; _hold = Mathf.Max(0f, delay); _scale = from; _vel = 0f;
            transform.localScale = _base * from;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _target = 0.93f;
            _pressTarget = 1f;
            if (!Sound) return;
            if (Note >= 0) { GameAudio.I?.Note(Note); Haptics.Light(); return; }
            switch (Kind)
            {
                case Voice.Back: GameAudio.I?.Back(); break;
                case Voice.Go: GameAudio.I?.Go(); break;
                default: GameAudio.I?.Click(); break;
            }
            Haptics.Light();
        }

        public void OnPointerUp(PointerEventData e) { _target = 1f; _vel += 3f; _pressTarget = 0f; }
        public void OnPointerExit(PointerEventData e) { _target = 1f; _pressTarget = 0f; }

        void OnDisable()
        {
            _target = 1f; _scale = 1f; _vel = 0f; _press = 0f; _pressTarget = 0f; _hold = -1f;
            Base();
            transform.localScale = _base;
            if (Top != null) Top.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (_hold >= 0f)
            {
                _hold -= Time.unscaledDeltaTime;
                transform.localScale = _base * _holdScale;
                if (_hold >= 0f) return;
                _scale = _holdScale; _vel = 0f;
            }
            _vel += ((_target - _scale) * 420f - _vel * 18f) * dt;
            _scale += _vel * dt;
            float breathe = Breathe && _pressTarget <= 0f ? 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 3.1f) : 1f;
            transform.localScale = _base * (_scale * breathe);
            if (Wiggle)
            {
                // every few seconds a happy little wiggle, like a cat batting at it
                float w = Mathf.Repeat(Time.unscaledTime + 1.3f, 3.6f);
                float ang = w < 0.6f && _pressTarget <= 0f ? 6f * Mathf.Sin(w * Mathf.PI * 5f) * (1f - w / 0.6f) : 0f;
                transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
            if (Top != null)
            {
                _press = Mathf.MoveTowards(_press, _pressTarget, dt * 14f);
                Top.anchoredPosition = new Vector2(0f, -Lip * 0.75f * _press);
            }
        }
    }
}
