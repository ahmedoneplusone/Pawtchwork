using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // All textures are painted procedurally at startup from the Palette (no imported art).
    public static partial class TexGen
    {
        public const int QuiltTiles = 4;           // 4x4 fabric tiles
        public const int IconCols = 8, IconRows = 4, IconTile = 256;   // the icon atlas: 8 x 4 tiles of 256 px
        // Box, Flame and Fan are the wishes of the house rules (chapter 12): a box, the warm hearth, too hot
        public enum Icon { Sun, Cloud, Pillow, Heart, Broken, Yarn, Snug, Check, Cross, Bubble, Dot, Paw, Sparkle, Zzz, Puff, Ring, Box, Flame, Fan }

        static Texture2D _quilt, _icons, _floor, _rug, _wall, _beam, _soft;
        static readonly Dictionary<string, Texture2D> _ui = new Dictionary<string, Texture2D>();

        public static Vector4 IconRect(Icon icon)
        {
            int i = (int)icon;
            int tx = i % IconCols, ty = i / IconCols;
            float su = 1f / IconCols, sv = 1f / IconRows, pu = 2f / (IconTile * IconCols), pv = 2f / (IconTile * IconRows);
            return new Vector4(tx * su + pu, 1f - (ty + 1) * sv + pv, (tx + 1) * su - pu, 1f - ty * sv - pv);
        }

        public static Vector4 QuiltRect(int tile)
        {
            tile = ((tile % 16) + 16) % 16;
            int tx = tile % QuiltTiles, ty = tile / QuiltTiles;
            float s = 1f / QuiltTiles, pad = 3f / 1024f;
            return new Vector4(tx * s + pad, ty * s + pad, (tx + 1) * s - pad, (ty + 1) * s - pad);
        }

        static Texture2D NewTex(int w, int h, string name, bool mips = true, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mips, false) { name = name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            return t;
        }

        static Color32 C32(Color c) => (Color32)c;

        static float Smooth(float d, float px) => Mathf.Clamp01(0.5f - d / px);

        // GLSL-style smoothstep (Mathf.SmoothStep is an interpolator, not an edge function)
        static float SStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        // ------------------------------------------------------------------ quilt fabric atlas
        public static Texture2D Quilt
        {
            get
            {
                if (_quilt != null) return _quilt;
                const int S = 1024, T = 256;
                var px = new Color32[S * S];
                var F = Palette.Fabric;
                for (int tile = 0; tile < 16; tile++)
                {
                    int tx = tile % 4, ty = tile / 4;
                    for (int y = 0; y < T; y++)
                        for (int x = 0; x < T; x++)
                        {
                            float u = (x + 0.5f) / T, v = (y + 0.5f) / T;
                            Color c = FabricPixel(tile, u, v, 1f / T, F);
                            // stitched border
                            float inset = 0.075f;
                            float du = Mathf.Min(Mathf.Abs(u - inset), Mathf.Abs(u - (1 - inset)));
                            float dv = Mathf.Min(Mathf.Abs(v - inset), Mathf.Abs(v - (1 - inset)));
                            bool insideBox = u > inset - 0.01f && u < 1 - inset + 0.01f && v > inset - 0.01f && v < 1 - inset + 0.01f;
                            float dash = 0.055f;
                            float sx = Mathf.Repeat(u, dash) / dash, sy = Mathf.Repeat(v, dash) / dash;
                            float stitch = 0f;
                            if (insideBox)
                            {
                                if (du < 0.009f && sy < 0.62f) stitch = Smooth(du - 0.006f, 1f / T);
                                if (dv < 0.009f && sx < 0.62f) stitch = Mathf.Max(stitch, Smooth(dv - 0.006f, 1f / T));
                            }
                            c = Color.Lerp(c, Palette.Thread, stitch * 0.9f);
                            // soft edge shade (gives puffiness under flat light)
                            float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                            c *= Mathf.Lerp(0.88f, 1f, Mathf.Clamp01(edge / 0.06f));
                            c.a = 1f;
                            px[(ty * T + y) * S + tx * T + x] = C32(c);
                        }
                }
                _quilt = NewTex(S, S, "QuiltAtlas");
                _quilt.SetPixels32(px);
                _quilt.Apply(true);
                return _quilt;
            }
        }

        static float Hash2(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }

        static float Circle(float u, float v, float cx, float cy, float r) => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r;

        static float HeartSdf(float x, float y)
        {
            // x in [-1,1], y up; heart centered roughly at origin (Inigo Quilez)
            x = Mathf.Abs(x);
            y += 0.6f;
            y *= 0.95f;
            if (y + x > 1.0f)
            {
                float dx = x - 0.25f, dy = y - 0.75f;
                return Mathf.Sqrt(dx * dx + dy * dy) - Mathf.Sqrt(2f) / 4f;
            }
            float ax = x, ay = y - 1f;
            float t = Mathf.Max(x + y, 0f) * 0.5f;
            float bx = x - t, by = y - t;
            return Mathf.Sqrt(Mathf.Min(ax * ax + ay * ay, bx * bx + by * by)) * Mathf.Sign(x - y);
        }

        static float Star(float x, float y, float r, float inner, int points)
        {
            float a = Mathf.Atan2(y, x);
            float d = Mathf.Sqrt(x * x + y * y);
            float seg = Mathf.PI * 2f / points;
            float f = Mathf.Abs(Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f) / (seg * 0.5f);
            float rr = Mathf.Lerp(r, r * inner, f);
            return d - rr;
        }

        static Color FabricPixel(int tile, float u, float v, float p, Color[] F)
        {
            Color cream = Palette.Hex("#FFF7EA");
            switch (tile)
            {
                case 0: // gingham
                {
                    float n = 7f;
                    float a = (Mathf.Repeat(u * n, 1f) < 0.5f ? 1f : 0f), b = (Mathf.Repeat(v * n, 1f) < 0.5f ? 1f : 0f);
                    return Color.Lerp(cream, F[0], (a + b) * 0.45f);
                }
                case 1: // polka dots
                {
                    float n = 5f; float gu = u * n, gv = v * n;
                    float row = Mathf.Floor(gv); if (((int)row & 1) == 1) gu += 0.5f;
                    float d = Circle(Mathf.Repeat(gu, 1f), Mathf.Repeat(gv, 1f), 0.5f, 0.5f, 0.2f) / n;
                    return Color.Lerp(F[1], cream, Smooth(d, p));
                }
                case 2: // tiny flowers
                {
                    float n = 4f; float gu = u * n, gv = v * n;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float lu = Mathf.Repeat(gu, 1f) - 0.5f, lv = Mathf.Repeat(gv, 1f) - 0.5f;
                    float best = 9f;
                    for (int k = 0; k < 5; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 5f;
                        best = Mathf.Min(best, Circle(lu, lv, Mathf.Cos(ang) * 0.16f, Mathf.Sin(ang) * 0.16f, 0.1f));
                    }
                    float center = Circle(lu, lv, 0f, 0f, 0.07f);
                    Color c = Color.Lerp(F[2], Palette.Hex("#FFFDF5"), Smooth(best / n, p));
                    return Color.Lerp(c, Palette.Hex("#F09A5A"), Smooth(center / n, p));
                }
                case 3: // diagonal stripes
                {
                    float s = Mathf.Repeat((u + v) * 6f, 1f);
                    float d = (Mathf.Abs(s - 0.5f) - 0.18f) / 6f;
                    return Color.Lerp(F[3], Palette.Hex("#F7D3D3"), Smooth(d, p));
                }
                case 4: // plaid
                {
                    float n = 3f;
                    float bu = Mathf.Abs(Mathf.Repeat(u * n, 1f) - 0.5f), bv = Mathf.Abs(Mathf.Repeat(v * n, 1f) - 0.5f);
                    Color c = F[4];
                    c = Color.Lerp(c, Palette.Hex("#B7C8DE"), (bu < 0.18f ? 0.5f : 0f) + (bv < 0.18f ? 0.5f : 0f));
                    float thin = Mathf.Min(Mathf.Abs(bu - 0.33f), Mathf.Abs(bv - 0.33f));
                    return Color.Lerp(c, Palette.Hex("#F6D58E"), Smooth(thin / n - 0.004f, p) * 0.8f);
                }
                case 5: // hearts
                {
                    float n = 4f; float gu = u * n, gv = v * n;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float lu = (Mathf.Repeat(gu, 1f) - 0.5f) * 4.2f, lv = (Mathf.Repeat(gv, 1f) - 0.5f) * 4.2f;
                    float d = HeartSdf(lu, lv) / (4.2f * n);
                    return Color.Lerp(F[5], F[3], Smooth(d, p));
                }
                case 6: // stars
                {
                    float n = 4f; float gu = u * n, gv = v * n;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float d = Star(Mathf.Repeat(gu, 1f) - 0.5f, Mathf.Repeat(gv, 1f) - 0.5f, 0.24f, 0.45f, 5) / n;
                    return Color.Lerp(F[6], Palette.Hex("#FFF9EE"), Smooth(d, p));
                }
                case 7: // scallops
                {
                    float n = 5f; float gu = u * n, gv = v * n * 1.2f;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float lu = Mathf.Repeat(gu, 1f), lv = Mathf.Repeat(gv, 1f);
                    float d = Mathf.Abs(Circle(lu, lv, 0.5f, 0f, 0.5f)) - 0.05f;
                    return Color.Lerp(F[7], Palette.Hex("#FBE2C4"), Smooth(d / n, p));
                }
                case 8: // small checker
                {
                    float n = 8f;
                    bool a = ((int)Mathf.Floor(u * n) + (int)Mathf.Floor(v * n)) % 2 == 0;
                    return a ? F[1] : Palette.Hex("#B9D3B5");
                }
                case 9: // pin dots
                {
                    float n = 10f;
                    float d = Circle(Mathf.Repeat(u * n, 1f), Mathf.Repeat(v * n, 1f), 0.5f, 0.5f, 0.13f) / n;
                    return Color.Lerp(Palette.Hex("#F3B99C"), cream, Smooth(d, p));
                }
                case 10: // leaves
                {
                    float n = 3.5f; float gu = u * n, gv = v * n;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float lu = Mathf.Repeat(gu, 1f) - 0.5f, lv = Mathf.Repeat(gv, 1f) - 0.5f;
                    float ca = Mathf.Cos(0.7f), sa = Mathf.Sin(0.7f);
                    float rx = lu * ca - lv * sa, ry = lu * sa + lv * ca;
                    float d = (Mathf.Sqrt(rx * rx / 0.09f + ry * ry / 0.016f) - 1f) * 0.12f;
                    float vein = Mathf.Abs(ry) - 0.008f;
                    Color c = Color.Lerp(cream, Palette.Hex("#8DB88A"), Smooth(d / n, p));
                    if (d < 0) c = Color.Lerp(c, Palette.Hex("#C9E0C2"), Smooth(vein / n, p) * (Mathf.Abs(rx) < 0.25f ? 1f : 0f));
                    return c;
                }
                case 11: // cross-stitch
                {
                    float n = 6f;
                    float lu = Mathf.Repeat(u * n, 1f) - 0.5f, lv = Mathf.Repeat(v * n, 1f) - 0.5f;
                    float d = Mathf.Min(Mathf.Abs(lu - lv), Mathf.Abs(lu + lv)) * 0.7071f - 0.06f;
                    float box = Mathf.Max(Mathf.Abs(lu), Mathf.Abs(lv)) - 0.28f;
                    d = Mathf.Max(d, box);
                    return Color.Lerp(F[3], Palette.Hex("#FFF4EE"), Smooth(d / n, p));
                }
                case 12: // herringbone
                {
                    float n = 8f;
                    float col = Mathf.Floor(u * n);
                    float dir = ((int)col & 1) == 0 ? 1f : -1f;
                    float s = Mathf.Repeat(v * n + dir * Mathf.Repeat(u * n, 1f), 1f);
                    return Color.Lerp(F[4], Palette.Hex("#A9BDD6"), s < 0.5f ? 0.8f : 0f);
                }
                case 13: // paw prints
                {
                    float n = 3f; float gu = u * n, gv = v * n;
                    if (((int)Mathf.Floor(gv) & 1) == 1) gu += 0.5f;
                    float lu = Mathf.Repeat(gu, 1f) - 0.5f, lv = Mathf.Repeat(gv, 1f) - 0.5f;
                    float d = PawSdf(lu * 2.4f, lv * 2.4f) / (2.4f * n);
                    return Color.Lerp(F[5], F[0], Smooth(d, p));
                }
                case 14: // bunting
                {
                    float n = 4f; float gu = u * n, gv = v * n;
                    float lu = Mathf.Repeat(gu, 1f) - 0.5f, lv = Mathf.Repeat(gv, 1f);
                    float tri = Mathf.Max(Mathf.Abs(lu) * 1.8f + lv - 0.95f, 0.15f - lv);
                    Color flag = ((int)Mathf.Floor(gu) + (int)Mathf.Floor(gv)) % 2 == 0 ? F[0] : F[1];
                    return Color.Lerp(F[2], flag, Smooth(tri / n * 0.5f, p));
                }
                default: // wavy lines
                {
                    float w = v * 7f + Mathf.Sin(u * Mathf.PI * 4f) * 0.25f;
                    float d = (Mathf.Abs(Mathf.Repeat(w, 1f) - 0.5f) - 0.12f) / 7f;
                    return Color.Lerp(F[6], Palette.Hex("#E9DDF5"), Smooth(d, p));
                }
            }
        }

        public static float PawSdf(float x, float y)
        {
            float pad = Mathf.Sqrt(x * x / 0.16f + (y + 0.12f) * (y + 0.12f) / 0.1f) - 1f;
            pad *= 0.3f;
            float d = pad;
            d = Mathf.Min(d, Circle(x, y, -0.36f, 0.22f, 0.13f));
            d = Mathf.Min(d, Circle(x, y, -0.13f, 0.42f, 0.14f));
            d = Mathf.Min(d, Circle(x, y, 0.13f, 0.42f, 0.14f));
            d = Mathf.Min(d, Circle(x, y, 0.36f, 0.22f, 0.13f));
            return d;
        }

        // ------------------------------------------------------------------ icon atlas
        sealed class Canvas
        {
            public readonly int S; public readonly Color[] px;
            public Canvas(int s) { S = s; px = new Color[s * s]; }
            public void Draw(Func<float, float, float> sdf, Color fill, Color outline, float outlineW, float alpha = 1f)
            {
                float p = 2f / S;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                        float d = sdf(u, v);
                        float aOut = outlineW > 0 ? Smooth(d - outlineW, p) : 0f;
                        float aIn = Smooth(d, p);
                        if (aOut <= 0f && aIn <= 0f) continue;
                        int i = y * S + x;
                        if (aOut > 0f) Blend(i, outline, aOut * alpha);
                        if (aIn > 0f) Blend(i, fill, aIn * alpha);
                    }
            }
            public void Glow(Func<float, float, float> sdf, Color col, float width, float alpha)
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                        float d = sdf(u, v);
                        float a = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / width);
                        a = a * a * alpha;
                        if (a > 0f) Blend(y * S + x, col, a);
                    }
            }
            void Blend(int i, Color c, float a)
            {
                Color d = px[i];
                float oa = a + d.a * (1f - a);
                if (oa < 1e-5f) return;
                Color o = (c * a + d * d.a * (1f - a)) / oa;
                o.a = oa;
                px[i] = o;
            }
        }

        static Canvas DrawIcon(Icon icon, int S)
        {
            var cv = new Canvas(S);
            Color ink = Palette.Ink;
            Color outline = Palette.Hex("#5C4A63");
            float ow = 0.06f;
            switch (icon)
            {
                case Icon.Sun:
                    cv.Draw((x, y) =>
                    {
                        float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y);
                        float ray = Mathf.Abs(Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f) * r - 0.08f;
                        return Mathf.Max(ray, r - 0.82f);
                    }, Palette.Hex("#FFC857"), outline, ow);
                    cv.Draw((x, y) => Mathf.Sqrt(x * x + y * y) - 0.5f, Palette.Hex("#FFE07A"), outline, ow);
                    break;
                case Icon.Cloud:
                    cv.Draw((x, y) =>
                    {
                        float d = Circle(x, y, -0.32f, -0.1f, 0.34f);
                        d = Mathf.Min(d, Circle(x, y, 0.05f, 0.12f, 0.42f));
                        d = Mathf.Min(d, Circle(x, y, 0.4f, -0.08f, 0.32f));
                        float box = Mathf.Max(Mathf.Abs(x) - 0.62f, Mathf.Abs(y + 0.25f) - 0.17f);
                        return Mathf.Min(d, box);
                    }, Palette.Hex("#B9C7E3"), outline, ow);
                    break;
                case Icon.Pillow:
                    cv.Draw((x, y) =>
                    {
                        float bx = Mathf.Abs(x) - 0.62f, by = Mathf.Abs(y) - 0.38f;
                        float pinch = 0.08f * (1f - Mathf.Cos(x * Mathf.PI * 1.6f)) * 0f;
                        float d = new Vector2(Mathf.Max(bx, 0), Mathf.Max(by, 0)).magnitude + Mathf.Min(Mathf.Max(bx, by), 0) - 0.2f;
                        return d + pinch;
                    }, Palette.Hex("#FFF4F6"), outline, ow);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x) - 0.4f, Mathf.Abs(y) - 0.02f), Palette.Hex("#F3C6D0"), outline, 0f, 0.9f);
                    break;
                case Icon.Heart:
                    cv.Draw((x, y) => HeartSdf(x * 1.25f, y * 1.25f - 0.05f) / 1.25f, Palette.Heart, outline, ow);
                    cv.Draw((x, y) => Circle(x, y, -0.3f, 0.25f, 0.1f), new Color(1, 1, 1, 0.8f), outline, 0f, 0.8f);
                    break;
                case Icon.Broken:
                    cv.Draw((x, y) =>
                    {
                        float h = HeartSdf(x * 1.25f, y * 1.25f - 0.05f) / 1.25f;
                        float zig = x - 0.12f * Mathf.Sign(Mathf.Sin(y * 9f)) * Mathf.Abs(Mathf.Sin(y * 9f));
                        float crack = Mathf.Abs(zig) - 0.06f;
                        return Mathf.Max(h, -crack);
                    }, Palette.Hex("#9A8FB8"), outline, ow);
                    break;
                case Icon.Yarn:
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, -0.05f, 0.05f, 0.62f), Mathf.Max(Mathf.Abs(y + 0.62f) - 0.06f, Mathf.Abs(x - 0.45f) - 0.32f)), Palette.Yarn, outline, ow);
                    cv.Draw((x, y) =>
                    {
                        float d = 9f;
                        for (int k = 0; k < 3; k++)
                        {
                            float off = -0.3f + k * 0.3f;
                            d = Mathf.Min(d, Mathf.Abs(Circle(x, y, off - 0.6f, 0.65f, 0.95f)) - 0.035f);
                        }
                        return Mathf.Max(d, Circle(x, y, -0.05f, 0.05f, 0.56f));
                    }, Palette.Hex("#A9DCD9"), outline, 0f);
                    break;
                case Icon.Snug:
                    cv.Draw((x, y) => new Vector2(Mathf.Max(Mathf.Abs(x) - 0.55f, 0), Mathf.Max(Mathf.Abs(y) - 0.55f, 0)).magnitude - 0.22f, Palette.UiSage, outline, ow);
                    cv.Draw((x, y) => new Vector2(Mathf.Max(Mathf.Abs(x) - 0.3f, 0), Mathf.Max(Mathf.Abs(y) - 0.3f, 0)).magnitude - 0.14f, Palette.Hex("#D9EAD8"), outline, 0f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0f, 0.2f), Palette.Accent, outline, 0.04f);
                    break;
                case Icon.Check:
                    cv.Draw((x, y) => Circle(x, y, 0, 0, 0.85f), Palette.Good, Palette.Hex("#3E8A5C"), 0.08f);
                    cv.Draw((x, y) =>
                    {
                        float a = SegDist(x, y, -0.42f, 0.02f, -0.12f, -0.3f);
                        float b = SegDist(x, y, -0.12f, -0.3f, 0.45f, 0.35f);
                        return Mathf.Min(a, b) - 0.11f;
                    }, Color.white, outline, 0f);
                    break;
                case Icon.Cross:
                    cv.Draw((x, y) => Circle(x, y, 0, 0, 0.85f), Palette.Bad, Palette.Hex("#B4564B"), 0.08f);
                    cv.Draw((x, y) => Mathf.Min(SegDist(x, y, -0.32f, -0.32f, 0.32f, 0.32f), SegDist(x, y, -0.32f, 0.32f, 0.32f, -0.32f)) - 0.1f, Color.white, outline, 0f);
                    break;
                case Icon.Bubble:
                    cv.Glow((x, y) => Circle(x, y - 0.05f, 0, 0, 0.8f), Palette.WithAlpha(Palette.Shadow, 1f), 0.18f, 0.35f);
                    cv.Draw((x, y) => Circle(x, y, 0, 0, 0.84f), Color.white, Palette.Hex("#E8D9EA"), 0.05f);
                    break;
                case Icon.Dot:
                    cv.Draw((x, y) => Circle(x, y, 0, 0, 0.82f), Color.white, Color.white, 0f);
                    break;
                case Icon.Paw:
                    cv.Draw((x, y) => PawSdf(x * 0.95f, y * 0.95f) / 0.95f, Color.white, Color.white, 0f);
                    break;
                case Icon.Sparkle:
                    cv.Glow((x, y) => Star(x, y, 0.5f, 0.25f, 4), Color.white, 0.4f, 0.5f);
                    cv.Draw((x, y) => Star(x, y, 0.85f, 0.18f, 4), Color.white, Color.white, 0f);
                    break;
                case Icon.Zzz:
                    cv.Draw((x, y) =>
                    {
                        float a = SegDist(x, y, -0.45f, 0.5f, 0.45f, 0.5f);
                        float b = SegDist(x, y, 0.45f, 0.5f, -0.45f, -0.5f);
                        float c = SegDist(x, y, -0.45f, -0.5f, 0.45f, -0.5f);
                        return Mathf.Min(a, Mathf.Min(b, c)) - 0.12f;
                    }, Color.white, Color.white, 0f);
                    break;
                case Icon.Puff:
                    cv.Glow((x, y) => Mathf.Sqrt(x * x + y * y) - 0.15f, Color.white, 0.85f, 1f);
                    break;
                case Icon.Ring:
                    cv.Glow((x, y) => Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.7f) - 0.05f, Color.white, 0.2f, 1f);
                    break;
                case Icon.Box:
                {
                    // a cardboard box with its flaps open and a strip of tape down the front
                    Color card = Palette.Hex("#DCA661"), flap = Palette.Hex("#EEC283"), inside = Palette.Hex("#9C6A35");
                    cv.Draw((x, y) => Mathf.Min(TriAny(x, y, -0.6f, 0.12f, -0.04f, 0.12f, -0.9f, 0.46f), TriAny(x, y, -0.04f, 0.12f, -0.24f, 0.52f, -0.9f, 0.46f)), flap, outline, ow);
                    cv.Draw((x, y) => Mathf.Min(TriAny(x, y, 0.6f, 0.12f, 0.04f, 0.12f, 0.9f, 0.46f), TriAny(x, y, 0.04f, 0.12f, 0.24f, 0.52f, 0.9f, 0.46f)), flap, outline, ow);
                    cv.Draw((x, y) => RoundRectSdf(x, y - 0.17f, 0.56f, 0.07f, 0.03f), inside, outline, ow);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.29f, 0.62f, 0.42f, 0.06f), card, outline, ow);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.13f, 0.1f, 0.26f, 0.02f), Palette.Hex("#F6E7C8"), outline, 0f, 0.95f);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.62f, 0.5f, 0.035f, 0.02f), Palette.Hex("#C08A48"), outline, 0f, 0.8f);
                    break;
                }
                case Icon.Flame:
                {
                    // the warm hearth: a round-bottomed flame with a golden heart
                    System.Func<float, float, float, float, float> flameAt = (x, y, s, dy) =>
                    {
                        float fx = x / s, fy = (y - dy) / s;
                        float c = Circle(fx, fy, 0f, -0.24f, 0.5f);
                        float t = TriAny(fx, fy, -0.46f, -0.14f, 0.46f, -0.14f, 0.06f, 0.86f);
                        return Mathf.Min(c, t) * s;
                    };
                    cv.Glow((x, y) => flameAt(x, y, 1f, 0f), Palette.Hex("#FFB25A"), 0.16f, 0.45f);
                    cv.Draw((x, y) => flameAt(x, y, 1f, 0f), Palette.Hex("#FF8A3D"), outline, ow);
                    cv.Draw((x, y) => flameAt(x, y, 0.55f, -0.24f), Palette.Hex("#FFD866"), outline, 0f);
                    break;
                }
                case Icon.Fan:
                {
                    // too hot: a round paper fan (an uchiwa) with a cool wave painted on it
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.62f, 0.07f, 0.3f, 0.06f), Palette.Hex("#C98B4F"), outline, ow);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.16f, 0.66f), Palette.Hex("#BFE7F7"), outline, ow);
                    cv.Draw((x, y) =>
                    {
                        float d = 9f;
                        for (int k = 0; k < 7; k++)
                        {
                            float a = Mathf.Lerp(0.35f, Mathf.PI - 0.35f, k / 6f);
                            d = Mathf.Min(d, SegDist(x, y, 0f, -0.36f, Mathf.Cos(a) * 0.6f, 0.16f + Mathf.Sin(a) * 0.6f));
                        }
                        return Mathf.Max(d - 0.018f, Circle(x, y, 0f, 0.16f, 0.6f));
                    }, Palette.WithAlpha(Color.white, 0.9f), outline, 0f);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(y - 0.08f - 0.09f * Mathf.Sin(x * 7f)) - 0.07f, Circle(x, y, 0f, 0.16f, 0.6f)), Palette.Hex("#5FB6E0"), outline, 0f);
                    break;
                }
            }
            return cv;
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public static Texture2D Icons
        {
            get
            {
                if (_icons != null) return _icons;
                const int T = IconTile, SW = IconTile * IconCols, SH = IconTile * IconRows;
                var all = new Color32[SW * SH];
                foreach (Icon icon in Enum.GetValues(typeof(Icon)))
                {
                    var cv = DrawIcon(icon, T);
                    int i = (int)icon, tx = i % IconCols, ty = IconRows - 1 - i / IconCols;
                    for (int y = 0; y < T; y++)
                        for (int x = 0; x < T; x++)
                        {
                            Color c = cv.px[y * T + x];
                            all[(ty * T + y) * SW + tx * T + x] = C32(c);
                        }
                }
                _icons = NewTex(SW, SH, "IconAtlas");
                _icons.SetPixels32(all);
                _icons.Apply(true);
                return _icons;
            }
        }

        // ------------------------------------------------------------------ room textures
        // honey floorboards running up the screen: 8 planks across, staggered ends, grain streaks, dark seams
        public static Texture2D Floor
        {
            get
            {
                if (_floor != null) return _floor;
                const int S = 1024;
                const int cols = 8;
                var px = new Color32[S * S];
                float colW = S / (float)cols;
                for (int x = 0; x < S; x++)
                {
                    int col = Mathf.FloorToInt(x / colW);
                    float lu = (x - col * colW) / colW;
                    float offset = Hash2(col, 3.1f);
                    for (int y = 0; y < S; y++)
                    {
                        float fv = (float)y / S * 2f + offset;
                        int plank = Mathf.FloorToInt(fv);
                        float lv = fv - plank;
                        float h = Hash2(col * 7 + plank, 1.7f);
                        Color baseC = h < 0.33f ? Palette.FloorDark : (h < 0.72f ? Palette.Floor : Palette.FloorLight);
                        baseC = Color.Lerp(baseC, Palette.Floor, 0.25f);
                        float grain = Sdf.Noise(new Vector3(x * 0.05f + col * 13f, y * 0.004f + plank * 7f, h * 9f), 3);
                        float streak = Mathf.Abs(Mathf.Sin(lu * 23f + grain * 5f + h * 11f));
                        Color c = baseC * (0.95f + 0.05f * grain);
                        c = Color.Lerp(c, Palette.FloorDark, Mathf.Pow(streak, 18f) * 0.35f);
                        // soft bevel at the plank edges
                        float edgeU = Mathf.Min(lu, 1f - lu) * colW;
                        float edgeV = Mathf.Min(lv, 1f - lv) * S / 2f;
                        float edge = Mathf.Min(edgeU, edgeV);
                        c = Color.Lerp(c * 0.9f, c, Mathf.Clamp01((edge - 2f) / 6f));
                        c = Color.Lerp(Palette.FloorSeam, c, Mathf.Clamp01((edge - 0.8f) / 1.6f));
                        c.a = 1f;
                        px[y * S + x] = C32(c);
                    }
                }
                _floor = NewTex(S, S, "FloorPlanks", true, TextureWrapMode.Repeat);
                _floor.SetPixels32(px);
                _floor.Apply(true);
                return _floor;
            }
        }

        static Texture2D _sand;
        // warm beach sand with soft wind ripples and speckles (tileable)
        public static Texture2D Sand
        {
            get
            {
                if (_sand != null) return _sand;
                const int S = 512;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (float)x / S, v = (float)y / S;
                        float n = Mathf.Sin((v + 0.05f * Mathf.Sin(u * Mathf.PI * 4f) + 0.03f * Mathf.Sin(u * Mathf.PI * 10f + 1.3f)) * Mathf.PI * 10f);
                        float band = Mathf.SmoothStep(0f, 1f, n * 0.5f + 0.5f);
                        Color c = Color.Lerp(Palette.Sand, Palette.SandLight, band * 0.55f);
                        float low = Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Sin(v * Mathf.PI * 2f + 0.7f);
                        c = Color.Lerp(c, Palette.SandDark, Mathf.Clamp01(low * 0.5f) * 0.6f);
                        float sp = Hash2(x * 1.7f, y * 3.1f);
                        if (sp > 0.985f) c = Color.Lerp(c, Palette.SandDark, 0.6f);
                        else if (sp < 0.012f) c = Color.Lerp(c, Color.white, 0.5f);
                        c.a = 1f;
                        px[y * S + x] = C32(c);
                    }
                _sand = NewTex(S, S, "Sand", true, TextureWrapMode.Repeat);
                _sand.SetPixels32(px);
                _sand.Apply(true);
                return _sand;
            }
        }

        // candy chevrons (tileable): one zigzag repeat per texture
        public static Texture2D Rug
        {
            get
            {
                if (_rug != null) return _rug;
                const int S = 256;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                        float c = ChevronMask(u, v, S);
                        px[y * S + x] = C32(Color.Lerp(Palette.Rug1, Palette.Rug2, c));
                    }
                _rug = NewTex(S, S, "RugChevron", true, TextureWrapMode.Repeat);
                _rug.SetPixels32(px);
                _rug.Apply(true);
                return _rug;
            }
        }

        static float ChevronMask(float u, float v, float pxPerUnit)
        {
            float t = v + Mathf.Abs(Mathf.Repeat(u, 1f) - 0.5f) * 0.9f;
            float f = Mathf.Repeat(t, 1f);
            float d = Mathf.Abs(f - 0.25f) - 0.17f; // band
            return Mathf.Clamp01(0.5f - d * pxPerUnit * 0.7f);
        }

        static Texture2D _towel, _mat;
        public static Texture2D Towel
        {
            get
            {
                if (_towel != null) return _towel;
                _towel = PaintRug(RugKind.Towel, 4f, 3f, 64);
                return _towel;
            }
        }

        public static Texture2D MatStripes
        {
            get
            {
                if (_mat != null) return _mat;
                _mat = PaintRug(RugKind.Mat, 2f, 2f, 64);
                return _mat;
            }
        }

        public enum RugKind { Chevron, Towel, Mat, Night, Patchwork, Gingham, Futon, Knit, Plaid, Blanket, Cafe, Snow }

        static float RoundRectSdf(float x, float z, float hw, float hd, float r)
        {
            float qx = Mathf.Abs(x) - hw + r, qz = Mathf.Abs(z) - hd + r;
            float ox = Mathf.Max(qx, 0f), oz = Mathf.Max(qz, 0f);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - r;
        }

        static readonly Dictionary<string, Texture2D> _rugs = new Dictionary<string, Texture2D>();

        // a rug painted for an exact size (world units), with its border band and inset line
        public static Texture2D PaintRug(RugKind kind, float w, float d, int ppu = 56)
        {
            string key = kind + "_" + w.ToString("F2") + "x" + d.ToString("F2");
            if (_rugs.TryGetValue(key, out var cached) && cached != null) return cached;
            int W = Mathf.Clamp(Mathf.RoundToInt(w * ppu), 16, 1024), H = Mathf.Clamp(Mathf.RoundToInt(d * ppu), 16, 1024);
            float sx = w / W, sz = d / H;
            float hw = w * 0.5f, hd = d * 0.5f;
            float corner = RugCorner(kind);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float wx = (x + 0.5f) * sx - hw, wz = (y + 0.5f) * sz - hd;
                    float inside = -RoundRectSdf(wx, wz, hw, hd, corner); // > 0 inside, units
                    float pix = 1f / ppu;
                    Color c;
                    switch (kind)
                    {
                        case RugKind.Towel:
                        {
                            float end = hw - Mathf.Abs(wx); // distance to the fringed ends
                            Color baseC = Palette.Towel;
                            c = baseC;
                            // zigzag bands near both ends
                            float zz = Mathf.Abs(Mathf.Repeat(wz * 2.2f, 1f) - 0.5f) * 0.32f;
                            if (end < 0.95f)
                            {
                                float band1 = Mathf.Abs(end - 0.32f - zz) - 0.07f;
                                float band2 = Mathf.Abs(end - 0.62f - zz) - 0.045f;
                                c = Color.Lerp(c, Palette.TowelStripe, Mathf.Clamp01(0.5f - Mathf.Min(band1, band2) / pix));
                                float dots = Circle(Mathf.Repeat(wz * 3f, 1f), end * 3f, 0.5f, 1.45f, 0.13f);
                                c = Color.Lerp(c, Palette.TowelDark, Mathf.Clamp01(0.5f - dots / (pix * 3f)) * 0.9f);
                            }
                            float side = hd - Mathf.Abs(wz);
                            float sideBand = Mathf.Abs(side - 0.16f) - 0.05f;
                            c = Color.Lerp(c, Palette.TowelStripe, Mathf.Clamp01(0.5f - sideBand / pix));
                            float edge = Mathf.Abs(end - 0.08f) - 0.03f;
                            c = Color.Lerp(c, Palette.TowelDark, Mathf.Clamp01(0.5f - edge / pix));
                            float weave = 0.97f + 0.03f * Mathf.Sin(x * 1.9f) * Mathf.Sin(y * 1.9f);
                            c *= weave;
                            break;
                        }
                        case RugKind.Mat:
                        {
                            float stripe = Mathf.Abs(Mathf.Repeat(wx * 2.5f, 1f) - 0.5f) - 0.18f;
                            c = Color.Lerp(Palette.Mat, Palette.MatStripe, Mathf.Clamp01(0.5f - stripe * 2.5f / pix * 0.4f));
                            float border = inside - 0.14f;
                            c = Color.Lerp(Palette.Hex("#3E9FB5"), c, Mathf.Clamp01(0.5f + border / pix));
                            float tuft = 0.96f + 0.04f * Sdf.Noise(new Vector3(x * 0.6f, y * 0.6f, 1f), 2);
                            c *= tuft;
                            break;
                        }
                        case RugKind.Patchwork:
                        case RugKind.Gingham:
                        case RugKind.Futon:
                        case RugKind.Knit:
                        case RugKind.Plaid:
                        case RugKind.Cafe:
                        case RugKind.Snow:
                            c = PaintFabric(kind, wx, wz, hw, hd, inside, pix, x, y);
                            break;
                        case RugKind.Blanket:
                            c = PaintBlanket(wx, wz, hw, hd, inside, pix, x, y);
                            break;
                        default:
                        {
                            c = PaintDenRug(wx, wz, hw, hd, inside, pix, x, y);
                            break;
                        }
                    }
                    c.a = 1f;
                    px[y * W + x] = C32(c);
                }
            var t = NewTex(W, H, "Rug_" + key, true, TextureWrapMode.Clamp);
            t.SetPixels32(px);
            t.Apply(true);
            _rugs[key] = t;
            return t;
        }

        static Texture2D _cellFrame;
        // white rounded-square outline for one grid cell
        public static Texture2D CellFrame
        {
            get
            {
                if (_cellFrame != null) return _cellFrame;
                const int S = 128;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S - 0.5f, v = (y + 0.5f) / S - 0.5f;
                        float d = RoundRectSdf(u, v, 0.445f, 0.445f, 0.07f);
                        float ring = Mathf.Abs(d + 0.017f) - 0.017f;
                        float a = Mathf.Clamp01(0.5f - ring * S);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                _cellFrame = NewTex(S, S, "CellFrame");
                _cellFrame.SetPixels32(px);
                _cellFrame.Apply(true);
                return _cellFrame;
            }
        }

        static Texture2D _water;
        // shoreline foam: a wavy white band that fades into the sea (u tiles along the shore)
        public static Texture2D Water
        {
            get
            {
                if (_water != null) return _water;
                const int W = 256, H = 128;
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (float)x / W, v = (float)y / H;
                        float wave = 0.62f + 0.06f * Mathf.Sin(u * Mathf.PI * 6f) + 0.03f * Mathf.Sin(u * Mathf.PI * 14f + 1f);
                        Color sea = Color.Lerp(Palette.Sea, Palette.SeaLight, Mathf.Clamp01((v - 0.1f) / wave));
                        float foam = Mathf.Abs(v - wave) - 0.035f;
                        float a = v < wave + 0.04f ? 1f : 0f;
                        Color c = Color.Lerp(sea, Palette.Foam, Mathf.Clamp01(0.5f - foam * H * 0.5f));
                        float lace = Mathf.Abs(v - wave + 0.13f + 0.04f * Mathf.Sin(u * Mathf.PI * 10f)) - 0.012f;
                        c = Color.Lerp(c, Palette.Foam, Mathf.Clamp01(0.5f - lace * H * 0.5f) * 0.7f);
                        c.a = a * Mathf.Clamp01((wave + 0.04f - v) * H * 0.4f);
                        px[y * W + x] = C32(c);
                    }
                _water = NewTex(W, H, "Water", true, TextureWrapMode.Repeat);
                _water.wrapModeV = TextureWrapMode.Clamp;   // it tiles along the shore only (no sea-coloured line on the sand)
                _water.SetPixels32(px);
                _water.Apply(true);
                return _water;
            }
        }

        public static Texture2D Wall
        {
            get
            {
                if (_wall != null) return _wall;
                const int S = 256;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                        float stripe = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f);
                        Color c = Color.Lerp(Palette.Wall, Palette.WallStripe, stripe < 0.14f ? 0.9f : 0f);
                        float dot = Circle(Mathf.Repeat(u * 4f, 1f), Mathf.Repeat(v * 4f, 1f), 0.0f, 0.5f, 0.06f);
                        c = Color.Lerp(Palette.Fabric[3], c, Mathf.Clamp01(dot * S / 4f + 0.5f));
                        c.a = 1f;
                        px[y * S + x] = C32(c);
                    }
                _wall = NewTex(S, S, "Wallpaper", true, TextureWrapMode.Repeat);
                _wall.SetPixels32(px);
                _wall.Apply(true);
                return _wall;
            }
        }

        // soft rounded-rect glow used for sun patches and placement highlights
        public static Texture2D SoftSquare
        {
            get
            {
                if (_soft != null) return _soft;
                const int S = 128;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                        float d = new Vector2(Mathf.Max(Mathf.Abs(u) - 0.55f, 0), Mathf.Max(Mathf.Abs(v) - 0.55f, 0)).magnitude;
                        float a = Mathf.Clamp01(1f - d / 0.42f);
                        a = a * a * (3 - 2 * a);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                _soft = NewTex(S, S, "SoftSquare");
                _soft.SetPixels32(px);
                _soft.Apply(true);
                return _soft;
            }
        }

        // long soft gradient for light shafts
        public static Texture2D Beam
        {
            get
            {
                if (_beam != null) return _beam;
                const int W = 64, H = 256;
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H;
                        float a = Mathf.Clamp01(1f - Mathf.Abs(u)) ;
                        a = a * a;
                        a *= SStep(0f, 0.25f, v) * (1f - SStep(0.55f, 1f, v));
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                _beam = NewTex(W, H, "Beam");
                _beam.SetPixels32(px);
                _beam.Apply(true);
                return _beam;
            }
        }

        // sunbeam column: bright where it lands (v = 0), fading towards the window
        static Texture2D _beamUp;
        public static Texture2D BeamUp
        {
            get
            {
                if (_beamUp != null) return _beamUp;
                const int W = 64, H = 256;
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u)), 1.2f) * Mathf.Pow(1f - v, 1.6f) * SStep(0f, 0.06f, v);
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                    }
                _beamUp = NewTex(W, H, "BeamUp");
                _beamUp.SetPixels32(px);
                _beamUp.Apply(true);
                return _beamUp;
            }
        }

        static readonly Dictionary<int, Texture2D> _faces = new Dictionary<int, Texture2D>();

        // ------------------------------------------------------------------ UI icons (individual textures for UI Toolkit)
        public static Texture2D UiIcon(string name)
        {
            if (_ui.TryGetValue(name, out var t)) return t;
            const int S = 128;
            var cv = new Canvas(S);
            Color w = Color.white;
            switch (name)
            {
                case "back":
                    cv.Draw((x, y) => Mathf.Min(SegDist(x, y, -0.35f, 0f, 0.15f, 0.45f), Mathf.Min(SegDist(x, y, -0.35f, 0f, 0.15f, -0.45f), SegDist(x, y, -0.35f, 0f, 0.5f, 0f))) - 0.12f, w, w, 0f);
                    break;
                case "restart":
                    cv.Draw((x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y);
                        float a = Mathf.Atan2(y, x);
                        float ring = Mathf.Abs(r - 0.5f) - 0.11f;
                        float gap = (a > 0.2f && a < 1.3f) ? 1f : -1f;
                        float arc = gap > 0 ? 1f : ring;
                        float head = Mathf.Max(Mathf.Max(-(y - 0.12f), (x - 0.82f)), (-(x - 0.35f) + (y - 0.12f) * 0.0f)) ;
                        float tri = Mathf.Max(Mathf.Max(y - 0.62f + (x - 0.58f) * 0f, -(y - 0.08f)), Mathf.Abs(x - 0.58f) - (0.62f - y) * 0.55f);
                        return Mathf.Min(arc, tri);
                    }, w, w, 0f);
                    break;
                case "hint":
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, 0f, 0.15f, 0.5f), Mathf.Max(Mathf.Abs(x) - 0.22f, Mathf.Abs(y + 0.52f) - 0.16f)), w, w, 0f);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x) - 0.2f, Mathf.Abs(y + 0.5f) - 0.03f), Palette.UiMustard, w, 0f);
                    break;
                case "gear":
                    cv.Draw((x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                        float teeth = 0.62f + 0.14f * Mathf.Clamp(Mathf.Sin(a * 8f) * 3f, -1f, 1f);
                        return Mathf.Max(r - teeth, -(r - 0.24f));
                    }, w, w, 0f);
                    break;
                case "music":
                    cv.Draw((x, y) =>
                    {
                        float d = Circle(x, y, -0.25f, -0.45f, 0.22f);
                        d = Mathf.Min(d, Circle(x, y, 0.4f, -0.3f, 0.22f));
                        d = Mathf.Min(d, Mathf.Max(Mathf.Abs(x + 0.06f) - 0.06f, Mathf.Abs(y - 0.1f) - 0.55f));
                        d = Mathf.Min(d, Mathf.Max(Mathf.Abs(x - 0.59f) - 0.06f, Mathf.Abs(y - 0.22f) - 0.5f));
                        d = Mathf.Min(d, SegDist(x, y, -0.06f, 0.6f, 0.59f, 0.72f) - 0.1f);
                        return d;
                    }, w, w, 0f);
                    break;
                case "sound":
                    cv.Draw((x, y) =>
                    {
                        float body = Mathf.Max(Mathf.Abs(x + 0.4f) - 0.16f, Mathf.Abs(y) - 0.2f);
                        float cone = Mathf.Max(Mathf.Max(x + 0.3f - 0.0f - 0.35f, -(x + 0.3f)), Mathf.Abs(y) - (0.2f + (x + 0.3f) * 1.1f));
                        float w1 = Mathf.Max(Mathf.Abs(Mathf.Sqrt((x + 0.1f) * (x + 0.1f) + y * y) - 0.45f) - 0.06f, -(x - 0.12f));
                        float w2 = Mathf.Max(Mathf.Abs(Mathf.Sqrt((x + 0.1f) * (x + 0.1f) + y * y) - 0.7f) - 0.06f, -(x - 0.2f));
                        return Mathf.Min(Mathf.Min(body, cone), Mathf.Min(w1, w2));
                    }, w, w, 0f);
                    break;
                case "vibrate":
                    cv.Draw((x, y) =>
                    {
                        float phone = new Vector2(Mathf.Max(Mathf.Abs(x) - 0.22f, 0), Mathf.Max(Mathf.Abs(y) - 0.45f, 0)).magnitude - 0.1f;
                        float hole = new Vector2(Mathf.Max(Mathf.Abs(x) - 0.14f, 0), Mathf.Max(Mathf.Abs(y) - 0.36f, 0)).magnitude - 0.04f;
                        float l = Mathf.Min(Mathf.Max(Mathf.Abs(x + 0.62f) - 0.05f, Mathf.Abs(y) - 0.3f), Mathf.Max(Mathf.Abs(x - 0.62f) - 0.05f, Mathf.Abs(y) - 0.3f));
                        return Mathf.Min(Mathf.Max(phone, -hole), l);
                    }, w, w, 0f);
                    break;
                case "lock":
                    cv.Draw((x, y) =>
                    {
                        float body = new Vector2(Mathf.Max(Mathf.Abs(x) - 0.42f, 0), Mathf.Max(Mathf.Abs(y + 0.2f) - 0.3f, 0)).magnitude - 0.08f;
                        float shackle = Mathf.Max(Mathf.Abs(Mathf.Sqrt(x * x + (y - 0.2f) * (y - 0.2f)) - 0.3f) - 0.08f, -(y - 0.2f));
                        float legs = Mathf.Min(Mathf.Max(Mathf.Abs(x - 0.3f) - 0.08f, Mathf.Abs(y - 0.1f) - 0.12f), Mathf.Max(Mathf.Abs(x + 0.3f) - 0.08f, Mathf.Abs(y - 0.1f) - 0.12f));
                        return Mathf.Min(body, Mathf.Min(shackle, legs));
                    }, w, w, 0f);
                    break;
                case "paw":
                    cv.Draw((x, y) => PawSdf(x * 0.95f, y * 0.95f) / 0.95f, w, w, 0f);
                    break;
                case "heart":
                    cv.Draw((x, y) => HeartSdf(x * 1.2f, y * 1.2f) / 1.2f, w, w, 0f);
                    break;
                case "play":
                    cv.Draw((x, y) => Mathf.Max(Mathf.Max(-x - 0.38f, (x * 0.5f + Mathf.Abs(y) * 0.866f) - 0.34f), -10f) - 0.0f, w, w, 0f);
                    break;
                case "check":
                    cv.Draw((x, y) => Mathf.Min(SegDist(x, y, -0.5f, 0.0f, -0.15f, -0.38f), SegDist(x, y, -0.15f, -0.38f, 0.55f, 0.45f)) - 0.13f, w, w, 0f);
                    break;
                case "close":
                    cv.Draw((x, y) => Mathf.Min(SegDist(x, y, -0.4f, -0.4f, 0.4f, 0.4f), SegDist(x, y, -0.4f, 0.4f, 0.4f, -0.4f)) - 0.12f, w, w, 0f);
                    break;
                default:
                    cv.Draw((x, y) => Mathf.Sqrt(x * x + y * y) - 0.6f, w, w, 0f);
                    break;
            }
            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = C32(cv.px[i]);
            t = NewTex(S, S, "ui_" + name);
            t.SetPixels32(px);
            t.Apply(true);
            _ui[name] = t;
            return t;
        }
    }
}
