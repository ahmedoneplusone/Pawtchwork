using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Sewing stitches for the fabric UI: a row of little thread dashes running round a rounded rectangle just inside
    // its edge (or along its top and bottom only, for ribbons). Built as one mesh that follows the rect at any size,
    // so every card, button and patch gets even stitches without a texture of its own.
    public sealed class Stitches : MaskableGraphic
    {
        public float Radius = 34f;          // corner radius of the shape the stitches follow (999 = a circle)
        public float Inset = 9f;            // how far in from the rect's edge the thread runs
        public float Dash = 13f, Gap = 8f, Width = 4.2f;
        public bool TopBottomOnly;          // ribbons: two straight seams

        static Texture2D _dash;
        // one thread dash: a soft capsule, a little thicker in the middle
        public static Texture2D DashTex
        {
            get
            {
                if (_dash != null) return _dash;
                const int W = 64, H = 16;
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = x + 0.5f, v = y + 0.5f;
                        float cx = Mathf.Clamp(u, 8f, 56f);
                        float r = 7.2f - 1.4f * Mathf.Abs(u - 32f) / 32f;
                        float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - 8f) * (v - 8f)) - r;
                        byte a = (byte)(Mathf.Clamp01(0.5f - d / 1.1f) * 255f);
                        px[y * W + x] = new Color32(255, 255, 255, a);
                    }
                _dash = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "StitchDash", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                _dash.SetPixels32(px);
                _dash.Apply(true, true);
                return _dash;
            }
        }

        public override Texture mainTexture => DashTex;

        public static Stitches Add(Transform parent, Color color, float radius, float inset, float scale = 1f, bool topBottom = false)
        {
            var go = new GameObject("Stitches", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var s = go.AddComponent<Stitches>();
            s.raycastTarget = false;
            s.color = color;
            s.Radius = radius; s.Inset = inset; s.TopBottomOnly = topBottom;
            s.Dash *= scale; s.Gap *= scale; s.Width *= scale;
            return s;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float hx = r.width * 0.5f - Inset, hy = r.height * 0.5f - Inset;
            if (hx <= 2f || hy <= 2f) return;
            Vector2 c = r.center;
            float period = Dash + Gap;
            if (TopBottomOnly)
            {
                float run = hx - Mathf.Max(0f, Radius - Inset);
                int n = Mathf.Max(1, Mathf.RoundToInt(2f * run / period));
                float step = 2f * run / n;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < n; i++)
                        AddDash(vh, c + new Vector2(-run + (i + 0.5f) * step, side * hy), Vector2.right);
                return;
            }
            float rad = Mathf.Clamp(Radius - Inset, 0f, Mathf.Min(hx, hy));
            float ax = hx - rad, ay = hy - rad, q = rad * Mathf.PI * 0.5f;
            float perim = 4f * ax + 4f * ay + 4f * q;
            int count = Mathf.Max(6, Mathf.RoundToInt(perim / period));
            float pstep = perim / count;
            for (int i = 0; i < count; i++)
            {
                PointAt((i + 0.5f) * pstep, ax, ay, rad, q, out Vector2 p, out Vector2 t);
                AddDash(vh, c + p, t);
            }
        }

        void AddDash(VertexHelper vh, Vector2 p, Vector2 t)
        {
            Vector2 n = new Vector2(-t.y, t.x);
            Vector2 a = t * (Dash * 0.5f), b = n * (Width * 0.5f);
            int i = vh.currentVertCount;
            var v = UIVertex.simpleVert;
            v.color = color;
            v.position = p - a - b; v.uv0 = new Vector4(0f, 0f); vh.AddVert(v);
            v.position = p + a - b; v.uv0 = new Vector4(1f, 0f); vh.AddVert(v);
            v.position = p + a + b; v.uv0 = new Vector4(1f, 1f); vh.AddVert(v);
            v.position = p - a + b; v.uv0 = new Vector4(0f, 1f); vh.AddVert(v);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }

        // a point and its direction along a rounded rectangle, measured clockwise from the middle of the top edge
        static void PointAt(float s, float ax, float ay, float r, float q, out Vector2 p, out Vector2 t)
        {
            float hx = ax + r, hy = ay + r, ir = 1f / Mathf.Max(r, 1e-4f);
            if (s < ax) { p = new Vector2(s, hy); t = Vector2.right; return; }
            s -= ax;
            if (s < q) { float a = s * ir; p = new Vector2(ax + r * Mathf.Sin(a), ay + r * Mathf.Cos(a)); t = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); return; }
            s -= q;
            if (s < 2f * ay) { p = new Vector2(hx, ay - s); t = Vector2.down; return; }
            s -= 2f * ay;
            if (s < q) { float a = s * ir; p = new Vector2(ax + r * Mathf.Cos(a), -ay - r * Mathf.Sin(a)); t = new Vector2(-Mathf.Sin(a), -Mathf.Cos(a)); return; }
            s -= q;
            if (s < 2f * ax) { p = new Vector2(ax - s, -hy); t = Vector2.left; return; }
            s -= 2f * ax;
            if (s < q) { float a = s * ir; p = new Vector2(-ax - r * Mathf.Sin(a), -ay - r * Mathf.Cos(a)); t = new Vector2(-Mathf.Cos(a), Mathf.Sin(a)); return; }
            s -= q;
            if (s < 2f * ay) { p = new Vector2(-hx, -ay + s); t = Vector2.up; return; }
            s -= 2f * ay;
            if (s < q) { float a = s * ir; p = new Vector2(-ax - r * Mathf.Cos(a), ay + r * Mathf.Sin(a)); t = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); return; }
            s -= q;
            p = new Vector2(-ax + s, hy); t = Vector2.right;
        }
    }
}
