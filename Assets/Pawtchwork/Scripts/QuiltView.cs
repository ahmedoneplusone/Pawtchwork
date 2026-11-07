using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The puffy patchwork quilt that is the puzzle board: patches, binding, sunbeams, pillows, props,
    // clutter, folded flaps and placement highlights.
    public sealed class QuiltView : MonoBehaviour
    {
        Board _b;
        Palette.Mood _mood;
        int _seed;
        int[,] _tile;
        Transform _bindingRoot, _hlRoot;
        readonly Dictionary<Vector2Int, GameObject> _clutter = new Dictionary<Vector2Int, GameObject>();
        readonly Dictionary<Vector2Int, GameObject> _ghost = new Dictionary<Vector2Int, GameObject>();
        readonly List<Transform> _flapPivot = new List<Transform>();
        readonly List<Vector3> _flapAxis = new List<Vector3>();
        readonly List<GameObject> _flapOpenTab = new List<GameObject>();
        readonly List<GameObject> _flapCloseTab = new List<GameObject>();
        readonly List<GameObject> _flapRoll = new List<GameObject>();
        readonly List<Transform> _hl = new List<Transform>();
        readonly List<MeshRenderer> _hlR = new List<MeshRenderer>();
        MaterialPropertyBlock _mpb;
        float _hintUntil;
        Vector2Int[] _hintCells;

        public Board Board => _b;
        static Color SunTint => Palette.WithAlpha(Palette.Hex("#FFC94D"), 0.5f);
        static Color SunGlow => Palette.WithAlpha(Palette.Sun, 0.35f);

        public Vector3 Cell(Vector2Int c) => new Vector3(c.x + 0.5f - _b.W * 0.5f, 0f, c.y + 0.5f - _b.H * 0.5f);
        public Vector3 Cell(int x, int z) => Cell(new Vector2Int(x, z));

        // anchor cell whose centre is nearest to a world point
        public Vector2Int Nearest(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x + _b.W * 0.5f - 0.5f), Mathf.RoundToInt(p.z + _b.H * 0.5f - 0.5f));

        public Bounds QuiltBounds => new Bounds(Vector3.zero, new Vector3(_b.W, 0.2f, _b.H));

        public void Build(Board b, Palette.Mood mood, int seed)
        {
            _b = b; _mood = mood; _seed = seed;
            _mpb = new MaterialPropertyBlock();
            foreach (Transform c in transform) Destroy(c.gameObject);
            _clutter.Clear(); _ghost.Clear(); _flapPivot.Clear(); _flapAxis.Clear();
            _flapOpenTab.Clear(); _flapCloseTab.Clear(); _flapRoll.Clear(); _hl.Clear(); _hlR.Clear();

            AssignTiles();

            // main patches
            var mb = new MeshBuilder();
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!b.Exists(c) || b.kind[x, z] == CellKind.Flap) continue;
                    AddPatch(mb, Cell(c), _tile[x, z], false);
                }
            var patches = PropFactory.Spawn("Patches", mb.ToMesh("Patches"), Look.Quilt, transform, Vector3.zero, 0f, false);
            patches.GetComponent<MeshRenderer>().receiveShadows = true;

            // sunbeams on the quilt
            var sun = new MeshBuilder();
            var glow = new MeshBuilder();
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                    if (b.sun[x, z] && b.kind[x, z] != CellKind.Flap && b.Exists(new Vector2Int(x, z)))
                    {
                        sun.FlatQuad(Cell(x, z) + Vector3.up * 0.082f, new Vector2(1.16f, 1.16f), SunTint, new Vector4(0, 0, 1, 1), Vector3.up);
                        glow.FlatQuad(Cell(x, z) + Vector3.up * 0.09f, new Vector2(1.0f, 1.0f), SunGlow, new Vector4(0, 0, 1, 1), Vector3.up);
                    }
            if (sun.Count > 0)
            {
                PropFactory.Spawn("SunTint", sun.ToMesh("SunTint"), Look.SunTintMat, transform, Vector3.zero, 0f, false);
                PropFactory.Spawn("SunGlow", glow.ToMesh("SunGlow"), Look.SunPatch, transform, Vector3.zero, 0f, false);
            }

            BuildSunColumns();
            BuildPillows();
            BuildProps();
            BuildFlaps();
            _bindingRoot = new GameObject("Binding").transform;
            _bindingRoot.SetParent(transform, false);
            RebuildBinding();
            _hlRoot = new GameObject("Highlights").transform;
            _hlRoot.SetParent(transform, false);
        }

        readonly List<Transform> _columns = new List<Transform>();

        // one slanted shaft of light per sunny patch group, falling from the window onto the quilt
        void BuildSunColumns()
        {
            _columns.Clear();
            var seen = new bool[_b.W, _b.H];
            Vector3 ldir = Quaternion.Euler(_mood.angles.x, _mood.angles.y, 0f) * Vector3.forward;
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    if (seen[x, z] || !_b.sun[x, z] || !_b.Exists(new Vector2Int(x, z)) || _b.kind[x, z] == CellKind.Flap) continue;
                    int minX = x, maxX = x, minZ = z, maxZ = z;
                    var st = new Stack<Vector2Int>();
                    st.Push(new Vector2Int(x, z));
                    seen[x, z] = true;
                    while (st.Count > 0)
                    {
                        var c = st.Pop();
                        minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minZ = Mathf.Min(minZ, c.y); maxZ = Mathf.Max(maxZ, c.y);
                        foreach (var d in Shapes.N4)
                        {
                            var n = c + d;
                            if (_b.In(n) && !seen[n.x, n.y] && _b.sun[n.x, n.y] && _b.kind[n.x, n.y] != CellKind.Flap && _b.Exists(n)) { seen[n.x, n.y] = true; st.Push(n); }
                        }
                    }
                    Vector3 center = (Cell(minX, minZ) + Cell(maxX, maxZ)) * 0.5f + Vector3.up * 0.1f;
                    float width = Mathf.Max(maxX - minX + 1, maxZ - minZ + 1) * 0.95f;
                    var mb = new MeshBuilder();
                    Color col = Palette.WithAlpha(Palette.Sun, 0.32f * _mood.beamStrength + 0.08f);
                    int a = mb.Vert(new Vector3(-0.5f, 0f, 0f), Vector3.back, col, new Vector2(0, 0));
                    int b = mb.Vert(new Vector3(0.5f, 0f, 0f), Vector3.back, col, new Vector2(1, 0));
                    int d2 = mb.Vert(new Vector3(0.5f, 1f, 0f), Vector3.back, col, new Vector2(1, 1));
                    int e = mb.Vert(new Vector3(-0.5f, 1f, 0f), Vector3.back, col, new Vector2(0, 1));
                    mb.Tri(a, d2, b); mb.Tri(a, e, d2);
                    var go = PropFactory.Spawn("SunColumn", mb.ToMesh("SunColumn"), Look.SunColumn, transform, center, 0f, false);
                    go.transform.localScale = new Vector3(width, 6f, 1f);
                    go.transform.rotation = Quaternion.LookRotation(Vector3.forward, -ldir);
                    _columns.Add(go.transform);
                }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _columns.Count == 0) return;
            foreach (var c in _columns)
            {
                Vector3 axis = c.up;
                Vector3 toCam = cam.transform.position - c.position;
                Vector3 nrm = toCam - Vector3.Dot(toCam, axis) * axis;
                if (nrm.sqrMagnitude < 1e-4f) continue;
                c.rotation = Quaternion.LookRotation(-nrm.normalized, axis);
            }
        }

        void AssignTiles()
        {
            _tile = new int[_b.W, _b.H];
            var rnd = new System.Random(_seed);
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    int t = rnd.Next(16);
                    for (int k = 0; k < 16; k++)
                    {
                        bool clash = (x > 0 && _tile[x - 1, z] == t) || (z > 0 && _tile[x, z - 1] == t) || (x > 0 && z > 0 && _tile[x - 1, z - 1] == t);
                        if (!clash) break;
                        t = (t + 5) % 16;
                    }
                    _tile[x, z] = t;
                }
        }

        static void AddPatch(MeshBuilder mb, Vector3 center, int tile, bool back, Color? tint = null)
        {
            const int N = 7;
            var rect = TexGen.QuiltRect(tile);
            int baseIdx = mb.Count;
            float H(float u, float v) => 0.014f + 0.058f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v)), 0.6f);
            Color col = tint ?? Color.white;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    float u = (float)i / N, v = (float)j / N;
                    float h = back ? -0.004f : H(u, v);
                    const float e = 0.02f;
                    Vector3 n = back ? Vector3.down : new Vector3(-(H(u + e, v) - H(u - e, v)) / (2f * e), 1f, -(H(u, v + e) - H(u, v - e)) / (2f * e)).normalized;
                    Vector3 p = center + new Vector3(u - 0.5f, h, v - 0.5f);
                    mb.Vert(p, n, col, new Vector2(Mathf.Lerp(rect.x, rect.z, u), Mathf.Lerp(rect.y, rect.w, v)));
                }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    int a = baseIdx + i * (N + 1) + j;
                    mb.Quad(a, a + N + 1, a + N + 2, a + 1, back ? Vector3.down : Vector3.up);
                }
        }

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
                    var mesh = PropFactory.Pillow(len, Palette.Hex("#FFF8F2"), Palette.Fabric[6]);
                    PropFactory.Spawn("Pillow", mesh, Look.VertexLit, transform, c + Vector3.up * 0.01f, 0f);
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
                            PropFactory.Spawn("Books", PropFactory.Books((x + z + _seed) % 4), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.04f, yaw);
                            break;
                        case CellKind.Teapot:
                            PropFactory.Spawn("Teapot", PropFactory.Teapot(), Look.Glossy, transform, Cell(c) + Vector3.up * 0.04f, yaw + 30f);
                            break;
                        case CellKind.Yarn:
                            PropFactory.Spawn("Yarn", PropFactory.Yarn(Palette.Yarn, Palette.YarnDark), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.03f, yaw);
                            break;
                        case CellKind.Clutter:
                        {
                            var go = PropFactory.Spawn("Clutter", PropFactory.Clutter(x * 3 + z * 5 + _seed), Look.VertexLit, transform, Cell(c) + Vector3.up * 0.05f, yaw * 3f);
                            var col = go.AddComponent<BoxCollider>();
                            col.center = new Vector3(0, 0.2f, 0); col.size = new Vector3(0.95f, 0.5f, 0.95f);
                            var tag = go.AddComponent<TapTag>(); tag.Kind = TapKind.Clutter; tag.Cell = c;
                            _clutter[c] = go;
                            var ghost = MakeTab("Ghost", Cell(c) + Vector3.up * 0.1f, TexGen.Icon.Ring, 0.8f, Palette.WithAlpha(Palette.Paper, 0.85f), false);
                            var gt = ghost.AddComponent<TapTag>(); gt.Kind = TapKind.Ghost; gt.Cell = c;
                            ghost.SetActive(false);
                            _ghost[c] = ghost;
                            break;
                        }
                    }
                }
        }

        GameObject MakeTab(string name, Vector3 pos, TexGen.Icon icon, float size, Color col, bool bubble)
        {
            var mb = new MeshBuilder();
            var r = TexGen.IconRect(icon);
            if (bubble)
            {
                var br = TexGen.IconRect(TexGen.Icon.Bubble);
                Quad(mb, Vector3.up * 0.0f, size * 1.25f, br, Color.white);
            }
            Quad(mb, Vector3.up * 0.005f, size, r, col);
            var go = PropFactory.Spawn(name, mb.ToMesh(name), Look.IconAlpha, transform, pos, 0f, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(Mathf.Max(0.9f, size * 1.2f), 0.4f, Mathf.Max(0.9f, size * 1.2f));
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

        // ------------------------------------------------------------------ flaps
        void BuildFlaps()
        {
            for (int f = 0; f < _b.flaps.Count; f++)
            {
                var cells = _b.flaps[f];
                // hinge: direction from flap cells towards the main quilt
                Vector2Int toBoard = Vector2Int.zero;
                foreach (var c in cells)
                    foreach (var d in Shapes.N4)
                    {
                        var n = c + d;
                        if (_b.Exists(n) && _b.kind[n.x, n.y] != CellKind.Flap) toBoard = d;
                    }
                if (toBoard == Vector2Int.zero) toBoard = new Vector2Int(0, -1);
                Vector3 centroid = Vector3.zero;
                foreach (var c in cells) centroid += Cell(c);
                centroid /= cells.Count;
                Vector3 dir = new Vector3(toBoard.x, 0, toBoard.y);
                // hinge line lies half a cell from the flap cells towards the board
                Vector3 hinge = centroid + dir * 0.5f;
                if (toBoard.x != 0)
                {
                    float hx = toBoard.x > 0 ? MaxX(cells) + 0.5f : MinX(cells) - 0.5f;
                    hinge = new Vector3(hx + 0.5f - _b.W * 0.5f - 0.5f, 0f, centroid.z);
                    hinge.x = (toBoard.x > 0 ? MaxX(cells) + 1 : MinX(cells)) - _b.W * 0.5f;
                }
                else
                {
                    hinge.z = (toBoard.y > 0 ? MaxZ(cells) + 1 : MinZ(cells)) - _b.H * 0.5f;
                    hinge.x = centroid.x;
                }
                Vector3 axis = Vector3.Cross(Vector3.up, dir); // rotation axis along the hinge

                var pivot = new GameObject("Flap" + f).transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = hinge;
                var front = new MeshBuilder();
                var back = new MeshBuilder();
                var sun = new MeshBuilder();
                foreach (var c in cells)
                {
                    Vector3 local = Cell(c) - hinge;
                    AddPatch(front, local, _tile[c.x, c.y], false);
                    AddPatch(back, local, 0, true, Palette.QuiltBack);
                    if (_b.sun[c.x, c.y])
                        sun.FlatQuad(local + Vector3.up * 0.082f, new Vector2(1.16f, 1.16f), SunTint, new Vector4(0, 0, 1, 1), Vector3.up);
                }
                var fr = PropFactory.Spawn("Front", front.ToMesh("FlapFront"), Look.Quilt, pivot, Vector3.zero, 0f, true);
                fr.GetComponent<MeshRenderer>().receiveShadows = true;
                PropFactory.Spawn("Back", back.ToMesh("FlapBack"), Look.VertexLit, pivot, Vector3.zero, 0f, false);
                if (sun.Count > 0) PropFactory.Spawn("Sun", sun.ToMesh("FlapSun"), Look.SunTintMat, pivot, Vector3.zero, 0f, false);
                _flapPivot.Add(pivot);
                _flapAxis.Add(axis);

                // folded edge roll along the hinge
                var roll = new MeshBuilder();
                Vector3 along = axis;
                float len = (toBoard.x != 0 ? (MaxZ(cells) - MinZ(cells) + 1) : (MaxX(cells) - MinX(cells) + 1)) - 0.1f;
                roll.Tube(new List<Vector3> { -along * len * 0.5f, along * len * 0.5f }, 0.075f, 0.075f, Palette.QuiltBack, 12, true);
                var rollGo = PropFactory.Spawn("FoldRoll", roll.ToMesh("Roll"), Look.VertexLit, transform, hinge + Vector3.up * 0.05f - dir * 0.03f, 0f);
                _flapRoll.Add(rollGo);

                var openTab = MakeTab("UnfoldTab", hinge - dir * 0.55f + Vector3.up * 0.16f, TexGen.Icon.Paw, 0.42f, Palette.Accent, true);
                var ot = openTab.AddComponent<TapTag>(); ot.Kind = TapKind.FlapOpen; ot.Flap = f;
                _flapOpenTab.Add(openTab);
                var closeTab = MakeTab("FoldTab", centroid - dir * 0.0f + Vector3.up * 0.14f - dir * (Mathf.Abs(toBoard.x) > 0 ? 0f : 0f) + (-dir) * 0.42f, TexGen.Icon.Ring, 0.45f, Palette.WithAlpha(Palette.Paper, 0.9f), false);
                closeTab.transform.localPosition = OuterEdge(cells, toBoard) + Vector3.up * 0.14f;
                var ct = closeTab.AddComponent<TapTag>(); ct.Kind = TapKind.FlapClose; ct.Flap = f;
                closeTab.SetActive(false);
                _flapCloseTab.Add(closeTab);
                SetFlap(f, _b.flapOpen[f], false);
            }
        }

        Vector3 OuterEdge(List<Vector2Int> cells, Vector2Int toBoard)
        {
            Vector3 c = Vector3.zero;
            foreach (var x in cells) c += Cell(x);
            c /= cells.Count;
            Vector3 away = new Vector3(-toBoard.x, 0, -toBoard.y);
            return c + away * 0.25f;
        }

        static int MinX(List<Vector2Int> l) { int m = int.MaxValue; foreach (var c in l) m = Mathf.Min(m, c.x); return m; }
        static int MaxX(List<Vector2Int> l) { int m = int.MinValue; foreach (var c in l) m = Mathf.Max(m, c.x); return m; }
        static int MinZ(List<Vector2Int> l) { int m = int.MaxValue; foreach (var c in l) m = Mathf.Min(m, c.y); return m; }
        static int MaxZ(List<Vector2Int> l) { int m = int.MinValue; foreach (var c in l) m = Mathf.Max(m, c.y); return m; }

        public void SetFlap(int f, bool open, bool animate)
        {
            if (f < 0 || f >= _flapPivot.Count) return;
            StopCoroutineSafe(f);
            if (animate) _flapAnims[f] = StartCoroutine(AnimateFlap(f, open));
            else
            {
                _flapPivot[f].localRotation = open ? Quaternion.identity : Quaternion.AngleAxis(180f, _flapAxis[f]);
                _flapPivot[f].localPosition = new Vector3(_flapPivot[f].localPosition.x, open ? 0f : -0.12f, _flapPivot[f].localPosition.z);
            }
            _flapRoll[f].SetActive(!open);
            _flapOpenTab[f].SetActive(!open);
            _flapCloseTab[f].SetActive(open);
            RebuildBinding();
        }

        readonly Dictionary<int, Coroutine> _flapAnims = new Dictionary<int, Coroutine>();

        void StopCoroutineSafe(int f)
        {
            if (_flapAnims.TryGetValue(f, out var co) && co != null) StopCoroutine(co);
            _flapAnims.Remove(f);
        }

        IEnumerator AnimateFlap(int f, bool open)
        {
            var p = _flapPivot[f];
            float from = open ? 180f : 0f, to = open ? 0f : 180f;
            float t = 0f;
            Vector3 lp = p.localPosition;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.55f);
                float e = open ? EaseOutBack(t) : t * t;
                float ang = Mathf.LerpUnclamped(from, to, e);
                p.localRotation = Quaternion.AngleAxis(ang, _flapAxis[f]);
                float y = Mathf.Lerp(open ? -0.12f : 0f, open ? 0f : -0.12f, Mathf.Clamp01(t * 1.6f));
                p.localPosition = new Vector3(lp.x, y + Mathf.Sin(t * Mathf.PI) * 0.15f, lp.z);
                yield return null;
            }
            p.localRotation = open ? Quaternion.identity : Quaternion.AngleAxis(180f, _flapAxis[f]);
            p.localPosition = new Vector3(lp.x, open ? 0f : -0.12f, lp.z);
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
            Vector3 start = Cell(c) + Vector3.up * 0.05f;
            Vector3 away = start.normalized; away.y = 0; if (away.sqrMagnitude < 0.01f) away = Vector3.right;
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
            Vector3 end = Cell(c) + Vector3.up * 0.05f;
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

        // ------------------------------------------------------------------ binding (piping around the active quilt)
        public void RebuildBinding()
        {
            if (_bindingRoot == null) return;
            foreach (Transform c in _bindingRoot) Destroy(c.gameObject);
            var mb = new MeshBuilder();
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!_b.Active(c)) continue;
                    // skip flap cells while their flap animates: binding follows the open state
                    Vector3 ctr = Cell(c);
                    foreach (var d in Shapes.N4)
                    {
                        if (_b.Active(c + d)) continue;
                        Vector3 n = new Vector3(d.x, 0, d.y);
                        Vector3 along = new Vector3(-d.y, 0, d.x);
                        Vector3 mid = ctr + n * 0.5f + Vector3.up * 0.035f;
                        mb.Tube(new List<Vector3> { mid - along * 0.53f, mid + along * 0.53f }, 0.06f, 0.06f, Palette.Binding, 10, true);
                    }
                }
            if (mb.Count > 0) PropFactory.Spawn("Piping", mb.ToMesh("Piping"), Look.VertexLit, _bindingRoot, Vector3.zero, 0f, true);
        }

        // ------------------------------------------------------------------ highlights
        Transform HL(int i)
        {
            while (_hl.Count <= i)
            {
                var mb = new MeshBuilder();
                mb.FlatQuad(Vector3.zero, new Vector2(1.05f, 1.05f), Color.white, new Vector4(0, 0, 1, 1), Vector3.up);
                var go = PropFactory.Spawn("HL", mb.ToMesh("HL"), Look.Highlight, _hlRoot, Vector3.zero, 0f, false);
                _hl.Add(go.transform);
                _hlR.Add(go.GetComponent<MeshRenderer>());
            }
            return _hl[i];
        }

        public void ShowPreview(Vector2Int[] cells, bool valid)
        {
            int n = 0;
            if (cells != null)
            {
                Color col = valid ? Palette.WithAlpha(Palette.Valid, 0.75f) : Palette.WithAlpha(Palette.Invalid, 0.6f);
                foreach (var c in cells)
                {
                    if (!_b.In(c)) continue;
                    var t = HL(n);
                    t.gameObject.SetActive(true);
                    t.localPosition = Cell(c) + Vector3.up * 0.1f;
                    _mpb.SetColor("_Color", col);
                    _hlR[n].SetPropertyBlock(_mpb);
                    n++;
                }
            }
            for (int i = n; i < _hl.Count; i++) _hl[i].gameObject.SetActive(false);
            if (cells == null && _hintCells != null && Time.time < _hintUntil) ShowHintNow();
        }

        public void HidePreview() => ShowPreview(null, true);

        public void ShowHint(Vector2Int[] cells, float seconds)
        {
            _hintCells = cells;
            _hintUntil = Time.time + seconds;
            ShowHintNow();
        }

        void ShowHintNow()
        {
            int n = 0;
            foreach (var c in _hintCells)
            {
                var t = HL(n);
                t.gameObject.SetActive(true);
                t.localPosition = Cell(c) + Vector3.up * 0.1f;
                n++;
            }
            for (int i = n; i < _hl.Count; i++) _hl[i].gameObject.SetActive(false);
        }

        void Update()
        {
            if (_hintCells != null)
            {
                if (Time.time < _hintUntil)
                {
                    float a = 0.35f + 0.35f * Mathf.Sin(Time.time * 7f);
                    _mpb.SetColor("_Color", Palette.WithAlpha(Palette.UiMustard, a));
                    for (int i = 0; i < _hintCells.Length && i < _hlR.Count; i++) _hlR[i].SetPropertyBlock(_mpb);
                }
                else
                {
                    _hintCells = null;
                    for (int i = 0; i < _hl.Count; i++) _hl[i].gameObject.SetActive(false);
                }
            }
            // gently bob the tabs so they read as tappable
            float bob = Mathf.Sin(Time.time * 3f) * 0.04f;
            foreach (var t in _flapOpenTab) if (t.activeSelf) t.transform.localScale = Vector3.one * (1f + bob);
        }
    }
}
