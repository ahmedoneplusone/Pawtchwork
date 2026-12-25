using UnityEngine;

namespace Pawtchwork
{
    // v1.3 campsite textures: a tileable night forest floor (moss, clover, dirt, pine needles, pebbles) and the striped
    // wool camp blanket the waiting cats lounge on.
    public static partial class TexGen
    {
        // periodic value noise on a (period x period) lattice, so the result tiles
        static float PNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period;
            int ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
            float s = seed * 37.3f;
            float a = Hash2(xa + s, ya), b = Hash2(xb + s, ya), c = Hash2(xa + s, yb), d = Hash2(xb + s, yb);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        // soft stamp into a wrapping colour buffer
        static void Stamp(Color[] col, int S, float cx, float cy, float rx, float ry, float rot, Color c, float alpha)
        {
            int R = Mathf.CeilToInt(Mathf.Max(rx, ry)) + 2;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            for (int dy = -R; dy <= R; dy++)
                for (int dx = -R; dx <= R; dx++)
                {
                    float px = dx + Mathf.Floor(cx) - cx, py = dy + Mathf.Floor(cy) - cy;
                    float lx = (px * cs + py * sn) / Mathf.Max(rx, 0.3f), ly = (-px * sn + py * cs) / Mathf.Max(ry, 0.3f);
                    float d = Mathf.Sqrt(lx * lx + ly * ly);
                    float cov = Mathf.Clamp01((1f - d) * Mathf.Min(rx, ry) + 0.5f) * alpha;
                    if (cov <= 0f) continue;
                    int ix = ((Mathf.FloorToInt(cx) + dx) % S + S) % S, iy = ((Mathf.FloorToInt(cy) + dy) % S + S) % S;
                    int i = iy * S + ix;
                    col[i] = Color.Lerp(col[i], c, cov);
                }
        }

        public static Texture2D ForestFloor
        {
            get
            {
                if (_floors.TryGetValue("forest", out var t) && t != null) return t;
                const int S = 512;
                var col = new Color[S * S];
                Color deep = H("#2E5E30"), mid = H("#3F7A3B"), moss = H("#5B9446"), dirt = H("#6A5034"), dirtL = H("#7E6040");
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (float)x / S, v = (float)y / S;
                        float n = PNoise(u, v, 4, 1) * 0.55f + PNoise(u, v, 9, 2) * 0.3f + PNoise(u, v, 23, 3) * 0.15f;
                        Color c = n < 0.5f ? Color.Lerp(deep, mid, n * 2f) : Color.Lerp(mid, moss, (n - 0.5f) * 2f);
                        // bare earth patches
                        float e = PNoise(u, v, 3, 7) * 0.7f + PNoise(u, v, 11, 8) * 0.3f;
                        float bare = Mathf.Clamp01((e - 0.62f) / 0.08f);
                        c = Color.Lerp(c, Color.Lerp(dirt, dirtL, PNoise(u, v, 31, 9)), bare * 0.85f);
                        // short grass strokes
                        float blade = Hash2(x, Mathf.Floor(y / 3f) + (x % 5) * 13f);
                        if (blade > 0.84f) c = Color.Lerp(c, moss * 1.12f, 0.4f * (1f - bare));
                        else if (blade < 0.12f) c = Color.Lerp(c, deep * 0.85f, 0.45f);
                        col[y * S + x] = c;
                    }
                var rnd = new System.Random(41);
                // clover clusters
                for (int k = 0; k < 40; k++)
                {
                    float cx = rnd.Next(S), cy = rnd.Next(S);
                    for (int l = 0; l < 3; l++)
                    {
                        float a = l * 2.094f + (float)rnd.NextDouble();
                        Stamp(col, S, cx + Mathf.Cos(a) * 3.2f, cy + Mathf.Sin(a) * 3.2f, 3.2f, 3.2f, 0f, H("#4C9A44"), 0.9f);
                    }
                }
                // fallen pine needles in rust and straw
                Color[] needle = { H("#A3602F"), H("#8A5530"), H("#C08F52"), H("#9C6B3C") };
                for (int k = 0; k < 520; k++)
                {
                    float cx = rnd.Next(S), cy = rnd.Next(S), a = (float)rnd.NextDouble() * Mathf.PI;
                    float len = 4f + (float)rnd.NextDouble() * 6f;
                    Stamp(col, S, cx, cy, len, 0.7f, a, needle[k % 4], 0.8f);
                }
                // pebbles with a soft highlight
                for (int k = 0; k < 70; k++)
                {
                    float cx = rnd.Next(S), cy = rnd.Next(S), r = 1.5f + (float)rnd.NextDouble() * 2.2f;
                    Color pc = Color.Lerp(H("#8B847E"), H("#A9A29B"), (float)rnd.NextDouble());
                    Stamp(col, S, cx, cy, r, r * 0.8f, (float)rnd.NextDouble() * 3f, pc * 0.8f, 1f);
                    Stamp(col, S, cx - r * 0.25f, cy + r * 0.25f, r * 0.55f, r * 0.45f, 0f, pc * 1.1f, 0.9f);
                }
                // a few tiny white and buttercup flowers
                for (int k = 0; k < 18; k++)
                {
                    float cx = rnd.Next(S), cy = rnd.Next(S);
                    Color pc = k % 3 == 0 ? H("#FFE58A") : H("#F4F1E6");
                    Stamp(col, S, cx, cy, 2.2f, 2.2f, 0f, pc, 0.95f);
                    Stamp(col, S, cx, cy, 0.9f, 0.9f, 0f, H("#F2B33D"), 1f);
                }
                var px = new Color32[S * S];
                for (int i = 0; i < px.Length; i++) { var c = col[i]; c.a = 1f; px[i] = C32(c); }
                t = NewTex(S, S, "ForestFloor", true, TextureWrapMode.Repeat);
                t.SetPixels32(px);
                t.Apply(true);
                _floors["forest"] = t;
                return t;
            }
        }

