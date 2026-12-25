using UnityEngine;

namespace Pawtchwork
{
    // v2.1 UI art: the birthday cake and party hat, Ramadan lanterns, a crescent and a star to hang up, snowflakes and
    // petals for the title's seasons, the wallpaper picture and a sunset (the wallpaper's time of day) and a soft glow.
    // The coloured ones carry their own colours (shown on white); the white ones are tinted like every other icon.
    public static partial class TexGen
    {
        static Texture2D MoreIcon(string name)
        {
            // the Memory Box art (TexGen9.cs)
            if (name == "box") return BoxIcon;
            if (name == "envelope") return Envelope;
            if (name.StartsWith("gift") && int.TryParse(name.Substring(4), out int gi)) return GiftIcon(gi);
            if (name.StartsWith("rosette")) return Rosette(name);       // the Cat Show (TexGen10.cs)
            string key = "icon_" + name;
            if (_uiArt.TryGetValue(key, out var t) && t != null) return t;
            const int S = 128;
            var cv = new Canvas(S);
            Color w = Color.white, ink = Palette.Ink;
            switch (name)
            {
                case "cake":
                {
                    Color plate = H("#FFF7EE"), sponge = H("#FF9EB8"), cream = H("#FFF4DF"), candle = H("#7FCDB0"), flame = H("#FFC23D");
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.74f, 0.8f, 0.07f, 0.07f), plate, ink, 0.075f);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.34f, 0.62f, 0.34f, 0.12f), sponge, ink, 0.075f);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.4f, 0.5f, 0.045f, 0.04f), H("#E8607F"), H("#E8607F"), 0f);
                    cv.Draw((x, y) =>
                    {
                        float top = RoundRectSdf(x, y, 0.64f, 0.1f, 0.1f);
                        float drips = Mathf.Min(Mathf.Min(Circle(x, y, -0.38f, -0.12f, 0.1f), Circle(x, y, 0.02f, -0.16f, 0.11f)), Circle(x, y, 0.4f, -0.1f, 0.09f));
                        return Mathf.Min(top, drips);
                    }, cream, ink, 0.05f);
                    cv.Draw((x, y) => RoundRectSdf(x, y - 0.3f, 0.07f, 0.2f, 0.04f), candle, ink, 0.05f);
                    cv.Draw((x, y) => Mathf.Min(Circle(x, y, 0f, 0.64f, 0.11f), TriSdf(x, y, -0.1f, 0.62f, 0.1f, 0.62f, 0f, 0.92f)), flame, ink, 0.04f);
                    break;
                }
                case "partyhat":
                {
                    Color a = H("#8DB8F2"), b = H("#FF8FB1"), pom = H("#FFC93C");
                    System.Func<float, float, float> cone = (x, y) => TriSdf(x, y, -0.5f, -0.66f, 0.5f, -0.66f, 0f, 0.6f) - 0.04f;
                    cv.Draw(cone, a, ink, 0.07f);
                    cv.Draw((x, y) => Mathf.Max(cone(x, y) + 0.03f, (Mathf.Abs(Mathf.Repeat(y * 2.2f + x * 0.9f + 0.25f, 1f) - 0.5f) - 0.2f) / 2.2f), b, b, 0f);
                    cv.Draw((x, y) => RoundRectSdf(x, y + 0.68f, 0.56f, 0.08f, 0.07f), H("#FFF4DF"), ink, 0.06f);
                    cv.Draw((x, y) => Circle(x, y, 0f, 0.66f, 0.17f), pom, ink, 0.06f);
                    break;
                }
                case "lantern": Lantern(cv, H("#F2B53A")); break;
                case "lanternTeal": Lantern(cv, H("#3DBFA8")); break;
                case "lanternPink": Lantern(cv, H("#F27BA0")); break;
                case "crescent":
                    cv.Draw((x, y) => Mathf.Max(Circle(x, y, -0.05f, 0.02f, 0.68f), -Circle(x, y, 0.27f, 0.16f, 0.56f)), H("#FFC93C"), ink, 0.07f);
                    cv.Draw((x, y) => Mathf.Max(Circle(x, y, -0.12f, 0.05f, 0.5f), -Circle(x, y, 0.2f, 0.2f, 0.56f)), H("#FFE27A"), H("#FFE27A"), 0f, 0.85f);
                    cv.Draw((x, y) => Star(x - 0.44f, y + 0.38f, 0.24f, 0.11f, 5) - 0.01f, H("#FFE27A"), ink, 0.05f);
                    break;
                case "starOrn":
                    cv.Draw((x, y) => Star(x, y + 0.05f, 0.84f, 0.44f, 5) - 0.05f, H("#FFC93C"), ink, 0.07f);
                    cv.Draw((x, y) => Star(x + 0.04f, y + 0.02f, 0.56f, 0.3f, 5) - 0.03f, H("#FFE27A"), H("#FFE27A"), 0f, 0.9f);
                    cv.Draw((x, y) => Circle(x, y, -0.18f, 0.26f, 0.08f), w, w, 0f, 0.9f);
                    break;
                case "snow":
                    cv.Draw((x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                        const float seg = Mathf.PI / 3f;
                        float af = Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f;
                        float px = r * Mathf.Cos(af), py = Mathf.Abs(r * Mathf.Sin(af));
                        float arm = SegDist(px, py, 0f, 0f, 0.8f, 0f) - 0.075f;
                        float twig = SegDist(px, py, 0.44f, 0f, 0.64f, 0.2f) - 0.06f;
                        float twig2 = SegDist(px, py, 0.2f, 0f, 0.32f, 0.13f) - 0.055f;
                        return Mathf.Min(arm, Mathf.Min(twig, twig2));
                    }, w, w, 0f);
                    break;
                case "petal":
                    cv.Draw((x, y) => Mathf.Max(Mathf.Max(Circle(x, y, -0.36f, -0.05f, 0.72f), Circle(x, y, 0.36f, -0.05f, 0.72f)), -Circle(x, y, 0f, 0.72f, 0.16f)), w, w, 0f);
                    break;
                case "image":
                    // a phone with a picture on it (Wallpapers): the case, a hill and a moon
                    cv.Draw((x, y) =>
                    {
                        float body = Mathf.Abs(RoundRectSdf(x, y, 0.44f, 0.72f, 0.16f)) - 0.08f;
                        float hill = Mathf.Max(Circle(x, y, -0.1f, -0.98f, 0.62f), RoundRectSdf(x, y + 0.3f, 0.36f, 0.4f, 0.08f));
                        float moon = Mathf.Max(Circle(x, y, 0.06f, 0.26f, 0.17f), -Circle(x, y, 0.15f, 0.32f, 0.14f));
                        return Mathf.Min(body, Mathf.Min(hill, moon));
                    }, w, w, 0f);
                    break;
                case "sunset":
                    cv.Draw((x, y) =>
                    {
                        float yy = y + 0.22f;
                        float disc = Mathf.Max(Circle(x, yy, 0f, 0f, 0.4f), -yy);
                        float horizon = Mathf.Max(Mathf.Abs(x) - 0.8f, Mathf.Abs(yy + 0.14f) - 0.075f);
                        float r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(yy, x);
                        float rays = Mathf.Max(Mathf.Max(Mathf.Abs(r - 0.67f) - 0.11f, (Mathf.Abs(Mathf.Repeat(a / (Mathf.PI / 4f) + 0.5f, 1f) - 0.5f) * r * 0.785f) - 0.065f), -(yy - 0.12f));
                        return Mathf.Min(Mathf.Min(disc, horizon), rays);
                    }, w, w, 0f);
                    break;
                case "camera":
                    // a little camera (the Nap Studio's photo): the body with a bump on top, a big lens and a flash
                    cv.Draw((x, y) =>
                    {
                        float body = Mathf.Min(RoundRectSdf(x, y + 0.08f, 0.8f, 0.52f, 0.16f), RoundRectSdf(x + 0.26f, y - 0.5f, 0.26f, 0.16f, 0.06f));
                        float lens = Circle(x, y, 0f, -0.08f, 0.37f), glass = Circle(x, y, 0f, -0.08f, 0.22f);
                        float flash = Circle(x, y, 0.54f, 0.26f, 0.085f);
                        return Mathf.Min(Mathf.Max(Mathf.Max(body, -lens), -flash), glass);
                    }, w, w, 0f);
                    break;
                case "palette":
                    // a painter's palette (the Nap Studio's scene): a round board, a thumb hole and three dabs of paint
                    cv.Draw((x, y) =>
                    {
                        float board = Circle(x, y * 1.16f, 0f, 0f, 0.84f);
                        float notch = Circle(x, y, 0.64f, -0.6f, 0.3f), thumb = Circle(x, y, 0.2f, -0.34f, 0.15f);
                        float dabs = Mathf.Min(Circle(x, y, -0.44f, 0.1f, 0.15f), Mathf.Min(Circle(x, y, -0.1f, 0.4f, 0.15f), Circle(x, y, 0.32f, 0.3f, 0.15f)));
                        return Mathf.Max(Mathf.Max(Mathf.Max(board, -notch), -thumb), -dabs);
                    }, w, w, 0f);
                    break;
                case "house":
                    // a little house (the cat home): a pointed roof with a chimney, the walls and a round-topped door
                    cv.Draw((x, y) =>
                    {
                        float roof = TriSdf(x, y, -0.9f, 0.1f, 0.9f, 0.1f, 0f, 0.86f) - 0.05f;
                        float walls = RoundRectSdf(x, y + 0.37f, 0.62f, 0.5f, 0.08f);
                        float chimney = RoundRectSdf(x - 0.48f, y - 0.6f, 0.1f, 0.22f, 0.03f);
                        float door = Mathf.Min(RoundRectSdf(x, y + 0.66f, 0.17f, 0.22f, 0.02f), Circle(x, y, 0f, -0.44f, 0.17f));
                        return Mathf.Max(Mathf.Min(Mathf.Min(roof, walls), chimney), -door);
                    }, w, w, 0f);
                    break;
                case "sofa":
                    // an armchair (Decorate): the back, the seat between two round arms, little legs
                    cv.Draw((x, y) =>
                    {
                        float back = RoundRectSdf(x, y - 0.2f, 0.56f, 0.34f, 0.16f);
                        float seat = RoundRectSdf(x, y + 0.27f, 0.6f, 0.17f, 0.08f);
                        float arms = Mathf.Min(RoundRectSdf(x + 0.7f, y + 0.08f, 0.17f, 0.36f, 0.14f), RoundRectSdf(x - 0.7f, y + 0.08f, 0.17f, 0.36f, 0.14f));
                        float legs = Mathf.Min(RoundRectSdf(x + 0.58f, y + 0.6f, 0.08f, 0.13f, 0.03f), RoundRectSdf(x - 0.58f, y + 0.6f, 0.08f, 0.13f, 0.03f));
                        float seam = Mathf.Max(Mathf.Abs(y + 0.09f) - 0.04f, Mathf.Abs(x) - 0.5f);
                        return Mathf.Max(Mathf.Min(Mathf.Min(back, seat), Mathf.Min(arms, legs)), -seam);
                    }, w, w, 0f);
                    break;
                case "glow":
                    cv.Glow((x, y) => Mathf.Sqrt(x * x + y * y) - 0.04f, w, 0.92f, 1f);
                    break;
                default:
                    return null;
            }
            return Finish(cv, S, key);
        }

        // a Ramadan lantern (fanous): a ring to hang it by, a pointed cap, a barrel of warm glass with a frame over it,
        // and a little finial underneath
        static void Lantern(Canvas cv, Color c)
        {
            Color dark = Color.Lerp(c, Palette.Ink, 0.38f), glass = H("#FFF0B8"), ink = Palette.Ink;
            System.Func<float, float, float> body = (x, y) =>
            {
                float yy = y + 0.02f;
                return Mathf.Max(Mathf.Abs(x) - (0.36f - 0.22f * yy * yy), Mathf.Abs(yy) - 0.5f);
            };
            cv.Draw((x, y) => Mathf.Abs(Circle(x, y, 0f, 0.86f, 0.08f)) - 0.03f, dark, ink, 0.035f);
            cv.Draw((x, y) => TriSdf(x, y, -0.36f, 0.5f, 0.36f, 0.5f, 0f, 0.76f) - 0.04f, c, ink, 0.06f);
            cv.Draw(body, glass, ink, 0.06f);
            cv.Glow((x, y) => Mathf.Max(body(x, y), -0.6f) + 0.18f, H("#FFC94A"), 0.3f, 0.55f);
            cv.Draw((x, y) =>
            {
                float bars = Mathf.Min(Mathf.Abs(x) - 0.035f, Mathf.Min(Mathf.Abs(Mathf.Abs(x) - 0.2f) - 0.028f, Mathf.Abs(y + 0.02f) - 0.04f));
                return Mathf.Max(bars, body(x, y));
            }, dark, dark, 0f);
            cv.Draw((x, y) => RoundRectSdf(x, y - 0.5f, 0.42f, 0.06f, 0.05f), c, ink, 0.06f);
            cv.Draw((x, y) => RoundRectSdf(x, y + 0.56f, 0.36f, 0.07f, 0.05f), c, ink, 0.06f);
            cv.Draw((x, y) => TriSdf(x, y, -0.16f, -0.62f, 0f, -0.86f, 0.16f, -0.62f) - 0.02f, c, ink, 0.05f);
        }
    }
}
