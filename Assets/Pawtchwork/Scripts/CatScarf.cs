using UnityEngine;

namespace Pawtchwork
{
    // Pudding's scarf: a fat knitted wrap round her neck, knotted on her right, and two knitted ends that hang from
    // the knot. The ends are little ropes of points (verlet) with weight: on the quilt they lie along her side, when
    // she is carried they dangle and swing, and when she is turned they swing round after her.
    public sealed partial class CatView
    {
        Transform _scarfWrap;
        Mesh[] _scarfMesh;
        Vector3[][] _scarfP, _scarfPrev;
        Vector3[] _scarfAnchorL, _scarfRestL;
        Vector3[] _rv, _rn; Color[] _rc; Vector2[] _ru0; Vector4[] _ru1;
        bool _scarfInit;
        Vector3 _scarfLast;
        float _scarfPuff;                 // she tucks her nose into it (Act.ScarfTuck)
        float _scarfK = 1f;
        // long, light ends that float: they drift and ripple in a little breeze even while she lies still
        const int ScarfN = 13;
        const float ScarfSeg = 0.072f, ScarfHalfW = 0.072f, ScarfThick = 0.016f;
        float _scarfLen = 1f;               // a kitten's ends are shorter, so they stay on her own square
        static readonly Color ScarfA = Palette.Hex("#FF7A90"), ScarfB = Palette.Hex("#FFF1E2");
        static Mesh _wrapMesh;

        public static Mesh ScarfWrapMesh()
        {
            if (_wrapMesh != null) return _wrapMesh;
            var mb = new MeshBuilder();
            var pts = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= 18; i++)
            {
                float ang = Mathf.Lerp(-84f, 84f, i / 18f) * Mathf.Deg2Rad;
                pts.Add(new Vector3(Mathf.Sin(ang) * 0.35f, Mathf.Cos(ang) * 0.3f - 0.27f, 0.03f - Mathf.Cos(ang) * 0.04f));
            }
            // knitted stripes round the band
            mb.Tube(pts, 0.075f, 0.075f, ScarfA, 14, true, t => (Mathf.FloorToInt(t * 11f) % 2 == 0) ? ScarfA : ScarfB);
            // the knot on her right
            mb.Ellipsoid(new Vector3(0.24f, 0.045f, -0.05f), new Vector3(0.09f, 0.08f, 0.085f), ScarfA, 14, 10);
            _wrapMesh = mb.ToMesh("ScarfWrap");
            CatFactory.SetPart(_wrapMesh, CatFactory.PartPlain);
            return _wrapMesh;
        }