        // warm oatmeal wool camp blanket: a framed border of green, red, gold and indigo stripes, soft woven diamonds
        // across the field, little "point" marks in one corner and a bound edge
        static Color PaintBlanket(float wx, float wz, float hw, float hd, float inside, float pix, int x, int y)
        {
            Color wool = H("#E8D6B2"), woolD = H("#D8C39C");
            Color[] bands = { H("#2F7A58"), H("#C8473D"), H("#E7B33F"), H("#2D4B7C") };
            float hb = 0.5f + 0.5f * Mathf.Sin(wx * 26f + Mathf.Abs(Mathf.Repeat(wz * 13f, 1f) - 0.5f) * 6f);
            Color c = Color.Lerp(wool, woolD, hb * 0.35f);
            // soft woven diamonds over the field
            float cell = 1.35f;
            float gx = Mathf.Repeat(wx + hw, cell) - cell * 0.5f, gz = Mathf.Repeat(wz + hd, cell) - cell * 0.5f;
            float dia = Mathf.Abs(gx) + Mathf.Abs(gz);
            float ring = Mathf.Abs(dia - 0.36f) - 0.035f;
            float dot = dia - 0.08f;
            int ci = (Mathf.FloorToInt((wx + hw) / cell) + Mathf.FloorToInt((wz + hd) / cell)) & 1;
            Color motif = ci == 0 ? H("#B9805E") : H("#7E9C7A");
            c = Color.Lerp(c, motif, Mathf.Clamp01(0.5f - ring / pix) * 0.42f);
            c = Color.Lerp(c, motif, Mathf.Clamp01(0.5f - dot / pix) * 0.5f);
            // framed stripe border (rectangular distance to the edge)
            float edgeD = Mathf.Min(hw - Mathf.Abs(wx), hd - Mathf.Abs(wz));
            float bw = 0.075f;
            float frame = Mathf.Clamp01(0.5f - (edgeD - 0.66f) / pix);          // inside the border zone
            if (frame > 0f) c = Color.Lerp(c, Color.Lerp(wool, H("#F2E6CC"), 0.6f), frame * 0.85f);
            for (int i = 0; i < 4; i++)
            {
                float c0 = 0.2f + i * bw * 1.45f;
                float d = Mathf.Abs(edgeD - c0) - bw * 0.5f;
                float a = Mathf.Clamp01(0.5f - d / pix);
                if (a > 0f) c = Color.Lerp(c, Color.Lerp(bands[i], bands[i] * 0.85f, hb * 0.5f), a);
            }
            // point marks near one corner
            float px0 = (hw - Mathf.Abs(wx)) - 0.85f;
            if (wx < 0f && wz > 0f)
                for (int k = 0; k < 3; k++)
                {
                    float lz = wz - (hd - 0.82f - k * 0.07f);
                    float d = Mathf.Max(Mathf.Abs(px0) - 0.07f, Mathf.Abs(lz) - 0.012f);
                    c = Color.Lerp(c, H("#2A2A30"), Mathf.Clamp01(0.5f - d / pix));
                }
            // bound edge
            float edge = inside - 0.05f;
            c = Color.Lerp(H("#C6AE86"), c, Mathf.Clamp01(0.5f + edge / pix));
            c *= 0.97f + 0.03f * Mathf.Sin(x * 2.3f) * Mathf.Sin(y * 2.3f);
            return c;
        }

        // storybook flame for billboards: three nested teardrops (red-orange, orange, gold) with soft, wavy edges
        static Texture2D _flame;
        public static Texture2D FlameSprite
        {
            get
            {
                if (_flame != null) return _flame;
                const int W = 128, Hh = 192;
                var px = new Color32[W * Hh];
                Color outer = H("#FF5A24"), midC = H("#FF9A2E"), inner = H("#FFE27A"), core = H("#FFF7D6");
                for (int y = 0; y < Hh; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / Hh;      // u -1..1, v 0 (base) .. 1 (tip)
                        float wav = 0.06f * Mathf.Sin(v * 9f + 1.3f) * v;
                        float Tear(float scale, float lift)
                        {
                            float vv = (v - lift) / scale;
                            if (vv < 0f) return 1f + (-vv) * 4f;
                            float width = 0.95f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, Mathf.Pow(vv, 0.62f))), 1.15f) * (1f - vv * 0.35f);
                            if (vv > 1f) return 1f + (vv - 1f) * 4f;
                            return (Mathf.Abs(u - wav) - width * scale) / Mathf.Max(0.05f, width * scale + 0.05f);
                        }
                        float dO = Tear(1f, 0f), dM = Tear(0.72f, 0.02f), dI = Tear(0.46f, 0.04f), dC = Tear(0.24f, 0.05f);
                        float aO = Mathf.Clamp01(0.5f - dO * 6f), aM = Mathf.Clamp01(0.5f - dM * 6f), aI = Mathf.Clamp01(0.5f - dI * 6f), aC = Mathf.Clamp01(0.5f - dC * 6f);
                        Color c = outer;
                        c = Color.Lerp(c, midC, aM);
                        c = Color.Lerp(c, inner, aI);
                        c = Color.Lerp(c, core, aC);
                        float alpha = aO * Mathf.Clamp01(1.2f - v * 0.35f);
                        c.a = alpha;
                        px[y * W + x] = C32(c);
                    }
                _flame = NewTex(W, Hh, "FlameSprite", true, TextureWrapMode.Clamp);
                _flame.SetPixels32(px);
                _flame.Apply(true);
                return _flame;
            }
        }
    }
}
