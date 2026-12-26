using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // v1.2 textures: floors for every setting (oak, walnut, grass, tatami), the fabrics the cats nap on (patchwork,
    // gingham, seigaiha futon, Fair Isle knit, tartan) and the extra UI art (stars, ribbon tails, icons).
    public static partial class TexGen
    {
        static Color H(string s) => Palette.Hex(s);

        public static float RugCornerOf(RugKind k) => RugCorner(k);

        static float RugCorner(RugKind k)
        {
            switch (k)
            {
                case RugKind.Towel: return 0.12f;
                case RugKind.Gingham: return 0.1f;
                case RugKind.Plaid: return 0.12f;
                case RugKind.Patchwork: return 0.3f;
                case RugKind.Futon: return 0.26f;
                case RugKind.Knit: return 0.22f;
                case RugKind.Blanket: return 0.1f;
                case RugKind.Cafe: return 0.3f;
                case RugKind.Snow: return 0.24f;
                default: return 0.38f;
            }
        }

        // anti-aliased stripe: 1 inside every other band of width s
        static float Band(float w, float s, float pix)
        {
            float t = Mathf.Repeat(w / s, 2f);
            float d = (t < 1f ? Mathf.Min(t, 1f - t) : -Mathf.Min(t - 1f, 2f - t)) * s;
            return Mathf.Clamp01(0.5f + d / pix);
        }

        static readonly Color[] PatchColors =
        {
            H("#FF9EB8"), H("#FFCF6E"), H("#86D9C8"), H("#9CC8FF"), H("#C7A6F7"), H("#FFB38A"), H("#B4E58C"), H("#FF8F8F"),
        };

        static Color PaintFabric(RugKind kind, float wx, float wz, float hw, float hd, float inside, float pix, int x, int y)
        {
            switch (kind)
            {
                case RugKind.Patchwork:
                {
                    const float M = 0.55f; // QuiltView.RugMargin: patches line up with the board cells
                    if (inside < 0.47f)
                    {
                        Color bind = H("#F58FAE");
                        Color c0 = Color.Lerp(bind, H("#D9607F"), Mathf.Clamp01(0.5f - (inside - 0.05f) / pix) * 0.6f);
                        bool horiz = (hd - Mathf.Abs(wz)) < (hw - Mathf.Abs(wx));
                        float along = horiz ? wx : wz;
                        float stitch = Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.25f) - 0.018f) / pix);
                        if (Mathf.Repeat(along * 7f, 1f) > 0.58f) stitch = 0f;
                        c0 = Color.Lerp(c0, Color.white, stitch * 0.9f);
                        float tex = 0.97f + 0.03f * Mathf.Sin(x * 1.7f + y * 0.9f);
                        return c0 * tex;
                    }
                    float ix = wx + hw - M, iz = wz + hd - M;
                    int cx = Mathf.FloorToInt(ix), cz = Mathf.FloorToInt(iz);
                    float fx = ix - cx, fz = iz - cz;
                    float h1 = Hash2(cx * 1.31f + 7.1f, cz * 2.17f + 3.3f);
                    float h2 = Hash2(cx + 11.3f, cz - 4.7f);
                    Color b = PatchColors[Mathf.Clamp((int)(h1 * PatchColors.Length), 0, PatchColors.Length - 1)];
                    Color light = Color.Lerp(b, Color.white, 0.62f), dark = Color.Lerp(b, Palette.Ink, 0.16f);
                    Color c = b;
                    int pat = Mathf.Clamp((int)(h2 * 5f), 0, 4);
                    switch (pat)
                    {
                        case 0: // polka dots
                        {
                            float du = Mathf.Repeat(fx * 4f, 1f), dv = Mathf.Repeat(fz * 4f, 1f);
                            float d = Circle(du, dv, 0.5f, 0.5f, 0.17f) * 0.25f;
                            c = Color.Lerp(c, light, Mathf.Clamp01(0.5f - d / pix));
                            break;
                        }
                        case 1: // candy stripes
                        {
                            float a = Band(fx + fz, 0.12f, pix * 1.4f);
                            c = Color.Lerp(c, light, a * 0.75f);
                            break;
                        }
                        case 2: // mini gingham
                        {
                            float ax = Band(fx, 0.1f, pix), az = Band(fz, 0.1f, pix);
                            c = Color.Lerp(c, light, Mathf.Clamp01(1f - ax - az) * 0.8f);
                            c = Color.Lerp(c, dark, ax * az * 0.7f);
                            break;
                        }
                        case 3: // little daisies
                        {
                            float du = Mathf.Repeat(fx * 2f, 1f) - 0.5f, dv = Mathf.Repeat(fz * 2f, 1f) - 0.5f;
                            float r = Mathf.Sqrt(du * du + dv * dv), ang = Mathf.Atan2(dv, du);
                            float petal = (r - (0.17f + 0.07f * Mathf.Cos(ang * 5f))) * 0.5f;
                            c = Color.Lerp(c, light, Mathf.Clamp01(0.5f - petal / pix));
                            c = Color.Lerp(c, H("#FFC23D"), Mathf.Clamp01(0.5f - (r - 0.06f) * 0.5f / pix));
                            break;
                        }
                        default: // hearts
                        {
                            float du = (Mathf.Repeat(fx * 2f, 1f) - 0.5f) * 3.2f, dv = (Mathf.Repeat(fz * 2f, 1f) - 0.48f) * 3.2f;
                            float d = HeartSdf(du, dv) / 6.4f;
                            c = Color.Lerp(c, light, Mathf.Clamp01(0.5f - d / pix));
                            break;
                        }
                    }
                    // quilted puff: each patch bulges, seams sink in
                    float e = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fz, 1f - fz));
                    c *= Mathf.Lerp(0.84f, 1.02f, Mathf.SmoothStep(0f, 1f, e / 0.2f));
                    c = Color.Lerp(c, dark, Mathf.Clamp01(0.5f - (e - 0.012f) / pix) * 0.6f);
                    return c;
                }
                case RugKind.Gingham:
                {
                    Color white = H("#FFF8F1"), mid = H("#F7A3A8"), deep = H("#E0505C");
                    float ax = Band(wx, 0.22f, pix), az = Band(wz, 0.22f, pix);
                    Color c = Color.Lerp(white, mid, Mathf.Clamp01(ax + az));
                    c = Color.Lerp(c, deep, ax * az);
                    c *= 0.97f + 0.03f * Mathf.Sin(x * 2.1f) * Mathf.Sin(y * 2.3f);
                    if (inside < 0.15f)
                    {
                        c = Color.Lerp(c, white, Mathf.Clamp01(0.5f - (inside - 0.13f) / pix) * 0.85f);
                        bool horiz = (hd - Mathf.Abs(wz)) < (hw - Mathf.Abs(wx));
                        float st = Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.07f) - 0.014f) / pix);
                        if (Mathf.Repeat((horiz ? wx : wz) * 8f, 1f) > 0.55f) st = 0f;
                        c = Color.Lerp(c, deep, st);
                    }
                    return c;
                }
                case RugKind.Futon:
                {
                    Color indigo = H("#33508E"), light = H("#5F82C4"), line = H("#E9F0FF"), cream = H("#F4EBDA");
                    if (inside < 0.24f)
                    {
                        Color c0 = cream * (0.97f + 0.03f * Mathf.Sin(x * 1.3f) * Mathf.Sin(y * 1.1f));
                        float l = Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.12f) - 0.012f) / pix);
                        return Color.Lerp(c0, indigo, l * 0.85f);
                    }
                    // seigaiha: overlapping wave fans, lower rows in front
                    const float R = 0.34f;
                    float u = wx / R, v = wz / R;
                    int j0 = Mathf.FloorToInt((v - 1f) / 0.5f), j1 = Mathf.CeilToInt((v + 1f) / 0.5f);
                    float best = 9f;
                    for (int j = j0; j <= j1; j++)
                    {
                        float cy = j * 0.5f;
                        float off = (j & 1) != 0 ? 1f : 0f;
                        float ci = Mathf.Round((u - off) / 2f) * 2f + off;
                        float dd = Mathf.Sqrt((u - ci) * (u - ci) + (v - cy) * (v - cy));
                        if (dd < 1f) { best = dd; break; }
                    }
                    if (best > 1f) best = 0.99f;
                    float ring = best * 4f;
                    int ri = Mathf.FloorToInt(ring);
                    float fr = ring - ri;
                    Color c = (ri % 2 == 0) ? indigo : light;
                    float lw = 0.13f;
                    float edge = Mathf.Min(fr, 1f - fr);
                    c = Color.Lerp(c, line, Mathf.Clamp01(0.5f - (edge - lw * 0.5f) * R / 4f / pix) * 0.9f);
                    return c;
                }
                case RugKind.Cafe:       // the cafe: soft teal waffle weave, cream paws, a caramel border
                {
                    Color teal = H("#4FA79B"), light = H("#63BBAE"), cream = H("#FFF1DA"), caramel = H("#D98B4F");
                    if (inside < 0.27f)
                    {
                        Color b0 = caramel;
                        b0 = Color.Lerp(b0, cream, Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.225f) - 0.022f) / pix));
                        bool hz = (hd - Mathf.Abs(wz)) < (hw - Mathf.Abs(wx));
                        float s0 = Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.1f) - 0.014f) / pix);
                        if (Mathf.Repeat((hz ? wx : wz) * 6f, 1f) > 0.6f) s0 = 0f;
                        return Color.Lerp(b0, cream, s0) * (0.97f + 0.03f * Mathf.Sin(x * 1.7f) * Mathf.Sin(y * 1.7f));
                    }
                    const float W = 0.21f;
                    float gx = Mathf.Abs(Mathf.Repeat(wx / W, 1f) - 0.5f) * 2f, gz = Mathf.Abs(Mathf.Repeat(wz / W, 1f) - 0.5f) * 2f;
                    Color cc = Color.Lerp(teal, light, Mathf.SmoothStep(0.35f, 0.95f, Mathf.Max(gx, gz)));
                    float ux = Mathf.Repeat(wx + (Mathf.Repeat(Mathf.Floor(wz + 50f), 2f) * 0.5f), 1f) - 0.5f, uz = Mathf.Repeat(wz, 1f) - 0.5f;
                    float pd = PawSdf(ux / 0.2f, uz / 0.2f) * 0.2f;
                    return Color.Lerp(cc, cream, Mathf.Clamp01(0.5f - pd / pix) * 0.85f);
                }
                case RugKind.Snow:       // the balcony: a berry-red blanket with cream snowflakes and a knitted border
                {
                    Color red = H("#C4485A"), deep = H("#A83A4E"), cream = H("#FFF4E6");
                    float sx = Mathf.Repeat(wx / 0.1f, 1f), sy = Mathf.Repeat(wz / 0.09f, 1f);
                    float vl = Mathf.Abs(Mathf.Abs(sx - 0.5f) * 2f - sy);
                    float kn = 0.88f + 0.12f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - vl * 1.5f));
                    Color b1 = red;
                    if (inside < 0.3f)
                    {
                        b1 = cream;
                        bool hz = (hd - Mathf.Abs(wz)) < (hw - Mathf.Abs(wx));
                        float al = Mathf.Repeat((hz ? wx : wz) * 3.2f, 1f), tri = 0.09f + Mathf.Abs(al - 0.5f) * 0.24f;
                        b1 = Color.Lerp(b1, deep, Mathf.Clamp01(0.5f + (inside - tri - 0.04f) / pix));
                        return b1 * kn;
                    }
                    float fx = Mathf.Repeat(wx + (Mathf.Repeat(Mathf.Floor(wz / 0.9f + 50f), 2f) * 0.5f), 1f) - 0.5f, fz = Mathf.Repeat(wz / 0.9f, 1f) * 0.9f - 0.45f;
                    float rr = Mathf.Sqrt(fx * fx + fz * fz), ang = Mathf.Atan2(fz, fx), seg = Mathf.PI / 3f;
                    float aa = Mathf.Abs(Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f);
                    float arm = rr * Mathf.Sin(aa), along = rr * Mathf.Cos(aa);
                    float flake = Mathf.Max(arm - 0.014f, along - 0.24f);
                    float twig = Mathf.Abs(arm - (along - 0.12f) * 0.75f) - 0.011f; if (along < 0.12f || along > 0.2f) twig = 1f;
                    flake = Mathf.Min(flake, twig);
                    b1 = Color.Lerp(b1, cream, Mathf.Clamp01(0.5f - flake / pix) * 0.92f);
                    return b1 * kn;
                }
                case RugKind.Knit:
                {
                    Color cream = H("#F4E6D0"), red = H("#D8514C"), green = H("#4B8C5C"), rib = H("#E6D3B6");
                    float sx = Mathf.Repeat(wx / 0.11f, 1f), sy = Mathf.Repeat(wz / 0.1f, 1f);
                    float vline = Mathf.Abs(Mathf.Abs(sx - 0.5f) * 2f - sy);
                    float knit = 0.84f + 0.16f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - vline * 1.5f));
                    Color b = cream;
                    float end = hd - Mathf.Abs(wz);
                    if (end > 0.3f && end < 0.88f)
                    {
                        b = red;
                        float hx = (Mathf.Repeat(wx / 0.42f + 0.5f, 1f) - 0.5f) * 2.6f;
                        float zc = Mathf.Sign(wz) * (hd - 0.59f);
                        float hy = (wz - zc) / 0.42f * 2.6f;
                        float hs = HeartSdf(hx, hy) * 0.42f / 2.6f;
                        b = Color.Lerp(b, cream, Mathf.Clamp01(0.5f - hs / (pix * 1.2f)));
                        float g1 = Mathf.Abs(end - 0.35f) - 0.03f, g2 = Mathf.Abs(end - 0.83f) - 0.03f;
                        b = Color.Lerp(b, green, Mathf.Clamp01(0.5f - Mathf.Min(g1, g2) / pix));
                    }
                    if (inside < 0.16f)
                    {
                        float ribs = 0.9f + 0.1f * Mathf.Abs(Mathf.Sin((wx + wz) * 40f));
                        b = Color.Lerp(b, rib * ribs, Mathf.Clamp01(0.5f - (inside - 0.15f) / pix));
                        return b;
                    }
                    return b * knit;
                }
                default: // Plaid tartan
                {
                    Color cxc = Sett(wx), czc = Sett(wz);
                    bool twill = ((x + y) >> 1) % 2 == 0;
                    Color c = Color.Lerp(cxc, czc, twill ? 0.3f : 0.7f);
                    c *= 0.95f + 0.05f * Mathf.Sin(x * 1.9f + y * 0.7f);
                    if (inside < 0.1f) c = Color.Lerp(c, c * 0.8f, Mathf.Clamp01(0.5f - (inside - 0.08f) / pix));
                    return c;
                }
            }
        }

        // the living-room carpet: an original teal kilim with a cream diamond lattice, mustard and coral
        // diamonds, little paw prints and a deep-teal border with a cream zigzag
        static Color PaintDenRug(float wx, float wz, float hw, float hd, float inside, float pix, int x, int y)
        {
            Color teal = H("#46AFA4"), deep = H("#2C7E78"), cream = H("#FFF0D4"), mustard = H("#F5B547"), coral = H("#FF876A");
            Color c;
            if (inside < 0.34f)
            {
                c = deep;
                bool horiz = (hd - Mathf.Abs(wz)) < (hw - Mathf.Abs(wx));
                float along = horiz ? wx : wz;
                float zig = 0.17f + (Mathf.Abs(Mathf.Repeat(along * 2.6f, 1f) - 0.5f) - 0.25f) * 0.2f;
                c = Color.Lerp(c, cream, Mathf.Clamp01(0.5f - (Mathf.Abs(inside - zig) - 0.022f) / pix));
                c = Color.Lerp(c, mustard, Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.045f) - 0.016f) / pix));
                c = Color.Lerp(c, mustard, Mathf.Clamp01(0.5f - (Mathf.Abs(inside - 0.31f) - 0.014f) / pix));
            }
            else
            {
                const float S = 0.62f;
                float u = (wx + wz) / S + 0.5f, v = (wx - wz) / S + 0.5f;
                int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v);
                float fu = u - iu, fv = v - iv;
                int k = ((iu + iv * 2) % 3 + 3) % 3;
                c = k == 0 ? teal : (k == 1 ? mustard : coral);
                float inner = Mathf.Abs(fu - 0.5f) + Mathf.Abs(fv - 0.5f);
                if (k == 0)
                {
                    // little cream paw print in the teal diamonds
                    float px = ((fu - 0.5f) + (fv - 0.5f)) * S * 0.5f, py = ((fu - 0.5f) - (fv - 0.5f)) * S * 0.5f;
                    float d = PawSdf(px / 0.15f, py / 0.15f) * 0.15f;
                    c = Color.Lerp(c, cream, Mathf.Clamp01(0.5f - d / pix) * 0.9f);
                }
                else c = Color.Lerp(c, cream, Mathf.Clamp01(0.5f - (Mathf.Abs(inner - 0.2f) - 0.03f) * S / pix) * 0.85f);
                float lattice = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv)) * S * 0.7071f;
                c = Color.Lerp(c, cream, Mathf.Clamp01(0.5f - (lattice - 0.03f) / pix));
                c = Color.Lerp(c, deep, Mathf.Clamp01(0.5f - (Mathf.Abs(lattice - 0.045f) - 0.008f) / pix) * 0.5f);
            }
            float fuzz = 0.965f + 0.035f * Sdf.Noise(new Vector3(x * 0.45f, y * 0.45f, 3f), 5);
            return c * fuzz;
        }

        static Color Sett(float w)
        {
            float t = Mathf.Repeat(w + 0.13f, 0.8f);
            if (t < 0.22f) return H("#2F5C3D");
            if (t < 0.26f) return H("#283252");
            if (t > 0.5f && t < 0.53f) return H("#F2C24E");
            if (t > 0.62f && t < 0.64f) return H("#283252");
            return H("#C8413A");
        }

        // ------------------------------------------------------------------ floors
        static readonly Dictionary<string, Texture2D> _floors = new Dictionary<string, Texture2D>();

        public static Texture2D LightPlanks => PlankFloor("oak", H("#D9A673"), H("#E8BB88"), H("#F3CFA0"), H("#B07B4C"));
        public static Texture2D DarkPlanks => PlankFloor("walnut", H("#7A3F22"), H("#94522D"), H("#A9643A"), H("#4E2614"));

        static Texture2D PlankFloor(string key, Color dark, Color mid, Color light, Color seam)
        {
            if (_floors.TryGetValue(key, out var t) && t != null) return t;
            const int S = 512, cols = 8;
            var px = new Color32[S * S];
            float colW = S / (float)cols;
            for (int x = 0; x < S; x++)
            {
                int col = Mathf.FloorToInt(x / colW);
                float lu = (x - col * colW) / colW;
                float offset = Hash2(col, 5.3f);
                for (int y = 0; y < S; y++)
                {
                    float fv = (float)y / S * 2f + offset;
                    int plank = Mathf.FloorToInt(fv);
                    float lv = fv - plank;
                    float h = Hash2(col * 7 + plank, 2.9f);
                    Color c = h < 0.33f ? dark : (h < 0.72f ? mid : light);
                    c = Color.Lerp(c, mid, 0.3f);
                    float grain = Sdf.Noise(new Vector3(x * 0.1f + col * 13f, y * 0.008f + plank * 7f, h * 9f), 3);
                    float streak = Mathf.Abs(Mathf.Sin(lu * 23f + grain * 5f + h * 11f));
                    c *= 0.95f + 0.05f * grain;
                    c = Color.Lerp(c, dark, Mathf.Pow(streak, 18f) * 0.35f);
                    float edge = Mathf.Min(Mathf.Min(lu, 1f - lu) * colW, Mathf.Min(lv, 1f - lv) * S / 2f);
                    c = Color.Lerp(c * 0.9f, c, Mathf.Clamp01((edge - 1f) / 3f));
                    c = Color.Lerp(seam, c, Mathf.Clamp01((edge - 0.4f) / 1f));
                    c.a = 1f;
                    px[y * S + x] = C32(c);
                }
            }
            t = NewTex(S, S, "Planks_" + key, true, TextureWrapMode.Repeat);
            t.SetPixels32(px);
            t.Apply(true);
            _floors[key] = t;
            return t;
        }

        // lush lawn with soft mowing stripes, blades and a sprinkle of daisies and clover flowers (tileable, 4 units)
        public static Texture2D Grass
        {
            get
            {
                if (_floors.TryGetValue("grass", out var t) && t != null) return t;
                const int S = 512;
                const float TAU = Mathf.PI * 2f;
                var col = new Color[S * S];
                Color dark = H("#5DAA45"), mid = H("#79C456"), light = H("#9AD86C");
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (float)x / S, v = (float)y / S;
                        float n = 0.5f + 0.22f * Mathf.Sin(TAU * (u * 2f + 0.25f * Mathf.Sin(TAU * v * 2f))) * Mathf.Sin(TAU * (v * 3f + 0.2f))
                                  + 0.12f * Mathf.Sin(TAU * (u * 7f + v * 5f)) + 0.08f * Mathf.Sin(TAU * (u * 13f - v * 11f));
                        Color c = n < 0.5f ? Color.Lerp(dark, mid, n * 2f) : Color.Lerp(mid, light, (n - 0.5f) * 2f);
                        float blade = Hash2(x, Mathf.Floor(y / 4f) + (x % 3) * 17f);
                        if (blade > 0.86f) c = Color.Lerp(c, light, 0.45f);
                        else if (blade < 0.1f) c = Color.Lerp(c, dark, 0.4f);
                        col[y * S + x] = c;
                    }
                var rnd = new System.Random(21);
                Color[] petals = { Color.white, Color.white, Color.white, H("#FFD9E6"), H("#FFF1A8") };
                for (int f = 0; f < 46; f++)
                {
                    int fx = rnd.Next(S), fy = rnd.Next(S);
                    bool clover = f % 4 == 3;
                    float r = clover ? 4.5f : 3.6f + (float)rnd.NextDouble() * 1.6f;
                    Color pc = clover ? H("#F2A5D3") : petals[rnd.Next(petals.Length)];
                    float rot = (float)rnd.NextDouble() * 6.28f;
                    for (int dy = -8; dy <= 8; dy++)
                        for (int dx = -8; dx <= 8; dx++)
                        {
                            float rr = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx) + rot;
                            float edge = clover ? r * (0.75f + 0.25f * Mathf.Abs(Mathf.Cos(a * 1.5f))) : r * (0.7f + 0.3f * Mathf.Abs(Mathf.Cos(a * 2.5f)));
                            float cov = Mathf.Clamp01(edge - rr + 0.5f);
                            if (cov <= 0f) continue;
                            int ix = (fx + dx + S) % S, iy = (fy + dy + S) % S;
                            Color cc = rr < r * 0.32f && !clover ? H("#FFC23D") : pc;
                            col[iy * S + ix] = Color.Lerp(col[iy * S + ix], cc, cov);
                        }
                }
                var px = new Color32[S * S];
                for (int i = 0; i < px.Length; i++) { var c = col[i]; c.a = 1f; px[i] = C32(c); }
                t = NewTex(S, S, "Grass", true, TextureWrapMode.Repeat);
                t.SetPixels32(px);
                t.Apply(true);
                _floors["grass"] = t;
                return t;
            }
        }

        // tatami mats laid like bricks: woven igusa straw with dark cloth borders on the long edges (tileable, 4 units)
        public static Texture2D Tatami
        {
            get
            {
                if (_floors.TryGetValue("tatami", out var t) && t != null) return t;
                const int S = 512;
                const float U = S / 4f; // pixels per unit
                var px = new Color32[S * S];
                Color straw = H("#D9CB8F"), strawDark = H("#BCAB6A"), heri = H("#3F4C3B"), heriLine = H("#5E6B4F");
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float vu = y / U, xu = x / U;
                        int row = Mathf.FloorToInt(vu);
                        float off = (row % 2) * 1f;
                        float along = Mathf.Repeat(xu + off, 4f);
                        int mat = Mathf.FloorToInt(along / 2f);
                        float lu = (along - mat * 2f) / 2f, lv = vu - row;
                        float hm = Hash2(row * 3 + mat, 8.1f);
                        Color c = Color.Lerp(straw, strawDark, hm * 0.35f);
                        float weave = 0.5f + 0.5f * Mathf.Sin(lv * Mathf.PI * 2f * 32f);
                        c *= 0.92f + 0.08f * weave;
                        c *= 0.97f + 0.03f * Mathf.Sin(xu * 40f + Mathf.Sin(lv * 9f));
                        float edgeV = Mathf.Min(lv, 1f - lv) * U;
                        if (edgeV < 7f) { c = heri; if (Mathf.Abs(edgeV - 3.5f) < 0.8f) c = heriLine; }
                        float edgeU = Mathf.Min(lu, 1f - lu) * 2f * U;
                        if (edgeU < 1.2f && edgeV >= 7f) c = Color.Lerp(c, strawDark * 0.7f, 0.8f);
                        c.a = 1f;
                        px[y * S + x] = C32(c);
                    }
                t = NewTex(S, S, "Tatami", true, TextureWrapMode.Repeat);
                t.SetPixels32(px);
                t.Apply(true);
                _floors["tatami"] = t;
                return t;
            }
        }

        // ------------------------------------------------------------------ UI art
        static readonly Dictionary<string, Texture2D> _uiArt = new Dictionary<string, Texture2D>();

        static Texture2D Finish(Canvas cv, int S, string name)
        {
            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = C32(cv.px[i]);
            var t = NewTex(S, S, name);
            t.SetPixels32(px);
            t.Apply(true);
            _uiArt[name] = t;
            return t;
        }

        // a chunky sticker star: gold with a highlight and ink outline (or an empty slot)
        public static Texture2D UiStar(bool full)
        {
            string key = full ? "starFull" : "starEmpty";
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 192;
            var cv = new Canvas(S);
            System.Func<float, float, float> star = (x, y) => Star(x, y + 0.06f, 0.78f, 0.46f, 5) - 0.07f;
            if (full)
            {
                cv.Draw(star, H("#FFC93C"), Palette.Ink, 0.075f);
                cv.Draw((x, y) => Star(x + 0.05f, y - 0.0f, 0.6f, 0.36f, 5) - 0.04f, H("#FFE27A"), H("#FFE27A"), 0f, 0.9f);
                cv.Draw((x, y) => Circle(x, y, -0.2f, 0.28f, 0.09f), Color.white, Color.white, 0f, 0.9f);
            }
            else
            {
                cv.Draw(star, H("#E8D9C2"), Palette.WithAlpha(Palette.Ink, 0.55f), 0.075f);
                cv.Draw((x, y) => Star(x, y + 0.02f, 0.58f, 0.36f, 5) - 0.04f, H("#DCCAB0"), H("#DCCAB0"), 0f, 0.8f);
            }
            return Finish(cv, S, key);
        }

        // ribbon tail with a V notch on its outer (left) end; mirror it for the right side
        public static Texture2D RibbonTail
        {
            get
            {
                if (_uiArt.TryGetValue("ribbonTail", out var t) && t != null) return t;
                const int S = 128;
                var cv = new Canvas(S);
                System.Func<float, float, float> sh = (x, y) =>
                {
                    float box = Mathf.Max(Mathf.Abs(x - 0.02f) - 0.86f, Mathf.Abs(y) - 0.5f);
                    float notch = -((x + 0.9f) - (0.5f - Mathf.Abs(y)) * 0.9f);
                    return Mathf.Max(box, notch);
                };
                cv.Draw(sh, Color.white, Palette.Ink, 0.09f);
                cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x - 0.4f) - 0.4f, Mathf.Abs(y - 0.34f) - 0.06f), Color.white, Color.white, 0f, 0.0f);
                return Finish(cv, S, "ribbonTail");
            }
        }

        // tileable polka dots for panel backgrounds
        public static Texture2D Dots
        {
            get
            {
                if (_uiArt.TryGetValue("dots", out var t) && t != null) return t;
                const int S = 64;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                        float d = Mathf.Min(Circle(u, v, 0.25f, 0.25f, 0.085f), Circle(u, v, 0.75f, 0.75f, 0.085f));
                        d = Mathf.Min(d, Mathf.Min(Circle(u, v, -0.25f, 0.75f, 0.085f), Circle(u, v, 0.75f, -0.25f, 0.085f)));
                        d = Mathf.Min(d, Mathf.Min(Circle(u, v, 1.25f, 0.25f, 0.085f), Circle(u, v, 0.25f, 1.25f, 0.085f)));
                        float a = Mathf.Clamp01(0.5f - d * S);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                t = NewTex(S, S, "dots", false, TextureWrapMode.Repeat);
                t.SetPixels32(px);
                t.Apply(false);
                _uiArt["dots"] = t;
                return t;
            }
        }

        // a triangle given counter-clockwise: the largest signed distance to its three edges (inside < 0; exact inside,
        // close enough outside for an antialiased edge)
        static float TriSdf(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float Edge(float x0, float y0, float x1, float y1)
            {
                float nx = y1 - y0, ny = x0 - x1, l = Mathf.Sqrt(nx * nx + ny * ny);
                return ((px - x0) * nx + (py - y0) * ny) / Mathf.Max(l, 1e-5f);
            }
            return Mathf.Max(Mathf.Max(Edge(ax, ay, bx, by), Edge(bx, by, cx, cy)), Edge(cx, cy, ax, ay));
        }

        // extra white UI glyphs; null when the name is not one of these
        public static Texture2D ExtraIcon(string name)
        {
            string key = "icon_" + name;
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 128;
            var cv = new Canvas(S);
            Color w = Color.white;
            switch (name)
            {
                case "star":
                    cv.Draw((x, y) => Star(x, y + 0.05f, 0.82f, 0.45f, 5) - 0.06f, w, w, 0f);
                    break;
                case "pause":
                    cv.Draw((x, y) => Mathf.Min(RoundRectSdf(x + 0.26f, y, 0.13f, 0.5f, 0.1f), RoundRectSdf(x - 0.26f, y, 0.13f, 0.5f, 0.1f)), w, w, 0f);
                    break;
                case "undo":
                    // the usual undo hook: an arrow pointing back to the left, its line bending round on the right
                    cv.Draw((x, y) =>
                    {
                        const float s = 0.78f;          // drawn a little larger, like the other HUD icons
                        float xx = x * s + 0.055f, yy = y * s - 0.025f;
                        float shaft = SegDist(xx, yy, -0.3f, 0.15f, 0.15f, 0.15f) - 0.11f;
                        float dx = xx - 0.15f, dy = yy + 0.12f;
                        float bend = dx >= 0f ? Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.27f) - 0.11f : 1f;
                        float tail = SegDist(xx, yy, 0.15f, -0.39f, -0.12f, -0.39f) - 0.11f;
                        float head = Mathf.Max(xx + 0.24f, Mathf.Abs(yy - 0.15f) - 0.75f * (xx + 0.64f));
                        return Mathf.Min(Mathf.Min(shaft, bend), Mathf.Min(tail, head)) / s;
                    }, w, w, 0f);
                    break;
                case "share":
                    // the usual share mark: an arrow rising out of an open tray
                    cv.Draw((x, y) =>
                    {
                        float tray = Mathf.Min(Mathf.Min(SegDist(x, y, -0.48f, 0.1f, -0.48f, -0.6f), SegDist(x, y, -0.48f, -0.6f, 0.48f, -0.6f)), SegDist(x, y, 0.48f, -0.6f, 0.48f, 0.1f)) - 0.1f;
                        float shaft = SegDist(x, y, 0f, -0.26f, 0f, 0.6f) - 0.1f;
                        float head = Mathf.Min(SegDist(x, y, 0f, 0.64f, -0.27f, 0.37f), SegDist(x, y, 0f, 0.64f, 0.27f, 0.37f)) - 0.1f;
                        return Mathf.Min(tray, Mathf.Min(shaft, head));
                    }, w, w, 0f);
                    break;
                case "text":
                    // a big letter A (Larger text)
                    cv.Draw((x, y) => Mathf.Min(Mathf.Min(SegDist(x, y, -0.46f, -0.62f, 0f, 0.62f), SegDist(x, y, 0f, 0.62f, 0.46f, -0.62f)), SegDist(x, y, -0.25f, -0.14f, 0.25f, -0.14f)) - 0.12f, w, w, 0f);
                    break;
                case "hand":
                    // a mitten: palm and fingers in one round shape, the thumb out to the side (Left-handed)
                    cv.Draw((x, y) => Mathf.Min(RoundRectSdf(x + 0.08f, y - 0.06f, 0.36f, 0.52f, 0.3f), SegDist(x, y, 0.22f, -0.22f, 0.55f, 0.08f) - 0.15f), w, w, 0f);
                    break;
                case "cats":
                    // a cat's head (the Cat Album): round face, two ears, two eyes cut out
                    cv.Draw((x, y) =>
                    {
                        float d = Circle(x, y, 0f, -0.14f, 0.56f);
                        d = Mathf.Min(d, TriSdf(x, y, -0.62f, -0.02f, -0.1f, 0.3f, -0.54f, 0.78f) - 0.04f);
                        d = Mathf.Min(d, TriSdf(x, y, 0.62f, -0.02f, 0.54f, 0.78f, 0.1f, 0.3f) - 0.04f);
                        d = Mathf.Max(d, -Circle(x, y, -0.21f, -0.1f, 0.085f));
                        d = Mathf.Max(d, -Circle(x, y, 0.21f, -0.1f, 0.085f));
                        return d;
                    }, w, w, 0f);
                    break;
                case "next":
                    cv.Draw((x, y) => Mathf.Min(SegDist(x, y, 0.35f, 0f, -0.15f, 0.45f), Mathf.Min(SegDist(x, y, 0.35f, 0f, -0.15f, -0.45f), SegDist(x, y, 0.35f, 0f, -0.5f, 0f))) - 0.12f, w, w, 0f);
                    break;
                case "grid":
                    cv.Draw((x, y) =>
                    {
                        float a = RoundRectSdf(Mathf.Abs(x) - 0.3f, Mathf.Abs(y) - 0.3f, 0.22f, 0.22f, 0.08f);
                        return a;
                    }, w, w, 0f);
                    break;
                case "sun":
                    cv.Draw((x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                        float rays = Mathf.Max(Mathf.Abs(r - 0.72f) - 0.13f, (Mathf.Abs(Mathf.Repeat(a / (Mathf.PI / 4f) + 0.5f, 1f) - 0.5f) * r * 0.785f) - 0.075f);
                        return Mathf.Min(r - 0.4f, rays);
                    }, w, w, 0f);
                    break;
                case "moon":
                    cv.Draw((x, y) => Mathf.Max(Circle(x, y, -0.05f, 0f, 0.66f), -Circle(x, y, 0.28f, 0.2f, 0.56f)), w, w, 0f);
                    cv.Draw((x, y) => Star(x - 0.5f, y + 0.42f, 0.24f, 0.11f, 4), w, w, 0f);
                    break;
                case "cloudsun":
                    cv.Draw((x, y) =>
                    {
                        float r = Mathf.Sqrt((x - 0.25f) * (x - 0.25f) + (y - 0.25f) * (y - 0.25f)), a = Mathf.Atan2(y - 0.25f, x - 0.25f);
                        float rays = Mathf.Max(Mathf.Abs(r - 0.6f) - 0.1f, (Mathf.Abs(Mathf.Repeat(a / (Mathf.PI / 4f) + 0.5f, 1f) - 0.5f) * r * 0.785f) - 0.06f);
                        return Mathf.Min(r - 0.36f, rays);
                    }, w, w, 0f);
                    cv.Draw((x, y) =>
                    {
                        float d = Circle(x, y, -0.25f, -0.25f, 0.34f);
                        d = Mathf.Min(d, Circle(x, y, 0.15f, -0.3f, 0.28f));
                        d = Mathf.Min(d, Circle(x, y, -0.62f, -0.38f, 0.22f));
                        d = Mathf.Min(d, RoundRectSdf(x + 0.2f, y + 0.47f, 0.62f, 0.15f, 0.14f));
                        return d;
                    }, w, Palette.Ink, 0.08f);
                    break;
                case "bulb":
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, 0f, 0.18f, 0.5f), RoundRectSdf(x, y + 0.5f, 0.24f, 0.2f, 0.06f)), w, w, 0f);
                    break;
                case "teddy":
                {
                    // a teddy's head: two round ears, a muzzle and button eyes (the darker parts tint with the icon)
                    Color mid = new Color(0.78f, 0.78f, 0.78f, 1f), dark = new Color(0.3f, 0.3f, 0.3f, 1f);
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, 0f, -0.1f, 0.58f), Mathf.Min(Circle(x, y, -0.46f, 0.44f, 0.25f), Circle(x, y, 0.46f, 0.44f, 0.25f))), w, w, 0f);
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, -0.46f, 0.44f, 0.12f), Circle(x, y, 0.46f, 0.44f, 0.12f)), mid, w, 0f);
                    cv.Draw((x, y) => Mathf.Sqrt(x * x / 1.4f + (y + 0.3f) * (y + 0.3f)) - 0.24f, mid, w, 0f);
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, -0.23f, 0.02f, 0.075f), Circle(x, y, 0.23f, 0.02f, 0.075f)), dark, w, 0f);
                    cv.Draw((x, y) => Mathf.Sqrt(x * x / 1.5f + (y + 0.22f) * (y + 0.22f)) - 0.075f, dark, w, 0f);
                    break;
                }
                case "calm":
                    // a leaf: two arcs meeting in points, with a stem
                    cv.Draw((x, y) =>
                    {
                        float u = (x + y) * 0.7071f, v = (x - y) * 0.7071f;
                        float leaf = Mathf.Max(Circle(u, v, 0f, 0.42f, 0.78f), Circle(u, v, 0f, -0.42f, 0.78f));
                        float stem = SegDist(x, y, -0.62f, -0.62f, 0.2f, 0.2f) - 0.05f;
                        return Mathf.Min(leaf, stem);
                    }, w, w, 0f);
                    break;
                default:
                    return MoreIcon(name);      // TexGen8.cs; null when it is none of those either
            }
            return Finish(cv, S, key);
        }
    }
}
