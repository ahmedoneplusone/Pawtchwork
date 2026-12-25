using UnityEngine;

namespace Pawtchwork
{
    // a soft shine that sweeps across a button's face every few seconds (the face masks it to its shape)
    public sealed class UiShine : MonoBehaviour
    {
        public float Every = 3.6f, Sweep = 0.55f;
        RectTransform _rt, _face;
        float _phase;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _face = (RectTransform)transform.parent;
            _phase = Random.Range(0f, Every);
        }

        void Update()
        {
            float w = _face.rect.width;
            float t = Mathf.Repeat(Time.unscaledTime + _phase, Every) / Sweep;
            _rt.anchoredPosition = new Vector2(Mathf.Lerp(-80f, w + 80f, Mathf.Clamp01(t)), 0f);
        }
    }
}
