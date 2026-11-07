using UnityEngine;
using UnityEngine.EventSystems;

namespace Pawtchwork
{
    // Squishy press feedback for every button: scale down on press, spring back with overshoot, click + tick.
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Sound = true;
        float _target = 1f, _scale = 1f, _vel;
        Vector3 _base = Vector3.one;

        void Awake() { _base = transform.localScale; }

        public void OnPointerDown(PointerEventData e)
        {
            _target = 0.9f;
            if (Sound) { GameAudio.I?.Click(); Haptics.Light(); }
        }

        public void OnPointerUp(PointerEventData e) { _target = 1f; _vel += 3f; }
        public void OnPointerExit(PointerEventData e) { _target = 1f; }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _vel += ((_target - _scale) * 420f - _vel * 18f) * dt;
            _scale += _vel * dt;
            transform.localScale = _base * _scale;
        }
    }
}