        void BuildScarf()
        {
            Vector3 F = _headBase * Vector3.forward, R = _headBase * Vector3.right;
            _scarfK = _parts.single ? 0.82f : 1f;
            _scarfLen = _parts.single ? 0.4f : 0.6f;
            _scarfWrap = MeshChild("ScarfWrap", _squash, ScarfWrapMesh(), true);
            _scarfWrap.localPosition = _parts.chestPos + F * 0.04f;
            _scarfWrap.localRotation = _parts.chestRot;
            _scarfWrap.localScale = Vector3.one * _scarfK;
            Vector3 knot = _scarfWrap.localPosition + (R * 0.24f + Vector3.up * 0.04f - F * 0.05f) * _scarfK;
            _scarfAnchorL = new[] { knot - R * 0.02f, knot - F * 0.04f - R * 0.05f };
            // both ends hang down her own right side, over her tummy, inside her own squares
            _scarfRestL = new[] { (-F * 0.98f - R * 0.06f).normalized, (-F * 0.93f - R * 0.36f).normalized };

            int rows = ScarfN;
            _rv = new Vector3[rows * 4]; _rn = new Vector3[rows * 4]; _rc = new Color[rows * 4];
            _ru0 = new Vector2[rows * 4]; _ru1 = new Vector4[rows * 4];
            var tri = new int[(rows - 1) * 12];
            for (int i = 0; i < rows - 1; i++)
            {
                int a = i * 4, b = a + 4, o = i * 12;
                // top face (0,1) and bottom face (2,3)
                tri[o] = a; tri[o + 1] = b; tri[o + 2] = a + 1; tri[o + 3] = a + 1; tri[o + 4] = b; tri[o + 5] = b + 1;
                tri[o + 6] = a + 2; tri[o + 7] = a + 3; tri[o + 8] = b + 2; tri[o + 9] = a + 3; tri[o + 10] = b + 3; tri[o + 11] = b + 2;
            }
            for (int i = 0; i < rows; i++)
            {
                // vertex colours are read as linear by the cat shader (MeshBuilder stores them the same way)
                Color c = (i >= rows - 1 ? ScarfB : ((i / 2) % 2 == 0 ? ScarfB : ScarfA)).linear;
                for (int k = 0; k < 4; k++) { _rc[i * 4 + k] = c; _ru1[i * 4 + k] = new Vector4(0f, CatFactory.PartPlain, 0f, 0f); }
            }
            _scarfMesh = new Mesh[2];
            _scarfP = new Vector3[2][]; _scarfPrev = new Vector3[2][];
            for (int e = 0; e < 2; e++)
            {
                var m = new Mesh { name = "ScarfEnd" };
                m.MarkDynamic();
                m.vertices = _rv; m.normals = _rn; m.colors = _rc; m.uv = _ru0; m.SetUVs(1, _ru1);
                m.triangles = tri;
                _scarfMesh[e] = m;
                MeshChild(e == 0 ? "ScarfEndA" : "ScarfEndB", _squash, m, true);
                _scarfP[e] = new Vector3[ScarfN]; _scarfPrev[e] = new Vector3[ScarfN];
            }
        }

        Vector3 ScarfRestWorld(int e, int i)
        {
            Vector3 dir = Quaternion.AngleAxis((e == 0 ? 4.5f : -3.5f) * i, Vector3.up) * _scarfRestL[e];
            Vector3 local = _scarfAnchorL[e] + dir * (ScarfSeg * _scarfK * _scarfLen * i);
            local.y = _scarfAnchorL[e].y + 0.004f * i;
            return _squash.TransformPoint(local);
        }

        bool OverBody(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            var c = new Vector2Int(Mathf.RoundToInt(l.x), Mathf.RoundToInt(l.z));
            for (int i = 0; i < BodyCount && i < BaseCells.Length; i++) if (BaseCells[i] == c) return true;
            return false;
        }

