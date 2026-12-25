using UnityEngine;

namespace Pawtchwork
{
    // The Memory Box art: the twenty gifts the cats leave (Memories.Gifts, in that order), an envelope for the letters
    // and the box itself (a white glyph for buttons). Each gift is a little sticker in its own colours with a cocoa
    // outline, drawn from signed distances like the other UI art.
    public static partial class TexGen
    {
        // a triangle in any winding
        static float TriAny(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
            return area >= 0f ? TriSdf(px, py, ax, ay, bx, by, cx, cy) : TriSdf(px, py, ax, ay, cx, cy, bx, by);
        }

        // an ellipse (close enough to a distance for an antialiased edge)
        static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        public static Texture2D GiftIcon(int g)
        {
            string key = "gift_" + g;
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 160;
            var cv = new Canvas(S);
            Color ink = Palette.Ink, w = Color.white;
            const float ow = 0.065f;
            switch (g)
            {
                case 0: // daisy
                    cv.Draw((x, y) => SegDist(x, y, 0.04f, -0.2f, 0.2f, -0.86f) - 0.05f, H("#7CC46A"), ink, 0.05f);
                    cv.Draw((x, y) => Ellipse(x, y, 0.32f, -0.6f, 0.2f, 0.09f), H("#7CC46A"), ink, 0.05f);
                    cv.Draw((x, y) => { float yy = y - 0.14f; float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(yy, x); return (r - (0.44f + 0.15f * Mathf.Cos(a * 8f))) * 0.85f; }, w, ink, ow);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.14f, 0.19f), H("#FFC23D"), ink, 0.05f);
                    break;
                case 1: // odd sock
                {
                    System.Func<float, float, float> sock = (x, y) => Mathf.Min(RoundRectSdf(x + 0.12f, y - 0.2f, 0.25f, 0.5f, 0.16f), RoundRectSdf(x - 0.08f, y + 0.44f, 0.45f, 0.21f, 0.2f));
                    cv.Draw(sock, H("#FF9EB8"), ink, ow);
                    cv.Draw((x, y) => { float st = (Mathf.Abs(Mathf.Repeat(y * 3.2f, 1f) - 0.5f) - 0.2f) / 3.2f; if (y < 0f) st = 1f; return Mathf.Max(sock(x, y) + 0.02f, st); }, H("#FFF4DF"), H("#FFF4DF"), 0f);
                    cv.Draw((x, y) => Mathf.Max(sock(x, y) + 0.02f, Circle(x, y, 0.42f, -0.46f, 0.16f)), H("#8DB8F2"), H("#8DB8F2"), 0f);
                    cv.Draw((x, y) => RoundRectSdf(x + 0.12f, y - 0.68f, 0.28f, 0.09f, 0.06f), H("#8DB8F2"), ink, 0.05f);
                    break;
                }
                case 2: // seashell
                {
                    System.Func<float, float, float> fan = (x, y) =>
                    {
                        float yy = y + 0.52f; float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(x, yy);
                        return Mathf.Max(r - (1.04f - 0.06f * Mathf.Abs(Mathf.Sin(a * 7f))), (Mathf.Abs(a) - 0.95f) * r);
                    };
                    cv.Draw(fan, H("#FFCFB0"), ink, ow);
                    cv.Draw((x, y) =>
                    {
                        float yy = y + 0.52f; float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(x, yy);
                        float rib = Mathf.Abs(Mathf.Repeat(a / 0.27f + 0.5f, 1f) - 0.5f) * 0.27f * r - 0.024f;
                        return Mathf.Max(Mathf.Max(rib, fan(x, y) + 0.05f), 0.24f - r);
                    }, H("#EE9F80"), H("#EE9F80"), 0f);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.56f, 0.24f, 0.11f, 0.05f), H("#FFCFB0"), ink, 0.06f);
                    break;
                }
                case 3: // shiny button
                    cv.Draw((x, y) => Circle(x, y, 0f, 0f, 0.74f), H("#8DB8F2"), ink, ow);
                    cv.Draw((x, y) => Mathf.Abs(Circle(x, y, 0f, 0f, 0.56f)) - 0.035f, H("#6E9AE0"), H("#6E9AE0"), 0f);
                    cv.Draw((x, y) => Mathf.Min(Mathf.Min(Circle(x, y, -0.17f, 0.17f, 0.09f), Circle(x, y, 0.17f, 0.17f, 0.09f)), Mathf.Min(Circle(x, y, -0.17f, -0.17f, 0.09f), Circle(x, y, 0.17f, -0.17f, 0.09f))), H("#3F5E9E"), ink, 0.03f);
                    cv.Draw((x, y) => Ellipse(x, y, -0.32f, 0.38f, 0.12f, 0.08f), w, w, 0f, 0.85f);
                    break;
                case 4: // hair ribbon: a bow
                {
                    System.Func<float, float, float> bow = (x, y) =>
                    {
                        float l = TriAny(x, y, 0f, 0.05f, -0.82f, 0.48f, -0.82f, -0.38f) - 0.09f;
                        float r = TriAny(x, y, 0f, 0.05f, 0.82f, -0.38f, 0.82f, 0.48f) - 0.09f;
                        float tails = Mathf.Min(SegDist(x, y, 0f, 0f, -0.34f, -0.78f), SegDist(x, y, 0f, 0f, 0.3f, -0.8f)) - 0.1f;
                        return Mathf.Min(Mathf.Min(l, r), tails);
                    };
                    cv.Draw(bow, H("#FF7AA2"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(bow(x, y) + 0.05f, Mathf.Min(Circle(x, y, -0.5f, 0.1f, 0.12f), Circle(x, y, 0.5f, 0.1f, 0.12f))), H("#FFB3C9"), H("#FFB3C9"), 0f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.05f, 0.17f), H("#E8507F"), ink, 0.05f);
                    break;
                }
                case 5: // four-leaf clover
                {
                    cv.Draw((x, y) => SegDist(x, y, 0.06f, -0.1f, 0.32f, -0.88f) - 0.055f, H("#5FAE5A"), ink, 0.05f);
                    System.Func<float, float, float> leaves = (x, y) =>
                    {
                        float d = 9f;
                        for (int k = 0; k < 4; k++)
                        {
                            float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                            float c = Mathf.Cos(a), s = Mathf.Sin(a);
                            // a heart pointing at the middle
                            float u = x * c + y * s, v = -x * s + y * c;
                            d = Mathf.Min(d, HeartSdf(v * 2.6f, (u - 0.36f) * 2.6f) / 2.6f);
                        }
                        return d;
                    };
                    cv.Draw((x, y) => leaves(x, y + 0.02f) - 0.03f, H("#79C96A"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(leaves(x, y + 0.02f) + 0.06f, Mathf.Min(Mathf.Abs(x) - 0.02f, Mathf.Abs(y + 0.02f) - 0.02f)), H("#5FAE5A"), H("#5FAE5A"), 0f);
                    break;
                }
                case 6: // pinecone
                {
                    System.Func<float, float, float> body = (x, y) => Ellipse(x, y, 0f, -0.06f, 0.5f, 0.76f);
                    cv.Draw((x, y) => RoundRectSdf(x, y - 0.78f, 0.06f, 0.12f, 0.03f), H("#7A4A2A"), ink, 0.04f);
                    cv.Draw(body, H("#B8783F"), ink, ow);
                    cv.Draw((x, y) =>
                    {
                        float yy = y + 0.06f;
                        float u = x / 0.25f + yy / 0.22f, v = -x / 0.25f + yy / 0.22f;
                        float line = Mathf.Min(Mathf.Abs(Mathf.Repeat(u, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(v, 1f) - 0.5f)) * 0.17f;
                        return Mathf.Max(body(x, y) + 0.05f, -(line - 0.075f));
                    }, H("#7A4A2A"), H("#7A4A2A"), 0f, 0.9f);
                    break;
                }
                case 7: // pillow feather
                {
                    const float c = 0.5655f, s = 0.8247f;     // along (0.95, 1.4)
                    System.Func<float, float, float> vane = (x, y) => { float u = x * c + y * s, v = -x * s + y * c; return Ellipse(u, v, 0.1f, 0f, 0.72f, 0.27f); };
                    cv.Draw(vane, H("#F8F4FF"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(vane(x, y) + 0.04f, Mathf.Abs(Mathf.Repeat((x * c + y * s) * 5f, 1f) - 0.5f) * 0.2f - 0.012f), H("#DCD3EE"), H("#DCD3EE"), 0f);
                    cv.Draw((x, y) => SegDist(x, y, -0.5f, -0.74f, 0.42f, 0.62f) - 0.035f, H("#C9B39A"), ink, 0.03f);
                    break;
                }
                case 8: // paper crane
                {
                    Color back = H("#F27BA0"), front = H("#FFB3C9");
                    cv.Draw((x, y) => TriAny(x, y, 0.02f, -0.12f, 0.38f, -0.12f, 0.48f, 0.6f) - 0.02f, back, ink, 0.05f);
                    System.Func<float, float, float> crane = (x, y) => Mathf.Min(Mathf.Min(
                        TriAny(x, y, -0.58f, -0.14f, 0.58f, -0.14f, 0.04f, -0.52f),
                        TriAny(x, y, -0.18f, -0.14f, 0.24f, -0.14f, -0.22f, 0.78f)), Mathf.Min(
                        TriAny(x, y, -0.58f, -0.14f, -0.32f, -0.14f, -0.86f, 0.36f),
                        TriAny(x, y, 0.32f, -0.14f, 0.58f, -0.14f, 0.88f, 0.42f))) - 0.02f;
                    cv.Draw(crane, front, ink, 0.05f);
                    cv.Draw((x, y) => TriAny(x, y, -0.86f, 0.36f, -0.72f, 0.3f, -0.96f, 0.22f), back, ink, 0.03f);
                    cv.Draw((x, y) => Mathf.Max(crane(x, y) + 0.03f, SegDist(x, y, -0.18f, -0.14f, 0.04f, -0.5f) - 0.012f), back, back, 0f);
                    break;
                }
                case 9: // sea glass
                {
                    System.Func<float, float, float> blob = (x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x); return r - (0.56f + 0.08f * Mathf.Sin(a * 3f + 0.4f) + 0.05f * Mathf.Cos(a * 5f)); };
                    cv.Draw(blob, H("#86DDBF"), ink, ow);
                    cv.Draw((x, y) => blob(x * 1.25f + 0.1f, y * 1.25f - 0.08f) / 1.25f, H("#B6F0DA"), H("#B6F0DA"), 0f, 0.8f);
                    cv.Draw((x, y) => Ellipse(x, y, -0.2f, 0.26f, 0.14f, 0.07f), w, w, 0f, 0.9f);
                    break;
                }
                case 10: // star sticker
                    cv.Draw((x, y) => Star(x, y + 0.04f, 0.86f, 0.46f, 5) - 0.08f, w, ink, 0.05f);
                    cv.Draw((x, y) => Star(x, y + 0.04f, 0.7f, 0.36f, 5) - 0.04f, H("#FFC93C"), H("#FFC93C"), 0f);
                    cv.Draw((x, y) => Star(x + 0.04f, y + 0.02f, 0.48f, 0.26f, 5) - 0.03f, H("#FFE27A"), H("#FFE27A"), 0f, 0.9f);
                    break;
                case 11: // mitten
                {
                    System.Func<float, float, float> mit = (x, y) => Mathf.Min(RoundRectSdf(x + 0.06f, y - 0.14f, 0.36f, 0.46f, 0.32f), SegDist(x, y, 0.24f, -0.1f, 0.56f, 0.22f) - 0.15f);
                    cv.Draw(mit, H("#E8605F"), ink, ow);
                    cv.Draw((x, y) => HeartSdf((x + 0.06f) * 4.2f, (y - 0.18f) * 4.2f) / 4.2f, H("#FFF4DF"), H("#FFF4DF"), 0f);
                    cv.Draw((x, y) => RoundRectSdf(x + 0.06f, y + 0.5f, 0.42f, 0.17f, 0.09f), H("#FFF4DF"), ink, 0.05f);
                    break;
                }
                case 12: // acorn
                    cv.Draw((x, y) => RoundRectSdf(x + 0.02f, y - 0.6f, 0.055f, 0.13f, 0.03f), H("#7A4A2A"), ink, 0.04f);
                    cv.Draw((x, y) => Mathf.Min(Ellipse(x, y, 0f, -0.2f, 0.44f, 0.56f), TriAny(x, y, -0.2f, -0.6f, 0.2f, -0.6f, 0f, -0.84f) - 0.03f), H("#D49A5C"), ink, ow);
                    cv.Draw((x, y) => Ellipse(x, y, -0.16f, -0.22f, 0.07f, 0.18f), H("#E8B87F"), H("#E8B87F"), 0f, 0.9f);
                    cv.Draw((x, y) => RoundRectSdf(x, y - 0.28f, 0.52f, 0.2f, 0.18f), H("#8A5A33"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(RoundRectSdf(x, y - 0.28f, 0.47f, 0.15f, 0.14f), Mathf.Min(Mathf.Abs(Mathf.Repeat((x + y) * 5f, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat((x - y) * 5f, 1f) - 0.5f)) * 0.2f - 0.012f), H("#6B4224"), H("#6B4224"), 0f);
                    break;
                case 13: // toasted marshmallow on a stick
                {
                    const float c = 0.7071f;
                    cv.Draw((x, y) => SegDist(x, y, -0.8f, -0.8f, 0.12f, 0.12f) - 0.05f, H("#9A6A42"), ink, 0.04f);
                    System.Func<float, float, float> mm = (x, y) => { float u = (x - 0.26f) * c + (y - 0.26f) * c, v = -(x - 0.26f) * c + (y - 0.26f) * c; return RoundRectSdf(u, v, 0.34f, 0.28f, 0.16f); };
                    cv.Draw(mm, H("#E9B272"), ink, ow);
                    cv.Draw((x, y) => mm(x, y) + 0.1f, H("#FFF1DA"), H("#FFF1DA"), 0f);
                    cv.Draw((x, y) => Mathf.Max(mm(x, y) + 0.02f, -Ellipse(x, y, 0.2f, 0.2f, 0.42f, 0.42f)), H("#C98B4E"), H("#C98B4E"), 0f, 0.8f);
                    break;
                }
                case 14: // dandelion clock
                    cv.Draw((x, y) => SegDist(x, y, 0f, -0.22f, 0.06f, -0.9f) - 0.045f, H("#7CC46A"), ink, 0.04f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.2f, 0.62f), H("#F4F1FF"), ink, 0.05f, 0.9f);
                    cv.Draw((x, y) =>
                    {
                        float yy = y - 0.2f; float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(yy, x);
                        float spoke = Mathf.Abs(Mathf.Repeat(a / 0.35f + 0.5f, 1f) - 0.5f) * 0.35f * r - 0.012f;
                        return Mathf.Max(spoke, r - 0.5f);
                    }, H("#C9C2DD"), H("#C9C2DD"), 0f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.2f, 0.09f), H("#C9B48A"), ink, 0.03f);
                    break;
                case 15: // tiny teacup
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.56f, 0.78f, 0.08f, 0.08f), H("#FFB3C7"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(Circle(x, y, 0.56f, -0.08f, 0.18f)) - 0.055f, -(x - 0.5f)), H("#FFB3C7"), ink, 0.05f);
                    cv.Draw((x, y) => Mathf.Min(Mathf.Max(Circle(x, y + 0.02f, 0f, 0.14f, 0.6f), y - 0.14f), RoundRectSdf(x, y - 0.12f, 0.62f, 0.06f, 0.05f)), H("#FFFFFF"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(Circle(x, y + 0.02f, 0f, 0.14f, 0.52f), Mathf.Abs(y + 0.16f) - 0.06f), H("#FF8FB1"), H("#FF8FB1"), 0f);
                    cv.Draw((x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(x + 0.14f - 0.07f * Mathf.Sin(y * 10f)) - 0.035f, Mathf.Abs(y - 0.5f) - 0.2f), Mathf.Max(Mathf.Abs(x - 0.14f - 0.07f * Mathf.Sin(y * 10f + 1.5f)) - 0.035f, Mathf.Abs(y - 0.52f) - 0.18f)), H("#E3DDF2"), H("#E3DDF2"), 0f, 0.9f);
                    break;
                case 16: // wool pompom
                {
                    System.Func<float, float, float> ball = (x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x); return r - (0.64f + 0.045f * Mathf.Sin(a * 17f) * Mathf.Cos(a * 7f)); };
                    cv.Draw(ball, H("#B79CF0"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(ball(x, y) + 0.06f, Mathf.Min(Mathf.Abs(Circle(x, y, 0.36f, 0.3f, 0.5f)) - 0.025f, Mathf.Abs(Circle(x, y, -0.4f, -0.3f, 0.55f)) - 0.025f)), H("#D6C5FA"), H("#D6C5FA"), 0f);
                    break;
                }
                case 17: // strawberry
                {
                    System.Func<float, float, float> berry = (x, y) => HeartSdf(x * 1.16f, (y + 0.02f) * 1.16f) / 1.16f;
                    cv.Draw(berry, H("#F0505E"), ink, ow);
                    cv.Draw((x, y) =>
                    {
                        float u = Mathf.Repeat(x / 0.2f + (Mathf.Floor(y / 0.2f) % 2f) * 0.5f, 1f) - 0.5f, v = Mathf.Repeat(y / 0.2f, 1f) - 0.5f;
                        return Mathf.Max(Ellipse(u * 0.2f, v * 0.2f, 0f, 0f, 0.022f, 0.032f), berry(x, y) + 0.08f);
                    }, H("#FFE27A"), H("#FFE27A"), 0f);
                    cv.Draw((x, y) =>
                    {
                        float yy = y - 0.5f; float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(yy, x);
                        return Mathf.Max(r - (0.18f + 0.16f * Mathf.Abs(Mathf.Cos(a * 2.5f))), yy - 0.06f);
                    }, H("#6BBF59"), ink, 0.05f);
                    cv.Draw((x, y) => RoundRectSdf(x, y - 0.66f, 0.05f, 0.12f, 0.03f), H("#5FAE5A"), ink, 0.04f);
                    break;
                }
                case 18: // smooth pebble
                    cv.Draw((x, y) => Ellipse(x, y, 0f, -0.04f, 0.72f, 0.48f), H("#A9B4C2"), ink, ow);
                    cv.Draw((x, y) =>
                    {
                        float u = Mathf.Repeat(x * 3.1f + 0.3f, 1f) - 0.5f, v = Mathf.Repeat(y * 2.7f + x * 0.9f, 1f) - 0.5f;
                        return Mathf.Max(Circle(u, v, 0f, 0f, 0.07f) / 3f, Ellipse(x, y, 0f, -0.04f, 0.64f, 0.4f));
                    }, H("#8995A6"), H("#8995A6"), 0f);
                    cv.Draw((x, y) => Ellipse(x, y, -0.26f, 0.16f, 0.22f, 0.08f), H("#D5DCE6"), H("#D5DCE6"), 0f, 0.9f);
                    break;
                default: // 19 marble
                    cv.Draw((x, y) => Circle(x, y, 0f, 0f, 0.66f), H("#7FD6C2"), ink, ow);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(y - 0.24f * Mathf.Sin(x * 4.2f)) - 0.1f, Circle(x, y, 0f, 0f, 0.6f)), H("#FF8FB1"), H("#FF8FB1"), 0f);
                    cv.Draw((x, y) => Mathf.Max(Mathf.Abs(y + 0.3f - 0.15f * Mathf.Sin(x * 3.6f + 1f)) - 0.05f, Circle(x, y, 0f, 0f, 0.6f)), H("#FFC93C"), H("#FFC93C"), 0f);
                    cv.Draw((x, y) => Ellipse(x, y, -0.24f, 0.3f, 0.16f, 0.1f), w, w, 0f, 0.9f);
                    break;
            }
            var tex = Finish(cv, S, key);
            return tex;
        }

        // a sealed letter: a cream envelope, its flap and a heart seal (coloured)
        public static Texture2D Envelope
        {
            get
            {
                const string key = "envelope";
                if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
                const int S = 160;
                var cv = new Canvas(S);
                Color ink = Palette.Ink;
                System.Func<float, float, float> body = (x, y) => RoundRectSdf(x, y, 0.86f, 0.58f, 0.1f);
                cv.Draw(body, H("#FFF6EA"), ink, 0.06f);
                cv.Draw((x, y) => Mathf.Max(body(x, y) + 0.02f, Mathf.Min(SegDist(x, y, -0.86f, -0.58f, -0.2f, 0.02f), SegDist(x, y, 0.86f, -0.58f, 0.2f, 0.02f)) - 0.025f), H("#E9D7BE"), H("#E9D7BE"), 0f);
                cv.Draw((x, y) => Mathf.Max(TriAny(x, y, -0.86f, 0.58f, 0.86f, 0.58f, 0f, -0.1f), body(x, y)), H("#FFE9D2"), ink, 0.05f);
                cv.Draw((x, y) => HeartSdf(x * 4.4f, (y + 0.08f) * 4.4f) / 4.4f, H("#F27BA0"), ink, 0.035f);
                return Finish(cv, S, key);
            }
        }

        // the Memory Box glyph for buttons (white, tinted like the other icons): a gift box with a bow
        public static Texture2D BoxIcon
        {
            get
            {
                const string key = "icon_box";
                if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
                const int S = 128;
                var cv = new Canvas(S);
                Color w = Color.white;
                cv.Draw((x, y) =>
                {
                    float body = RoundRectSdf(x, y + 0.32f, 0.58f, 0.36f, 0.08f);      // y -0.68..0.04
                    float lid = RoundRectSdf(x, y - 0.2f, 0.7f, 0.12f, 0.06f);         // y 0.08..0.32, a gap under it
                    float loops = Mathf.Min(TriAny(x, y, 0f, 0.36f, -0.5f, 0.78f, -0.12f, 0.82f), TriAny(x, y, 0f, 0.36f, 0.12f, 0.82f, 0.5f, 0.78f)) - 0.07f;
                    float d = Mathf.Min(Mathf.Min(body, lid), loops);
                    // the ribbon down the middle: a thin line either side of it
                    if (y < 0.33f) d = Mathf.Max(d, -(Mathf.Abs(Mathf.Abs(x) - 0.12f) - 0.025f));
                    return d;
                }, w, w, 0f);
                return Finish(cv, S, key);
            }
        }
    }
}
