using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // One squishy cat: assembles the generated parts and owns every bit of its motion
    // (springy squash & stretch, breathing, blinking, tail sway, lean while carried, purr, expressions).
    public sealed class CatView : MonoBehaviour
    {
        public int Index;
        public CatDef Def;
        public int Rot;
        public bool Placed;
        public Vector2Int Anchor;
        public bool Held;
        public bool HeadOnPillow;
        public bool OnPillow;
        public Vector2Int[] BaseCells;
        public float SurfaceY;

        CatParts _parts;
        Transform _squash, _body, _head, _tail, _eyeL, _eyeR, _shadow, _bubbleRoot;
        GameObject _happyEyes, _sleepyEyes, _mouthW, _mouthO;
        Quaternion _headBase, _tailBase;
        Vector3 _headPosBase;

        Vector3 _pos, _posTarget, _posVel;
        float _yaw, _yawTarget, _yawVel;
        float _scale = 1f, _scaleTarget = 1f, _scaleVel;
        Vector3 _sq = Vector3.one, _sqVel;
        Vector2 _lean, _leanVel;
        float _hop, _hopT = 1f, _hopHeight;
        Vector3 _hopFrom;
        float _breath, _blinkTimer, _blinkT = -1f, _purrT, _zTimer, _grumbleTimer, _happyT, _lookT, _headYaw, _headYawTarget;
        bool _allMet;
        readonly List<Bubble> _bubbles = new List<Bubble>();

        public Vector3 Position => _pos;
        public bool AllMet => _allMet;
        public float Scale => _scale;

        sealed class Bubble
        {
            public Transform root;
            public GameObject check, cross;
            public Wish wish;
            public MeshRenderer bg;
            public BoxCollider hit;
        }

        public Vector2Int[] CurrentCells(Vector2Int anchor, int rot)
        {
            var res = new Vector2Int[BaseCells.Length];
            for (int i = 0; i < BaseCells.Length; i++) res[i] = anchor + Shapes.Rot(BaseCells[i], rot);
            return res;
        }

        public Vector2Int[] BoardCells => Placed ? CurrentCells(Anchor, Rot) : null;

        // footprint of the current rotation, relative to the pivot
        public void Footprint(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(1e3f, 1e3f); max = new Vector2(-1e3f, -1e3f);
            foreach (var c in BaseCells)
            {
                var r = Shapes.Rot(c, Rot);
                min = Vector2.Min(min, new Vector2(r.x - 0.5f, r.y - 0.5f));
                max = Vector2.Max(max, new Vector2(r.x + 0.5f, r.y + 0.5f));
            }
        }

        public void Init(CatDef def, int index)
        {
            Def = def;
            Index = index;
            BaseCells = Shapes.Cells[def.shape];
            _parts = CatFactory.Build(def.shape, def.coat);
            _breath = Random.value * 10f;
            _blinkTimer = Random.Range(1.5f, 4f);
            _lookT = Random.Range(1f, 3f);

            _squash = NewChild("Squash", transform);
            _body = MeshChild("Body", _squash, _parts.body, Look.Fur);
            _head = NewChild("Head", _squash);
            _head.localPosition = _headPosBase = _parts.headPos;
            _head.localRotation = _headBase = _parts.headRot;
            _head.localScale = Vector3.one * _parts.headScale;
            MeshChild("HeadMesh", _head, _parts.head, Look.Fur);
            MeshChild("Face", _head, _parts.face, Look.VertexLit, false);
            _mouthW = MeshChild("MouthW", _head, _parts.mouthW, Look.VertexLit, false).gameObject;
            _mouthO = MeshChild("MouthO", _head, _parts.mouthO, Look.VertexLit, false).gameObject;
            _mouthO.SetActive(false);
            _eyeL = MeshChild("EyeL", _head, _parts.eye, Look.Glossy, false);
            _eyeL.localPosition = _parts.eyeL; _eyeL.localRotation = _parts.eyeRotL;
            _eyeR = MeshChild("EyeR", _head, _parts.eye, Look.Glossy, false);
            _eyeR.localPosition = _parts.eyeR; _eyeR.localRotation = _parts.eyeRotR;
            _happyEyes = MeshChild("EyesHappy", _head, _parts.eyesHappy, Look.VertexLit, false).gameObject;
            _sleepyEyes = MeshChild("EyesSleepy", _head, _parts.eyesSleepy, Look.VertexLit, false).gameObject;
            _happyEyes.SetActive(false); _sleepyEyes.SetActive(false);
            var tailPivot = NewChild("TailPivot", _squash);
            tailPivot.localPosition = _parts.tailRoot;
            tailPivot.localRotation = _tailBase = _parts.tailRot;
            _tail = tailPivot;
            MeshChild("TailMesh", tailPivot, _parts.tail, Look.Fur);

            // touch targets: one box per cell
            var hit = NewChild("Hit", transform);
            foreach (var c in BaseCells)
            {
                var bc = hit.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(c.x, 0.3f, c.y);
                bc.size = new Vector3(1.0f, 0.75f, 1.0f);
            }

            // soft contact shadow
            var mb = new MeshBuilder();
            foreach (var c in BaseCells)
                mb.FlatQuad(new Vector3(c.x, 0f, c.y), new Vector2(1.25f, 1.25f), Palette.WithAlpha(Palette.Shadow, 0.38f), new Vector4(0, 0, 1, 1), Vector3.up);
            _shadow = MeshChild("ContactShadow", transform, mb.ToMesh("Shadow"), Look.Highlight, false);
            _shadow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _bubbleRoot = NewChild("Bubbles", transform);
        }

        static Transform NewChild(string n, Transform parent)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Transform MeshChild(string n, Transform parent, Mesh mesh, Material mat, bool shadows = true)
        {
            var t = NewChild(n, parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return t;
        }

        // ------------------------------------------------------------------ wishes
        public void BuildBubbles(CatView[] all)
        {
            foreach (Transform c in _bubbleRoot) Destroy(c.gameObject);
            _bubbles.Clear();
            if (Def.wishes == null) return;
            foreach (var w in Def.wishes)
            {
                var b = new Bubble { wish = w };
                b.root = NewChild("Wish_" + w.type, _bubbleRoot);
                var mb = new MeshBuilder();
                AddBillboardQuad(mb, Vector3.zero, 0.64f, TexGen.Icon.Bubble, Color.white, 0f);
                AddBillboardQuad(mb, Vector3.zero, 0.42f, IconFor(w.type), Color.white, -0.01f);
                if ((w.type == WishType.Friend || w.type == WishType.Avoid) && w.other >= 0 && w.other < all.Length)
                {
                    var oc = Palette.Coats[all[w.other].Def.coat % Palette.Coats.Length];
                    AddBillboardQuad(mb, new Vector3(-0.2f, -0.18f, 0f), 0.24f, TexGen.Icon.Dot, Palette.Hex("#5C4A63"), -0.02f);
                    AddBillboardQuad(mb, new Vector3(-0.2f, -0.18f, 0f), 0.19f, TexGen.Icon.Dot, oc.baseC, -0.03f);
                    AddBillboardQuad(mb, new Vector3(-0.2f, -0.18f, 0f), 0.1f, TexGen.Icon.Dot, oc.mark, -0.04f);
                }
                var go = b.root.gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Bubble");
                b.bg = go.AddComponent<MeshRenderer>();
                b.bg.sharedMaterial = Look.IconOnTop;
                b.bg.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.check = BadgeChild(b.root, TexGen.Icon.Check);
                b.cross = BadgeChild(b.root, TexGen.Icon.Cross);
                b.check.SetActive(false); b.cross.SetActive(false);
                b.hit = go.AddComponent<BoxCollider>();
                b.hit.size = new Vector3(0.6f, 0.6f, 0.1f);
                go.AddComponent<WishTag>().Set(this, w);
                _bubbles.Add(b);
            }
        }

        GameObject BadgeChild(Transform parent, TexGen.Icon icon)
        {
            var t = NewChild("Badge", parent);
            var mb = new MeshBuilder();
            AddBillboardQuad(mb, new Vector3(0.2f, 0.2f, 0f), 0.24f, icon, Color.white, -0.05f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Badge");
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Look.IconOnTop;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t.gameObject;
        }

        static void AddBillboardQuad(MeshBuilder mb, Vector3 c, float size, TexGen.Icon icon, Color col, float z)
        {
            var r = TexGen.IconRect(icon);
            float h = size * 0.5f;
            int a = mb.Vert(c + new Vector3(-h, -h, z), Vector3.back, col, new Vector2(r.x, r.y));
            int b = mb.Vert(c + new Vector3(h, -h, z), Vector3.back, col, new Vector2(r.z, r.y));
            int d = mb.Vert(c + new Vector3(h, h, z), Vector3.back, col, new Vector2(r.z, r.w));
            int e = mb.Vert(c + new Vector3(-h, h, z), Vector3.back, col, new Vector2(r.x, r.w));
            mb.Tri(a, d, b); mb.Tri(a, e, d);
        }

        public static TexGen.Icon IconFor(WishType t)
        {
            switch (t)
            {
                case WishType.Sun: return TexGen.Icon.Sun;
                case WishType.Shade: return TexGen.Icon.Cloud;
                case WishType.Pillow: return TexGen.Icon.Pillow;
                case WishType.Friend: return TexGen.Icon.Heart;
                case WishType.Avoid: return TexGen.Icon.Broken;
                case WishType.Yarn: return TexGen.Icon.Yarn;
                default: return TexGen.Icon.Snug;
            }
        }

        // returns true if this update newly satisfied the cat
        public bool SetWishStates(bool[] met, bool placed)
        {
            bool all = placed;
            for (int i = 0; i < _bubbles.Count; i++)
            {
                bool m = placed && met[i];
                _bubbles[i].check.SetActive(m);
                _bubbles[i].cross.SetActive(placed && !met[i]);
                all &= met[i];
            }
            bool newly = all && !_allMet;
            _allMet = all;
            if (newly) { _happyT = 2.6f; _purrT = 1.1f; }
            return newly;
        }

        public void ShowBubbles(bool show) { _bubbleRoot.gameObject.SetActive(show); }

        // ------------------------------------------------------------------ motion API
        public void Teleport(Vector3 pos, int rot, float scale)
        {
            _pos = _posTarget = pos; _posVel = Vector3.zero;
            Rot = rot; _yaw = _yawTarget = rot * 90f; _yawVel = 0f;
            _scale = _scaleTarget = scale; _scaleVel = 0f;
            Apply();
        }

        public void MoveTo(Vector3 pos, float scale, bool hop, float hopHeight = 0.9f)
        {
            _posTarget = pos;
            _scaleTarget = scale;
            if (hop)
            {
                _hopFrom = _pos;
                _hopT = 0f;
                _hopHeight = hopHeight;
            }
        }

        public void SetRotation(int rot, bool spin = true)
        {
            int diff = ((rot - Rot) % 4 + 4) % 4;
            Rot = rot;
            _yawTarget += diff * 90f;
            if (spin) { _sqVel += new Vector3(-1.5f, 3.5f, -1.5f); }
        }

        public void SetHeld(bool held)
        {
            Held = held;
            if (held)
            {
                _sqVel += new Vector3(-3.5f, 6f, -3.5f);
                _hopT = 1f;
            }
            _mouthO.SetActive(held);
            _mouthW.SetActive(!held);
        }

        public void DragTo(Vector3 pos) { _posTarget = pos; }

        public void Land(float strength = 1f)
        {
            _sq = new Vector3(1f + 0.16f * strength, 1f - 0.3f * strength, 1f + 0.16f * strength);
            _sqVel = Vector3.zero;
        }

        public void Nope()
        {
            _leanVel += new Vector2(0f, 14f);
            _sqVel += new Vector3(2f, -2f, 2f);
        }

        public void Celebrate(float delay)
        {
            _purrT = 1.6f + delay;
            _sqVel += new Vector3(-2f, 5f, -2f) * 0.6f;
            _happyT = 3.5f;
        }

        public Vector3 HeadWorld => _head != null ? _head.position : transform.position;

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            float t = Time.time;

            // position
            Vector3 prev = _pos;
            if (Held)
            {
                float k = 1f - Mathf.Exp(-22f * dt);
                _pos = Vector3.Lerp(_pos, _posTarget, k);
                _posVel = (_pos - prev) / Mathf.Max(dt, 1e-4f);
            }
            else if (_hopT < 1f)
            {
                _hopT = Mathf.Min(1f, _hopT + dt / 0.38f);
                float e = 1f - (1f - _hopT) * (1f - _hopT);
                Vector3 p = Vector3.Lerp(_hopFrom, _posTarget, e);
                p.y += Mathf.Sin(_hopT * Mathf.PI) * _hopHeight;
                _pos = p;
                _posVel = (_pos - prev) / Mathf.Max(dt, 1e-4f);
                if (_hopT >= 1f) Land(0.8f);
            }
            else
            {
                // critically damped follow
                float w = 18f;
                Vector3 a = (_posTarget - _pos) * (w * w) - _posVel * (2f * w);
                _posVel += a * dt;
                _pos += _posVel * dt;
            }

            // yaw spring (slight overshoot)
            {
                float k = 260f, d = 22f;
                _yawVel += ((_yawTarget - _yaw) * k - _yawVel * d) * dt;
                _yaw += _yawVel * dt;
            }
            // scale
            {
                float k = 200f, d = 24f;
                _scaleVel += ((_scaleTarget - _scale) * k - _scaleVel * d) * dt;
                _scale += _scaleVel * dt;
            }
            // squash spring (bouncy)
            {
                Vector3 target = Held ? new Vector3(0.95f, 1.08f, 0.95f) : Vector3.one;
                float k = 320f, d = 13f;
                _sqVel += ((target - _sq) * k - _sqVel * d) * dt;
                _sq += _sqVel * dt;
            }
            // lean toward motion while carried
            {
                Vector2 vel = new Vector2(_posVel.x, _posVel.z);
                Vector2 target = Held ? Vector2.ClampMagnitude(vel * 3.2f, 22f) : Vector2.zero;
                float k = 180f, d = 11f;
                _leanVel += ((target - _lean) * k - _leanVel * d) * dt;
                _lean += _leanVel * dt;
            }

            // breathing
            bool sleepy = Placed && _allMet && _happyT <= 0f;
            _breath += dt * Mathf.PI * 2f / (sleepy ? 3.6f : 2.6f);
            float s = Mathf.Sin(_breath);
            _body.localScale = new Vector3(1f + 0.012f * s, 1f + (sleepy ? 0.055f : 0.035f) * s, 1f + 0.012f * s);
            _head.localPosition = _headPosBase + Vector3.up * (0.012f * s + (HeadOnPillow ? 0.07f : 0f));

            // purr shiver
            Vector3 shiver = Vector3.zero;
            if (_purrT > 0f)
            {
                _purrT -= dt;
                shiver = new Vector3(Mathf.Sin(t * 150f), 0f, Mathf.Cos(t * 130f)) * 0.006f;
            }

            // head look / wiggle
            _lookT -= dt;
            if (_lookT <= 0f)
            {
                _lookT = Random.Range(2.2f, 5f);
                _headYawTarget = (Placed && _allMet) ? 0f : Random.Range(-14f, 14f);
            }
            float wig = Held ? Mathf.Sin(t * 14f) * 7f : 0f;
            _headYaw = Mathf.Lerp(_headYaw, _headYawTarget, 1f - Mathf.Exp(-4f * dt));
            float nod = Mathf.Sin(_breath) * 2f + (_purrT > 0f ? Mathf.Sin(t * 9f) * 4f : 0f);
            _head.localRotation = _headBase * Quaternion.Euler(nod, _headYaw + wig, 0f);

            // tail
            float amp = Held ? 24f : (_allMet && Placed ? 7f : 11f);
            float freq = Held ? 7f : (_allMet && Placed ? 1.2f : 2.1f);
            _tail.localRotation = _tailBase * Quaternion.Euler(0f, Mathf.Sin(t * freq + Index) * amp, 0f);

            // eyes / expressions
            if (_happyT > 0f) _happyT -= dt;
            bool happyFace = Placed && _allMet && _happyT > 0f;
            bool sleepFace = sleepy;
            _happyEyes.SetActive(happyFace && !Held);
            _sleepyEyes.SetActive(sleepFace && !Held);
            bool open = !(happyFace || sleepFace) || Held;
            _eyeL.gameObject.SetActive(open);
            _eyeR.gameObject.SetActive(open);
            if (open)
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f && _blinkT < 0f) { _blinkT = 0f; _blinkTimer = Random.Range(2.2f, 5.5f); }
                float lid = 1f;
                if (_blinkT >= 0f)
                {
                    _blinkT += dt;
                    lid = 1f - 0.88f * Mathf.Sin(Mathf.Clamp01(_blinkT / 0.15f) * Mathf.PI);
                    if (_blinkT > 0.15f) _blinkT = -1f;
                }
                float wide = Held ? 1.18f : 1f;
                _eyeL.localScale = new Vector3(wide, 1f, lid * wide);
                _eyeR.localScale = new Vector3(wide, 1f, lid * wide);
            }

            // ambient emotes
            if (sleepFace && !Held)
            {
                _zTimer -= dt;
                if (_zTimer <= 0f) { _zTimer = Random.Range(2.6f, 4.2f); Fx.I?.Zzz(HeadWorld + Vector3.up * 0.35f + Vector3.right * 0.15f); }
            }
            if (Placed && !_allMet && !Held)
            {
                _grumbleTimer -= dt;
                if (_grumbleTimer <= 0f) { _grumbleTimer = Random.Range(3.5f, 6f); _sqVel += new Vector3(0.8f, -1.2f, 0.8f); }
            }

            Apply(shiver);

            // keep wish bubbles above the head, facing the camera
            var cam = Camera.main;
            if (cam != null && _bubbles.Count > 0)
            {
                Vector3 basePos = HeadWorld + Vector3.up * (0.55f * _scale + 0.12f);
                Vector3 right = cam.transform.right;
                Vector3 up = cam.transform.up;
                float bob = Mathf.Sin(t * 2.2f + Index) * 0.03f;
                for (int i = 0; i < _bubbles.Count; i++)
                {
                    float off = (i - (_bubbles.Count - 1) * 0.5f) * 0.68f * _scale;
                    var br = _bubbles[i].root;
                    br.position = basePos + right * off + up * (bob + 0.12f);
                    br.rotation = cam.transform.rotation;
                    br.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, _scale) / Mathf.Max(0.2f, _scale);
                }
            }
        }

        void Apply(Vector3 extra = default)
        {
            transform.position = _pos + extra + Vector3.up * (OnPillow && Placed && !Held ? 0.04f : 0f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            transform.localScale = Vector3.one * Mathf.Max(0.05f, _scale);
            if (_squash != null)
            {
                Quaternion lean = Quaternion.Inverse(transform.rotation) * Quaternion.Euler(_lean.y, 0f, -_lean.x) * transform.rotation;
                _squash.localRotation = lean;
                _squash.localScale = new Vector3(Mathf.Max(0.3f, _sq.x), Mathf.Max(0.3f, _sq.y), Mathf.Max(0.3f, _sq.z));
            }
            if (_shadow != null)
            {
                // contact shadow stays on the surface below the cat
                _shadow.position = new Vector3(transform.position.x, SurfaceY + 0.015f, transform.position.z);
                float lift = Mathf.Clamp01((_pos.y - SurfaceY) / 1.2f);
                _shadow.localScale = Vector3.one * Mathf.Lerp(1f, 0.8f, lift);
            }
        }
    }
}
