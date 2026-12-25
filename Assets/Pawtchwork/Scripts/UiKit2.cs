using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The special pieces of the craft UI: washi tape, a big paw-print button, a tear-off calendar tile, a star
    // rosette and the tail of a speech bubble. Shapes are signed-distance fields drawn into small textures.
    public static partial class UiKit
    {
        static Sprite _tape, _tapePaws, _tail2, _scallopLine, _scallopFace, _tailLine, _tailFace;
        static readonly Dictionary<string, Sprite> _shapes = new Dictionary<string, Sprite>();

        static Texture2D NewMask(int w, int h, string name, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear };
        }

        static Sprite Finish(Texture2D t, Color32[] px, Vector2 pivot, Vector4 border = default)
        {
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, 100f, 0, SpriteMeshType.FullRect, border);
        }

        static Color32 A(float a) => new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));

        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static float EllipseSdf(float x, float y, float cx, float cy, float rx, float ry, float ang = 0f)
        {
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang), dx = x - cx, dy = y - cy;
            float u = dx * c + dy * s, v = -dx * s + dy * c;
            return (Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry)) - 1f) * Mathf.Min(rx, ry);
        }

        // ------------------------------------------------------------------ washi tape
        // a strip of tape with pinked (zigzag) ends, sliced so it stretches to any width; a little paper grain
        public static Sprite TapeSprite
        {
            get
            {
                if (_tape != null) return _tape;
                const int W = 160, H = 96;
                const float tooth = 8f, per = 12f, x0 = 4f, x1 = W - 4f;
                var px = new Color32[W * H];
                var rnd = new System.Random(4);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = x + 0.5f, v = y + 0.5f;
                        float zig = tooth * Mathf.Abs(Mathf.Repeat(v / per, 1f) - 0.5f) * 2f;
                        float inside = Mathf.Min(Mathf.Min(u - (x0 + zig), (x1 - zig) - u), Mathf.Min(v - 1f, H - 1f - v));
                        float grain = 0.93f + 0.07f * (float)rnd.NextDouble();
                        px[y * W + x] = A(Mathf.Clamp01(inside + 0.5f) * grain);
                    }
                _tape = Finish(NewMask(W, H, "uiTape"), px, new Vector2(0.5f, 0.5f), new Vector4(24, 0, 24, 0));
                return _tape;
            }
        }

        // the print on the tape: tiny paw prints, two rows, tiled along the strip
        public static Sprite TapePaws
        {
            get
            {
                if (_tapePaws != null) return _tapePaws;
                const int W = 64, H = 96;
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = x + 0.5f, v = y + 0.5f, d = 99f;
                        for (int k = 0; k < 2; k++)
                        {
                            float cx = k == 0 ? 18f : 50f, cy = k == 0 ? 76f : 20f;
                            d = Mathf.Min(d, Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - 5f);
                            float[] ox = { -6.5f, -2.3f, 2.3f, 6.5f }, oy = { 5.5f, 9f, 9f, 5.5f };
                            for (int t = 0; t < 4; t++)
                                d = Mathf.Min(d, Mathf.Sqrt((u - cx - ox[t]) * (u - cx - ox[t]) + (v - cy - oy[t]) * (v - cy - oy[t])) - 2.3f);
                        }
                        px[y * W + x] = A(0.5f - d);
                    }
                var t2 = NewMask(W, H, "uiTapePaws", TextureWrapMode.Repeat);
                _tapePaws = Finish(t2, px, new Vector2(0.5f, 0.5f));
                return _tapePaws;
            }
        }

        // ------------------------------------------------------------------ paw-print button
        // the main pad of a paw, sized for a button whose pad half-width is s (canvas units), grown by `grow`
        static Sprite PawPadSprite(float s, float grow, out Vector2 size)
        {
            float m = grow + 4f;
            int W = Mathf.CeilToInt(2f * 0.97f * s + 2f * m), H = Mathf.CeilToInt((0.52f + 1.0f) * s + 2f * m);
            size = new Vector2(W, H);
            string key = "pad" + Mathf.RoundToInt(s) + "_" + Mathf.RoundToInt(grow);
            if (_shapes.TryGetValue(key, out var sp) && sp != null) return sp;
            float oy = H - (0.52f * s + m);          // the pad's origin, in pixels from the bottom
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // the shape is laid out with v pointing down (like a drawing), in units of s
                    float u = (x + 0.5f - W * 0.5f) / s, v = -(y + 0.5f - oy) / s;
                    float d = EllipseSdf(u, v, 0f, 0.12f, 0.86f, 0.6f);
                    d = SMin(d, Mathf.Sqrt((u + 0.52f) * (u + 0.52f) + (v - 0.42f) * (v - 0.42f)) - 0.42f, 0.22f);
                    d = SMin(d, Mathf.Sqrt(u * u + (v - 0.52f) * (v - 0.52f)) - 0.46f, 0.22f);
                    d = SMin(d, Mathf.Sqrt((u - 0.52f) * (u - 0.52f) + (v - 0.42f) * (v - 0.42f)) - 0.42f, 0.22f);
                    px[y * W + x] = A(0.5f - (d * s - grow));
                }
            sp = Finish(NewMask(W, H, key), px, new Vector2(0.5f, oy / H));
            _shapes[key] = sp;
            return sp;
        }

        // the four toe beans: centre (in units of s, v down), radii and tilt
        static readonly Vector4[] Beans =
        {
            new Vector4(-0.98f, -0.62f, 0.27f, 0.34f), new Vector4(-0.36f, -1.0f, 0.29f, 0.37f),
            new Vector4(0.36f, -1.0f, 0.29f, 0.37f), new Vector4(0.98f, -0.62f, 0.27f, 0.34f)
        };
        static readonly float[] BeanTilt = { -0.5f, -0.15f, 0.15f, 0.5f };

        static void PawLayer(RectTransform parent, string name, float s, float grow, Color color, Vector2 at, bool raycast = false)
        {
            var pad = PawPadSprite(s, grow, out Vector2 psize);
            var root = Rect(name, parent);
            Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, Vector2.zero);
            var pi = Image(root, "Pad", color, pad, raycast);
            pi.rectTransform.pivot = pad.pivot / psize;
            Place(pi.rectTransform, new Vector2(0.5f, 0.5f), pi.rectTransform.pivot, Vector2.zero, psize);
            for (int i = 0; i < 4; i++)
            {
                var b = Beans[i];
                var bi = Image(root, "Bean" + i, color, Circle, raycast);
                Place(bi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(b.x * s, -b.y * s), new Vector2(2f * b.z * s + 2f * grow, 2f * b.w * s + 2f * grow));
                bi.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -BeanTilt[i] * Mathf.Rad2Deg);
            }
        }

        // a big paw print that is a button: soft pads with a cocoa outline and a lip, "Play" written on the main pad;
        // the pads sink into the lip when pressed
        public static Button PawButton(Transform parent, string name, string label, Color color, float s, float fontSize)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(2.62f * s, 2.42f * s + 26f);
            const float lip = 14f, ol = 7f;
            Vector2 o = new Vector2(0f, -0.2f * s);
            var sh = Image(rt, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.26f), Shadow);
            Place(sh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), o + new Vector2(0f, -0.3f * s - lip - 10f), new Vector2(2.1f * s, 1.5f * s));
            PawLayer(rt, "LineLip", s, ol, Line, o + new Vector2(0f, -lip));
            PawLayer(rt, "Line", s, ol, Line, o, true);
            PawLayer(rt, "Lip", s, 0f, Shade(color, -0.22f), o + new Vector2(0f, -lip));
            var top = Rect("Top", rt);
            Stretch(top);
            PawLayer(top, "Face", s, 0f, color, o);
            // a squishy shine on every pad
            var shine = Palette.WithAlpha(Color.white, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                var b = Beans[i];
                var hi = Image(top, "Shine" + i, shine, Circle);
                Place(hi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), o + new Vector2((b.x - 0.07f) * s, -(b.y - 0.13f) * s), new Vector2(0.2f * s, 0.13f * s));
                hi.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 17f);
            }
            var hp = Image(top, "ShinePad", shine, Circle);
            Place(hp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), o + new Vector2(-0.36f * s, 0.12f * s), new Vector2(0.4f * s, 0.15f * s));
            hp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 17f);
            var t = Title(top, "Label", label, fontSize);
            t.enableAutoSizing = true; t.fontSizeMax = fontSize; t.fontSizeMin = fontSize * 0.55f;
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), o + new Vector2(0f, -0.2f * s), new Vector2(1.6f * s, 0.8f * s));

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.Find("Line/Pad").GetComponent<Image>();
            btn.transition = Selectable.Transition.None;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            var fx = rt.gameObject.AddComponent<PressFx>();
            fx.Top = top; fx.Lip = lip;
            return btn;
        }

        // ------------------------------------------------------------------ calendar tile
        // a little tear-off calendar page that is a button: a coloured band with the binding rings, a big day number
        public static Button CalendarTile(Transform parent, string name, Color band, Vector2 size, out TextMeshProUGUI bandText, out TextMeshProUGUI day, out TextMeshProUGUI month)
        {
            var b = Button(parent, name, null, Palette.UiPaper, size, 40f);
            var top = (RectTransform)b.transform.Find("Top");
            b.transform.Find("Lip").GetComponent<Image>().color = Palette.UiPaperDark;
            var seam = top.Find("Stitches"); if (seam != null) Object.Destroy(seam.gameObject);
            float lip = Mathf.Clamp(size.y * 0.085f, 7f, 12f);
            float faceH = size.y - 2f * Outline - lip, bandH = Mathf.Round(faceH * 0.3f);
            var bandImg = Image(top, "Band", band, Round, false, 40f / 34f);
            bandImg.rectTransform.anchorMin = new Vector2(0f, 1f); bandImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            bandImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            bandImg.rectTransform.offsetMin = new Vector2(Outline, -Outline - bandH);
            bandImg.rectTransform.offsetMax = new Vector2(-Outline, -Outline);
            var square = Image(top, "BandFoot", band, null);
            square.rectTransform.anchorMin = new Vector2(0f, 1f); square.rectTransform.anchorMax = new Vector2(1f, 1f);
            square.rectTransform.offsetMin = new Vector2(Outline, -Outline - bandH);
            square.rectTransform.offsetMax = new Vector2(-Outline, -Outline - bandH + 22f);
            var rule = Image(top, "Rule", Line, null);
            rule.rectTransform.anchorMin = new Vector2(0f, 1f); rule.rectTransform.anchorMax = new Vector2(1f, 1f);
            rule.rectTransform.offsetMin = new Vector2(Outline, -Outline - bandH - 2f);
            rule.rectTransform.offsetMax = new Vector2(-Outline, -Outline - bandH + 2f);
            for (int k = -1; k <= 1; k += 2)
            {
                var ring = Image(top, "Ring", Line, Circle);
                Place(ring.rectTransform, new Vector2(0.5f + k * 0.25f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(30f, 30f));
                var hole = Image(ring.transform, "Hole", band, Circle);
                Stretch(hole.rectTransform, 8f, 8f, 8f, 8f);
            }
            bandText = Sticker(top, "BandText", "", bandH * 0.5f);
            bandText.textWrappingMode = TextWrappingModes.NoWrap;
            bandText.enableAutoSizing = true; bandText.fontSizeMax = bandH * 0.5f; bandText.fontSizeMin = bandH * 0.26f;
            bandText.rectTransform.anchorMin = new Vector2(0f, 1f); bandText.rectTransform.anchorMax = new Vector2(1f, 1f);
            bandText.rectTransform.offsetMin = new Vector2(Outline + 14f, -Outline - bandH + 2f);
            bandText.rectTransform.offsetMax = new Vector2(-Outline - 14f, -Outline - 8f);
            day = Label(top, "Day", "", faceH * 0.44f, Line, true);
            day.rectTransform.anchorMin = new Vector2(0f, 0f); day.rectTransform.anchorMax = new Vector2(1f, 0f);
            day.rectTransform.pivot = new Vector2(0.5f, 0f);
            day.rectTransform.offsetMin = new Vector2(Outline, Outline + lip + faceH * 0.2f);
            day.rectTransform.offsetMax = new Vector2(-Outline, Outline + lip + faceH * 0.66f);
            month = Label(top, "Month", "", faceH * 0.13f, Palette.InkSoft, false);
            month.rectTransform.anchorMin = new Vector2(0f, 0f); month.rectTransform.anchorMax = new Vector2(1f, 0f);
            month.rectTransform.offsetMin = new Vector2(Outline, Outline + lip + 6f);
            month.rectTransform.offsetMax = new Vector2(-Outline, Outline + lip + faceH * 0.22f);
            return b;
        }

        // ------------------------------------------------------------------ rosette
        static Sprite ScallopSprite(bool line)
        {
            ref Sprite sp = ref (line ? ref _scallopLine : ref _scallopFace);
            if (sp != null) return sp;
            const int S = 256;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x + 0.5f - S * 0.5f, v = y + 0.5f - S * 0.5f;
                    float r = Mathf.Sqrt(u * u + v * v), th = Mathf.Atan2(v, u);
                    float d = r - 104f * (1f + 0.075f * Mathf.Cos(14f * th));
                    px[y * S + x] = A(0.5f - (d - (line ? 14f : 0f)));
                }
            sp = Finish(NewMask(S, S, line ? "uiScallopLine" : "uiScallopFace"), px, new Vector2(0.5f, 0.5f));
            return sp;
        }

        // a ribbon tail hanging down, with a V cut at its end
        static Sprite TailSprite(bool line)
        {
            ref Sprite sp = ref (line ? ref _tailLine : ref _tailFace);
            if (sp != null) return sp;
            const int W = 64, H = 128;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x + 0.5f - W * 0.5f, v = y + 0.5f;
                    float side = Mathf.Abs(u) - 18f;
                    float notch = (14f + 18f - Mathf.Abs(u) * 0.95f) - v;           // the V at the bottom
                    float topEdge = v - (H - 8f);
                    float d = Mathf.Max(side, Mathf.Max(notch, topEdge));
                    px[y * W + x] = A(0.5f - (d - (line ? 6f : 0f)));
                }
            sp = Finish(NewMask(W, H, line ? "uiTailLine" : "uiTailFace"), px, new Vector2(0.5f, 1f));
            return sp;
        }

        // a gold star rosette with two ribbon tails: the big number in the middle, the total under it
        public static RectTransform Rosette(Transform parent, string name, float size, Color tails, out TextMeshProUGUI count, out TextMeshProUGUI total)
        {
            var root = Rect(name, parent);
            root.sizeDelta = new Vector2(size, size * 1.3f);
            var rose = Rect("Rose", root);
            Place(rose, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size, size));
            for (int k = -1; k <= 1; k += 2)
            {
                var tl = Image(root, "TailLine", Line, TailSprite(true));
                Place(tl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(k * size * 0.2f, -size * 0.5f), new Vector2(size * 0.32f, size * 0.64f));
                tl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 16f);
                var tf = Image(tl.transform, "Tail", tails, TailSprite(false));
                Stretch(tf.rectTransform);
            }
            rose.SetAsLastSibling();
            var sl = Image(rose, "Outline", Line, ScallopSprite(true));
            Stretch(sl.rectTransform);
            var sf = Image(rose, "Face", Palette.Hex("#FFC93C"), ScallopSprite(false));
            Stretch(sf.rectTransform);
            var ring = Image(rose, "Ring", Palette.Hex("#E2A92A"), Circle);
            Stretch(ring.rectTransform, size * 0.18f, size * 0.18f, size * 0.18f, size * 0.18f);
            var paper = Image(rose, "Paper", Palette.UiPaper, Circle);
            Stretch(paper.rectTransform, size * 0.2f, size * 0.2f, size * 0.2f, size * 0.2f);
            count = Label(rose, "Count", "0", size * 0.27f, Line, true);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.enableAutoSizing = true; count.fontSizeMax = size * 0.27f; count.fontSizeMin = size * 0.14f;
            Place(count.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, size * 0.05f), new Vector2(size * 0.52f, size * 0.3f));
            total = Label(rose, "Total", "", size * 0.11f, Palette.InkSoft, true);
            total.textWrappingMode = TextWrappingModes.NoWrap;
            Place(total.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.15f), new Vector2(size * 0.52f, size * 0.14f));
            return root;
        }

        // ------------------------------------------------------------------ speech bubble tail
        // a little triangle that points left, out of a speech bubble (outline layer grown by the line width)
        public static Sprite BubbleTail(bool line)
        {
            string key = line ? "tailL" : "tailF";
            if (_shapes.TryGetValue(key, out var sp) && sp != null) return sp;
            const int W = 72, H = 72;
            Vector2 a = new Vector2(66f, 58f), b = new Vector2(66f, 14f), c = new Vector2(10f, 22f);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Tri(p, a, b, c) - 4f - (line ? Outline : 0f);
                    px[y * W + x] = A(0.5f - d);
                }
            sp = Finish(NewMask(W, H, key), px, new Vector2(1f, 0.5f));
            _shapes[key] = sp;
            return sp;
        }

        static float Tri(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2, v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 q0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 q1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 q2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float sg = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            float dd = Mathf.Min(Mathf.Min(q0.sqrMagnitude, q1.sqrMagnitude), q2.sqrMagnitude);
            float ds = Mathf.Min(Mathf.Min(sg * (v0.x * e0.y - v0.y * e0.x), sg * (v1.x * e1.y - v1.y * e1.x)), sg * (v2.x * e2.y - v2.y * e2.x));
            return -Mathf.Sqrt(dd) * Mathf.Sign(ds);
        }
    }
}
