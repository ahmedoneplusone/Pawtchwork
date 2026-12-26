using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pawtchwork
{
    // Signed-distance helpers and a naive Surface Nets mesher used for every soft, squishy shape in the game.
    public static class Sdf
    {
        public static float RoundBox(Vector3 p, Vector3 half, float r)
        {
            float qx = Mathf.Abs(p.x) - half.x + r;
            float qy = Mathf.Abs(p.y) - half.y + r;
            float qz = Mathf.Abs(p.z) - half.z + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f), oz = Mathf.Max(qz, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy + oz * oz) + Mathf.Min(Mathf.Max(qx, Mathf.Max(qy, qz)), 0f) - r;
        }

        public static float Sphere(Vector3 p, float r) => p.magnitude - r;

        public static float Ellipsoid(Vector3 p, Vector3 r)
        {
            float k0 = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z).magnitude;
            float k1 = new Vector3(p.x / (r.x * r.x), p.y / (r.y * r.y), p.z / (r.z * r.z)).magnitude;
            if (k1 < 1e-6f) return -Mathf.Min(r.x, Mathf.Min(r.y, r.z));
            return k0 * (k0 - 1f) / k1;
        }

        public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float r)
        {
            Vector3 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Mathf.Max(1e-6f, Vector3.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        // tapered capsule (approximate distance, fine for meshing)
        public static float Taper(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Mathf.Max(1e-6f, Vector3.Dot(ba, ba)));
            return (pa - ba * h).magnitude - Mathf.Lerp(ra, rb, h);
        }

        public static float SMin(float a, float b, float k)
        {
            if (k <= 0f) return Mathf.Min(a, b);
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        public static float SMax(float a, float b, float k) => -SMin(-a, -b, k);

        // --- cheap deterministic value noise
        static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 1274126177 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xffff) / 65535f;
            }
        }

        public static float Noise(Vector3 p, int seed)
        {
            int x0 = Mathf.FloorToInt(p.x), y0 = Mathf.FloorToInt(p.y), z0 = Mathf.FloorToInt(p.z);
            float fx = p.x - x0, fy = p.y - y0, fz = p.z - z0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float c000 = Hash(x0, y0, z0, seed), c100 = Hash(x0 + 1, y0, z0, seed);
            float c010 = Hash(x0, y0 + 1, z0, seed), c110 = Hash(x0 + 1, y0 + 1, z0, seed);
            float c001 = Hash(x0, y0, z0 + 1, seed), c101 = Hash(x0 + 1, y0, z0 + 1, seed);
            float c011 = Hash(x0, y0 + 1, z0 + 1, seed), c111 = Hash(x0 + 1, y0 + 1, z0 + 1, seed);
            float x00 = Mathf.Lerp(c000, c100, fx), x10 = Mathf.Lerp(c010, c110, fx);
            float x01 = Mathf.Lerp(c001, c101, fx), x11 = Mathf.Lerp(c011, c111, fx);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, fy), Mathf.Lerp(x01, x11, fy), fz);
        }

        public static float Fbm(Vector3 p, int seed)
        {
            return Noise(p, seed) * 0.65f + Noise(p * 2.1f + new Vector3(5.2f, 1.3f, 7.7f), seed + 7) * 0.35f;
        }
    }

    public static class SdfMesher
    {
        public delegate float Field(Vector3 p);
        public delegate Color Paint(Vector3 p, Vector3 n);
        public delegate void Attr(Vector3 p, Vector3 n, out Vector2 uv0, out Vector4 uv1);

        static readonly int[,] Edges =
        {
            { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 },
            { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 },
            { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 },
        };

        public static Mesh Build(Field f, Bounds bounds, float step, Paint paint, string name, Attr attr = null)
        {
            Vector3 min = bounds.min - Vector3.one * (step * 2f);
            Vector3 size = bounds.size + Vector3.one * (step * 4f);
            int nx = Mathf.CeilToInt(size.x / step) + 1;
            int ny = Mathf.CeilToInt(size.y / step) + 1;
            int nz = Mathf.CeilToInt(size.z / step) + 1;
            int sxy = nx * ny;
            var field = new float[nx * ny * nz];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        field[x + y * nx + z * sxy] = f(min + new Vector3(x * step, y * step, z * step));

            int cx = nx - 1, cy = ny - 1, cz = nz - 1;
            var cellVert = new int[cx * cy * cz];
            for (int i = 0; i < cellVert.Length; i++) cellVert[i] = -1;
            var verts = new List<Vector3>(4096);
            var corner = new float[8];
            var cornerPos = new Vector3[8];

            for (int z = 0; z < cz; z++)
                for (int y = 0; y < cy; y++)
                    for (int x = 0; x < cx; x++)
                    {
                        int mask = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            int dx = c & 1, dy = (c >> 1) & 1, dz = (c >> 2) & 1;
                            float v = field[(x + dx) + (y + dy) * nx + (z + dz) * sxy];
                            corner[c] = v;
                            cornerPos[c] = new Vector3(x + dx, y + dy, z + dz);
                            if (v < 0f) mask |= 1 << c;
                        }
                        if (mask == 0 || mask == 255) continue;
                        Vector3 acc = Vector3.zero;
                        int cnt = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int a = Edges[e, 0], b = Edges[e, 1];
                            bool ia = corner[a] < 0f, ib = corner[b] < 0f;
                            if (ia == ib) continue;
                            float t = corner[a] / (corner[a] - corner[b]);
                            acc += Vector3.Lerp(cornerPos[a], cornerPos[b], t);
                            cnt++;
                        }
                        Vector3 p = min + (acc / cnt) * step;
                        // project onto the surface for smoothness
                        for (int it = 0; it < 2; it++)
                        {
                            float d = f(p);
                            Vector3 g = Grad(f, p, step * 0.25f);
                            float gl = g.sqrMagnitude;
                            if (gl < 1e-8f) break;
                            Vector3 delta = g * (d / gl);
                            if (delta.magnitude > step) delta = delta.normalized * step;
                            p -= delta;
                        }
                        cellVert[x + y * cx + z * cx * cy] = verts.Count;
                        verts.Add(p);
                    }

            var tris = new List<int>(verts.Count * 6);
            // x-edges
            for (int z = 1; z < cz; z++)
                for (int y = 1; y < cy; y++)
                    for (int x = 0; x < cx; x++)
                    {
                        float a = field[x + y * nx + z * sxy], b = field[(x + 1) + y * nx + z * sxy];
                        if ((a < 0f) == (b < 0f)) continue;
                        Quad(tris, verts, cellVert, cx, cy,
                            new Vector3Int(x, y - 1, z - 1), new Vector3Int(x, y, z - 1), new Vector3Int(x, y, z), new Vector3Int(x, y - 1, z),
                            a < 0f ? Vector3.right : Vector3.left);
                    }
            // y-edges
            for (int z = 1; z < cz; z++)
                for (int y = 0; y < cy; y++)
                    for (int x = 1; x < cx; x++)
                    {
                        float a = field[x + y * nx + z * sxy], b = field[x + (y + 1) * nx + z * sxy];
                        if ((a < 0f) == (b < 0f)) continue;
                        Quad(tris, verts, cellVert, cx, cy,
                            new Vector3Int(x - 1, y, z - 1), new Vector3Int(x, y, z - 1), new Vector3Int(x, y, z), new Vector3Int(x - 1, y, z),
                            a < 0f ? Vector3.up : Vector3.down);
                    }
            // z-edges
            for (int z = 0; z < cz; z++)
                for (int y = 1; y < cy; y++)
                    for (int x = 1; x < cx; x++)
                    {
                        float a = field[x + y * nx + z * sxy], b = field[x + y * nx + (z + 1) * sxy];
                        if ((a < 0f) == (b < 0f)) continue;
                        Quad(tris, verts, cellVert, cx, cy,
                            new Vector3Int(x - 1, y - 1, z), new Vector3Int(x, y - 1, z), new Vector3Int(x, y, z), new Vector3Int(x - 1, y, z),
                            a < 0f ? Vector3.forward : Vector3.back);
                    }

            var normals = new Vector3[verts.Count];
            var colors = new Color[verts.Count];
            var uv0 = attr != null ? new Vector2[verts.Count] : null;
            var uv1 = attr != null ? new List<Vector4>(verts.Count) : null;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 n = Grad(f, verts[i], step * 0.5f).normalized;
                normals[i] = n;
                Color c = paint != null ? paint(verts[i], n) : Color.white;
                colors[i] = c.linear;
                if (attr != null)
                {
                    attr(verts[i], n, out var a0, out var a1);
                    uv0[i] = a0;
                    uv1.Add(a1);
                }
            }

            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            if (attr != null) { mesh.uv = uv0; mesh.SetUVs(1, uv1); }
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Grad(Field f, Vector3 p, float h)
        {
            return new Vector3(
                f(p + new Vector3(h, 0, 0)) - f(p - new Vector3(h, 0, 0)),
                f(p + new Vector3(0, h, 0)) - f(p - new Vector3(0, h, 0)),
                f(p + new Vector3(0, 0, h)) - f(p - new Vector3(0, 0, h))) / (2f * h);
        }

        static void Quad(List<int> tris, List<Vector3> verts, int[] cellVert, int cx, int cy,
            Vector3Int c0, Vector3Int c1, Vector3Int c2, Vector3Int c3, Vector3 outward)
        {
            int v0 = cellVert[c0.x + c0.y * cx + c0.z * cx * cy];
            int v1 = cellVert[c1.x + c1.y * cx + c1.z * cx * cy];
            int v2 = cellVert[c2.x + c2.y * cx + c2.z * cx * cy];
            int v3 = cellVert[c3.x + c3.y * cx + c3.z * cx * cy];
            if (v0 < 0 || v1 < 0 || v2 < 0 || v3 < 0) return;
            // the corners go round +x and +z the right way, and -y: so the winding is known without looking at the
            // corners (a folded square used to be judged by one of its triangles, which left a pinhole in the mesh)
            bool flip = (outward.x + outward.z - outward.y) < 0f;
            if (flip) { int t = v1; v1 = v3; v3 = t; }
            Vector3 p0 = verts[v0], p1 = verts[v1], p2 = verts[v2], p3 = verts[v3];
            // cut the square along the diagonal that folds it least
            Vector3 a0 = Vector3.Cross(p1 - p0, p2 - p0), a1 = Vector3.Cross(p2 - p0, p3 - p0);
            Vector3 b0 = Vector3.Cross(p2 - p1, p3 - p1), b1 = Vector3.Cross(p3 - p1, p0 - p1);
            Vector3 n = Vector3.Cross(p2 - p0, p3 - p1);
            float qa = Mathf.Min(Vector3.Dot(a0, n), Vector3.Dot(a1, n)), qb = Mathf.Min(Vector3.Dot(b0, n), Vector3.Dot(b1, n));
            if (qa >= qb)
            {
                tris.Add(v0); tris.Add(v1); tris.Add(v2);
                tris.Add(v0); tris.Add(v2); tris.Add(v3);
            }
            else
            {
                tris.Add(v1); tris.Add(v2); tris.Add(v3);
                tris.Add(v1); tris.Add(v3); tris.Add(v0);
            }
        }
    }
}
