using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The puzzle board: a thick rug (or beach towel) with white rounded cell frames, warm sunbeam cells,
    // cushions, obstacles, tidy-able clutter and roll-out mats that extend the grid.
    // Cell frames turn blue under a valid drop, red under an invalid one and green beneath placed cats.
    public sealed partial class QuiltView : MonoBehaviour
    {
        Board _b;
        Palette.Mood _mood;
        int _seed, _chapter;
        Setting _set;
        Transform _frameRoot;
        Mesh _frameMesh;
        readonly Dictionary<Vector2Int, GameObject> _clutter = new Dictionary<Vector2Int, GameObject>();
        readonly Dictionary<Vector2Int, GameObject> _ghost = new Dictionary<Vector2Int, GameObject>();
        readonly List<Transform> _flapPivot = new List<Transform>();
        readonly List<Vector3> _flapOut = new List<Vector3>();
        readonly List<float> _flapLen = new List<float>();
        readonly List<Transform> _flapRoll = new List<Transform>();
        readonly List<GameObject> _flapOpenTab = new List<GameObject>();
        readonly List<GameObject> _flapCloseTab = new List<GameObject>();
        readonly Dictionary<int, Coroutine> _flapAnims = new Dictionary<int, Coroutine>();
        Vector2Int[] _previewCells;
        bool _previewValid;
        float _hintUntil;
        Vector2Int[] _hintCells;
        int[] _lastSig;
        float _moteTimer;

        public const float RugMargin = 0.55f;
        public const float SurfaceY = 0f;
        public Board Board => _b;
        public Rect RugRect { get; private set; }

        public Vector3 Cell(Vector2Int c) => new Vector3(c.x + 0.5f - _b.W * 0.5f, 0f, c.y + 0.5f - _b.H * 0.5f);
        public Vector3 Cell(int x, int z) => Cell(new Vector2Int(x, z));

        // anchor cell whose centre is nearest to a world point
        public Vector2Int Nearest(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x + _b.W * 0.5f - 0.5f), Mathf.RoundToInt(p.z + _b.H * 0.5f - 0.5f));

        public Bounds QuiltBounds => new Bounds(new Vector3(RugRect.center.x, 0f, RugRect.center.y), new Vector3(RugRect.width, 0.2f, RugRect.height));

        // rugs whose border pattern runs deep get a little more room, so the pattern stays clear of the squares
        static Vector2 RugExtra(TexGen.RugKind k)
        {
            switch (k)
            {
                case TexGen.RugKind.Towel: return new Vector2(0.42f, 0f);   // the zigzag bands at both ends
                case TexGen.RugKind.Knit: return new Vector2(0f, 0.42f);    // the heart bands at the top and bottom
                default: return Vector2.zero;
            }
        }

        public static TexGen.RugKind RugKindFor(Place p)
        {
            switch (p)
            {
                case Place.Bedroom: return TexGen.RugKind.Patchwork;
                case Place.Beach: return TexGen.RugKind.Towel;
                case Place.Picnic: return TexGen.RugKind.Gingham;
                case Place.Tatami: return TexGen.RugKind.Futon;
                case Place.Cabin: return TexGen.RugKind.Knit;
                case Place.Campfire: return TexGen.RugKind.Plaid;
                case Place.Cafe: return TexGen.RugKind.Cafe;
                case Place.Balcony: return TexGen.RugKind.Snow;
                default: return TexGen.RugKind.Chevron;
            }
        }

        public void Build(Board b, Palette.Mood mood, int seed, Setting set)
        {
            int chapter = (int)set.time + 1;
            _b = b; _mood = mood; _seed = seed; _chapter = chapter; _set = set;
            foreach (Transform c in transform) Destroy(c.gameObject);
            _clutter.Clear(); _ghost.Clear(); _flapPivot.Clear(); _flapOut.Clear(); _flapLen.Clear(); _flapRoll.Clear();
            _flapOpenTab.Clear(); _flapCloseTab.Clear(); _flapAnims.Clear();
            _previewCells = null; _hintCells = null; _lastSig = null; _dents.Clear(); _footFill = _footLine = null;

            // main rug over the non-flap cells
            float minX = 1e3f, maxX = -1e3f, minZ = 1e3f, maxZ = -1e3f;
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!b.Exists(c) || b.kind[x, z] == CellKind.Flap) continue;
                    Vector3 p = Cell(c);
                    minX = Mathf.Min(minX, p.x - 0.5f); maxX = Mathf.Max(maxX, p.x + 0.5f);
                    minZ = Mathf.Min(minZ, p.z - 0.5f); maxZ = Mathf.Max(maxZ, p.z + 0.5f);
                }
            float m = RugMargin;
            var kind = RugKindFor(set.place);
            Vector2 ex = RugExtra(kind);
            RugRect = Rect.MinMaxRect(minX - m - ex.x, minZ - m - ex.y, maxX + m + ex.x, maxZ + m + ex.y);
            _rugGo = SpawnRug("Rug", RugRect, TexGen.RugCornerOf(kind), kind, -0.06f, 0f, transform);
            if (set.place == Place.Beach) BuildFringe(RugRect, Palette.Towel);
            else if (set.place == Place.Campfire) BuildFringe(RugRect, Palette.Hex("#B8372F"));
            else if (set.place == Place.Cabin) BuildFringe(RugRect, Palette.Hex("#EFDFC6"));

            // sunbeam cells must read at a glance on any fabric: a warm glow, slanting bands of window light that run
            // on across neighbouring sunny cells (the band texture is laid out in world space), and a little sun mark
            // in the corner (the light mask does the real lighting)
            var glow = new MeshBuilder();
            var rays = new MeshBuilder();
            var marks = new MeshBuilder();
            Color warm = Palette.Hex("#FFD772");
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                {
                    if (!b.sun[x, z] || b.kind[x, z] == CellKind.Flap || !b.Exists(new Vector2Int(x, z))) continue;
                    Vector3 p = Cell(x, z);
                    glow.FlatQuad(p + Vector3.up * 0.006f, new Vector2(1.02f, 1.02f), Palette.WithAlpha(warm, _mood.night ? 0.32f : 0.45f), new Vector4(0, 0, 1, 1), Vector3.up);
                    const float ru = 0.42f;   // band repeats every 1/0.42 units, diagonally
                    rays.FlatQuad(p + Vector3.up * 0.007f, new Vector2(0.98f, 0.98f), Palette.WithAlpha(Color.Lerp(warm, Color.white, 0.25f), _mood.night ? 0.3f : 0.5f),
                        new Vector4((p.x - 0.49f) * ru, (p.z - 0.49f) * ru, (p.x + 0.49f) * ru, (p.z + 0.49f) * ru), Vector3.up);
                    marks.FlatQuad(p + new Vector3(0.31f, 0.012f, 0.31f), new Vector2(0.24f, 0.24f), Palette.WithAlpha(Palette.Hex("#FFB21E"), 0.95f), new Vector4(0, 0, 1, 1), Vector3.up);
                }
            if (glow.Count > 0)
            {
                PropFactory.Spawn("SunGlow", glow.ToMesh("SunGlow"), Look.SunPatch, transform, Vector3.zero, 0f, false);
                PropFactory.Spawn("SunRays", rays.ToMesh("SunRays"), SunRaysMat, transform, Vector3.zero, 0f, false);
                PropFactory.Spawn("SunMarks", marks.ToMesh("SunMarks"), SunMarkMat, transform, Vector3.zero, 0f, false);
            }
            BuildSunShafts();

            BuildPillows();
            BuildProps();
            BuildFlaps();
            BuildRules();      // QuiltView2.cs: the house rules of chapter 12

            _frameRoot = new GameObject("CellFrames").transform;
            _frameRoot.SetParent(transform, false);
            _frameMesh = new Mesh { name = "CellFrames" };
            _frameMesh.MarkDynamic();
            _frameRoot.gameObject.AddComponent<MeshFilter>().sharedMesh = _frameMesh;
            var fr = _frameRoot.gameObject.AddComponent<MeshRenderer>();
            fr.sharedMaterial = Look.CellLines;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fr.receiveShadows = false;
            RefreshFrames(true);
        }

        // ------------------------------------------------------------------ rug geometry
        // rounded slab: perimeter rings for the soft raised rim, fan for the flat top
        public static GameObject SpawnRug(string name, Rect r, float corner, TexGen.RugKind kind, float bottomY, float topY, Transform parent)
        {
            var tex = TexGen.PaintRug(kind, r.width, r.height);
            var mat = Look.Lit("rugtex_" + tex.name, tex, 0f, 0.05f, 0.5f, 0.6f);
            var mesh = RugMesh(r.width, r.height, corner, bottomY, topY);
            var go = PropFactory.Spawn(name, mesh, mat, parent, new Vector3(r.center.x, 0f, r.center.y), 0f, false);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            // a drawn ink border all round the rug: the same shape, a little larger, lying just under its edge
            const float ink = 0.05f;
            var edge = PropFactory.Spawn(name + "Ink", RugMesh(r.width + ink * 2f, r.height + ink * 2f, corner + ink, bottomY + 0.004f, bottomY + 0.012f), Look.InkFlat, go.transform, Vector3.zero, 0f, false);
            edge.GetComponent<MeshRenderer>().receiveShadows = false;
            return go;
        }

        public static Mesh RugMesh(float w, float d, float corner, float bottomY, float topY)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            float[] insets = { 0f, 0.012f, 0.03f, 0.055f, 0.09f, 0.13f, 0.18f };
            float H(float inset)
            {
                float t = Mathf.Clamp01(inset / 0.06f);
                float rise = Mathf.Sin(t * Mathf.PI * 0.5f);
                float bulge = Mathf.Exp(-Mathf.Pow((inset - 0.09f) / 0.045f, 2f)) * 0.012f;
                return Mathf.Lerp(bottomY, topY, rise) + bulge;
            }
            const int C = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            int per = 4 * (C + 1);
            for (int ri = 0; ri < insets.Length; ri++)
            {
                float ins = insets[ri];
                float rw = hw - ins, rd = hd - ins, rr = Mathf.Max(0.002f, corner - ins);
                float y = H(ins);
                for (int k = 0; k < 4; k++)
                {
                    float sx = (k == 0 || k == 3) ? 1f : -1f;
                    float sz = (k < 2) ? 1f : -1f;
                    Vector2 cc = new Vector2(sx * (rw - rr), sz * (rd - rr));
                    float a0 = k * 90f;
                    for (int j = 0; j <= C; j++)
                    {
                        float a = (a0 + 90f * j / C) * Mathf.Deg2Rad;
                        Vector2 p = cc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                        verts.Add(new Vector3(p.x, y, p.y));
                        uvs.Add(new Vector2(p.x / w + 0.5f, p.y / d + 0.5f));
                        cols.Add(Color.white);
                    }
                }
            }
            int center = verts.Count;
            verts.Add(new Vector3(0f, H(insets[insets.Length - 1]), 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            cols.Add(Color.white);
            var tris = new List<int>();
            for (int ri = 0; ri < insets.Length - 1; ri++)
                for (int j = 0; j < per; j++)
                {
                    int a = ri * per + j, b = ri * per + (j + 1) % per;
                    int c = (ri + 1) * per + j, e = (ri + 1) * per + (j + 1) % per;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(e);
                }
            int last = (insets.Length - 1) * per;
            for (int j = 0; j < per; j++)
            {
                tris.Add(last + j); tris.Add(center); tris.Add(last + (j + 1) % per);
            }
            var mesh = new Mesh { name = "Rug" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            // fix orientation if the winding came out downwards
            var n = mesh.normals;
            if (n.Length > 0 && n[center].y < 0f)
            {
                for (int i = 0; i < tris.Count; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        // slanting bands of window light (tiles seamlessly, laid out in world space) and the little sun mark
        static Material _sunRaysMat, _sunMarkMat;
        static Material SunRaysMat
        {
            get
            {
                if (_sunRaysMat != null) return _sunRaysMat;
                const int S = 64;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                        float band = 0.5f + 0.5f * Mathf.Cos((u + v) * Mathf.PI * 2f);
                        band = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((band - 0.25f) / 0.5f));
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(255 * (0.18f + 0.82f * band)));
                    }
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "SunRays", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                tex.SetPixels32(px);
                tex.Apply(true);
                _sunRaysMat = Look.Sprite("sunRays", tex, true, 3007);
                return _sunRaysMat;
            }
        }
        static Material SunMarkMat => _sunMarkMat != null ? _sunMarkMat : (_sunMarkMat = Look.Sprite("sunMark", TexGen.ExtraIcon("sun"), false, 3008));

        // soft shafts of light standing on the sunbeam cells, leaning towards the sun like light from a window
        void BuildSunShafts()
        {
            var cam = Camera.main;
            Vector4 ld = Shader.GetGlobalVector("_PawLightDir");
            Vector3 toLight = new Vector3(ld.x, ld.y, ld.z);
            if (cam == null || toLight.sqrMagnitude < 0.01f) return;
            toLight.Normalize();
            Vector3 toCam = -cam.transform.forward;
            Vector3 side = Vector3.Cross(toLight, toCam);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side.Normalize();
            var mb = new MeshBuilder();
            Color c = Palette.WithAlpha(Color.Lerp(Palette.Sun, Color.white, 0.35f), _mood.night ? 0.14f : 0.28f);
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    if (!_b.sun[x, z] || _b.kind[x, z] == CellKind.Flap || !_b.Exists(new Vector2Int(x, z))) continue;
                    Vector3 p = Cell(x, z) + Vector3.up * 0.02f;
                    const float len = 3.4f, w = 0.92f;
                    Vector3 a = p - side * w * 0.5f, b = p + side * w * 0.5f;
                    int i0 = mb.Vert(a, toCam, c, new Vector2(0f, 0f)), i1 = mb.Vert(b, toCam, c, new Vector2(1f, 0f));
                    int i2 = mb.Vert(b + toLight * len, toCam, c, new Vector2(1f, 1f)), i3 = mb.Vert(a + toLight * len, toCam, c, new Vector2(0f, 1f));
                    mb.Quad(i0, i1, i2, i3, toCam);
                }
            if (mb.Count > 0) PropFactory.Spawn("SunShafts", mb.ToMesh("SunShafts"), Look.SunColumn, transform, Vector3.zero, 0f, false);
        }

        void BuildFringe(Rect r, Color yarn)
        {
            var mb = new MeshBuilder();
            var rnd = new System.Random(_seed);
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side > 0 ? r.xMax : r.xMin;
                int count = Mathf.RoundToInt(r.height / 0.16f);
                for (int i = 0; i < count; i++)
                {
                    float z = Mathf.Lerp(r.yMin + 0.12f, r.yMax - 0.12f, (i + 0.5f) / count);
                    float len = 0.22f + (float)rnd.NextDouble() * 0.06f;
                    float wob = ((float)rnd.NextDouble() - 0.5f) * 0.05f;
                    var pts = new List<Vector3> { new Vector3(x0 - side * 0.02f, -0.035f, z), new Vector3(x0 + side * len * 0.5f, -0.045f, z + wob * 0.5f), new Vector3(x0 + side * len, -0.05f, z + wob) };
                    mb.Tube(pts, 0.018f, 0.012f, yarn, 5, true);
                }
            }
            PropFactory.Spawn("Fringe", mb.ToMesh("Fringe"), Look.VertexLit, transform, Vector3.zero, 0f, false);
        }

        // ------------------------------------------------------------------ cell frames
        int[] Signature()
        {
            var sig = new int[_b.W * _b.H];
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    int s = 0;
                    if (!_b.Active(c)) s = -1;
                    else
                    {
                        var k = _b.kind[x, z];
                        if (k == CellKind.Book || k == CellKind.Teapot || k == CellKind.Yarn) s = -1;
                        else if (_b.occ[x, z] >= 0) s = 1;
                    }
                    sig[x + z * _b.W] = s;
                }
            if (_previewCells != null)
                foreach (var c in _previewCells)
                    if (_b.In(c) && sig[c.x + c.y * _b.W] >= 0) sig[c.x + c.y * _b.W] = _previewValid ? 2 : 3;
            if (_hintCells != null && Time.time < _hintUntil)
                foreach (var c in _hintCells)
                    if (_b.In(c)) sig[c.x + c.y * _b.W] = 4;
            return sig;
        }

        void RefreshFrames(bool force)
        {
            if (_b == null || _frameMesh == null) return;
            var sig = Signature();
            if (!force && _lastSig != null && _lastSig.Length == sig.Length)
            {
                bool same = true;
                for (int i = 0; i < sig.Length; i++) if (sig[i] != _lastSig[i]) { same = false; break; }
                if (same) return;
            }
            _lastSig = sig;
            var mb = new MeshBuilder();
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    int s = sig[x + z * _b.W];
                    if (s < 0) continue;
                    Color col;
                    switch (s)
                    {
                        case 1: col = Palette.WithAlpha(Palette.CellPlaced, 0.95f); break;
                        case 2: col = Palette.WithAlpha(Palette.CellPreview, 1f); break;
                        case 3: col = Palette.WithAlpha(Palette.CellBad, 1f); break;
                        case 4: col = Palette.WithAlpha(Palette.Accent, 1f); break;
                        default:
                            // sunbeam cells get a warm golden frame so they read at a glance on any fabric; the squares of a
                            // house rule (chapter 12) get their own colour: wet blue, hearth orange, sparks red, windy sky
                            col = _b.sun[x, z] ? Palette.Hex("#FFC93C") : RuleFrame(x, z, Palette.WithAlpha(Palette.CellLine, _set.place == Place.Den ? 0.85f : 0.95f));
                            break;
                    }
                    bool onMat = _b.kind[x, z] == CellKind.Flap;
                    mb.FlatQuad(Cell(x, z) + Vector3.up * (onMat ? 0.016f : 0.006f), new Vector2(1f, 1f), col, new Vector4(0, 0, 1, 1), Vector3.up);
                }
            var tmp = mb.ToMesh("tmp");
            _frameMesh.Clear();
            _frameMesh.SetVertices(tmp.vertices);
            _frameMesh.SetNormals(tmp.normals);
            _frameMesh.SetColors(tmp.colors);
            _frameMesh.SetUVs(0, new List<Vector2>(tmp.uv));
            _frameMesh.SetTriangles(tmp.triangles, 0);
            _frameMesh.RecalculateBounds();
            Destroy(tmp);
        }

        public void ShowPreview(Vector2Int[] cells, bool valid)
        {
            _previewCells = cells;
            _previewValid = valid;
            RefreshFrames(false);
            ShowFootprint(cells, valid);        // QuiltView3.cs
        }

        public void HidePreview() => ShowPreview(null, true);

        // the glow of a night-light: the squares it lights right now (they count as a warm spot)
        MeshFilter _litGlow;
        public void SetLit(bool[,] lit)
        {
            if (_litGlow == null)
            {
                var go = new GameObject("NightLightGlow");
                go.transform.SetParent(transform, false);
                _litGlow = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Look.SunPatch;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            var glow = new MeshBuilder();
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                    if (lit[x, z] && !_b.sun[x, z] && _b.Active(new Vector2Int(x, z)))
                        glow.FlatQuad(Cell(x, z) + Vector3.up * 0.0065f, new Vector2(0.94f, 0.94f), Palette.WithAlpha(Palette.Hex("#FFE58A"), 0.62f), new Vector4(0, 0, 1, 1), Vector3.up);
            _litGlow.sharedMesh = glow.Count > 0 ? glow.ToMesh("NightLightGlow") : null;
        }

        public void ShowHint(Vector2Int[] cells, float seconds)
        {
            _hintCells = cells;
            _hintUntil = Time.time + seconds;
            RefreshFrames(true);
        }

        // ------------------------------------------------------------------ cushions and obstacles
        void BuildPillows()
        {
            for (int z = 0; z < _b.H; z++)
            {
                int x = 0;
                while (x < _b.W)
                {
                    if (!_b.pillow[x, z]) { x++; continue; }
                    int len = 1;
                    if (x + 1 < _b.W && _b.pillow[x + 1, z]) len = 2;
                    Vector3 c = (Cell(x, z) + Cell(x + len - 1, z)) * 0.5f;
                    var mesh = PropFactory.Pillow(len, Palette.Cushion, Palette.CushionDark);
                    Look.Inked(PropFactory.Spawn("Cushion", mesh, Look.VertexLit, transform, c + Vector3.up * (_b.kind[x, z] == CellKind.Flap ? 0.012f : 0.002f), 0f));
                    x += len;
                }
            }
        }

        void BuildProps()
        {
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    var k = _b.kind[x, z];
                    float yaw = ((x * 37 + z * 61 + _seed) % 40) - 20f;
                    switch (k)
                    {
                        case CellKind.Book:
                            Look.Inked(PropFactory.Spawn("Books", PropFactory.Books((x + z + _seed) % 4), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.005f, yaw));
                            break;
                        case CellKind.Teapot:
                            Look.Inked(PropFactory.Spawn("Teapot", PropFactory.Teapot(), Look.Glossy, transform, Cell(c) + Vector3.up * 0.005f, yaw + 30f));
                            break;
                        case CellKind.Yarn:
                            Look.Inked(PropFactory.Spawn("Yarn", PropFactory.Yarn(Palette.Yarn, Palette.YarnDark), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.005f, yaw));
                            break;
                        case CellKind.Clutter:
                        {
                            var go = Look.Inked(PropFactory.Spawn("Clutter", PropFactory.Clutter(x * 3 + z * 5 + _seed), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.01f, yaw * 3f));
                            var col = go.AddComponent<BoxCollider>();
                            col.center = new Vector3(0, 0.2f, 0); col.size = new Vector3(0.95f, 0.5f, 0.95f);
                            var tag = go.AddComponent<TapTag>(); tag.Kind = TapKind.Clutter; tag.Cell = c;
                            _clutter[c] = go;
                            var ghost = MakeTab("Ghost", Cell(c) + Vector3.up * 0.05f, TexGen.Icon.Ring, 0.8f, Palette.WithAlpha(Color.white, 0.75f), false, transform);
                            var gt = ghost.AddComponent<TapTag>(); gt.Kind = TapKind.Ghost; gt.Cell = c;
                            ghost.SetActive(false);
                            _ghost[c] = ghost;
                            break;
                        }
                    }
                }
        }

        static GameObject MakeTab(string name, Vector3 pos, TexGen.Icon icon, float size, Color col, bool bubble, Transform parent)
        {
            var mb = new MeshBuilder();
            var r = TexGen.IconRect(icon);
            if (bubble)
            {
                var br = TexGen.IconRect(TexGen.Icon.Bubble);
                Quad(mb, Vector3.zero, size * 1.3f, br, Color.white);
            }
            Quad(mb, Vector3.up * 0.005f, size, r, col);
            var go = PropFactory.Spawn(name, mb.ToMesh(name), Look.IconAlpha, parent, pos, 0f, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(Mathf.Max(0.9f, size * 1.3f), 0.4f, Mathf.Max(0.9f, size * 1.3f));
            return go;
        }

        static void Quad(MeshBuilder mb, Vector3 c, float size, Vector4 r, Color col)
        {
            float h = size * 0.5f;
            int a = mb.Vert(c + new Vector3(-h, 0, -h), Vector3.up, col, new Vector2(r.x, r.y));
            int b = mb.Vert(c + new Vector3(h, 0, -h), Vector3.up, col, new Vector2(r.z, r.y));
            int d = mb.Vert(c + new Vector3(h, 0, h), Vector3.up, col, new Vector2(r.z, r.w));
            int e = mb.Vert(c + new Vector3(-h, 0, h), Vector3.up, col, new Vector2(r.x, r.w));
            mb.Quad(a, b, d, e, Vector3.up);
        }

        // ------------------------------------------------------------------ roll-out mats (grid extensions)
        void BuildFlaps()
        {
            for (int f = 0; f < _b.flaps.Count; f++)
            {
                var cells = _b.flaps[f];
                Vector2Int toBoard = Vector2Int.zero;
                foreach (var c in cells)
                    foreach (var d in Shapes.N4)
                    {
                        var nb = c + d;
                        if (_b.Exists(nb) && _b.kind[nb.x, nb.y] != CellKind.Flap) toBoard = d;
                    }
                if (toBoard == Vector2Int.zero) toBoard = new Vector2Int(0, -1);
                float mnX = 1e3f, mxX = -1e3f, mnZ = 1e3f, mxZ = -1e3f;
                foreach (var c in cells)
                {
                    Vector3 p = Cell(c);
                    mnX = Mathf.Min(mnX, p.x - 0.5f); mxX = Mathf.Max(mxX, p.x + 0.5f);
                    mnZ = Mathf.Min(mnZ, p.z - 0.5f); mxZ = Mathf.Max(mxZ, p.z + 0.5f);
                }
                const float pad = 0.08f;
                var rect = Rect.MinMaxRect(mnX - pad, mnZ - pad, mxX + pad, mxZ + pad);
                Vector3 inward = new Vector3(toBoard.x, 0f, toBoard.y);
                Vector3 outward = -inward;
                // hinge on the board side of the mat
                Vector3 hinge;
                float len;
                if (toBoard.x != 0)
                {
                    hinge = new Vector3(toBoard.x > 0 ? rect.xMax : rect.xMin, 0f, rect.center.y);
                    len = rect.width;
                }
                else
                {
                    hinge = new Vector3(rect.center.x, 0f, toBoard.y > 0 ? rect.yMax : rect.yMin);
                    len = rect.height;
                }
                float across = toBoard.x != 0 ? rect.height : rect.width;

                var pivot = new GameObject("Mat" + f).transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = hinge;
                pivot.localRotation = Quaternion.LookRotation(outward, Vector3.up);
                // the mat sits in pivot space: z from 0 (hinge) to len
                var tex = TexGen.PaintRug(TexGen.RugKind.Mat, across, len);
                var mat = Look.Lit("rugtex_" + tex.name, tex, 0f, 0.05f, 0.5f, 0.6f);
                var mesh = RugMesh(across, len, 0.16f, -0.05f, 0.012f);
                var matGo = PropFactory.Spawn("MatTop", mesh, mat, pivot, new Vector3(0f, 0f, len * 0.5f), 0f, false);
                matGo.GetComponent<MeshRenderer>().receiveShadows = true;
                // sun glow on sunny mat cells
                var glow = new MeshBuilder();
                foreach (var c in cells)
                    if (_b.sun[c.x, c.y])
                        glow.FlatQuad(pivot.InverseTransformPoint(transform.TransformPoint(Cell(c))) + Vector3.up * 0.018f, new Vector2(1.12f, 1.12f), Palette.WithAlpha(Palette.Sun, 0.22f), new Vector4(0, 0, 1, 1), Vector3.up);
                if (glow.Count > 0) PropFactory.Spawn("MatSun", glow.ToMesh("MatSun"), Look.SunPatch, pivot, Vector3.zero, 0f, false);
                _flapPivot.Add(pivot);
                _flapOut.Add(outward);
                _flapLen.Add(len);

                // the rolled-up mat
                var roll = new MeshBuilder();
                roll.Tube(new List<Vector3> { new Vector3(-across * 0.5f + 0.06f, 0f, 0f), new Vector3(across * 0.5f - 0.06f, 0f, 0f) }, 0.15f, 0.15f, Palette.Mat, 18, false);
                var rollT = new GameObject("Roll").transform;
                rollT.SetParent(pivot, false);
                PropFactory.Spawn("RollMesh", roll.ToMesh("Roll"), Look.VertexLit, rollT, Vector3.zero, 0f, true);
                // spiral end caps: discs at both ends, rotated to face sideways
                var cap = new MeshBuilder();
                for (int s = -1; s <= 1; s += 2)
                {
                    cap.Xf = Matrix4x4.TRS(new Vector3(s * (across * 0.5f - 0.06f), 0f, 0f), Quaternion.Euler(0f, 0f, s * 90f), Vector3.one);
                    cap.Disc(Vector3.zero, 0.15f, Palette.MatBack, Palette.Hex("#3E9FB5"), 20);
                }
                cap.Xf = Matrix4x4.identity;
                PropFactory.Spawn("RollCaps", cap.ToMesh("RollCaps"), Look.VertexLit, rollT, Vector3.zero, 0f, false);
                _flapRoll.Add(rollT);

                var openTab = MakeTab("UnrollTab", hinge + outward * 0.75f + Vector3.up * 0.42f, TexGen.Icon.Paw, 0.42f, Palette.UiButton, true, transform);
                var ot = openTab.AddComponent<TapTag>(); ot.Kind = TapKind.FlapOpen; ot.Flap = f;
                _flapOpenTab.Add(openTab);
                var closeTab = MakeTab("RollTab", hinge + outward * (len - 0.18f) + Vector3.up * 0.06f, TexGen.Icon.Ring, 0.42f, Palette.WithAlpha(Color.white, 0.9f), false, transform);
                var ct = closeTab.AddComponent<TapTag>(); ct.Kind = TapKind.FlapClose; ct.Flap = f;
                closeTab.SetActive(false);
                _flapCloseTab.Add(closeTab);
                SetFlap(f, _b.flapOpen[f], false);
            }
        }

        public void SetFlap(int f, bool open, bool animate)
        {
            if (f < 0 || f >= _flapPivot.Count) return;
            if (_flapAnims.TryGetValue(f, out var co) && co != null) StopCoroutine(co);
            _flapAnims.Remove(f);
            if (animate) _flapAnims[f] = StartCoroutine(AnimateFlap(f, open));
            else ApplyFlap(f, open ? 1f : 0f);
            _flapOpenTab[f].SetActive(!open);
            _flapCloseTab[f].SetActive(open);
            RefreshFrames(true);
        }

        void ApplyFlap(int f, float t)
        {
            var p = _flapPivot[f];
            float len = _flapLen[f];
            float s = Mathf.Max(0.001f, t);
            // the top mesh is a child at z = len/2; scaling the pivot along z unrolls it from the hinge
            p.localScale = new Vector3(1f, 1f, s);
            // the roll rides on the unrolled edge, shrinking as the mat runs out (compensate the pivot scale)
            var roll = _flapRoll[f];
            float r = Mathf.Lerp(0.15f, 0.05f, Mathf.Clamp01(t));
            roll.localScale = new Vector3(1f, r / 0.15f, (r / 0.15f) / s);
            roll.localPosition = new Vector3(0f, r - 0.04f, Mathf.Max(len * t, 0.17f) / s);
            roll.gameObject.SetActive(t < 0.98f);
        }

        IEnumerator AnimateFlap(int f, bool open)
        {
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.5f);
                float e = open ? EaseOutBack(t) : 1f - t * t;
                ApplyFlap(f, Mathf.Clamp(e, 0f, 1.08f));
                yield return null;
            }
            ApplyFlap(f, open ? 1f : 0f);
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public Vector3 FlapCenter(int f)
        {
            Vector3 c = Vector3.zero;
            foreach (var x in _b.flaps[f]) c += Cell(x);
            return c / _b.flaps[f].Count;
        }

        // ------------------------------------------------------------------ clutter
        public void SetClutter(Vector2Int c, bool tidied, bool animate)
        {
            if (!_clutter.TryGetValue(c, out var go)) return;
            var ghost = _ghost[c];
            if (!animate)
            {
                go.SetActive(!tidied);
                ghost.SetActive(tidied);
                return;
            }
            StartCoroutine(tidied ? TidyAnim(go, ghost, c) : UntidyAnim(go, ghost, c));
        }

        IEnumerator TidyAnim(GameObject go, GameObject ghost, Vector2Int c)
        {
            Vector3 start = Cell(c) + Vector3.up * 0.01f;
            Vector3 away = new Vector3(start.x, 0f, start.z);
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;
            away.Normalize();
            float t = 0f;
            var tr = go.transform;
            Quaternion r0 = tr.localRotation;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.45f);
                float s = t < 0.25f ? Mathf.Lerp(1f, 1.25f, t / 0.25f) : Mathf.Lerp(1.25f, 0f, (t - 0.25f) / 0.75f);
                tr.localScale = Vector3.one * s;
                tr.localPosition = start + away * (t * t * 2.2f) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.9f;
                tr.localRotation = r0 * Quaternion.Euler(0f, t * 540f, t * 120f);
                yield return null;
            }
            go.SetActive(false);
            tr.localScale = Vector3.one; tr.localPosition = start; tr.localRotation = r0;
            ghost.SetActive(true);
        }

        IEnumerator UntidyAnim(GameObject go, GameObject ghost, Vector2Int c)
        {
            ghost.SetActive(false);
            go.SetActive(true);
            var tr = go.transform;
            Vector3 end = Cell(c) + Vector3.up * 0.01f;
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.35f);
                tr.localPosition = end + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                tr.localScale = Vector3.one * Mathf.Min(1f, EaseOutBack(t));
                yield return null;
            }
            tr.localPosition = end; tr.localScale = Vector3.one;
        }

        void Update()
        {
            if (_b == null) return;
            if (_hintCells != null && Time.time >= _hintUntil) _hintCells = null;
            RefreshFrames(false);
            RulesTick();
            UpdateDents();
            // gently bob the unroll tabs so they read as tappable
            float bob = Mathf.Sin(Time.time * 3f) * 0.05f;
            foreach (var t in _flapOpenTab) if (t != null && t.activeSelf) t.transform.localScale = Vector3.one * (1f + bob);
            // drifting sparkles over sunny cells
            _moteTimer -= Time.deltaTime;
            if (_moteTimer <= 0f && Fx.I != null)
            {
                _moteTimer = 0.35f;
                int tries = 6;
                while (tries-- > 0)
                {
                    int x = Random.Range(0, _b.W), z = Random.Range(0, _b.H);
                    if (!_b.sun[x, z] || !_b.Active(new Vector2Int(x, z))) continue;
                    Vector3 p = Cell(x, z) + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.6f), Random.Range(-0.4f, 0.4f));
                    Fx.I.Mote(p, Palette.Sun);
                    break;
                }
            }
        }
    }
}