        void UpdateScarf(float dt)
        {
            if (_scarfMesh == null) return;
            float h = Mathf.Min(dt, 1f / 30f);
            float sc = transform.lossyScale.x;
            float seg = ScarfSeg * _scarfK * _scarfLen * sc;
            float tw = Time.time;
            Vector3 a0 = _squash.TransformPoint(_scarfAnchorL[0]);
            if (!_scarfInit || (a0 - _scarfLast).sqrMagnitude > 2.25f)
            {
                _scarfInit = true;
                for (int e = 0; e < 2; e++)
                    for (int i = 0; i < ScarfN; i++) _scarfP[e][i] = _scarfPrev[e][i] = ScarfRestWorld(e, i);
            }
            _scarfLast = a0;
            float bodyTop = transform.position.y + 0.49f * sc;
            float floorY = SurfaceY + 0.03f;
            for (int e = 0; e < 2; e++)
            {
                var P = _scarfP[e]; var Q = _scarfPrev[e];
                P[0] = Q[0] = _squash.TransformPoint(_scarfAnchorL[e]);
                for (int i = 1; i < ScarfN; i++)
                {
                    Vector3 rest = ScarfRestWorld(e, i);
                    Vector3 v = (P[i] - Q[i]) * (Held ? 0.96f : 0.93f);
                    // light as a feather: little weight, a soft pull back towards her tummy, and a breeze that lifts
                    // and ripples the ends (more towards the tips)
                    float tip = i / (float)(ScarfN - 1);
                    Vector3 across = _squash.TransformDirection(_headBase * Vector3.right);
                    Vector3 breeze = across * (Mathf.Sin(tw * 1.7f - i * 0.55f + e * 1.3f) * 2.6f * tip)
                                   + Vector3.up * ((0.6f + Mathf.Sin(tw * 2.3f - i * 0.7f + e) * 0.9f) * tip);
                    Vector3 acc = Vector3.down * (Held ? 6f : 1.6f) + (rest - P[i]) * (Held ? 10f : 34f) + breeze * (Held ? 0.5f : 1f);
                    Q[i] = P[i];
                    P[i] += v + acc * (h * h);
                    float ground = OverBody(P[i]) ? bodyTop : floorY;
                    if (P[i].y < ground) P[i].y = ground;
                }
                for (int it = 0; it < 4; it++)
                    for (int i = 1; i < ScarfN; i++)
                    {
                        Vector3 d = P[i] - P[i - 1];
                        float len = d.magnitude;
                        if (len < 1e-5f) continue;
                        Vector3 fix = d * ((len - seg) / len);
                        if (i == 1) P[i] -= fix;
                        else { P[i] -= fix * 0.5f; P[i - 1] += fix * 0.5f; }
                    }
                // never longer than it was knitted, however fast she is swept along
                for (int i = 1; i < ScarfN; i++)
                {
                    Vector3 d = P[i] - P[i - 1];
                    if (d.sqrMagnitude <= seg * seg * 1.1f) continue;
                    Vector3 to = P[i - 1] + d.normalized * seg;
                    Q[i] += to - P[i];
                    P[i] = to;
                }
                // and never far from where it hangs, so the ends can't fold up on themselves or cross a neighbour
                for (int i = 1; i < ScarfN; i++)
                {
                    Vector3 rest = ScarfRestWorld(e, i);
                    Vector3 off = P[i] - rest;
                    float room = seg * i * (Held ? 0.7f : 0.22f);
                    if (off.sqrMagnitude <= room * room) continue;
                    Vector3 to = rest + off.normalized * room;
                    Q[i] += to - P[i];
                    P[i] = to;
                }
                // the knitted ribbon along the points, in the cat's own space
                for (int i = 0; i < ScarfN; i++)
                {
                    Vector3 p = _squash.InverseTransformPoint(P[i]);
                    Vector3 dir = i < ScarfN - 1 ? P[i + 1] - P[i] : P[i] - P[i - 1];
                    dir = _squash.InverseTransformDirection(dir);
                    if (dir.sqrMagnitude < 1e-8f) dir = Vector3.back;
                    dir.Normalize();
                    Vector3 across = Vector3.Cross(Vector3.up, dir);
                    if (across.sqrMagnitude < 0.01f) across = Vector3.right;
                    across.Normalize();
                    Vector3 nrm = Vector3.Cross(dir, across).normalized;
                    if (nrm.y < 0f) nrm = -nrm;
                    float w = ScarfHalfW * _scarfK * (i == ScarfN - 1 ? 1.1f : 1f);
                    int b = i * 4;
                    _rv[b] = p - across * w + nrm * ScarfThick; _rv[b + 1] = p + across * w + nrm * ScarfThick;
                    _rv[b + 2] = p - across * w - nrm * ScarfThick; _rv[b + 3] = p + across * w - nrm * ScarfThick;
                    _rn[b] = _rn[b + 1] = nrm; _rn[b + 2] = _rn[b + 3] = -nrm;
                }
                _scarfMesh[e].vertices = _rv;
                _scarfMesh[e].normals = _rn;
                _scarfMesh[e].RecalculateBounds();
            }
            if (_scarfWrap != null)
                _scarfWrap.localScale = new Vector3(1f + 0.1f * _scarfPuff, 1f + 0.3f * _scarfPuff, 1f + 0.1f * _scarfPuff) * _scarfK;
        }
    }
}
