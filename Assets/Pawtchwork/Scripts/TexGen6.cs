using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    public static partial class TexGen
    {
        static readonly Dictionary<int, Texture2D> _fabrics = new Dictionary<int, Texture2D>();

        // the print of a map patch, in white (tinted by the patch colour underneath), already cut to the patch's
        // rounded face: every place has its own fabric, the same one its blanket is made of
        public static Texture2D PatchFabric(Place place, int w, int h, float radius)
        {
            int key = (int)place * 100000 + w * 100 + h;
            if (_fabrics.TryGetValue(key, out var cached) && cached != null) return cached;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x + 0.5f, v = y + 0.5f, a;
                    switch (place)
                    {
                        case Place.Beach:     // towel stripes, on the slant
                            a = Stripe((u + v) / 34f, 0.36f);
                            break;
                        case Place.Picnic:    // gingham: see-through stripes both ways, darker where they cross
                            a = 0.5f * Stripe(u / 30f, 0.44f) + 0.5f * Stripe(v / 30f, 0.44f);
                            break;
                        case Place.Bedroom:   // polka dots in staggered rows
                        {
                            float row = Mathf.Floor(v / 30f);
                            float cx = Mathf.Repeat(u + (row % 2f) * 17f, 34f) - 17f, cy = Mathf.Repeat(v, 30f) - 15f;
                            a = Mathf.Clamp01(6.5f - Mathf.Sqrt(cx * cx + cy * cy));
                            break;
                        }
                        case Place.Tatami:    // gentle waves (seigaiha-like rows of ripples)
                        {
                            float wv = v + 7f * Mathf.Sin(u / 40f * Mathf.PI * 2f);
                            a = Stripe(wv / 24f, 0.3f);
                            break;
                        }
                        case Place.Cabin:     // a knitted look: rows of little V stitches
                        {
                            float cu = Mathf.Repeat(u, 16f) - 8f, row = Mathf.Repeat(v, 18f);
                            float vline = Mathf.Abs(row - 4f - Mathf.Abs(cu) * 0.9f);
                            a = Mathf.Clamp01(2.4f - vline) * (Mathf.Abs(cu) < 7f ? 1f : 0f);
                            break;
                        }
                        case Place.Campfire:  // tartan: pairs of thin lines both ways over a soft wide band
                        {
                            float lx = Mathf.Min(Mathf.Abs(Mathf.Repeat(u, 46f) - 6f), Mathf.Abs(Mathf.Repeat(u, 46f) - 14f));
                            float ly = Mathf.Min(Mathf.Abs(Mathf.Repeat(v, 46f) - 6f), Mathf.Abs(Mathf.Repeat(v, 46f) - 14f));
                            a = Mathf.Max(Mathf.Clamp01(2.2f - lx), Mathf.Clamp01(2.2f - ly)) * 0.9f
                                + 0.35f * (Stripe(u / 46f + 0.6f, 0.3f) + Stripe(v / 46f + 0.6f, 0.3f)) * 0.5f;
                            break;
                        }
                        case Place.Cafe:      // tiles
                        {
                            bool on = (Mathf.FloorToInt(u / 27f) + Mathf.FloorToInt(v / 27f)) % 2 == 0;
                            a = on ? 0.85f : 0f;
                            break;
                        }
                        case Place.Balcony:   // snowfall: dots of two sizes
                        {
                            float dx = Mathf.Repeat(u + (Mathf.FloorToInt(v / 26f) % 2) * 17f, 34f) - 17f, dy = Mathf.Repeat(v, 26f) - 13f;
                            float big = Mathf.FloorToInt(v / 26f) % 2 == 0 ? 6.5f : 4f;
                            a = Mathf.Clamp01(big - Mathf.Sqrt(dx * dx + dy * dy));
                            break;
                        }
                        default:              // the den: chevron zigzags
                        {
                            float zz = v + Mathf.Abs(Mathf.Repeat(u, 40f) - 20f) * 0.9f;
                            a = Stripe(zz / 26f, 0.34f);
                            break;
                        }
                    }
                    // cut to the patch's rounded face
                    float d = RoundRectSdf(u - w * 0.5f, v - h * 0.5f, w * 0.5f, h * 0.5f, radius);
                    a = Mathf.Clamp01(a) * Mathf.Clamp01(0.5f - d);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            var t = NewTex(w, h, "Fabric_" + place, false, TextureWrapMode.Clamp);
            t.SetPixels32(px);
            t.Apply(false, true);
            _fabrics[key] = t;
            return t;
        }

        // a soft-edged stripe: 1 for the first `fill` of every repeat (t counts repeats), with a pixel-wide soft edge
        static float Stripe(float t, float fill)
        {
            float f = Mathf.Repeat(t, 1f);
            float d = f < fill ? Mathf.Min(f, fill - f) : -Mathf.Min(f - fill, 1f - f);
            return Mathf.Clamp01(0.5f + d * 30f);
        }
    }
}
