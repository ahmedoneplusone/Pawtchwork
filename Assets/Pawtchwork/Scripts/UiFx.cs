using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Shared UI motion: panels that bounce in with a little wobble while their buttons follow one by one, panels that
    // tuck away again, things that drop in from above, and bursts of tiny stars and hearts.
    public static class UiFx
    {
        static readonly Dictionary<Graphic, float> _alpha = new Dictionary<Graphic, float>();
        static readonly Dictionary<RectTransform, Vector2> _home = new Dictionary<RectTransform, Vector2>();

        static float BaseAlpha(Graphic g)
        {
            if (!_alpha.TryGetValue(g, out float a)) _alpha[g] = a = g.color.a;
            return a;
        }

        // where a moving element rests (remembered the first time it is animated)
        public static Vector2 Home(RectTransform rt)
        {
            if (!_home.TryGetValue(rt, out var p)) _home[rt] = p = rt.anchoredPosition;
            return p;
        }

        // it rests somewhere else now (left-handed mode mirrors the HUD)
        public static void Rehome(RectTransform rt) { if (rt != null) _home[rt] = rt.anchoredPosition; }

        static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

        static CanvasGroup Group(Component c)
        {
            var g = c.GetComponent<CanvasGroup>();
            if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
            return g;
        }

        static readonly HashSet<string> Skin = new HashSet<string> { "Shadow", "Outline", "Face", "Gloss", "Dots", "Stitches", "Ribbon" };

        // a panel (root with a Scrim and a Card) bounces in: the card rises with a wobble, the ribbon unrolls, and
        // the card's buttons and rows pop up one after another
        public static IEnumerator ModalIn(RectTransform root, string cardName = "Card", float kidsAt = 0.1f)
        {
            var card = root.Find(cardName) as RectTransform;
            if (card == null) yield break;
            var scrimT = root.Find("Scrim");
            var scrim = scrimT != null ? scrimT.GetComponent<Image>() : null;
            float sa = scrim != null ? BaseAlpha(scrim) : 0f;
            Vector2 home = Home(card);
            var cg = Group(card);
            cg.alpha = 1f;
            var rib = card.Find("Ribbon") as RectTransform;
            var kids = new List<RectTransform>();
            foreach (Transform ch in card)
            {
                if (Skin.Contains(ch.name) || !ch.gameObject.activeSelf) continue;
                if (ch.GetComponent<Button>() != null || ch.name.EndsWith("Row")) kids.Add((RectTransform)ch);
            }
            const float dur = 0.42f, step = 0.045f, kidDur = 0.3f;
            float first = kidsAt;
            for (int i = 0; i < kids.Count; i++)
            {
                var fx = kids[i].GetComponent<PressFx>();
                if (fx != null) fx.Pop(0.5f, first + step * i);
                else kids[i].localScale = Vector3.one * 0.6f;
            }
            float end = Mathf.Max(dur, first + step * kids.Count + kidDur);
            for (float el = 0f; ; el += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(el / dur), e = Ease.OutBack(t), f = Ease.OutCubic(Mathf.Clamp01(el / 0.22f));
                if (scrim != null) SetAlpha(scrim, sa * f);
                card.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, e);
                card.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-3.5f, 0f, e));
                card.anchoredPosition = home + new Vector2(0f, Mathf.LerpUnclamped(-56f, 0f, e));
                if (rib != null) rib.localScale = new Vector3(Mathf.LerpUnclamped(0.2f, 1f, Ease.OutBack(Mathf.Clamp01((el - 0.07f) / 0.34f))), 1f, 1f);
                for (int i = 0; i < kids.Count; i++)
                    if (kids[i].GetComponent<PressFx>() == null)
                        kids[i].localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(Mathf.Clamp01((el - first - step * i) / kidDur)));
                if (el >= end) break;
                yield return null;
            }
            if (scrim != null) SetAlpha(scrim, sa);
            card.localScale = Vector3.one; card.localRotation = Quaternion.identity; card.anchoredPosition = home;
            if (rib != null) rib.localScale = Vector3.one;
        }

        // the panel tucks away (a quick shrink and fade), then hides
        public static IEnumerator ModalOut(RectTransform root, string cardName = "Card")
        {
            var card = root.Find(cardName) as RectTransform;
            var scrimT = root.Find("Scrim");
            var scrim = scrimT != null ? scrimT.GetComponent<Image>() : null;
            float sa = scrim != null ? BaseAlpha(scrim) : 0f;
            CanvasGroup cg = card != null ? Group(card) : null;
            yield return Ease.Tween(0.15f, t =>
            {
                if (scrim != null) SetAlpha(scrim, sa * (1f - t));
                if (card != null) { card.localScale = Vector3.one * Mathf.Lerp(1f, 0.86f, t); cg.alpha = 1f - t; }
            }, Ease.OutCubic);
            root.gameObject.SetActive(false);
            if (scrim != null) SetAlpha(scrim, sa);
            if (card != null) { card.localScale = Vector3.one; cg.alpha = 1f; }
        }

        // drops in from above and bounces onto its place
        public static IEnumerator DropIn(RectTransform rt, float delay, float height = 190f, float duration = 0.5f)
        {
            if (rt == null) yield break;
            Vector2 home = Home(rt);
            rt.anchoredPosition = home + new Vector2(0f, height);
            for (float d = 0f; d < delay; d += Time.unscaledDeltaTime) yield return null;
            yield return Ease.Tween(duration, t => rt.anchoredPosition = home + new Vector2(0f, Mathf.LerpUnclamped(height, 0f, t)), Ease.OutBack);
            rt.anchoredPosition = home;
        }

        // a pendulum swing that settles (a sewn-on label caught by a breeze)
        public static IEnumerator Swing(RectTransform rt, float rest, float amp = 9f, float duration = 1.1f)
        {
            yield return Ease.Tween(duration, t => rt.localRotation = Quaternion.Euler(0f, 0f, rest + amp * Mathf.Exp(-4f * t) * Mathf.Sin(t * 19f)), t => t);
            rt.localRotation = Quaternion.Euler(0f, 0f, rest);
        }

        // little stars and hearts flying out of a point, then fading
        public static void Burst(MonoBehaviour host, RectTransform parent, Vector2 at, int count, float reach, params Color[] colors)
        {
            if (host == null || parent == null || !host.isActiveAndEnabled) return;
            host.StartCoroutine(BurstRoutine(parent, at, count, reach, colors));
        }

        static IEnumerator BurstRoutine(RectTransform parent, Vector2 at, int count, float reach, Color[] colors)
        {
            var bits = new List<RectTransform>();
            var vel = new List<Vector2>();
            var spin = new List<float>();
            for (int i = 0; i < count; i++)
            {
                bool heart = i % 3 == 2;
                var img = UiKit.Image(parent, "Bit", colors.Length > 0 ? colors[i % colors.Length] : Color.white, heart ? UiKit.Icon("heart") : UiKit.Icon("star"));
                float s = Random.Range(26f, 44f) * (heart ? 0.9f : 1f);
                UiKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(s, s));
                img.preserveAspect = true;
                float a = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                bits.Add(img.rectTransform);
                vel.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach * Random.Range(2.2f, 3.2f) + new Vector2(0f, reach * 0.8f));
                spin.Add(Random.Range(-260f, 260f));
            }
            const float life = 0.7f;
            for (float el = 0f; el < life; el += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime, k = el / life;
                for (int i = 0; i < bits.Count; i++)
                {
                    if (bits[i] == null) continue;
                    vel[i] = vel[i] * (1f - 3.2f * dt) + new Vector2(0f, -reach * 5f * dt);
                    bits[i].anchoredPosition += vel[i] * dt;
                    bits[i].localRotation = Quaternion.Euler(0f, 0f, spin[i] * el);
                    bits[i].localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.3f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 0.2f, (k - 0.15f) / 0.85f));
                }
                yield return null;
            }
            foreach (var b in bits) if (b != null) Object.Destroy(b.gameObject);
        }
    }
}
