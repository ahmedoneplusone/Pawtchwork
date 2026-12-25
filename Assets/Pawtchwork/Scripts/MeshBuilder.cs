using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pawtchwork
{
    // Accumulates vertex-coloured primitives (rounded boxes, ellipsoids, lathes, tubes) into one mesh.
    public sealed class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>(1024);
        readonly List<Vector3> n = new List<Vector3>(1024);
        readonly List<Color> c = new List<Color>(1024);
        readonly List<Vector2> uv = new List<Vector2>(1024);
        readonly List<int> t = new List<int>(2048);
        public Matrix4x4 Xf = Matrix4x4.identity;

        public int Count => v.Count;

        public int Vert(Vector3 p, Vector3 nrm, Color col, Vector2 tex)
        {
            v.Add(Xf.MultiplyPoint3x4(p));
            n.Add(Xf.MultiplyVector(nrm).normalized);
            c.Add(col.linear);
            uv.Add(tex);
            return v.Count - 1;
        }

        public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }

        // adds a quad facing roughly along `outward` (world-space after Xf)
        public void Quad(int a, int b, int d, int e, Vector3 outward)
        {
            Vector3 nn = Vector3.Cross(v[b] - v[a], v[d] - v[a]);
            if (nn.sqrMagnitude < 1e-12f) nn = Vector3.Cross(v[d] - v[a], v[e] - v[a]);
            if (Vector3.Dot(nn, outward) >= 0f) { Tri(a, b, d); Tri(a, d, e); }
            else { Tri(a, d, b); Tri(a, e, d); }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public void Clear() { v.Clear(); n.Clear(); c.Clear(); uv.Clear(); t.Clear(); Xf = Matrix4x4.identity; }

        // ---------------------------------------------------------------- rounded box
        static List<float> AxisCoords(float h, float r, int k)
        {
            var list = new List<float>();
            r = Mathf.Min(r, h);
            for (int j = k; j >= 1; j--) list.Add(-h + r - r * Mathf.Tan(Mathf.PI * 0.25f * j / k));
            list.Add(-h + r);
            if (h - r > -h + r + 1e-4f) list.Add(h - r);
            for (int j = 1; j <= k; j++) list.Add(h - r + r * Mathf.Tan(Mathf.PI * 0.25f * j / k));
            return list;
        }

        public void RoundBox(Vector3 center, Vector3 size, float radius, Color col, int k = 3, System.Func<Vector3, Vector3, Color> paint = null)
        {
            Vector3 h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            var ax = AxisCoords(h.x, radius, k);
            var ay = AxisCoords(h.y, radius, k);
            var az = AxisCoords(h.z, radius, k);
            Vector3 inner = h - Vector3.one * radius;
            // 6 faces: axis index, sign
            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2;
                float sign = (face % 2 == 0) ? 1f : -1f;
                List<float> ua, va;
                if (axis == 0) { ua = ay; va = az; }
                else if (axis == 1) { ua = ax; va = az; }
                else { ua = ax; va = ay; }
                int nu = ua.Count, nv = va.Count;
                int baseIdx = v.Count;
                Vector3 outward = Vector3.zero;
                outward[axis] = sign;
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        Vector3 p;
                        if (axis == 0) p = new Vector3(sign * h.x, ua[i], va[j]);
                        else if (axis == 1) p = new Vector3(ua[i], sign * h.y, va[j]);
                        else p = new Vector3(ua[i], va[j], sign * h.z);
                        Vector3 q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 nrm = (p - q);
                        nrm = nrm.sqrMagnitude > 1e-10f ? nrm.normalized : outward;
                        Vector3 pos = q + nrm * radius;
                        Color cc = paint != null ? paint(pos, nrm) : col;
                        Vert(center + pos, nrm, cc, new Vector2((pos.x / size.x) + 0.5f, (pos.z / size.z) + 0.5f));
                    }
                for (int i = 0; i < nu - 1; i++)
                    for (int j = 0; j < nv - 1; j++)
                    {
                        int a = baseIdx + i * nv + j;
                        Quad(a, a + nv, a + nv + 1, a + 1, Xf.MultiplyVector(outward));
                    }
            }
        }

        // ---------------------------------------------------------------- ellipsoid
        public void Ellipsoid(Vector3 center, Vector3 radii, Color col, int lon = 18, int lat = 12, Quaternion? rotation = null,
            System.Func<Vector3, Vector3, Color> paint = null)
        {
            Quaternion rq = rotation ?? Quaternion.identity;
            int baseIdx = v.Count;
            for (int i = 0; i <= lat; i++)
            {
                float a = Mathf.PI * i / lat - Mathf.PI * 0.5f;
                float cy = Mathf.Sin(a), cr = Mathf.Cos(a);
                for (int j = 0; j <= lon; j++)
                {
                    float b = 2f * Mathf.PI * j / lon;
                    Vector3 unit = new Vector3(cr * Mathf.Cos(b), cy, cr * Mathf.Sin(b));
                    Vector3 p = Vector3.Scale(unit, radii);
                    Vector3 nrm = new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
                    Color cc = paint != null ? paint(p, nrm) : col;
                    Vert(center + rq * p, rq * nrm, cc, new Vector2((float)j / lon, (float)i / lat));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = baseIdx + i * (lon + 1) + j;
                    int b = a + lon + 1;
                    Vector3 mid = (v[a] + v[b + 1]) * 0.5f;
                    Vector3 ctr = Xf.MultiplyPoint3x4(center);
                    Quad(a, a + 1, b + 1, b, mid - ctr);
                }
        }

        // ---------------------------------------------------------------- lathe (profile: x = radius, y = height)
        public void Lathe(Vector3 center, Vector2[] profile, Color[] colors, int seg = 24, float startAngle = 0f, float sweep = 360f)
        {
            int np = profile.Length;
            int baseIdx = v.Count;
            for (int i = 0; i < np; i++)
            {
                Vector2 prev = profile[Mathf.Max(0, i - 1)], next = profile[Mathf.Min(np - 1, i + 1)];
                Vector2 tan = (next - prev);
                if (tan.sqrMagnitude < 1e-10f) tan = Vector2.up;
                tan.Normalize();
                Vector2 n2 = new Vector2(tan.y, -tan.x);
                Color col = colors[Mathf.Min(i, colors.Length - 1)];
                for (int j = 0; j <= seg; j++)
                {
                    float ang = (startAngle + sweep * j / seg) * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    Vector3 p = new Vector3(profile[i].x * cs, profile[i].y, profile[i].x * sn);
                    Vector3 nrm = new Vector3(n2.x * cs, n2.y, n2.x * sn);
                    Vert(center + p, nrm, col, new Vector2((float)j / seg, (float)i / (np - 1)));
                }
            }
            for (int i = 0; i < np - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = baseIdx + i * (seg + 1) + j;
                    int b = a + seg + 1;
                    Vector3 outward = (n[a] + n[b + 1]);
                    Quad(a, a + 1, b + 1, b, outward);
                }
        }

        // ---------------------------------------------------------------- tube along a polyline
        // A path drawn through a few hand-placed points bends in visible straight pieces. This runs a smooth curve
        // (Catmull-Rom, through every point) along it. Paths with a sharp corner are meant to be angular (frames,
        // poles) and are left alone; so are all paths on low-memory phones.
        public static IList<Vector3> SmoothPath(IList<Vector3> pts)
        {
            int np = pts.Count;
            if (np < 3 || Perf.Lite) return pts;
            for (int i = 1; i < np - 1; i++)
            {
                Vector3 a = pts[i] - pts[i - 1], b = pts[i + 1] - pts[i];
                if (a.sqrMagnitude < 1e-10f || b.sqrMagnitude < 1e-10f || Vector3.Angle(a, b) > 80f) return pts;
            }
            var res = new List<Vector3>(np * 5);
            for (int i = 0; i < np - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(np - 1, i + 2)];
                float bend = Mathf.Max(i > 0 ? Vector3.Angle(p1 - p0, p2 - p1) : 0f, i + 2 < np ? Vector3.Angle(p2 - p1, p3 - p2) : 0f);
                int sub = bend < 4f ? 1 : bend < 20f ? 3 : bend < 45f ? 5 : 7;      // more rings where it turns more
                for (int k = 0; k < sub; k++)
                {
                    float t = (float)k / sub, t2 = t * t, t3 = t2 * t;
                    res.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            res.Add(pts[np - 1]);
            return res;
        }

        public void Tube(IList<Vector3> pts, float r0, float r1, Color col, int sides = 8, bool roundEnds = true, System.Func<float, Color> paintAlong = null)
        {
            pts = SmoothPath(pts);
            int np = pts.Count;
            if (np < 2) return;
            Vector3 prevNormal = Vector3.zero;
            int baseIdx = v.Count;
            for (int i = 0; i < np; i++)
            {
                Vector3 tan = (pts[Mathf.Min(np - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                Vector3 nrm;
                if (i == 0)
                {
                    nrm = Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                }
                else
                {
                    nrm = (prevNormal - Vector3.Dot(prevNormal, tan) * tan).normalized;
                }
                prevNormal = nrm;
                Vector3 bin = Vector3.Cross(tan, nrm);
                float s = (float)i / (np - 1);
                float r = Mathf.Lerp(r0, r1, s);
                Color cc = paintAlong != null ? paintAlong(s) : col;
                for (int k = 0; k <= sides; k++)
                {
                    float a = 2f * Mathf.PI * k / sides;
                    Vector3 dir = nrm * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Vert(pts[i] + dir * r, dir, cc, new Vector2((float)k / sides, s));
                }
            }
            for (int i = 0; i < np - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = baseIdx + i * (sides + 1) + k;
                    int b = a + sides + 1;
                    Quad(a, a + 1, b + 1, b, n[a] + n[b + 1]);
                }
            if (roundEnds)
            {
                Color c0 = paintAlong != null ? paintAlong(0f) : col;
                Color c1 = paintAlong != null ? paintAlong(1f) : col;
                Ellipsoid(pts[0], Vector3.one * r0, c0, sides, Mathf.Max(4, sides / 2));
                Ellipsoid(pts[np - 1], Vector3.one * r1, c1, sides, Mathf.Max(4, sides / 2));
            }
        }

        // ---------------------------------------------------------------- flat shapes
        public void FlatQuad(Vector3 center, Vector2 size, Color col, Vector4 uvRect, Vector3 normal)
        {
            Vector3 right = Vector3.right, fwd = Vector3.forward;
            if (Mathf.Abs(normal.y) < 0.5f) { right = Vector3.Cross(Vector3.up, normal).normalized; fwd = Vector3.up; }
            Vector3 hx = right * size.x * 0.5f, hz = fwd * size.y * 0.5f;
            int a = Vert(center - hx - hz, normal, col, new Vector2(uvRect.x, uvRect.y));
            int b = Vert(center + hx - hz, normal, col, new Vector2(uvRect.z, uvRect.y));
            int d = Vert(center + hx + hz, normal, col, new Vector2(uvRect.z, uvRect.w));
            int e = Vert(center - hx + hz, normal, col, new Vector2(uvRect.x, uvRect.w));
            Quad(a, b, d, e, Xf.MultiplyVector(normal));
        }

        public void Disc(Vector3 center, float radius, Color inner, Color outer, int seg = 40)
        {
            int ci = Vert(center, Vector3.up, inner, new Vector2(0.5f, 0.5f));
            int first = v.Count;
            for (int j = 0; j <= seg; j++)
            {
                float a = 2f * Mathf.PI * j / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vert(center + d * radius, Vector3.up, outer, new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f));
            }
            for (int j = 0; j < seg; j++)
            {
                Vector3 nn = Vector3.Cross(v[first + j] - v[ci], v[first + j + 1] - v[ci]);
                if (Vector3.Dot(nn, Xf.MultiplyVector(Vector3.up)) >= 0f) Tri(ci, first + j, first + j + 1);
                else Tri(ci, first + j + 1, first + j);
            }
        }
    }
}
