using UnityEngine;

namespace Pawtchwork
{
    public static partial class TexGen
    {
        // pale natural wood boards with soft seams (the floor of the Blender look, lightened to a pale oak)
        public static Texture2D HoneyPlanks => PlankFloor("paleoak", H("#CDAA80"), H("#DCBE96"), H("#E8D0AC"), H("#A3825F"));

        // the damp band the waves leave on the sand (an alpha mask, tinted by the quad's colour): solid at the water's
        // edge (v = 1, it runs on under the foam), fading up the beach (v = 0) to a wavy line where the last wave
        // reached, which is drawn a touch darker. u runs along the shore and tiles.
        static Texture2D _wetSand;
        public static Texture2D WetSand
        {
            get
            {
                if (_wetSand != null) return _wetSand;
                const int W = 256, Hh = 128;
                var px = new Color32[W * Hh];
                for (int y = 0; y < Hh; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W, v = (y + 0.5f) / Hh;
                        float reach = 0.3f + 0.07f * Mathf.Sin(u * Mathf.PI * 4f) + 0.035f * Mathf.Sin(u * Mathf.PI * 10f + 1.3f);
                        float t = Mathf.Clamp01((v - reach) / 0.2f);
                        float wet = Mathf.Clamp01((v - reach) * Hh / 1.5f + 0.5f) * (0.78f + 0.22f * t * t * (3f - 2f * t));
                        float rim = Mathf.Clamp01(0.5f - (Mathf.Abs(v - reach - 0.012f) - 0.01f) * Hh / 1.5f);
                        float a = Mathf.Max(wet, rim);
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                    }
                _wetSand = NewTex(W, Hh, "WetSand", true, TextureWrapMode.Repeat);
                _wetSand.wrapModeV = TextureWrapMode.Clamp;
                _wetSand.SetPixels32(px);
                _wetSand.Apply(true);
                return _wetSand;
            }
        }

        // real-looking pale beach sand: fine grain, soft wind ripples, damp and dry patches, the odd shell crumb.
        // Every wave runs a whole number of times across the tile, so it repeats seamlessly (4 units a tile).
        static Texture2D _beachSand;
        public static Texture2D BeachSand
        {
            get
            {
                if (_beachSand != null) return _beachSand;
                const int S = 1024;
                var px = new Color32[S * S];
                var rnd = new System.Random(5);
                Color baseC = Palette.Sand, light = Palette.SandLight, dark = Palette.SandDark, shell = H("#D8B4AC");
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (float)x / S, v = (float)y / S;
                        float rip = Mathf.Sin((v * 9f + 0.35f * Mathf.Sin(u * Mathf.PI * 4f) + 0.12f * Mathf.Sin(u * Mathf.PI * 10f + 1.1f)) * Mathf.PI * 2f);
                        Color c = Color.Lerp(baseC, light, (rip * 0.5f + 0.5f) * 0.3f);
                        float patch = 0.5f + 0.25f * Mathf.Sin(u * Mathf.PI * 2f + 0.7f) * Mathf.Sin(v * Mathf.PI * 4f + 1.9f)
                                    + 0.25f * Mathf.Sin(u * Mathf.PI * 6f + 2.3f) * Mathf.Sin(v * Mathf.PI * 2f);
                        c = Color.Lerp(c, dark, Mathf.Clamp01(patch - 0.55f) * 0.45f);
                        float g = (float)rnd.NextDouble(), grain = ((float)rnd.NextDouble() - 0.5f) * 0.075f;
                        c = new Color(c.r + grain, c.g + grain, c.b + grain * 0.85f, 1f);
                        if (g > 0.992f) c = Color.Lerp(c, dark, 0.55f);
                        else if (g > 0.983f) c = Color.Lerp(c, Color.white, 0.45f);
                        else if (g < 0.0025f) c = Color.Lerp(c, shell, 0.6f);
                        px[y * S + x] = C32(c);
                    }
                _beachSand = NewTex(S, S, "BeachSand", true, TextureWrapMode.Repeat);
                _beachSand.SetPixels32(px);
                _beachSand.Apply(true);
                return _beachSand;
            }
        }

        // a cat's paw print for the win card (full: pink beans with a dark rim and a shine; empty: a pale outline)
        public static Texture2D UiPaw(bool full)
        {
            string key = full ? "pawFull" : "pawEmpty";
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 192;
            var px = new Color32[S * S];
            Color fill = full ? H("#FF9EBB") : new Color(1f, 1f, 1f, 0.42f);
            Color ink = full ? H("#6B2F45") : H("#C8B4BE");
            float E(float x, float y, float cx, float cy, float rx, float ry) => (Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry)) - 1f) * Mathf.Min(rx, ry);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float qx = (x + 0.5f) / S * 2f - 1f, qy = (y + 0.5f) / S * 2f - 1f;
                    float pad = E(qx, qy, 0f, -0.34f, 0.47f, 0.38f);
                    float toes = Mathf.Min(Mathf.Min(E(qx, qy, -0.6f, 0.1f, 0.18f, 0.22f), E(qx, qy, -0.23f, 0.44f, 0.19f, 0.24f)),
                                           Mathf.Min(E(qx, qy, 0.23f, 0.44f, 0.19f, 0.24f), E(qx, qy, 0.6f, 0.1f, 0.18f, 0.22f)));
                    float d = Mathf.Min(pad, toes);
                    float aa = 1.5f / S;
                    float outer = Mathf.Clamp01(0.5f - d / aa), inner = Mathf.Clamp01(0.5f - (d + 0.075f) / aa);
                    Color c = Color.Lerp(ink, fill, inner);
                    if (full)
                    {
                        float sh = Mathf.Min(E(qx, qy, -0.17f, -0.2f, 0.13f, 0.07f), E(qx, qy, -0.27f, 0.5f, 0.05f, 0.07f));
                        c = Color.Lerp(c, new Color(1f, 1f, 1f, 1f), Mathf.Clamp01(0.5f - sh / aa) * 0.7f * inner);
                    }
                    c.a *= outer;
                    px[y * S + x] = C32(c);
                }
            t = NewTex(S, S, key);
            t.SetPixels32(px);
            t.Apply(true);
            _uiArt[key] = t;
            return t;
        }

        // the soft shadow of a gliding seagull (wings out), for the beach
        static Texture2D _gullShadow;
        public static Texture2D GullShadow
        {
            get
            {
                if (_gullShadow != null) return _gullShadow;
                const int W = 128, Hh = 64;
                var px = new Color32[W * Hh];
                for (int y = 0; y < Hh; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / Hh * 2f - 1f;
                        // two long wings swept back a little at the tips, meeting at a small body
                        float au = Mathf.Abs(u);
                        float vc = 0.18f - 0.5f * au + 0.28f * au * au;
                        float h = 0.3f * Mathf.Pow(Mathf.Max(0f, 1f - au), 0.7f) + 0.02f;
                        float wing = Mathf.Abs(v - vc) - h;
                        float body = (new Vector2(u / 0.1f, (v + 0.05f) / 0.42f).magnitude - 1f) * 0.1f;
                        float d = Mathf.Min(wing, body);
                        float a = Mathf.Clamp01(0.5f - d * 40f) * Mathf.Clamp01((1f - au) * 8f);
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                _gullShadow = NewTex(W, Hh, "GullShadow");
                _gullShadow.SetPixels32(px);
                _gullShadow.Apply(true);
                return _gullShadow;
            }
        }
    }
}
