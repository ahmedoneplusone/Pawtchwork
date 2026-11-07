using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    public static class Layout
    {
        public const float FloorY = -1.3f;
        public const float BedMargin = 0.45f;
        public const float HeadSpace = 1.45f;
        public const float TrayGap = 0.95f;      // distance from the bed's foot to the waiting rug
        public static float BedBottomZ(int h) => -h * 0.5f - BedMargin;
        public static float BedTopZ(int h) => h * 0.5f + HeadSpace;
        public static float TrayTopZ(int h) => BedBottomZ(h) - TrayGap;
    }

    // The cozy bedroom around the quilt: floorboards, bed, headboard, pillows, nightstands, lamp, plants,
    // wallpaper, the waiting rug, light shafts and drifting dust motes. Rebuilt per level size and chapter.
    public sealed class RoomView : MonoBehaviour
    {
        readonly List<Transform> _beams = new List<Transform>();
        Palette.Mood _mood;
        int _chapter;
        Bounds _moteVolume;
        float _moteTimer;
        Transform _steam;
        float _steamTimer;
        public Bounds FrameBounds { get; private set; }

        public void Build(int w, int h, int chapter, Palette.Mood mood, Rect tray)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            _beams.Clear();
            _mood = mood; _chapter = chapter;
            float fy = Layout.FloorY;
            float zb = Layout.BedBottomZ(h), zt = Layout.BedTopZ(h);
            float bw = w + Layout.BedMargin * 2f;
            float depth = zt - zb;
            float zc = (zt + zb) * 0.5f;

            // floor
            var mb = new MeshBuilder();
            float half = 40f;
            int a = mb.Vert(new Vector3(-half, fy, -half), Vector3.up, mood.floorTint, new Vector2(-half, -half));
            int b = mb.Vert(new Vector3(half, fy, -half), Vector3.up, mood.floorTint, new Vector2(half, -half));
            int d = mb.Vert(new Vector3(half, fy, half), Vector3.up, mood.floorTint, new Vector2(half, half));
            int e = mb.Vert(new Vector3(-half, fy, half), Vector3.up, mood.floorTint, new Vector2(-half, half));
            mb.Quad(a, b, d, e, Vector3.up);
            var floor = PropFactory.Spawn("Floor", mb.ToMesh("Floor"), Look.FloorMat, transform, Vector3.zero, 0f, false);
            floor.GetComponent<MeshRenderer>().receiveShadows = true;

            // back wall with baseboard
            float wallZ = zt + 0.75f;
            mb.Clear();
            a = mb.Vert(new Vector3(-half, fy, wallZ), Vector3.back, Color.white, new Vector2(-half * 0.5f, 0f));
            b = mb.Vert(new Vector3(half, fy, wallZ), Vector3.back, Color.white, new Vector2(half * 0.5f, 0f));
            d = mb.Vert(new Vector3(half, fy + 8f, wallZ), Vector3.back, Color.white, new Vector2(half * 0.5f, 4f));
            e = mb.Vert(new Vector3(-half, fy + 8f, wallZ), Vector3.back, Color.white, new Vector2(-half * 0.5f, 4f));
            mb.Quad(a, b, d, e, Vector3.back);
            PropFactory.Spawn("Wall", mb.ToMesh("Wall"), Look.WallMat, transform, Vector3.zero, 0f, false);
            mb.Clear();
            mb.RoundBox(new Vector3(0f, fy + 0.18f, wallZ - 0.06f), new Vector3(half * 2f, 0.36f, 0.12f), 0.04f, Palette.Trim, 2);
            PropFactory.Spawn("Baseboard", mb.ToMesh("Baseboard"), Look.VertexLit, transform, Vector3.zero);

            // bed
            mb.Clear();
            mb.RoundBox(new Vector3(0f, -0.29f, zc), new Vector3(bw, 0.56f, depth), 0.16f, Palette.Linen, 3, (p, n) =>
                n.y < 0.5f ? Palette.LinenShade : Palette.Linen);
            PropFactory.Spawn("Mattress", mb.ToMesh("Mattress"), Look.VertexLit, transform, Vector3.zero);
            mb.Clear();
            mb.RoundBox(new Vector3(0f, -0.66f, zc), new Vector3(bw + 0.24f, 0.32f, depth + 0.24f), 0.07f, Palette.Wood, 2);
            // legs
            foreach (var lx in new[] { -1f, 1f })
                foreach (var lz in new[] { zb - 0.05f, zt + 0.05f })
                    mb.RoundBox(new Vector3(lx * (bw * 0.5f + 0.02f), (fy - 0.66f) * 0.5f - 0.1f, lz), new Vector3(0.2f, -0.66f - fy + 0.1f, 0.2f), 0.05f, Palette.WoodDark, 2);
            // footboard
            mb.RoundBox(new Vector3(0f, -0.55f, zb - 0.2f), new Vector3(bw + 0.32f, 0.58f, 0.2f), 0.09f, Palette.Wood, 2);
            // headboard: frame + panel
            mb.RoundBox(new Vector3(0f, 0.2f, zt + 0.2f), new Vector3(bw + 0.36f, 2.6f, 0.24f), 0.2f, Palette.Wood, 3);
            mb.RoundBox(new Vector3(0f, 0.45f, zt + 0.06f), new Vector3(bw - 0.3f, 1.3f, 0.06f), 0.12f, Palette.WoodLight, 2);
            PropFactory.Spawn("BedFrame", mb.ToMesh("BedFrame"), Look.VertexLit, transform, Vector3.zero);

            // big pillows at the head of the bed
            float pw = Mathf.Max(1.1f, w * 0.5f - 0.12f);
            var pm = PropFactory.BigPillow(pw);
            PropFactory.Spawn("PillowL", pm, Look.VertexLit, transform, new Vector3(-pw * 0.5f - 0.06f, -0.02f, zt - 0.6f), -4f);
            PropFactory.Spawn("PillowR", pm, Look.VertexLit, transform, new Vector3(pw * 0.5f + 0.06f, -0.02f, zt - 0.62f), 5f);

            // soft shadow under the bed
            mb.Clear();
            mb.FlatQuad(new Vector3(0f, fy + 0.006f, zc), new Vector2(bw + 1.6f, depth + 1.4f), Palette.WithAlpha(Palette.Shadow, 0.45f), new Vector4(0, 0, 1, 1), Vector3.up);
            PropFactory.Spawn("BedShadow", mb.ToMesh("BedShadow"), Look.Highlight, transform, Vector3.zero, 0f, false);

            // nightstands
            float nx = bw * 0.5f + 0.95f;
            float nz = zt - 0.35f;
            float ntop = -0.12f;
            foreach (var side in new[] { -1f, 1f })
            {
                mb.Clear();
                mb.RoundBox(new Vector3(side * nx, (fy + ntop) * 0.5f, nz), new Vector3(1.25f, ntop - fy, 1.0f), 0.09f, Palette.WoodLight, 2);
                mb.RoundBox(new Vector3(side * nx, ntop - 0.45f, nz - 0.5f), new Vector3(0.95f, 0.36f, 0.04f), 0.03f, Palette.Wood, 2);
                mb.Ellipsoid(new Vector3(side * nx, ntop - 0.45f, nz - 0.54f), new Vector3(0.06f, 0.06f, 0.04f), Palette.Brass, 10, 6);
                PropFactory.Spawn("Nightstand", mb.ToMesh("Nightstand"), Look.VertexLit, transform, Vector3.zero);
            }
            bool lampOn = chapter == 3;
            PropFactory.Spawn("Lamp", PropFactory.Lamp(lampOn), Look.VertexLit, transform, new Vector3(-nx - 0.15f, ntop, nz + 0.1f), 0f);
            PropFactory.Spawn("Books", PropFactory.Books(5), Look.VertexLit, transform, new Vector3(-nx + 0.32f, ntop, nz - 0.18f), 18f);
            if (chapter == 2)
            {
                PropFactory.Spawn("Mug", PropFactory.Mug(), Look.VertexLit, transform, new Vector3(nx - 0.2f, ntop, nz - 0.1f), 30f);
                _steam = new GameObject("Steam").transform;
                _steam.SetParent(transform, false);
                _steam.localPosition = new Vector3(nx - 0.2f, ntop + 0.32f, nz - 0.1f);
            }
            else _steam = null;
            PropFactory.Spawn("Plant", PropFactory.Plant(chapter), Look.VertexLit, transform, new Vector3(nx + 0.12f, ntop, nz + 0.12f), 20f);

            // lamp glow
            if (lampOn)
            {
                mb.Clear();
                mb.FlatQuad(new Vector3(-nx - 0.15f, ntop + 0.02f, nz + 0.1f), new Vector2(3.4f, 3.4f), Palette.WithAlpha(Palette.Lamp, 0.55f), TexGen.IconRect(TexGen.Icon.Puff), Vector3.up);
                PropFactory.Spawn("LampGlow", mb.ToMesh("Glow"), Look.FxAdd, transform, Vector3.zero, 0f, false);
                var shadeGlow = Look.Lit("lampShade", null, 0f, 0f);
                shadeGlow.SetColor("_Emission", (Palette.Lamp * 1.6f).linear);
                PropFactory.Spawn("LampShine", PropFactory.Lamp(true), shadeGlow, transform, new Vector3(-nx - 0.15f, ntop, nz + 0.1f), 0f, false).transform.localScale = Vector3.one * 1.001f;
                // fairy lights along the headboard
                mb.Clear();
                int nb = Mathf.RoundToInt(bw * 2.2f);
                for (int i = 0; i <= nb; i++)
                {
                    float t = (float)i / nb;
                    float x = Mathf.Lerp(-bw * 0.5f - 0.1f, bw * 0.5f + 0.1f, t);
                    float y = 1.32f - Mathf.Sin(Mathf.Repeat(t * 4f, 1f) * Mathf.PI) * 0.28f;
                    Color c = i % 3 == 0 ? Palette.Lamp : (i % 3 == 1 ? Palette.Hex("#FFB4C2") : Palette.Hex("#BDE6C8"));
                    mb.Ellipsoid(new Vector3(x, y, zt + 0.02f), Vector3.one * 0.055f, c * 2.2f, 8, 6);
                }
                var bulbs = Look.Lit("bulbs", null, 0f, 0f);
                bulbs.SetColor("_Emission", new Color(0.9f, 0.75f, 0.55f).linear);
                PropFactory.Spawn("FairyLights", mb.ToMesh("Bulbs"), bulbs, transform, Vector3.zero, 0f, false);
            }

            // corner plants and floor decor
            PropFactory.Spawn("BigPlant", PropFactory.Plant(7), Look.VertexLit, transform, new Vector3(-nx - 1.6f, fy, nz + 0.3f), 0f).transform.localScale = Vector3.one * 2.1f;
            PropFactory.Spawn("Slipper", PropFactory.Clutter(1), Look.VertexLit, transform, new Vector3(bw * 0.5f + 0.5f, fy, zb + 0.2f), 70f);
            PropFactory.Spawn("Slipper2", PropFactory.Clutter(1), Look.VertexLit, transform, new Vector3(bw * 0.5f + 0.75f, fy, zb + 0.55f), 95f);
            PropFactory.Spawn("FloorYarn", PropFactory.Yarn(Palette.Fabric[3], Palette.Hex("#C98088")), Look.VertexLit, transform, new Vector3(-bw * 0.5f - 0.7f, fy, zb - 0.1f), 40f);

            // waiting rug
            mb.Clear();
            Vector2 rc = tray.center;
            float rx = tray.width * 0.5f + 0.75f, rz = tray.height * 0.5f + 0.55f;
            mb.Xf = Matrix4x4.TRS(new Vector3(rc.x, fy + 0.008f, rc.y), Quaternion.identity, new Vector3(rx, 1f, rz));
            mb.Disc(Vector3.zero, 1f, Color.white, Color.white, 64);
            mb.Xf = Matrix4x4.identity;
            var rug = PropFactory.Spawn("Rug", mb.ToMesh("Rug"), Look.RugMat, transform, Vector3.zero, 0f, false);
            rug.GetComponent<MeshRenderer>().receiveShadows = true;

            // light shafts from the window (upper left)
            Vector3 ldir = Quaternion.Euler(mood.angles.x, mood.angles.y, 0f) * Vector3.forward;
            for (int i = 0; i < 3; i++)
            {
                var beam = new GameObject("Beam" + i).transform;
                beam.SetParent(transform, false);
                Vector3 target = new Vector3(-w * 0.25f + i * 1.3f, 0f, h * 0.1f - i * 0.7f);
                beam.localPosition = target - ldir * 5f;
                var bm = new MeshBuilder();
                Color bc = Palette.WithAlpha(mood.beam, (0.06f + 0.03f * i) * mood.beamStrength);
                int q0 = bm.Vert(new Vector3(-0.5f, 0f, 0f), Vector3.up, bc, new Vector2(0, 0));
                int q1 = bm.Vert(new Vector3(0.5f, 0f, 0f), Vector3.up, bc, new Vector2(1, 0));
                int q2 = bm.Vert(new Vector3(0.5f, 0f, 1f), Vector3.up, bc, new Vector2(1, 1));
                int q3 = bm.Vert(new Vector3(-0.5f, 0f, 1f), Vector3.up, bc, new Vector2(0, 1));
                bm.Quad(q0, q1, q2, q3, Vector3.up);
                var bgo = beam.gameObject;
                bgo.AddComponent<MeshFilter>().sharedMesh = bm.ToMesh("Beam");
                var mr = bgo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Look.Beam;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beam.localScale = new Vector3(0.9f + i * 0.35f, 1f, 10f);
                beam.rotation = Quaternion.LookRotation(ldir, Vector3.up);
                _beams.Add(beam);
            }
            _moteVolume = new Bounds(new Vector3(0f, 0.8f, 0f), new Vector3(w + 2f, 1.6f, h + 2f));

            var fb = new Bounds(new Vector3(0f, 0f, zc), new Vector3(bw + 0.4f, 0.5f, depth + 0.4f));
            fb.Encapsulate(new Vector3(rc.x - rx, fy, rc.y - rz));
            fb.Encapsulate(new Vector3(rc.x + rx, fy, rc.y - rz));
            fb.Encapsulate(new Vector3(0f, 0.3f, zt + 0.2f));
            FrameBounds = fb;
        }

        // turn each shaft around its own axis so its face points at the camera
        public void OrientBeams(Camera cam)
        {
            foreach (var b in _beams)
            {
                Vector3 axis = b.forward;
                Vector3 toCam = (cam.transform.position - b.position);
                Vector3 nrm = (toCam - Vector3.Dot(toCam, axis) * axis).normalized;
                b.rotation = Quaternion.LookRotation(axis, nrm);
            }
        }

        void Update()
        {
            if (Fx.I == null) return;
            _moteTimer -= Time.deltaTime;
            if (_moteTimer <= 0f && _mood.beamStrength > 0.2f)
            {
                _moteTimer = 0.18f;
                Vector3 p = new Vector3(Random.Range(_moteVolume.min.x, _moteVolume.max.x), Random.Range(_moteVolume.min.y, _moteVolume.max.y), Random.Range(_moteVolume.min.z, _moteVolume.max.z));
                Fx.I.Mote(p, _mood.beam);
            }
            if (_steam != null)
            {
                _steamTimer -= Time.deltaTime;
                if (_steamTimer <= 0f)
                {
                    _steamTimer = 0.35f;
                    Fx.I.Emit(_steam.position, new Vector3(Random.Range(-0.05f, 0.05f), 0.35f, 0f), 1.6f, 0.08f, 0.28f,
                        Palette.WithAlpha(Color.white, 0.35f), Palette.WithAlpha(Color.white, 0f), TexGen.Icon.Puff, false, 0f, 0.3f, 0f, 1.5f);
                }
            }
        }
    }
}
