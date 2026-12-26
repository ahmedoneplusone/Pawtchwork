using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // uGUI construction kit in a "felt, paper and thread" craft style: warm cocoa outlines, flat felt buttons with a
    // stitched seam and a lip to press into, paper notes, washi-tape titles, paw prints. Lilita One for display text
    // (white with a cocoa outline), Fredoka for body text. All art is procedural (UiKit2.cs has the special pieces:
    // the paw-print button, the calendar tile, the star rosette, the tape).
    public static partial class UiKit
    {
        static Sprite _round, _roundSmall, _circle, _shadow, _pill, _dots, _starFull, _starEmpty, _tail;
        static TMP_FontAsset _display, _body, _bodyBold;
        static Material _displayOutline, _bodyOutline, _nameTag;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        public const float Outline = 6f;
        // the outline and lettering colour of the whole UI: a warm cocoa brown (softer than black ink)
        public static readonly Color Line = Palette.Hex("#5A3A31");

        // ------------------------------------------------------------------ fonts
        static TMP_FontAsset LoadFont(ref TMP_FontAsset cache, string path, string fallback)
        {
            if (cache == null) cache = Resources.Load<TMP_FontAsset>(path);
            if (cache == null && fallback != null) cache = Resources.Load<TMP_FontAsset>(fallback);
            if (cache == null) cache = TMP_Settings.defaultFontAsset;
            return cache;
        }

        public static TMP_FontAsset Display => LoadFont(ref _display, "Fonts/LilitaOne SDF", "Fonts/SnigletBold SDF");
        public static TMP_FontAsset Body => LoadFont(ref _body, "Fonts/Fredoka SDF", "Fonts/SnigletRegular SDF");
        public static TMP_FontAsset BodyBold => LoadFont(ref _bodyBold, "Fonts/FredokaBold SDF", "Fonts/SnigletBold SDF");
        public static TMP_FontAsset Bold => Display;
        public static TMP_FontAsset Regular => Body;

        // outline presets are saved as assets by PawSetup so their shader variants ship in builds
        static Material Preset(ref Material cache, string path, TMP_FontAsset font, float outline, bool underlay, float dilate)
        {
            if (cache != null) return cache;
            var asset = Resources.Load<Material>(path);
            if (asset != null && font != null && asset.GetTexture(ShaderUtilities.ID_MainTex) == font.atlasTexture)
            {
                cache = new Material(asset) { name = asset.name + " (warm)" };
                cache.SetColor(ShaderUtilities.ID_OutlineColor, Line);
                if (underlay) cache.SetColor(ShaderUtilities.ID_UnderlayColor, Palette.WithAlpha(Line, 0.5f));
                return cache;
            }
            cache = new Material(font.material) { name = path + " (runtime)" };
            cache.EnableKeyword(ShaderUtilities.Keyword_Outline);
            cache.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            cache.SetColor(ShaderUtilities.ID_OutlineColor, Line);
            cache.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            if (underlay)
            {
                cache.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                cache.SetColor(ShaderUtilities.ID_UnderlayColor, Palette.WithAlpha(Line, 0.5f));
                cache.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.75f);
                cache.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
                cache.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
            }
            return cache;
        }

        public static Material DisplayOutline => Preset(ref _displayOutline, "Fonts/LilitaOne Outline", Display, 0.24f, true, 0.18f);
        public static Material BodyOutline => Preset(ref _bodyOutline, "Fonts/FredokaBold Outline", BodyBold, 0.22f, false, 0.12f);
        public static Material NameTagMaterial
        {
            get
            {
                var m = Preset(ref _nameTag, "Fonts/LilitaOne NameTag", Display, 0.3f, false, 0.2f);
                m.renderQueue = 3400;
                return m;
            }
        }

        // ------------------------------------------------------------------ sprites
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

        static Sprite FromTex(Texture2D t, Vector4 border = default)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Sprite Round => _round != null ? _round : (_round = MakeRounded(128, 40f, 1.4f, "uiRound"));
        public static Sprite RoundSmall => _roundSmall != null ? _roundSmall : (_roundSmall = MakeRounded(96, 22f, 1.4f, "uiRoundSmall"));
        public static Sprite Circle => _circle != null ? _circle : (_circle = MakeRounded(128, 63f, 1.4f, "uiCircle"));
        public static Sprite Pill => _pill != null ? _pill : (_pill = MakeRounded(128, 63f, 1.4f, "uiPill"));
        public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = MakeRounded(128, 30f, 1f, "uiShadow", 18f));
        public static Sprite Dots => _dots != null ? _dots : (_dots = FromTex(TexGen.Dots));
        public static Sprite StarFull => _starFull != null ? _starFull : (_starFull = FromTex(TexGen.UiStar(true)));
        public static Sprite StarEmpty => _starEmpty != null ? _starEmpty : (_starEmpty = FromTex(TexGen.UiStar(false)));
        public static Sprite RibbonTail => _tail != null ? _tail : (_tail = FromTex(TexGen.RibbonTail));

        public static Sprite Icon(string name)
        {
            if (_icons.TryGetValue(name, out var s) && s != null) return s;
            var t = TexGen.ExtraIcon(name) ?? TexGen.UiIcon(name);
            s = FromTex(t);
            _icons[name] = s;
            return s;
        }

        // the thread colour that shows on a fabric of this colour
        public static Color SeamColor(Color face) => IsPaper(face) ? Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f) : Palette.WithAlpha(Color.white, 0.6f);
        public static bool IsPaper(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b > 0.86f;

        public static Color Shade(Color c, float k) => k < 0f ? Color.Lerp(c, Line, -k) : Color.Lerp(c, Color.white, k);

        // ------------------------------------------------------------------ layout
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

        public static Image Image(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false, float cornerScale = 1f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.pixelsPerUnitMultiplier = cornerScale;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        // tiled polka dots over a panel face
        public static Image DotsOverlay(Transform parent, Color c, float inset)
        {
            var d = Image(parent, "Dots", c, Dots);
            d.type = UnityEngine.UI.Image.Type.Tiled;
            d.pixelsPerUnitMultiplier = 1.3f;
            Stretch(d.rectTransform, inset, inset, inset, inset);
            return d;
        }

        // outlined sticker card; content goes under the returned root (drawn above the face)
        public static RectTransform Card(Transform parent, string name, Color color, out Image face, bool raycast = true, bool dots = false)
        {
            var root = Rect(name, parent);
            var sh = Image(root, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.32f), Shadow);
            Stretch(sh.rectTransform, -12, 4, -12, -24);
            var ol = Image(root, "Outline", Line, Round, raycast);
            Stretch(ol.rectTransform);
            face = Image(root, "Face", color, Round, false, 40f / 34f);
            Stretch(face.rectTransform, Outline, Outline, Outline, Outline);
            if (dots) DotsOverlay(root, Palette.WithAlpha(Shade(color, -0.35f), 0.07f), Outline + 6f);
            // a coloured card is felt, with a sewn seam just inside its edge; a paper note stays plain
            if (!IsPaper(color)) Stitches.Add(root, SeamColor(color), 40f, Outline + 11f);
            return root;
        }

        // ------------------------------------------------------------------ text
        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, bool bold = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? Display : Body;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        // white display text with an ink outline and a drop shadow
        public static TextMeshProUGUI Title(Transform parent, string name, string text, float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Label(parent, name, text, size, color ?? Color.white, true, align);
            t.fontSharedMaterial = DisplayOutline;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        // ------------------------------------------------------------------ buttons
        // chunky 3D button: ink outline, darker lip underneath, glossy face; the face sinks while pressed
        public static Button Button(Transform parent, string name, string label, Color color, Vector2 size, float fontSize = 54f, string icon = null, Color? labelColor = null, bool round = false)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = size;
            var sprite = round ? Circle : Round;
            float rad = round ? 63f : 40f;
            float lip = Mathf.Clamp(size.y * 0.085f, 7f, 12f);
            var sh = Image(rt, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.3f), Shadow);
            Stretch(sh.rectTransform, -8, lip + 4, -8, -lip - 14);
            var ol = Image(rt, "Outline", Line, sprite, true);
            Stretch(ol.rectTransform);
            var lipImg = Image(rt, "Lip", Shade(color, -0.28f), sprite, false, rad / (rad - Outline));
            Stretch(lipImg.rectTransform, Outline, Outline, Outline, Outline);
            var top = Rect("Top", rt);
            Stretch(top, 0, 0, 0, 0);
            var face = Image(top, "Face", color, sprite, false, rad / (rad - Outline));
            Stretch(face.rectTransform, Outline, Outline, Outline, Outline + lip);
            // a felt patch: a stitched seam runs round the face
            float small = Mathf.Min(size.x, size.y);
            var seam = Stitches.Add(top, Palette.WithAlpha(Color.white, 0.62f), round ? 999f : rad - Outline, small < 110f ? 6.5f : 8.5f, small < 110f ? 0.78f : 1f);
            Stretch(seam.rectTransform, Outline, Outline, Outline, Outline + lip);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = ol;
            btn.transition = Selectable.Transition.None;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            var fx = rt.gameObject.AddComponent<PressFx>();
            fx.Top = top; fx.Lip = lip;

            Color lc = labelColor ?? Color.white;
            var content = Rect("Content", top);
            Stretch(content, Outline, Outline, Outline, Outline + lip);
            if (!string.IsNullOrEmpty(icon))
            {
                float s = Mathf.Min(size.x, size.y - lip) * (string.IsNullOrEmpty(label) ? 0.5f : 0.46f);
                var ish = Image(content, "IconShadow", Palette.WithAlpha(Line, 0.3f), Icon(icon));
                var ic = Image(content, "Icon", lc, Icon(icon));
                if (string.IsNullOrEmpty(label))
                {
                    Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                    Place(ish.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(s, s));
                }
                else
                {
                    Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(size.y * 0.22f, 0f), new Vector2(s, s));
                    Place(ish.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(size.y * 0.22f, -4f), new Vector2(s, s));
                }
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Title(content, "Label", label, fontSize, lc);
                t.enableAutoSizing = true; t.fontSizeMax = fontSize; t.fontSizeMin = fontSize * 0.6f;
                Stretch(t.rectTransform, string.IsNullOrEmpty(icon) ? 14 : size.y * 0.78f, 2, 14, 6);
            }
            return btn;
        }

        // the main button of a screen: it breathes gently and gives a happy little wiggle now and then
        public static void Feature(Button b)
        {
            var fx = b.GetComponent<PressFx>();
            if (fx != null) { fx.Breathe = true; fx.Wiggle = true; }
        }

        public static Button RoundButton(Transform parent, string name, string icon, Color color, float size)
        {
            return Button(parent, name, null, color, new Vector2(size, size), 40f, icon, null, true);
        }

        // ------------------------------------------------------------------ ribbons, chips, stars
        // a title on a strip of washi tape: pastel, a little see-through, pinked ends, tiny paw prints printed on it,
        // stuck on at a slight tilt (it used to be a ribbon; callers still find the label as "Text")
        public static RectTransform Ribbon(Transform parent, string name, string text, Color color, float width, float height = 118f, float fontSize = 66f)
        {
            var root = Rect(name, parent);
            float h = Mathf.Round(height * 0.84f);
            root.sizeDelta = new Vector2(width, h);
            Color tc = Color.Lerp(color, Color.white, 0.32f); tc.a = 0.95f;
            var shadow = Image(root, "Shadow", Palette.WithAlpha(Line, 0.12f), TapeSprite);
            Stretch(shadow.rectTransform, 2, 7, -2, -7);
            var tape = Image(root, "Face", tc, TapeSprite);
            Stretch(tape.rectTransform);
            var print = Image(root, "Print", Palette.WithAlpha(Color.white, 0.5f), TapePaws);
            print.type = UnityEngine.UI.Image.Type.Tiled;
            Stretch(print.rectTransform, 20, 0, 20, 0);
            var t = Label(root, "Text", text, fontSize, Line, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMax = fontSize * 0.92f; t.fontSizeMin = fontSize * 0.5f;
            Stretch(t.rectTransform, 36, 2, 36, 4);
            int hash = 0; foreach (char ch in name) hash = hash * 31 + ch;
            root.localRotation = Quaternion.Euler(0f, 0f, (hash & 1) == 0 ? -2.2f : 1.8f);
            return root;
        }

        // white lettering with an ink outline, in the rounder body font: for sentences on a coloured sticker
        public static TextMeshProUGUI Sticker(Transform parent, string name, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Label(parent, name, text, size, Color.white, false, align);
            t.font = BodyBold;
            t.fontSharedMaterial = BodyOutline;
            return t;
        }

        public static RectTransform Chip(Transform parent, string name, string icon, Color iconColor, string text, out TextMeshProUGUI label, float height = 84f, Color? faceColor = null)
        {
            var root = Rect(name, parent);
            var sh = Image(root, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.28f), Shadow);
            Stretch(sh.rectTransform, -10, 4, -10, -18);
            var ol = Image(root, "Outline", Line, RoundSmall);
            Stretch(ol.rectTransform);
            var face = Image(root, "Face", faceColor ?? Palette.UiPaper, RoundSmall, false, 22f / 16f);
            Stretch(face.rectTransform, Outline, Outline, Outline, Outline);
            if (faceColor.HasValue)
            {
                var gl = Image(root, "Gloss", Palette.WithAlpha(Color.white, 0.22f), RoundSmall);
                Stretch(gl.rectTransform, Outline + 16f, Outline + 4f, Outline + 16f, height * 0.56f);
            }
            Stitches.Add(root, SeamColor(faceColor ?? Palette.UiPaper), 22f, Outline + 6f, 0.75f);
            float s = height * 0.86f;
            Image ic;
            if (icon == "star") ic = Image(root, "Icon", Color.white, StarFull);
            else ic = Image(root, "Icon", iconColor, Icon(icon));
            Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(height * 0.5f, 2f), new Vector2(s, s));
            label = faceColor.HasValue ? Sticker(root, "Text", text, height * 0.5f, TextAlignmentOptions.Left)
                                       : Label(root, "Text", text, height * 0.5f, Line, true, TextAlignmentOptions.Left);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(label.rectTransform, height * 0.98f, 2, 18, 6);
            return root;
        }

        public static Image Star(Transform parent, string name, bool full, float size)
        {
            var img = Image(parent, name, Color.white, full ? StarFull : StarEmpty);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.preserveAspect = true;
            return img;
        }

        public static Image Scrim(Transform parent, float alpha = 0.6f)
        {
            var s = Image(parent, "Scrim", Palette.WithAlpha(Palette.Hex("#3A2448"), alpha), null, true);
            // past every edge: the pages live inside the safe area, the shade also covers the notch and the home bar
            s.rectTransform.anchorMin = Vector2.zero; s.rectTransform.anchorMax = Vector2.one;
            s.rectTransform.offsetMin = new Vector2(-400, -400); s.rectTransform.offsetMax = new Vector2(400, 400);
            return s;
        }
    }
}
