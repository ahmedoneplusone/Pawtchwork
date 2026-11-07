using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Pawtchwork
{
    // Small uGUI construction kit: procedural rounded sprites, palette-styled panels, labels and buttons.
    public static class UiKit
    {
        static Sprite _round, _circle, _shadow, _pill;
        static TMP_FontAsset _bold, _regular;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        public static TMP_FontAsset Bold
        {
            get
            {
                if (_bold == null) _bold = Resources.Load<TMP_FontAsset>("Fonts/SnigletBold SDF");
                if (_bold == null) _bold = TMP_Settings.defaultFontAsset;
                return _bold;
            }
        }

        public static TMP_FontAsset Regular
        {
            get
            {
                if (_regular == null) _regular = Resources.Load<TMP_FontAsset>("Fonts/SnigletRegular SDF");
                if (_regular == null) _regular = Bold;
                return _regular;
            }
        }

        static Sprite MakeRounded(int size, float radius, float softness, string name, float shadowBlur = 0f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px0 = Mathf.Abs(x + 0.5f - half) - (half - radius - shadowBlur);
                    float py0 = Mathf.Abs(y + 0.5f - half) - (half - radius - shadowBlur);
                    float d = new Vector2(Mathf.Max(px0, 0f), Mathf.Max(py0, 0f)).magnitude + Mathf.Min(Mathf.Max(px0, py0), 0f) - radius;
                    float a = shadowBlur > 0f ? Mathf.Clamp01(1f - (d + shadowBlur) / (shadowBlur * 2f)) : Mathf.Clamp01(0.5f - d / softness);
                    if (shadowBlur > 0f) a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            float border = radius + shadowBlur + 2f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        public static Sprite Round => _round != null ? _round : (_round = MakeRounded(128, 40f, 1.4f, "uiRound"));
        public static Sprite Circle => _circle != null ? _circle : (_circle = MakeRounded(128, 63f, 1.4f, "uiCircle"));
        public static Sprite Pill => _pill != null ? _pill : (_pill = MakeRounded(128, 63f, 1.4f, "uiPill"));
        public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = MakeRounded(128, 30f, 1f, "uiShadow", 18f));

        public static Sprite Icon(string name)
        {
            if (_icons.TryGetValue(name, out var s) && s != null) return s;
            var t = TexGen.UiIcon(name);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            _icons[name] = s;
            return s;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static UnityEngine.UI.Image Image(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        // rounded card with a soft lavender drop shadow; content goes under the returned root (drawn above the face)
        public static RectTransform Card(Transform parent, string name, Color color, out UnityEngine.UI.Image face, bool raycast = true)
        {
            var root = Rect(name, parent);
            var sh = Image(root, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.35f), Shadow);
            Stretch(sh.rectTransform, -14, -6, -14, -26);
            face = Image(root, "Face", color, Round, raycast);
            Stretch(face.rectTransform);
            return root;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, bool bold = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? Bold : Regular;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static UnityEngine.UI.Button Button(Transform parent, string name, string label, Color color, Vector2 size, float fontSize = 54f, string icon = null, Color? labelColor = null)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = size;
            var shadow = Image(rt, "Shadow", Palette.WithAlpha(Color.Lerp(color, Palette.Ink, 0.55f), 1f), Round);
            Stretch(shadow.rectTransform, 0, 10, 0, -10);
            var face = Image(rt, "Face", color, Round, true);
            Stretch(face.rectTransform);
            var hl = Image(face.rectTransform, "Shine", Palette.WithAlpha(Color.white, 0.18f), Round);
            Stretch(hl.rectTransform, 10, 8, 10, size.y * 0.52f);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.normalColor = Color.white; colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.92f, 0.9f, 0.92f, 1f); colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            var nav = btn.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; btn.navigation = nav;
            rt.gameObject.AddComponent<PressFx>();
            Color lc = labelColor ?? Palette.Paper;
            if (!string.IsNullOrEmpty(icon))
            {
                var ic = Image(face.rectTransform, "Icon", lc, Icon(icon));
                float s = Mathf.Min(size.x, size.y) * 0.56f;
                if (string.IsNullOrEmpty(label)) Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                else Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(size.y * 0.25f, 0f), new Vector2(s, s));
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(face.rectTransform, "Label", label, fontSize, lc);
                Stretch(t.rectTransform, string.IsNullOrEmpty(icon) ? 12 : size.y * 0.8f, 4, 12, 8);
            }
            return btn;
        }

        public static UnityEngine.UI.Image Scrim(Transform parent, float alpha = 0.6f)
        {
            var s = Image(parent, "Scrim", Palette.WithAlpha(Palette.Ink, alpha), null, true);
            Stretch(s.rectTransform);
            return s;
        }
    }
}
