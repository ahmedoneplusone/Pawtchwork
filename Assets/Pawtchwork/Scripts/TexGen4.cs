using UnityEngine;

namespace Pawtchwork
{
    // v1.5: the little cat portraits follow each character's face (Cast.cs), and the stitched frame that marks a
    // toy's square.
    public static partial class TexGen
    {
        // a small front-facing portrait of one member of the cast, used in the Cat Album, the talking cat in tips, the
        // journey map and friend / grumpy bubbles. Normally the portrait rendered from the cat's own 3D head (hat and
        // all: Resources/Cut/face_N.png, baked by Tools/Faces); the drawing below is only the fallback. It is a
        // simplified drawing of the same face the 3D head wears: eye size and spacing, where the pupils rest, lids and
        // brows, mouth, teeth, tongue, ears and cheeks.
        public static Texture2D FaceOf(CatDef d) => d.own ? OwnLook.Face() : CatFace(d.coat);

        public static Texture2D CatFace(int coatIndex)
        {
            coatIndex = ((coatIndex % Palette.Coats.Length) + Palette.Coats.Length) % Palette.Coats.Length;
            if (_faces.TryGetValue(coatIndex, out var cached) && cached != null) return cached;
            var painted = Art.Tex("Cut/face_" + coatIndex);
            if (painted != null) { _faces[coatIndex] = painted; return painted; }
            const int S = 128;
            var coat = Palette.Coats[coatIndex];
            var who = Cast.Of(coatIndex);
            var cv = new Canvas(S);
            Color ink = Palette.Ink;
            Color fur = coat.baseC;
            float ck = Mathf.Lerp(1f, who.cheeks, 1.4f);
            float EarOf(float x, float y, int s)
            {
                float len = who.earLen * (who.earBentL && s < 0 ? 0.62f : 1f);
                float ex = x - s * 0.42f * who.earSpread, ey = y - 0.38f;
                if (who.earBentL && s < 0) ex += ey * 0.55f;
                return Mathf.Max(Mathf.Abs(ex) * 1.2f + ey * 0.62f / len - 0.16f, -ey - 0.32f);
            }
            float Head(float x, float y)
            {
                float h = Mathf.Sqrt(x * x / (0.42f * ck) + (y + 0.12f) * (y + 0.12f) / 0.3f) - 1f;
                h *= 0.55f;
                for (int s = -1; s <= 1; s += 2) h = Mathf.Min(h, EarOf(x, y, s));
                if (who.tuft) h = Mathf.Min(h, Mathf.Max(Mathf.Abs(x - 0.03f) * 1.5f + (y - 0.44f) * 0.55f - 0.1f, -(y - 0.44f) - 0.2f));
                return h;
            }
            cv.Draw(Head, fur, ink, 0.07f);
            // markings
            if (coat.pattern == Palette.Pattern.Calico || coat.pattern == Palette.Pattern.Patches)
            {
                cv.Draw((x, y) => Mathf.Max(Head(x, y), Circle(x, y, 0.32f, 0.12f, 0.3f)), coat.mark, ink, 0f);
                if (coat.mark2 != coat.mark) cv.Draw((x, y) => Mathf.Max(Head(x, y), Circle(x, y, -0.36f, 0.28f, 0.24f)), coat.mark2, ink, 0f);
            }
            if (coat.pattern == Palette.Pattern.Points) cv.Draw((x, y) => Mathf.Max(Head(x, y), Mathf.Sqrt(x * x / 0.2f + (y + 0.22f) * (y + 0.22f) / 0.14f) - 1f), coat.mark, ink, 0f);
            if (coat.pattern == Palette.Pattern.Mask) cv.Draw((x, y) => Mathf.Max(Head(x, y), 0.18f - y), coat.mark, ink, 0f);
            if (coat.pattern == Palette.Pattern.Tabby)
                for (int k = -1; k <= 1; k++) { float kx = k * 0.14f; cv.Draw((x, y) => Mathf.Max(Head(x, y), SegDist(x, y, kx, 0.18f, kx * 1.15f, 0.42f) - 0.045f), coat.mark, ink, 0f); }
            if (coat.pattern == Palette.Pattern.Tuxedo || coat.pattern == Palette.Pattern.Socks)
                cv.Draw((x, y) => Mathf.Max(Head(x, y), Mathf.Sqrt(x * x / 0.12f + (y + 0.42f) * (y + 0.42f) / 0.08f) - 1f), coat.belly, ink, 0f);

            // the features sit around (0, -0.14) and can be bunched in for a small face on a big head
            float fs = who.faceScale;
            Vector2 P(float x, float y) => new Vector2(x * fs, (y + 0.14f) * fs - 0.14f);
            bool whites = coat.sclera || who.whites;
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                // inner ear
                cv.Draw((x, y) => EarOf(x, y, side) + 0.07f, coat.darkFur ? Palette.Hex("#E8869A") : Palette.InnerEar, ink, 0f);
                // eye
                float sz = who.eyeSize * (side < 0 ? who.eyeLeft : 1f);
                Vector2 c = P(side * who.eyeGap * 1.9f, -0.05f + (who.eyeY - 0.03f) * 1.9f);
                float r = 0.15f * sz * fs, ry = r * who.eyeTall;
                Vector2 rest = (side < 0 ? who.restL : who.restR) * (r * 0.42f);
                float Eye(float x, float y) => (Mathf.Sqrt((x - c.x) * (x - c.x) / (r * r) + (y - c.y) * (y - c.y) / (ry * ry)) - 1f) * Mathf.Min(r, ry);
                cv.Draw(Eye, whites ? Color.white : coat.eye, ink, 0.05f * Mathf.Max(0.8f, fs));
                if (whites) cv.Draw((x, y) => Mathf.Max(Eye(x, y), Circle(x, y, c.x + rest.x, c.y + rest.y, r * 0.68f)), coat.eye, ink, 0f);
                float pr = r * 0.5f * who.pupil, sl = 1f - 0.6f * who.slit;
                cv.Draw((x, y) => Mathf.Max(Eye(x, y), Mathf.Sqrt((x - c.x - rest.x) * (x - c.x - rest.x) / (sl * sl) + (y - c.y - rest.y) * (y - c.y - rest.y)) - pr), ink, ink, 0f);
                cv.Draw((x, y) => Mathf.Max(Eye(x, y), Circle(x, y, c.x + rest.x - r * 0.27f, c.y + rest.y + r * 0.3f, r * 0.23f)), Color.white, ink, 0f);
                if (who.lid > 0.05f)
                {
                    // a heavy upper lid
                    float cut = c.y + ry - 2f * ry * who.lid * 0.9f;
                    cv.Draw((x, y) => Mathf.Max(Eye(x, y) - 0.02f, cut + who.lidTilt * side * (x - c.x) - y), fur, ink, 0f);
                    cv.Draw((x, y) => Mathf.Max(Eye(x, y) - 0.03f, Mathf.Abs(y - cut - who.lidTilt * side * (x - c.x)) - 0.022f), ink, ink, 0f);
                }
                if (who.brow > 0.05f)
                {
                    float bx0 = c.x - side * r * 0.9f, bx1 = c.x + side * r * 0.9f, by = c.y + ry + 0.09f * fs, sl2 = who.browSlope * r * 0.9f;
                    cv.Draw((x, y) => SegDist(x, y, bx0, by - sl2, bx1, by + sl2) - 0.032f * who.brow, ink, ink, 0f);
                }
            }
            // moustache / chin spot
            if (who.mark == FaceMark.Moustache)
                for (int s = -1; s <= 1; s += 2) { int side = s; Vector2 m = P(side * 0.12f, -0.3f); cv.Draw((x, y) => Mathf.Sqrt((x - m.x) * (x - m.x) / 0.016f + (y - m.y) * (y - m.y) / 0.004f) - 1f, coat.baseC, ink, 0f); }
            if (who.mark == FaceMark.ChinSpot) { Vector2 m = P(0.12f, -0.47f); cv.Draw((x, y) => Mathf.Max(Head(x, y), Circle(x, y, m.x, m.y, 0.11f)), coat.mark, ink, 0f); }
            // tongue, then nose and mouth
            Vector2 mo = P(0f, -0.33f);
            if (who.tongue > 0.3f) cv.Draw((x, y) => Mathf.Max(Circle(x, y, mo.x, mo.y - 0.07f * fs, 0.06f * fs), y - mo.y), Palette.Hex("#FF8FA6"), ink, 0.02f);
            Vector2 nz = P(0f, -0.22f);
            cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x - nz.x) * 1.3f + (y - nz.y) * 0.9f - 0.07f * fs, -(y - nz.y) - 0.06f * fs), coat.nose, ink, 0.03f);
            float lw = 0.024f * Mathf.Max(0.8f, fs);
            float Poly(float x, float y, params float[] p)
            {
                float d = 9f;
                for (int i = 0; i + 3 < p.Length; i += 2)
                    d = Mathf.Min(d, SegDist(x, y, mo.x + p[i] * fs, mo.y + p[i + 1] * fs, mo.x + p[i + 2] * fs, mo.y + p[i + 3] * fs));
                return d - lw;
            }
            switch (who.mouth)
            {
                case MouthStyle.Smirk: cv.Draw((x, y) => Poly(x, y, -0.1f, 0.02f, -0.03f, -0.04f, 0.04f, 0.02f, 0.14f, 0.07f), ink, ink, 0f); break;
                case MouthStyle.Frown: cv.Draw((x, y) => Poly(x, y, -0.11f, -0.06f, 0f, 0.01f, 0.11f, -0.06f), ink, ink, 0f); break;
                case MouthStyle.Tiny: cv.Draw((x, y) => Mathf.Abs(Circle(x, y, mo.x, mo.y - 0.03f * fs, 0.035f * fs)) - lw * 0.8f, ink, ink, 0f); break;
                case MouthStyle.Grin: cv.Draw((x, y) => Poly(x, y, -0.13f, 0.02f, -0.02f, -0.06f, 0.1f, -0.02f, 0.17f, 0.06f), ink, ink, 0f); break;
                case MouthStyle.Slack: cv.Draw((x, y) => Mathf.Sqrt((x - mo.x) * (x - mo.x) / (0.008f * fs * fs) + (y - mo.y + 0.03f * fs) * (y - mo.y + 0.03f * fs) / (0.0035f * fs * fs)) - 1f, Palette.Hex("#6B2130"), ink, 0.02f); break;
                default: cv.Draw((x, y) => Poly(x, y, -0.11f, 0.03f, -0.055f, -0.03f, 0f, 0.03f, 0.055f, -0.03f, 0.11f, 0.03f), ink, ink, 0f); break;
            }
            if (who.teeth == Teeth.Buck)
                for (int s = -1; s <= 1; s += 2) { int side = s; cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x - mo.x - side * 0.032f * fs) - 0.026f * fs, Mathf.Abs(y - mo.y + 0.045f * fs) - 0.04f * fs), Color.white, ink, 0.016f); }
            else if (who.teeth == Teeth.Snaggle)
                cv.Draw((x, y) => Mathf.Max(Mathf.Abs(x - mo.x + 0.07f * fs) * 1.6f + (mo.y - 0.01f * fs - y) * -0.5f - 0.035f * fs, y - mo.y + 0.005f), Color.white, ink, 0.016f);

            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = C32(cv.px[i]);
            var t = NewTex(S, S, "face_" + coatIndex);
            t.SetPixels32(px);
            t.Apply(true);
            _faces[coatIndex] = t;
            return t;
        }

        // the stitched, dashed square under a toy: this square is taken, but it is not the cat
        static Texture2D _dash;
        public static Texture2D DashFrame
        {
            get
            {
                if (_dash != null) return _dash;
                const int S = 128;
                var cv = new Canvas(S);
                float Ring(float x, float y)
                {
                    float qx = Mathf.Abs(x) - 0.66f, qy = Mathf.Abs(y) - 0.66f;
                    float box = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - 0.22f;
                    float ring = Mathf.Abs(box) - 0.045f;
                    // dashes run along each side
                    float along = Mathf.Abs(x) > Mathf.Abs(y) ? y : x;
                    float gap = Mathf.Abs(Mathf.Repeat(along * 2.4f + 0.5f, 1f) - 0.5f) - 0.3f;
                    return Mathf.Max(ring, gap * 0.4f);
                }
                cv.Draw(Ring, Palette.Hex("#FFF8EC"), Palette.WithAlpha(Palette.Ink, 0.55f), 0.035f, 0.95f);
                var px = new Color32[S * S];
                for (int i = 0; i < px.Length; i++) px[i] = C32(cv.px[i]);
                _dash = NewTex(S, S, "DashFrame");
                _dash.SetPixels32(px);
                _dash.Apply(true);
                return _dash;
            }
        }
    }
}
