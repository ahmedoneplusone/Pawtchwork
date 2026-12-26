using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Tiny batched billboard particle system (hearts, puffs, sparkles, zzz, confetti, dust motes).
    public sealed class Fx : MonoBehaviour
    {
        public static Fx I;

        struct P
        {
            public Vector3 pos, vel;
            public float life, max, size0, size1, rot, spin, grav, drag, wobble, phase;
            public Color col0, col1;
            public TexGen.Icon icon;
            public bool twinkle;
        }

        readonly List<P> _alpha = new List<P>(256), _add = new List<P>(256);
        Mesh _meshA, _meshB;
        readonly List<Vector3> _v = new List<Vector3>(1024);
        readonly List<Vector2> _uv = new List<Vector2>(1024);
        readonly List<Color> _c = new List<Color>(1024);
        readonly List<int> _t = new List<int>(1536);
        Camera _cam;

        void Awake()
        {
            I = this;
            _meshA = Child("FxAlpha", Look.FxAlpha);
            _meshB = Child("FxAdd", Look.FxAdd);
        }

        Mesh Child(string n, Material m)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = n };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = 2500;     // over the cut-out cats
            return mesh;
        }

        public void Emit(Vector3 pos, Vector3 vel, float life, float size0, float size1, Color c0, Color c1, TexGen.Icon icon,
            bool additive = false, float grav = 0f, float drag = 0f, float spin = 0f, float wobble = 0f)
        {
            var p = new P
            {
                pos = pos, vel = vel, life = 0f, max = Mathf.Max(0.05f, life), size0 = size0, size1 = size1,
                col0 = c0, col1 = c1, icon = icon, grav = grav, drag = drag, spin = spin, rot = Random.Range(-0.3f, 0.3f),
                wobble = wobble, phase = Random.value * 10f
            };
            (additive ? _add : _alpha).Add(p);
        }

        public void Puff(Vector3 pos, int n, float radius = 0.5f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + Random.value * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a));
                Emit(pos + d * radius * 0.4f, d * Random.Range(0.8f, 1.6f), Random.Range(0.35f, 0.55f), 0.16f, 0.42f,
                    Palette.WithAlpha(Palette.Trim, 0.85f), Palette.WithAlpha(Palette.Trim, 0f), TexGen.Icon.Puff, false, 0f, 3.5f);
            }
        }

        public void Hearts(Vector3 pos, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.9f, 1.4f), Random.Range(-0.2f, 0.2f));
                Emit(pos + Random.insideUnitSphere * 0.12f, v, Random.Range(0.9f, 1.3f), 0.18f, 0.3f,
                    Palette.Heart, Palette.WithAlpha(Palette.Heart, 0f), TexGen.Icon.Heart, false, -0.3f, 1.2f, 0f, 2.2f);
            }
        }

        public void Sparkles(Vector3 pos, int n, Color c, float spread = 0.4f)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Random.insideUnitSphere * 1.4f + Vector3.up * 0.9f;
                Emit(pos + Random.insideUnitSphere * spread, v, Random.Range(0.4f, 0.8f), 0.22f, 0.02f,
                    c, Palette.WithAlpha(c, 0f), TexGen.Icon.Sparkle, true, -1.5f, 2.2f, Random.Range(-4f, 4f));
            }
        }

        // a glint that swells and fades where it is, like light catching something shiny
        public void Twinkle(Vector3 pos, float size, Color c, float life = 0.7f)
        {
            _add.Add(new P
            {
                pos = pos, vel = Vector3.zero, life = 0f, max = Mathf.Max(0.1f, life), size0 = size, size1 = size, col0 = c, col1 = c,
                icon = TexGen.Icon.Sparkle, rot = Random.Range(-0.3f, 0.3f), spin = Random.Range(-1.4f, 1.4f), twinkle = true
            });
        }

        public void Zzz(Vector3 pos)
        {
            Color z = Palette.Hex("#5C9DFF");
            Emit(pos, new Vector3(0.18f, 0.45f, 0.05f), 2.2f, 0.14f, 0.28f,
                Palette.WithAlpha(z, 1f), Palette.WithAlpha(z, 0f), TexGen.Icon.Zzz, false, 0f, 0.4f, 0.2f, 1.2f);
        }

        public void Grumble(Vector3 pos)
        {
            Emit(pos, new Vector3(0f, 0.35f, 0f), 1.0f, 0.2f, 0.26f,
                Palette.WithAlpha(Palette.Hex("#9A8FB8"), 0.95f), Palette.WithAlpha(Palette.Hex("#9A8FB8"), 0f), TexGen.Icon.Broken, false, 0f, 0.5f, 0f, 1f);
        }

        public void Confetti(Vector3 center, float spread, int n)
        {
            Color[] bright = { Palette.Accent, Palette.Heart, Palette.Hex("#FFC94D"), Palette.UiSage, Palette.Fabric[4], Palette.Fabric[6] };
            for (int i = 0; i < n; i++)
            {
                Color c = bright[Random.Range(0, bright.Length)];
                var icon = Random.value < 0.25f ? TexGen.Icon.Heart : (Random.value < 0.5f ? TexGen.Icon.Paw : TexGen.Icon.Dot);
                Vector3 p = center + new Vector3(Random.Range(-spread, spread), Random.Range(2.5f, 4.5f), Random.Range(-spread, spread));
                Emit(p, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.6f), Random.Range(-0.4f, 0.4f)), Random.Range(2.4f, 3.4f),
                    0.2f, 0.2f, c, Palette.WithAlpha(c, 0.0f), icon, false, -2.2f, 1.6f, Random.Range(-5f, 5f), 3f);
            }
        }

        // one snowflake, drifting down for a few seconds
        public void Snowflake(Vector3 pos, float size)
        {
            var c = new Color(1f, 1f, 1f, 0.9f);
            Emit(pos, new Vector3(Random.Range(-0.35f, 0.15f), -0.55f, Random.Range(-0.75f, -0.3f)), Random.Range(5f, 7.5f), size, size, c, Palette.WithAlpha(c, 0f), TexGen.Icon.Dot, false, 0f, 0f, Random.Range(-1f, 1f), 0.6f);
        }

        public void Mote(Vector3 pos, Color c)
        {
            Emit(pos, new Vector3(Random.Range(-0.04f, 0.06f), Random.Range(0.02f, 0.08f), Random.Range(-0.04f, 0.04f)), Random.Range(3f, 6f),
                0.045f, 0.03f, Palette.WithAlpha(c, 0.0f), Palette.WithAlpha(c, 0f), TexGen.Icon.Puff, true, 0f, 0f, 0f, 0.4f);
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Build(_alpha, _meshA, dt);
            Build(_add, _meshB, dt);
        }

        void Build(List<P> list, Mesh mesh, float dt)
        {
            _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear();
            Vector3 right = _cam.transform.right, up = _cam.transform.up;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                p.life += dt;
                if (p.life >= p.max) { list.RemoveAt(i); continue; }
                p.vel += Vector3.down * p.grav * dt;
                p.vel *= 1f / (1f + p.drag * dt);
                p.pos += p.vel * dt;
                p.rot += p.spin * dt;
                list[i] = p;
            }
            foreach (var p in list)
            {
                float t = p.life / p.max;
                float size = Mathf.Lerp(p.size0, p.size1, t);
                // pop in
                size *= Mathf.Clamp01(p.life / 0.08f);
                Color col = Color.Lerp(p.col0, p.col1, t * t);
                if (p.icon == TexGen.Icon.Puff && p.size0 < 0.06f) // motes fade in and out
                    col.a = Mathf.Sin(t * Mathf.PI) * 0.75f;
                if (p.twinkle) { size = p.size0 * Mathf.Sin(t * Mathf.PI); col = p.col0; }
                Vector3 pos = p.pos + right * Mathf.Sin(p.phase + p.life * 3f) * p.wobble * 0.05f;
                float cs = Mathf.Cos(p.rot), sn = Mathf.Sin(p.rot);
                Vector3 r = (right * cs + up * sn) * size, u = (-right * sn + up * cs) * size;
                var rect = TexGen.IconRect(p.icon);
                int b = _v.Count;
                _v.Add(pos - r - u); _v.Add(pos + r - u); _v.Add(pos + r + u); _v.Add(pos - r + u);
                _uv.Add(new Vector2(rect.x, rect.y)); _uv.Add(new Vector2(rect.z, rect.y)); _uv.Add(new Vector2(rect.z, rect.w)); _uv.Add(new Vector2(rect.x, rect.w));
                _c.Add(col); _c.Add(col); _c.Add(col); _c.Add(col);
                _t.Add(b); _t.Add(b + 2); _t.Add(b + 1); _t.Add(b); _t.Add(b + 3); _t.Add(b + 2);
            }
            mesh.Clear();
            mesh.SetVertices(_v);
            mesh.SetUVs(0, _uv);
            mesh.SetColors(_c);
            mesh.SetTriangles(_t, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
        }

        public void ClearAll() { _alpha.Clear(); _add.Clear(); }
    }
}
