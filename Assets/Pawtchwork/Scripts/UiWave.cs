using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Slices a UI graphic (a RawImage or simple Image quad) into vertical strips and rolls a gentle wave through
    // them, so a single drawn picture such as the logo wobbles like jelly. A child laid over part of the picture
    // (the logo cat's blink patch) sets U0..U1 to the slice of the parent it covers, and moves exactly with it.
    [RequireComponent(typeof(Graphic))]
    public sealed class UiWave : BaseMeshEffect
    {
        public int Columns = 28;
        public float Amplitude = 6f;     // canvas units
        public float Speed = 2.4f;       // radians per second
        public float Waves = 1.35f;      // wavelengths across the whole picture
        public float U0 = 0f, U1 = 1f;   // the part of the full picture this graphic covers

        void Update()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount != 4) return;
            UIVertex bl = default, tl = default, tr = default, br = default;
            vh.PopulateUIVertex(ref bl, 0);
            vh.PopulateUIVertex(ref tl, 1);
            vh.PopulateUIVertex(ref tr, 2);
            vh.PopulateUIVertex(ref br, 3);
            vh.Clear();
            int n = Mathf.Max(2, Mathf.CeilToInt(Columns * Mathf.Max(0.05f, U1 - U0)));
            float t = Time.unscaledTime * Speed;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n;
                float off = Mathf.Sin(t - Mathf.Lerp(U0, U1, u) * Mathf.PI * 2f * Waves) * Amplitude;
                vh.AddVert(Mix(bl, br, u, off));
                vh.AddVert(Mix(tl, tr, u, off));
                if (i == 0) continue;
                int k = i * 2;
                vh.AddTriangle(k - 2, k - 1, k + 1);
                vh.AddTriangle(k - 2, k + 1, k);
            }
        }

        static UIVertex Mix(UIVertex a, UIVertex b, float u, float lift)
        {
            var v = a;
            v.position = Vector3.Lerp(a.position, b.position, u) + Vector3.up * lift;
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, u);
            return v;
        }
    }
}
