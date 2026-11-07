using System;
using System.Collections;
using UnityEngine;

namespace Pawtchwork
{
    // Easing curves + a coroutine tween that runs on unscaled time by default (UI keeps moving while paused).
    public static class Ease
    {
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutElastic(float t)
        {
            const float c4 = (2f * Mathf.PI) / 3f;
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true, float delay = 0f)
        {
            if (delay > 0f)
            {
                float d = 0f;
                while (d < delay) { d += unscaled ? Time.unscaledDeltaTime : Time.deltaTime; yield return null; }
            }
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / Mathf.Max(0.0001f, duration))
            {
                apply(ease(t));
                yield return null;
            }
            apply(ease(1f));
        }
    }
}
