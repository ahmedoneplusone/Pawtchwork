using UnityEngine;

namespace Pawtchwork
{
    // v2.2 house-rule marks (chapter 12): the little signs in the corner of a square, like the sun mark on a sunbeam.
    // A water drop on the wet beach towel, a spark by the campfire, a gust of wind on a picnic corner, a flame on the
    // warm squares by the cabin hearth. They carry their own colours and an ink line, so they read on any fabric.
    public static partial class TexGen
    {
        public static Texture2D RuleMark(string name)
        {
            string key = "rule_" + name;
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 128;
            var cv = new Canvas(S);
            Color ink = Palette.Ink, w = Color.white;
            switch (name)
            {
                case "drop":
                {
                    // a water drop, point up
                    System.Func<float, float, float> drop = (x, y) => Mathf.Min(Circle(x, y, 0f, -0.2f, 0.5f), TriAny(x, y, -0.43f, -0.02f, 0.43f, -0.02f, 0f, 0.84f));
                    cv.Draw(drop, H("#57B9EC"), ink, 0.08f);
                    cv.Draw((x, y) => Ellipse(x, y, -0.18f, -0.22f, 0.1f, 0.18f), Palette.WithAlpha(w, 0.9f), w, 0f);
                    break;
                }
                case "spark":
                {
                    cv.Glow((x, y) => Star(x, y, 0.55f, 0.3f, 4), H("#FF9C3A"), 0.35f, 0.6f);
                    cv.Draw((x, y) => Star(x, y, 0.88f, 0.3f, 4) - 0.02f, H("#FFC53D"), H("#C8462A"), 0.08f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0f, 0.14f), H("#FFF3C4"), H("#FFF3C4"), 0f);
                    break;
                }
                case "wind":
                {
                    // three gusts, each ending in a little curl
                    System.Func<float, float, float, float, float, float> gust = (x, y, y0, x1, r) =>
                    {
                        float line = SegDist(x, y, -0.78f, y0, x1, y0);
                        // the right half of a ring that starts where the line ends: the gust curls up and back
                        float ring = Mathf.Max(Mathf.Abs(Circle(x, y, x1, y0 + r, r)), (x1 - 0.02f) - x);
                        return Mathf.Min(line, ring);
                    };
                    System.Func<float, float, float> all = (x, y) => Mathf.Min(Mathf.Min(gust(x, y, 0.32f, 0.28f, 0.2f), gust(x, y, -0.04f, 0.5f, 0.22f)), gust(x, y, -0.4f, 0.12f, 0.16f));
                    cv.Draw((x, y) => all(x, y) - 0.11f, ink, ink, 0f);
                    cv.Draw((x, y) => all(x, y) - 0.06f, H("#E9F6FF"), H("#E9F6FF"), 0f);
                    break;
                }
                case "flame":
                {
                    System.Func<float, float, float, float, float> flame = (x, y, s, dy) =>
                    {
                        float fx = x / s, fy = (y - dy) / s;
                        return Mathf.Min(Circle(fx, fy, 0f, -0.24f, 0.5f), TriAny(fx, fy, -0.46f, -0.14f, 0.46f, -0.14f, 0.06f, 0.86f)) * s;
                    };
                    cv.Draw((x, y) => flame(x, y, 0.95f, 0f), H("#FF7A33"), ink, 0.08f);
                    cv.Draw((x, y) => flame(x, y, 0.52f, -0.24f), H("#FFD45E"), H("#FFD45E"), 0f);
                    break;
                }
                default:
                    return null;
            }
            return Finish(cv, S, key);
        }

        // the Cat Show rosette: a pleated ring in the prize colour (gold for best in show, blue, pink), a cream centre with
        // a paw print, and two ribbon tails with a V cut. "rosette" is the gold one.
        public static Texture2D Rosette(string name)
        {
            string key = "ui_" + name;
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            int tier = name.Length > 7 && int.TryParse(name.Substring(7), out int n) ? n : 3;
            Color main = tier >= 3 ? H("#FFC93C") : tier == 2 ? H("#6FB3FF") : H("#FF8FB1");
            Color dark = Color.Lerp(main, Palette.Ink, 0.3f), light = Color.Lerp(main, Color.white, 0.45f);
            const int S = 192;
            var cv = new Canvas(S);
            Color ink = Palette.Ink;
            System.Func<float, float, float, float> tail = (x, y, side) =>
            {
                // a strip hanging down and out from the centre, its end cut in a V
                float a = TriAny(x, y, side * 0.04f, 0.1f, side * 0.34f, 0.1f, side * 0.52f, -0.92f);
                float b = TriAny(x, y, side * 0.04f, 0.1f, side * 0.52f, -0.92f, side * 0.18f, -0.92f);
                float notch = TriAny(x, y, side * 0.18f, -0.93f, side * 0.52f, -0.93f, side * 0.33f, -0.72f);
                return Mathf.Max(Mathf.Min(a, b), -notch);
            };
            cv.Draw((x, y) => tail(x, y, -1f), dark, ink, 0.06f);
            cv.Draw((x, y) => tail(x, y, 1f), main, ink, 0.06f);
            System.Func<float, float, float> pleats = (x, y) =>
            {
                float yy = y - 0.18f;
                float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(yy, x);
                return r - (0.66f + 0.06f * Mathf.Cos(a * 14f));
            };
            cv.Draw(pleats, main, ink, 0.06f);
            cv.Draw((x, y) => Mathf.Abs(Circle(x, y, 0f, 0.18f, 0.5f)) - 0.035f, light, light, 0f, 0.9f);
            cv.Draw((x, y) => Circle(x, y, 0f, 0.18f, 0.4f), H("#FFF6E6"), ink, 0.05f);
            cv.Draw((x, y) => PawSdf((x) / 0.3f, (y - 0.16f) / 0.3f) * 0.3f, dark, dark, 0f);
            return Finish(cv, S, key);
        }
    }
}
