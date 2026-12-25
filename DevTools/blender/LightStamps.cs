using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The light on the floor round the blanket, baked in Blender (Tools: blender/work/lights.py): greyscale "stamps"
    // of a floor under one light, 1 where all its light gets through and 0 where it is all blocked, with soft
    // Blender shadows (window bars, a curtain, leaves, a lattice and bamboo, a hearth, a ring of stones, a lantern's
    // posts, a tree). They are Resources/Light/<name>.bytes (PNG data) plus sizes.bytes (name and width in units).
    // The room puts them into its light mask: centred on a spot, turned, mirrored for the morning sun.
    public static class LightStamps
    {
        sealed class Stamp { public int W, H; public byte[] V; public float Size; }   // one byte a texel: a few MB at most

        public enum Mode
        {
            Max,        // m = max(m, level * stamp * falloff): a pool of light (a window, a fire, a lantern)
            Multiply,   // m = m * lerp(level, 1, stamp): shade over whatever light is there (a tree, a plant)
        }

        static readonly Dictionary<string, Stamp> _cache = new Dictionary<string, Stamp>();
        static Dictionary<string, float> _sizes;

        public static bool Has(string name) => Get(name) != null;

        static float SizeOf(string name)
        {
            if (_sizes == null)
            {
                _sizes = new Dictionary<string, float>();
                var t = Resources.Load<TextAsset>("Light/sizes");
                if (t != null)
                {
                    foreach (var line in t.text.Split('\n'))
                    {
                        var p = line.Trim().Split(' ');
                        if (p.Length == 2 && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
                            _sizes[p[0]] = v;
                    }
                    Resources.UnloadAsset(t);
                }
            }
            return _sizes.TryGetValue(name, out float s) ? s : 0f;
        }

        static Stamp Get(string name)
        {
            if (_cache.TryGetValue(name, out var s)) return s;
            s = null;
            float size = SizeOf(name);
            var ta = size > 0f ? Resources.Load<TextAsset>("Light/" + name) : null;
            if (ta != null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                if (ImageConversion.LoadImage(tex, ta.bytes, false))
                {
                    var px = tex.GetPixels32();
                    s = new Stamp { W = tex.width, H = tex.height, V = new byte[px.Length], Size = size };
                    for (int i = 0; i < px.Length; i++) s.V[i] = px[i].r;
                }
                Object.Destroy(tex);
                Resources.UnloadAsset(ta);
            }
            _cache[name] = s;
            return s;
        }

        // Put a stamp into the mask m (N x N over `world`). centre: where the stamp's middle lands; scale: x its baked
        // width; angle: degrees, turning it counter-clockwise seen from above; mirror: flip it left-right (the morning
        // sun comes from the other side). radius > 0 fades a pool of light out to that distance (Max mode only).
        public static bool Apply(float[] m, int N, Rect world, string name, Vector2 centre, float scale, float angle, bool mirror,
            Mode mode, float level, float radius = 0f)
        {
            var s = Get(name);
            if (s == null) return false;
            float size = s.Size * scale;
            float ca = Mathf.Cos(angle * Mathf.Deg2Rad), sa = Mathf.Sin(angle * Mathf.Deg2Rad);
            float ext = size * 0.7072f;
            if (radius > 0f) ext = Mathf.Min(ext, radius);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((centre.x - ext - world.x) / world.width * N), 0, N - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((centre.x + ext - world.x) / world.width * N), 0, N - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((centre.y - ext - world.y) / world.height * N), 0, N - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((centre.y + ext - world.y) / world.height * N), 0, N - 1);
            float inv = 1f / size, r2 = radius * radius;
            for (int z = z0; z <= z1; z++)
            {
                float wz = world.y + (z + 0.5f) / N * world.height - centre.y;
                for (int x = x0; x <= x1; x++)
                {
                    float wx = world.x + (x + 0.5f) / N * world.width - centre.x;
                    float lx = wx * ca + wz * sa, lz = -wx * sa + wz * ca;
                    if (mirror) lx = -lx;
                    float u = lx * inv + 0.5f, v = lz * inv + 0.5f;
                    if (u < 0f || v < 0f || u > 1f || v > 1f) continue;
                    float st = Sample(s, u, v);
                    int i = z * N + x;
                    if (mode == Mode.Multiply)
                    {
                        m[i] *= level + (1f - level) * st;
                        continue;
                    }
                    float f = 1f;
                    if (radius > 0f)
                    {
                        float d2 = wx * wx + wz * wz;
                        if (d2 >= r2) continue;
                        float t = 1f - Mathf.Sqrt(d2) / radius;
                        f = t * t * (3f - 2f * t);
                    }
                    float val = level * st * f;
                    if (val > m[i]) m[i] = val;
                }
            }
            return true;
        }

        static float Sample(Stamp s, float u, float v)
        {
            float fx = u * s.W - 0.5f, fy = v * s.H - 0.5f;
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            float tx = fx - ix, ty = fy - iy;
            int xa = Mathf.Clamp(ix, 0, s.W - 1), xb = Mathf.Clamp(ix + 1, 0, s.W - 1);
            int ya = Mathf.Clamp(iy, 0, s.H - 1), yb = Mathf.Clamp(iy + 1, 0, s.H - 1);
            float a = s.V[ya * s.W + xa], b = s.V[ya * s.W + xb], c = s.V[yb * s.W + xa], d = s.V[yb * s.W + xb];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) * (1f / 255f);
        }
    }
}
