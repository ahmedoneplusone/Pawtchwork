using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The house rules on the quilt (chapter 12): open cardboard boxes in the living room, a knitted hot-water bottle in
    // the bed, the gap between two futons in the tatami room, the wet edge of the beach towel nearest the sea, sparks
    // by the campfire, picnic-blanket corners that flap in the breeze until a big cat lies on them, and the warm squares
    // in front of the cabin hearth. Each rule square also gets a little sign in its top-left corner (TexGen10.cs).
    public sealed partial class QuiltView
    {
        // the square outlines off for a moment (the Nap Studio's photo shows just the blanket and the cats)
        public void ShowFrames(bool on) { if (_frameRoot != null) _frameRoot.gameObject.SetActive(on); }

        sealed class Flutter { public Transform flap; public Vector2Int cell; public float phase, angle; }
        readonly List<Flutter> _flutter = new List<Flutter>();
        GameObject _rugGo;          // this quilt's rug (the old one may still be there this frame: Destroy waits)
        Material _warmMat;
        float _ruleMoteT;

        static Material Plain(int queue) => Look.Sprite("rulePlain" + queue, Texture2D.whiteTexture, false, queue);

        Color RuleFrame(int x, int z, Color plain)
        {
            if (!_b.HasRules) return plain;
            if (_b.wet[x, z]) return Palette.Hex("#7CC8F2");
            if (_b.warm[x, z]) return Palette.Hex("#EE5F22");
            if (_b.spark[x, z]) return Palette.Hex("#FF5A3C");
            if (_b.windy[x, z]) return Palette.Hex("#9FD8FF");
            return plain;
        }
        static Material MarkMat(string name) => Look.Sprite("ruleMark_" + name, TexGen.RuleMark(name), false, 3008);

        void BuildRules()
        {
            _flutter.Clear();
            if (_warmMat != null) { Destroy(_warmMat); _warmMat = null; }
            if (_b == null || !_b.HasRules) return;
            BuildBoxes();
            BuildFutonGaps();
            BuildBottles();
            BuildCellTints();
            BuildWindyCorners();
        }

        void CellBounds(System.Func<int, int, bool> pick, out int x0, out int z0, out int x1, out int z1)
        {
            x0 = z0 = int.MaxValue; x1 = z1 = int.MinValue;
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                    if (pick(x, z)) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
        }

        // ------------------------------------------------------------------ cardboard boxes (living room)
        void BuildBoxes()
        {
            if (!_b.HasBoxes) return;
            var seen = new HashSet<int>();
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    int r = _b.region[x, z];
                    if (!Board.IsBoxRegion(r) || !seen.Add(r)) continue;
                    CellBounds((i, j) => _b.region[i, j] == r, out int x0, out int z0, out int x1, out int z1);
                    Vector3 lo = Cell(x0, z0), hi = Cell(x1, z1);
                    float w = hi.x - lo.x + 1f, d = hi.z - lo.z + 1f;
                    Look.Inked(PropFactory.Spawn("Box" + r, CardboardBox(w, d), Look.VertexLit, transform, (lo + hi) * 0.5f, 0f));
                }
        }

        static readonly Dictionary<string, Mesh> _ruleMeshes = new Dictionary<string, Mesh>();

        // an open box: a shady floor just under the square frames, four low walls and four flaps leaning out
        static Mesh CardboardBox(float w, float d)
        {
            string key = "box" + w.ToString("F1") + "x" + d.ToString("F1");
            if (_ruleMeshes.TryGetValue(key, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            Color floorC = Palette.Hex("#B88247"), wallTop = Palette.Hex("#F0C98C"), wallSide = Palette.Hex("#D49F5D");
            Color flapC = Palette.Hex("#E4B473"), flapIn = Palette.Hex("#C99256"), tape = Palette.Hex("#F6E6C3");
            const float t = 0.055f, h = 0.2f, flapLen = 0.22f, lean = 34f;
            mb.FlatQuad(new Vector3(0f, 0.003f, 0f), new Vector2(w - 0.02f, d - 0.02f), floorC, new Vector4(0, 0, 1, 1), Vector3.up);
            System.Func<Vector3, Vector3, Color> wallPaint = (p, n) => n.y > 0.6f ? wallTop : wallSide;
            mb.RoundBox(new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), 0.02f, wallSide, 2, wallPaint);
            mb.RoundBox(new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), 0.02f, wallSide, 2, wallPaint);
            mb.RoundBox(new Vector3(0f, h * 0.5f, -d * 0.5f + t * 0.5f), new Vector3(w - t * 2f, h, t), 0.02f, wallSide, 2, wallPaint);
            mb.RoundBox(new Vector3(0f, h * 0.5f, d * 0.5f - t * 0.5f), new Vector3(w - t * 2f, h, t), 0.02f, wallSide, 2, wallPaint);
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side < 2;                       // the left and right flaps run along z
                float s = side % 2 == 0 ? -1f : 1f;
                Vector3 hinge = alongZ ? new Vector3(s * w * 0.5f, h, 0f) : new Vector3(0f, h, s * d * 0.5f);
                Quaternion rot = alongZ ? Quaternion.Euler(0f, 0f, -s * lean) : Quaternion.Euler(s * lean, 0f, 0f);
                float len = (alongZ ? d : w) - 0.08f;
                // the inner face (it faces up once the flap leans out) is a shade darker than the printed outside
                Vector3 inward = alongZ ? new Vector3(-s, 0f, 0f) : new Vector3(0f, 0f, -s);
                System.Func<Vector3, Vector3, Color> flapPaint = (p, n) => Vector3.Dot(n, inward) > 0.5f ? flapIn : flapC;
                mb.Xf = Matrix4x4.TRS(hinge, rot, Vector3.one);
                Vector3 size = alongZ ? new Vector3(0.02f, flapLen, len) : new Vector3(len, flapLen, 0.02f);
                mb.RoundBox(new Vector3(0f, flapLen * 0.5f, 0f), size, 0.008f, flapC, 1, flapPaint);
                // a torn strip of packing tape hanging off the long flaps
                if (alongZ == (d >= w))
                {
                    Vector3 tsz = alongZ ? new Vector3(0.026f, flapLen * 0.7f, 0.12f) : new Vector3(0.12f, flapLen * 0.7f, 0.026f);
                    mb.RoundBox(new Vector3(0f, flapLen * 0.62f, 0f), tsz, 0.006f, tape);
                }
            }
            mb.Xf = Matrix4x4.identity;
            m = mb.ToMesh("CardboardBox");
            _ruleMeshes[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ two futons (tatami room)
        void BuildFutonGaps()
        {
            if (!_b.HasFutons) return;
            var gap = new MeshBuilder();
            var shade = new MeshBuilder();
            Color dark = Palette.WithAlpha(Palette.Hex("#3B3149"), 0.9f), soft = Palette.WithAlpha(Palette.Hex("#3B3149"), 0.32f), piping = Palette.WithAlpha(Color.white, 0.8f);
            var uv = new Vector4(0, 0, 1, 1);
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    int r = _b.region[x, z];
                    if (r < 11 || !_b.Exists(new Vector2Int(x, z))) continue;
                    for (int k = 0; k < 2; k++)
                    {
                        bool vertical = k == 0;      // a gap between this square and the one to its right runs up the board
                        var n = new Vector2Int(x + (vertical ? 1 : 0), z + (vertical ? 0 : 1));
                        if (!_b.Exists(n) || _b.region[n.x, n.y] == r || _b.region[n.x, n.y] < 11) continue;
                        Vector3 mid = (Cell(x, z) + Cell(n)) * 0.5f;
                        Vector3 dir = vertical ? Vector3.forward : Vector3.right;
                        Vector3 a = mid - dir * 0.5f, b = mid + dir * 0.5f;
                        var back = vertical ? new Vector2Int(x, z - 1) : new Vector2Int(x - 1, z);
                        var fwd = vertical ? new Vector2Int(x, z + 1) : new Vector2Int(x + 1, z);
                        // where the gap meets the edge of the board it runs on to the edge of the futons
                        if (!_b.Exists(back)) a -= dir * (RugMargin + 0.06f);
                        if (!_b.Exists(fwd)) b += dir * (RugMargin + 0.06f);
                        Vector3 c = (a + b) * 0.5f;
                        float len = (b - a).magnitude;
                        Vector3 across = vertical ? Vector3.right : Vector3.forward;
                        Vector2 Sz(float wAcross) => vertical ? new Vector2(wAcross, len) : new Vector2(len, wAcross);
                        shade.FlatQuad(c + Vector3.up * 0.0061f, Sz(0.46f), soft, uv, Vector3.up);
                        gap.FlatQuad(c + Vector3.up * 0.0066f, Sz(0.085f), dark, uv, Vector3.up);
                        for (int s = -1; s <= 1; s += 2)
                            gap.FlatQuad(c + across * (0.085f * s) + Vector3.up * 0.0067f, Sz(0.024f), piping, uv, Vector3.up);
                    }
                }
            if (shade.Count > 0) PropFactory.Spawn("FutonShade", shade.ToMesh("FutonShade"), Look.Sprite("futonShade", TexGen.SoftSquare, false, 3001), transform, Vector3.zero, 0f, false);
            if (gap.Count > 0) PropFactory.Spawn("FutonGap", gap.ToMesh("FutonGap"), Plain(3003), transform, Vector3.zero, 0f, false);
        }

        // ------------------------------------------------------------------ the hot-water bottle (bedroom)
        void BuildBottles()
        {
            for (int bi = 0; bi < _b.bottles.Count; bi++)
            {
                int id = bi;
                CellBounds((i, j) => _b.bottleId[i, j] == id, out int x0, out int z0, out int x1, out int z1);
                float w = x1 - x0 + 1, d = z1 - z0 + 1;
                bool alongX = w >= d;
                Vector3 center = (Cell(x0, z0) + Cell(x1, z1)) * 0.5f;
                // the cap points away from the middle of the bed
                float yaw = alongX ? (center.x > 0f ? 180f : 0f) : (center.z > 0f ? 90f : -90f);
                var mesh = HotWaterBottle(alongX ? w : d, alongX ? d : w);
                Look.Inked(PropFactory.Spawn("HotWaterBottle", mesh, Look.VertexLit, transform, center + Vector3.up * 0.002f, yaw));
            }
        }

        // a knitted pink cover with ribs, the rubber neck and a stopper poking out at one end (built along -x .. +x)
        static Mesh HotWaterBottle(float len, float wid)
        {
            string key = "bottle" + len.ToString("F1") + "x" + wid.ToString("F1");
            if (_ruleMeshes.TryGetValue(key, out var m) && m != null) return m;
            float hl = len * 0.5f - 0.16f, hw = wid * 0.5f - 0.15f;
            Color knitA = Palette.Hex("#F7A6BA"), knitB = Palette.Hex("#EC86A1"), rubber = Palette.Hex("#E2577D"), stopper = Palette.Hex("#9E3D5C"), heart = Palette.Hex("#FFF2F5");
            float F(Vector3 p)
            {
                // the shoulders narrow towards the neck, like a real bottle
                float k = Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.x + hl) / (hl * 0.5f))));
                var q = new Vector3(p.x, p.y, p.z / k);
                float px = p.x / hl, pz = q.z / hw;
                float puff = Mathf.Clamp01(1f - px * px) * Mathf.Clamp01(1f - pz * pz);
                float body = Sdf.RoundBox(q - new Vector3(0f, 0.04f, 0f), new Vector3(hl, 0.03f, hw), 0.03f) * k - puff * 0.035f;
                float neck = Sdf.RoundBox(p - new Vector3(-hl - 0.06f, 0.045f, 0f), new Vector3(0.08f, 0.028f, 0.08f), 0.026f);
                float cap = Sdf.RoundBox(p - new Vector3(-hl - 0.16f, 0.05f, 0f), new Vector3(0.04f, 0.036f, 0.07f), 0.03f);
                return Mathf.Min(body, Mathf.Min(neck, cap));
            }
            var bounds = new Bounds(new Vector3(-0.1f, 0.06f, 0f), new Vector3(len + 0.3f, 0.26f, wid + 0.1f));
            m = SdfMesher.Build(F, bounds, 0.028f, (p, n) =>
            {
                if (p.x < -hl - 0.12f) return stopper;
                if (p.x < -hl + 0.01f) return rubber;
                // a little white heart knitted into the middle of the cover
                float hx = (p.z) / 0.16f, hy = (p.x - 0.02f) / 0.16f;
                if (n.y > 0.5f && HeartInside(hx, hy)) return heart;
                return Mathf.Repeat(p.z * 7f, 1f) < 0.5f ? knitA : knitB;
            }, "HotWaterBottle");
            _ruleMeshes[key] = m;
            return m;
        }

        static bool HeartInside(float x, float y)
        {
            x = Mathf.Abs(x);
            y += 0.45f;
            return (x * x + Mathf.Pow(y - Mathf.Sqrt(x), 2f)) < 0.42f;
        }

        // ------------------------------------------------------------------ wet towel, sparks, the warm hearth
        void BuildCellTints()
        {
            var wet = new MeshBuilder();
            var hot = new MeshBuilder();
            var sparks = new MeshBuilder();
            var foam = new MeshBuilder();
            var marks = new Dictionary<string, MeshBuilder>();
            var uv = new Vector4(0, 0, 1, 1);
            void Mark(string name, Vector3 p)
            {
                if (!marks.TryGetValue(name, out var mb)) marks[name] = mb = new MeshBuilder();
                mb.FlatQuad(p + new Vector3(-0.3f, 0.012f, 0.3f), new Vector2(0.3f, 0.3f), Color.white, uv, Vector3.up);
            }
            Color wetC = Palette.WithAlpha(Palette.Hex("#2F86C4"), _mood.night ? 0.5f : 0.46f);
            Color warmC = Palette.WithAlpha(Palette.Hex("#FF7428"), _mood.night ? 0.5f : 0.46f);
            Color sparkC = Palette.WithAlpha(Palette.Hex("#FF6A2A"), _mood.night ? 0.34f : 0.28f);
            Color foamC = Palette.WithAlpha(Color.white, 0.85f);
            var dot = TexGen.IconRect(TexGen.Icon.Dot);
            var rnd = new System.Random(_seed + 77);
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!_b.Exists(c)) continue;
                    Vector3 p = Cell(x, z);
                    if (_b.wet[x, z])
                    {
                        // the wet runs on to the end of the towel nearest the sea
                        bool edge = !_b.Exists(new Vector2Int(x, z + 1));
                        float ext = edge ? Mathf.Max(0f, RugRect.yMax - (p.z + 0.5f) - 0.06f) : 0f;
                        wet.FlatQuad(p + new Vector3(0f, 0.0062f, ext * 0.5f), new Vector2(1f, 1f + ext), wetC, uv, Vector3.up);
                        Mark("drop", p);
                        // a frill of foam where the tide stopped: along every side that meets a dry square
                        foreach (var dd in Shapes.N4)
                        {
                            var n = c + dd;
                            if (!_b.Exists(n) || _b.wet[n.x, n.y]) continue;
                            Vector3 side = new Vector3(dd.x, 0f, dd.y) * 0.5f;
                            Vector3 along = new Vector3(dd.y, 0f, dd.x);
                            for (int k = 0; k < 6; k++)
                            {
                                float t = (k + 0.5f) / 6f - 0.5f;
                                float sz = 0.1f + (float)rnd.NextDouble() * 0.08f;
                                Vector3 q = p + side * 0.96f + along * t + new Vector3(dd.x, 0f, dd.y) * ((float)rnd.NextDouble() - 0.5f) * 0.05f;
                                foam.FlatQuad(q + Vector3.up * 0.0068f, new Vector2(sz, sz), foamC, dot, Vector3.up);
                            }
                        }
                    }
                    if (_b.warm[x, z]) { hot.FlatQuad(p + Vector3.up * 0.0063f, new Vector2(1.06f, 1.06f), warmC, uv, Vector3.up); Mark("flame", p); }
                    if (_b.spark[x, z]) { sparks.FlatQuad(p + Vector3.up * 0.0063f, new Vector2(1.04f, 1.04f), sparkC, uv, Vector3.up); Mark("spark", p); }
                    if (_b.windy[x, z]) Mark("wind", p);
                }
            if (wet.Count > 0) PropFactory.Spawn("WetTowel", wet.ToMesh("WetTowel"), Plain(3001), transform, Vector3.zero, 0f, false);
            if (foam.Count > 0) PropFactory.Spawn("Foam", foam.ToMesh("Foam"), Look.IconAlpha, transform, Vector3.zero, 0f, false);
            if (hot.Count > 0)
            {
                // a tint, not a light: an additive glow washes out to white on a cream blanket
                _warmMat = new Material(Look.Sprite("hearthTint", TexGen.SoftSquare, false, 3004)) { name = "HearthGlow" };
                PropFactory.Spawn("HearthGlow", hot.ToMesh("HearthGlow"), _warmMat, transform, Vector3.zero, 0f, false);
            }
            if (sparks.Count > 0) PropFactory.Spawn("SparkGlow", sparks.ToMesh("SparkGlow"), Look.SunPatch, transform, Vector3.zero, 0f, false);
            foreach (var kv in marks) PropFactory.Spawn("Mark_" + kv.Key, kv.Value.ToMesh("Mark_" + kv.Key), MarkMat(kv.Key), transform, Vector3.zero, 0f, false);
        }

        // ------------------------------------------------------------------ windy picnic corners
        // the corner of the blanket beyond a windy corner square lifts and flutters until a big cat lies on that square
        void BuildWindyCorners()
        {
            var rugMat = _rugGo != null ? _rugGo.GetComponent<MeshRenderer>().sharedMaterial : Look.VertexLit;
            float rad = TexGen.RugCornerOf(RugKindFor(_set.place));
            for (int x = 0; x < _b.W; x++)
                for (int z = 0; z < _b.H; z++)
                {
                    if (!_b.windy[x, z]) continue;
                    bool left = !_b.Exists(new Vector2Int(x - 1, z)), right = !_b.Exists(new Vector2Int(x + 1, z));
                    bool down = !_b.Exists(new Vector2Int(x, z - 1)), up = !_b.Exists(new Vector2Int(x, z + 1));
                    if (!((left || right) && (down || up))) continue;     // only a real corner can flap
                    Vector3 C = new Vector3(left ? RugRect.xMin : RugRect.xMax, 0f, down ? RugRect.yMin : RugRect.yMax);
                    Vector3 ix = new Vector3(left ? 1f : -1f, 0f, 0f), iz = new Vector3(0f, 0f, down ? 1f : -1f);
                    const float L = 1.25f;
                    Vector3 p1 = C + ix * L, p2 = C + iz * L, mid = (p1 + p2) * 0.5f;
                    // the outline: along one edge, round the rug's own rounded corner, back along the other edge
                    var poly = new List<Vector3> { p1 };
                    Vector3 cr = C + (ix + iz) * rad;
                    for (int k = 0; k <= 8; k++)
                    {
                        float a = k / 8f * Mathf.PI * 0.5f;
                        poly.Add(cr - iz * (rad * Mathf.Cos(a)) - ix * (rad * Mathf.Sin(a)));
                    }
                    poly.Add(p2);
                    var pivot = new GameObject("WindyCorner").transform;
                    pivot.SetParent(transform, false);
                    pivot.localPosition = mid + Vector3.up * 0.004f;
                    pivot.localRotation = Quaternion.LookRotation((C - mid).normalized, Vector3.up);
                    var flap = new GameObject("Flap").transform;
                    flap.SetParent(pivot, false);
                    var inv = Quaternion.Inverse(pivot.localRotation);
                    var top = new MeshBuilder();
                    var under = new MeshBuilder();
                    Color backC = Palette.Hex("#E8DCCB");
                    int topC = top.Vert(Vector3.zero, Vector3.up, Color.white, RugUv(mid));
                    int botC = under.Vert(Vector3.zero, Vector3.down, backC, Vector2.zero);
                    for (int k = 0; k < poly.Count; k++)
                    {
                        Vector3 lp = inv * (poly[k] - mid);
                        top.Vert(lp, Vector3.up, Color.white, RugUv(poly[k]));
                        under.Vert(lp + Vector3.down * 0.002f, Vector3.down, backC, Vector2.zero);
                    }
                    // the top must wind clockwise seen from above: mirrored corners go round the other way
                    float area = 0f;
                    for (int k = 0; k < poly.Count; k++) { var a0 = poly[k]; var a1 = poly[(k + 1) % poly.Count]; area += a0.x * a1.z - a1.x * a0.z; }
                    bool cw = area < 0f;
                    for (int k = 0; k + 1 < poly.Count; k++)
                    {
                        if (cw) { top.Tri(topC, topC + 1 + k, topC + 2 + k); under.Tri(botC, botC + 2 + k, botC + 1 + k); }
                        else { top.Tri(topC, topC + 2 + k, topC + 1 + k); under.Tri(botC, botC + 1 + k, botC + 2 + k); }
                    }
                    PropFactory.Spawn("FlapTop", top.ToMesh("WindyTop"), rugMat, flap, Vector3.zero, 0f, true);
                    PropFactory.Spawn("FlapUnder", under.ToMesh("WindyUnder"), Look.VertexLit, flap, Vector3.zero, 0f, false);
                    _flutter.Add(new Flutter { flap = flap, cell = new Vector2Int(x, z), phase = x * 1.7f + z * 2.3f, angle = 20f });
                }
        }

        Vector2 RugUv(Vector3 p) => new Vector2((p.x - RugRect.center.x) / RugRect.width + 0.5f, (p.z - RugRect.center.y) / RugRect.height + 0.5f);

        void RulesTick()
        {
            float t = Time.time;
            foreach (var f in _flutter)
            {
                if (f.flap == null) continue;
                bool held = _b.occ[f.cell.x, f.cell.y] >= 0;
                float target = held ? 0f : 22f + 13f * Mathf.Sin(t * 2.4f + f.phase) + 6f * Mathf.Sin(t * 5.7f + f.phase * 2f);
                f.angle = Mathf.Lerp(f.angle, target, 1f - Mathf.Exp(-(held ? 10f : 6f) * Time.deltaTime));
                f.flap.localRotation = Quaternion.Euler(-Mathf.Max(0f, f.angle), 0f, 0f);
            }
            if (_warmMat != null)
            {
                float k = 0.82f + 0.12f * Mathf.Sin(t * 7.3f) + 0.07f * Mathf.Sin(t * 12.9f + 1.7f);
                _warmMat.SetColor("_Color", new Color(1f, 1f, 1f, k));
            }
            // embers rising off the sparky squares, a glint now and then on the wet towel
            if (!_b.HasRules || Fx.I == null) return;
            _ruleMoteT -= Time.deltaTime;
            if (_ruleMoteT > 0f) return;
            _ruleMoteT = 0.2f;
            for (int tries = 0; tries < 6; tries++)
            {
                int x = Random.Range(0, _b.W), z = Random.Range(0, _b.H);
                if (!_b.Exists(new Vector2Int(x, z))) continue;
                Vector3 p = Cell(x, z) + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.08f, 0.5f), Random.Range(-0.4f, 0.4f));
                if (_b.spark[x, z]) { Fx.I.Mote(p, Palette.Hex("#FF8A2A")); break; }
                if (_b.wet[x, z] && Random.value < 0.35f) { Fx.I.Mote(p, Palette.Hex("#BFE9FF")); break; }
                if (_b.warm[x, z] && Random.value < 0.4f) { Fx.I.Mote(p, Palette.Hex("#FFB066")); break; }
            }
        }
    }
}
