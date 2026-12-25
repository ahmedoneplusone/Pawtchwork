using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // v1.3 night campsite: a forest clearing lit by a crackling fire, a glowing tent and lanterns. The waiting cats
    // lounge on a striped wool blanket inside the lantern light; pines frame the clearing, ferns, mossy rocks, pine
    // cones and grass tufts fill the ground, fairy lights hang over the camp and fireflies drift around.
    public sealed partial class RoomView
    {
        readonly List<Vector2> _lanternSpots = new List<Vector2>();
        readonly List<Vector2> _lanternPosts = new List<Vector2>();   // real lanterns (not the tent door): baked spokes
        readonly List<Transform> _bulbGlows = new List<Transform>();
        readonly List<Vector3> _bulbScale = new List<Vector3>();
        Rect _view;
        bool _hasView;

        // ------------------------------------------------------------------ what the gameplay camera will show
        // (the same solve as GameController.FrameCamera, so props can hug the real screen edges)
        Rect ViewRect(Bounds b)
        {
            var gc = GameController.I;
            float fov = gc != null ? gc.CameraFov : 30f, pitch = gc != null ? gc.CameraPitch : 80f;
            Quaternion rot = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right, up = rot * Vector3.up;
            Vector3 center = b.center;
            float aspect = Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float tanV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            Vector2 vmin = new Vector2(0.025f, 0.012f), vmax = new Vector2(0.975f, 0.862f);
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            float dist = 20f;
            for (int iter = 0; iter < 4; iter++)
            {
                float lo = 3f, hi = 100f;
                for (int k = 0; k < 32; k++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (ViewFits(corners, center - fwd * mid, rot, tanV, aspect, vmin, vmax)) hi = mid; else lo = mid;
                }
                dist = hi;
                Vector2 cmin = new Vector2(9, 9), cmax = new Vector2(-9, -9);
                foreach (var c in corners)
                {
                    Vector2 vp = ViewProject(c, center - fwd * dist, rot, tanV, aspect);
                    cmin = Vector2.Min(cmin, vp); cmax = Vector2.Max(cmax, vp);
                }
                Vector2 cc = (cmin + cmax) * 0.5f, target = (vmin + vmax) * 0.5f;
                float vh = 2f * dist * tanV, vw = vh * aspect;
                center += right * ((cc.x - target.x) * vw) + up * ((cc.y - target.y) * vh);
            }
            Vector3 cam = center - fwd * dist;
            float xmin = -1e6f, xmax = 1e6f, zmin = 1e6f, zmax = -1e6f;
            for (int i = 0; i < 4; i++)
            {
                float vx = (i & 1) == 0 ? 0f : 1f, vy = (i & 2) == 0 ? 0f : 1f;
                Vector3 dir = rot * new Vector3((vx - 0.5f) * 2f * tanV * aspect, (vy - 0.5f) * 2f * tanV, 1f);
                if (dir.y > -1e-4f) continue;
                float t = (Layout.FloorY - cam.y) / dir.y;
                Vector3 h = cam + dir * t;
                if (vx < 0.5f) xmin = Mathf.Max(xmin, h.x); else xmax = Mathf.Min(xmax, h.x);
                zmin = Mathf.Min(zmin, h.z); zmax = Mathf.Max(zmax, h.z);
            }
            return Rect.MinMaxRect(xmin, zmin, xmax, zmax);
        }

        static bool ViewFits(Vector3[] corners, Vector3 camPos, Quaternion rot, float tanV, float aspect, Vector2 vmin, Vector2 vmax)
        {
            foreach (var c in corners)
            {
                Vector3 l = Quaternion.Inverse(rot) * (c - camPos);
                if (l.z < 0.6f) return false;
                float x = 0.5f + 0.5f * l.x / (l.z * tanV * aspect);
                float y = 0.5f + 0.5f * l.y / (l.z * tanV);
                if (x < vmin.x || x > vmax.x || y < vmin.y || y > vmax.y) return false;
            }
            return true;
        }

        static Vector2 ViewProject(Vector3 p, Vector3 camPos, Quaternion rot, float tanV, float aspect)
        {
            Vector3 l = Quaternion.Inverse(rot) * (p - camPos);
            if (l.z < 0.1f) return new Vector2(-9, -9);
            return new Vector2(0.5f + 0.5f * l.x / (l.z * tanV * aspect), 0.5f + 0.5f * l.y / (l.z * tanV));
        }

        // ------------------------------------------------------------------ helpers
        readonly List<Transform> _flameBoards = new List<Transform>();
        readonly List<Vector3> _flameBoardScale = new List<Vector3>();
        Quaternion _camRot = Quaternion.identity;

        // the campfire as camera-facing storybook flames (a top-down camera only ever sees the top of a 3D flame)
        void FireCamp(Vector3 pos, float scale, float glowSize)
        {
            var gc = GameController.I;
            _camRot = Quaternion.Euler(gc != null ? gc.CameraPitch : 80f, 0f, 0f);
            _flameBoards.Clear(); _flameBoardScale.Clear();
            var mat = Look.Sprite("flameSprite", TexGen.FlameSprite, false, 3070);
            Vector3[] offs = { new Vector3(0f, 0f, 0f), new Vector3(-0.17f, 0f, 0.05f), new Vector3(0.18f, 0f, -0.02f) };
            float[] sizes = { 1f, 0.62f, 0.68f };
            for (int i = 0; i < offs.Length; i++)
            {
                var mb = new MeshBuilder();
                float w = 0.62f * sizes[i] * scale, h = 1.0f * sizes[i] * scale;
                int a = mb.Vert(new Vector3(-w * 0.5f, 0f, 0f), Vector3.back, Color.white, new Vector2(0f, 0f));
                int b = mb.Vert(new Vector3(w * 0.5f, 0f, 0f), Vector3.back, Color.white, new Vector2(1f, 0f));
                int c = mb.Vert(new Vector3(w * 0.5f, h, 0f), Vector3.back, Color.white, new Vector2(1f, 1f));
                int d = mb.Vert(new Vector3(-w * 0.5f, h, 0f), Vector3.back, Color.white, new Vector2(0f, 1f));
                mb.Tri(a, d, c); mb.Tri(a, c, b);
                var go = PropFactory.Spawn("Flame" + i, mb.ToMesh("FlameBoard"), mat, transform, pos + offs[i] + Vector3.up * 0.05f, 0f, false);
                go.transform.rotation = _camRot;
                _flameBoards.Add(go.transform); _flameBoardScale.Add(go.transform.localScale);
            }
            Glow(pos, glowSize, Palette.Hex("#FFB25A"), 0.55f, true);
            Glow(pos, glowSize * 0.42f, Palette.Hex("#FFD27A"), 0.6f, true);
            _firePos = pos; _hasFire = true;
        }

        void CampLantern(Vector3 pos, bool onStump)
        {
            float fy = Layout.FloorY;
            Vector3 top = pos;
            if (onStump)
            {
                Prop("LanternStump", DecorFactory.StumpTable(), new Vector3(pos.x, fy, pos.z), Random.Range(0f, 90f), 0.62f);
                top = new Vector3(pos.x, fy + 0.236f, pos.z);
            }
            Prop("Lantern", DecorFactory.Lantern(), top, 0f, 1.2f, null, !onStump);
            Prop("LanternGlow", DecorFactory.LanternGlass(), top, 0f, 1.21f, Emissive("lanternGlass", Palette.Lamp, 2f), false);
            Glow(new Vector3(pos.x, fy, pos.z), 3.2f, Palette.Lamp, 0.42f, true);
            _lanternSpots.Add(new Vector2(pos.x, pos.z));
            _lanternPosts.Add(new Vector2(pos.x, pos.z));
        }

        void StringOfLights(List<Vector3> path, float step)
        {
            DecorFactory.StringLights(path, step, out var wire, out var bulbs, out var spots);
            Prop("LightWire", wire, Vector3.zero, 0f, 1f, null, false);
            Prop("LightBulbs", bulbs, Vector3.zero, 0f, 1f, Emissive("fairyBulb", Palette.Hex("#FFC86A"), 2.6f), false);
            foreach (var p in spots)
            {
                var g = new MeshBuilder();
                g.FlatQuad(Vector3.zero, new Vector2(0.9f, 0.9f), Palette.WithAlpha(Palette.Hex("#FFC86A"), 0.16f), TexGen.IconRect(TexGen.Icon.Puff), Vector3.up);
                var go = PropFactory.Spawn("BulbGlow", g.ToMesh("BulbGlow"), Look.FxAdd, transform, new Vector3(p.x, Layout.FloorY + 0.035f, p.z), 0f, false);
                _bulbGlows.Add(go.transform); _bulbScale.Add(go.transform.localScale);
            }
        }

        // a sagging garland between two points (droops towards the bottom of the screen so it reads from above)
        static List<Vector3> Garland(Vector3 a, Vector3 b, float sag, int n = 16)
        {
            var pts = new List<Vector3>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, s = 4f * t * (1f - t);
                pts.Add(Vector3.Lerp(a, b, t) + new Vector3(0f, -sag * 0.6f, -sag) * s);
            }
            return pts;
        }

        static bool Blocked(Vector2 p, List<Rect> keepOut, List<Vector4> circles)
        {
            foreach (var r in keepOut) if (r.Contains(p)) return true;
            foreach (var c in circles)
            {
                float dx = p.x - c.x, dz = p.y - c.y;
                if (dx * dx + dz * dz < c.z * c.z) return true;
            }
            return false;
        }

        static Rect Grow(Rect r, float m) => new Rect(r.x - m, r.y - m, r.width + 2f * m, r.height + 2f * m);

        // wool tassels along the blanket's two short (left / right) ends
        static Mesh BlanketFringe(Rect r)
        {
            var mb = new MeshBuilder();
            Color yarn = Palette.Hex("#E2CDA4");
            float y = Layout.FloorY + 0.012f;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float x0 = sgn < 0 ? r.xMin : r.xMax;
                for (float z = r.yMin + 0.12f; z < r.yMax - 0.08f; z += 0.11f)
                {
                    float wob = Mathf.Sin(z * 17f) * 0.02f;
                    mb.Tube(new List<Vector3> { new Vector3(x0 - sgn * 0.01f, y, z), new Vector3(x0 + sgn * 0.13f, y - 0.006f, z + wob) }, 0.016f, 0.012f, yarn, 4, true);
                }
            }
            return mb.ToMesh("BlanketFringe");
        }

        // ------------------------------------------------------------------ the campsite
        void BuildCampfire2(float L, float R, float T, float B, float midZ, Rect tray)
        {
            float fy = Layout.FloorY;
            Rect rug = _rug;
            _lanternSpots.Clear(); _lanternPosts.Clear(); _bulbGlows.Clear(); _bulbScale.Clear();
            var rnd = new System.Random(Mathf.RoundToInt(rug.width * 37f + rug.height * 11f));
            float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var pit = new Vector3(rug.xMax - 0.55f, fy, rug.yMax + 1.0f);
            var content = new Bounds(new Vector3(rug.center.x, 0f, rug.center.y), new Vector3(rug.width, 0.3f, rug.height));
            content.Encapsulate(new Vector3(tray.xMin, fy, tray.yMin));
            content.Encapsulate(new Vector3(tray.xMax, fy, tray.yMax));
            content.Encapsulate(new Vector3(pit.x, fy, pit.z + 0.35f));
            Rect V = ViewRect(content);
            _view = V; _hasView = true;

            var keepOut = new List<Rect> { Grow(rug, 0.3f) };
            var circles = new List<Vector4>();

            // ---- the waiting cats lounge on a striped wool camp blanket
            // (on a wide screen the waiting cats lie beside the rug, not under it)
            float blanketTop = tray.xMin > rug.xMax ? tray.yMax + 0.24f : Mathf.Min(tray.yMax + 0.24f, rug.yMin - 0.14f);
            var blanket = Rect.MinMaxRect(tray.xMin - 0.45f, tray.yMin - 0.6f, tray.xMax + 0.45f, blanketTop);
            QuiltView.SpawnRug("CampBlanket", blanket, TexGen.RugCornerOf(TexGen.RugKind.Blanket), TexGen.RugKind.Blanket, fy - 0.004f, fy + 0.018f, transform);
            keepOut.Add(Grow(blanket, 0.08f));
            Prop("BlanketFringe", BlanketFringe(blanket), Vector3.zero, 0f, 1f, null, false);

            // ---- the fire: worn clearing, stone ring, storybook flames, a kettle warming, chairs pulled up close
            Prop("Clearing", DecorFactory.Clearing(1.55f, 7), new Vector3(pit.x, fy, pit.z), 0f, 1f, null, false);
            Prop("FirePit", DecorFactory.FirePit(), pit, 0f, 1.1f);
            FireCamp(pit + new Vector3(0f, 0.1f, 0f), 1.15f, 6.8f);
            circles.Add(new Vector4(pit.x, pit.z, 1.75f, 0f));
            Prop("Kettle", DecorFactory.Kettle(), pit + new Vector3(0.62f, 0f, 0.42f), -35f, 1.05f);
            Prop("Marshmallow", DecorFactory.Marshmallow(), pit + new Vector3(-0.98f, 0f, -0.3f), 15f, 1.1f);
            Prop("Marshmallow2", DecorFactory.Marshmallow(), pit + new Vector3(-0.85f, 0f, 0.55f), -32f, 1.05f);
            Vector3 chair1 = pit + new Vector3(-1.5f, 0f, 0.2f), chair2 = pit + new Vector3(0.05f, 0f, 1.45f);
            Prop("CampChair", DecorFactory.CampChair(1), chair1, -80f, 1.05f);
            Prop("CampChair2", DecorFactory.CampChair(0), chair2, 4f, 1.0f);
            circles.Add(new Vector4(chair1.x, chair1.z, 0.6f, 0f));
            Vector3 log = pit + new Vector3(1.1f, 0f, -0.85f);
            Prop("LogSeat", DecorFactory.LogSeat(1.3f), log, 62f, 1f);
            circles.Add(new Vector4(log.x, log.z, 0.75f, 0f));
            Vector3 wood = pit + new Vector3(1.55f, 0f, 0.55f);
            Prop("Firewood", DecorFactory.FirewoodStack(), wood, -12f, 0.95f);
            circles.Add(new Vector4(wood.x, wood.z, 0.6f, 0f));

            // ---- the tent, glowing from a lantern inside, with gear beside it
            var tentPos = new Vector3(Mathf.Max(rug.xMin + 0.55f, V.xMin + 0.75f), fy, rug.yMax + 1.9f);
            const float tentYaw = 16f;
            Quaternion tq = Quaternion.Euler(0f, tentYaw, 0f);
            Prop("Tent", DecorFactory.Tent(), tentPos, tentYaw, 1.05f);
            Prop("TentDoor", DecorFactory.TentDoorGlow(), tentPos, tentYaw, 1.05f, Emissive("tentDoor", Palette.Hex("#FFB45A"), 1.1f), false);
            Vector3 door = tentPos + tq * new Vector3(0f, 0f, -1.15f);
            Glow(door, 2.4f, Palette.Lamp, 0.5f, false);
            _lanternSpots.Add(new Vector2(door.x, door.z));
            circles.Add(new Vector4(tentPos.x, tentPos.z, 1.35f, 0f));
            Vector3 bag = tentPos + tq * new Vector3(1.4f, 0f, -0.15f), pack = tentPos + tq * new Vector3(-1.2f, 0f, -0.5f);
            Prop("SleepingBag", DecorFactory.SleepingBagRoll(), bag, 70f, 1f);
            Prop("Backpack", DecorFactory.Backpack(), pack, 25f, 0.95f);
            circles.Add(new Vector4(bag.x, bag.z, 0.5f, 0f));
            circles.Add(new Vector4(pack.x, pack.z, 0.55f, 0f));

            // ---- fairy lights from the tent's ridge pole across the camp to the pine by the fire
            Vector3 ridge = tentPos + tq * new Vector3(0f, 1.5f, -0.86f);
            Vector3 farPost = new Vector3(Mathf.Min(V.xMax + 0.15f, pit.x + 2.2f), 1.75f, pit.z + 1.6f);
            StringOfLights(Garland(ridge, farPost, 0.75f, 22), 0.28f);
            // and a second strand dipping down the left side of the quilt
            Vector3 leftPost = new Vector3(V.xMin - 0.1f, 1.1f, rug.center.y - rug.height * 0.15f);
            StringOfLights(Garland(ridge, leftPost, 0.35f, 18), 0.3f);

            // ---- lanterns on stumps either side of the blanket keep the waiting cats in warm light
            CampLantern(new Vector3(Mathf.Max(blanket.xMin - 0.32f, V.xMin - 0.25f), fy, blanket.yMax - Mathf.Min(1.2f, blanket.height * 0.3f)), true);
            CampLantern(new Vector3(Mathf.Min(blanket.xMax + 0.32f, V.xMax + 0.25f), fy, blanket.yMin + Mathf.Min(1.6f, blanket.height * 0.45f)), true);
            // a little stump table with two cocoas beside the orange camp chair
            Vector3 stump = chair1 + new Vector3(0.45f, 0f, -0.7f);
            stump.z = Mathf.Max(stump.z, rug.yMax + 0.55f);
            Prop("CocoaStump", DecorFactory.StumpTable(), stump, 30f, 0.85f);
            Prop("Cocoa", DecorFactory.CocoaMug(0), stump + new Vector3(-0.1f, 0.325f, 0.06f), 40f, 1f, null, false);
            Prop("Cocoa2", DecorFactory.CocoaMug(1), stump + new Vector3(0.12f, 0.325f, -0.07f), 200f, 1f, null, false);

            // ---- pines frame the clearing: tall ones in the top corners, tips peeking in along the sides
            Prop("PineTL", DecorFactory.PineTree2(1), new Vector3(V.xMin - 0.7f, fy, V.yMax + 1.45f), 0f, 1.9f);
            Prop("PineTR", DecorFactory.PineTree2(2), new Vector3(V.xMax + 1.45f, fy, V.yMax + 0.85f), 25f, 2.05f);
            Prop("PineT", DecorFactory.PineTree2(3), new Vector3((tentPos.x + pit.x) * 0.5f, fy, V.yMax + 1.75f), 50f, 1.8f);
            float side = 1.7f;
            Prop("PineL", DecorFactory.PineTree2(4), new Vector3(V.xMin - side * 0.92f, fy, rug.center.y + 0.6f), 10f, side);
            Prop("PineR", DecorFactory.PineTree2(5), new Vector3(V.xMax + side * 0.92f, fy, rug.center.y - 1.4f), 70f, side);
            Prop("PineBL", DecorFactory.PineTree2(6), new Vector3(V.xMin - side * 0.95f, fy, V.yMin + 0.8f), 35f, side);
            Prop("PineBR", DecorFactory.PineTree2(7), new Vector3(V.xMax + side * 0.95f, fy, V.yMin + 1.6f), 5f, side);

            // ---- ferns, mossy rocks, mushrooms and pine cones wherever the ground is free
            var spots = new List<Vector2>
            {
                new Vector2(V.xMin + 0.25f, V.yMin + 0.3f), new Vector2(V.xMax - 0.25f, V.yMin + 0.35f),
                new Vector2(V.xMin + 0.2f, rug.yMax + 0.5f), new Vector2(V.xMax - 0.2f, rug.yMax + 0.35f),
                new Vector2(V.xMin + 0.15f, rug.yMin - 0.2f), new Vector2(V.xMax - 0.15f, rug.yMin - 0.25f),
                new Vector2(rug.center.x, V.yMax - 0.3f), new Vector2(V.xMin + 0.2f, rug.center.y), new Vector2(V.xMax - 0.2f, rug.center.y + 1.2f)
            };
            int fern = 0, rock = 0, mush = 0;
            for (int i = 0; i < spots.Count; i++)
            {
                Vector2 s = spots[i];
                if (Blocked(s, keepOut, circles)) continue;
                Vector3 p = new Vector3(s.x, fy, s.y);
                switch (i % 3)
                {
                    case 0: Prop("Fern" + i, DecorFactory.Fern(fern++), p, Rand(0f, 360f), Rand(0.9f, 1.2f)); circles.Add(new Vector4(s.x, s.y, 0.7f, 0f)); break;
                    case 1: Prop("Rock" + i, DecorFactory.MossyRock(rock++), p, Rand(0f, 360f), Rand(0.9f, 1.3f)); circles.Add(new Vector4(s.x, s.y, 0.45f, 0f)); break;
                    default:
                        Prop("Mush" + i, DecorFactory.Mushroom(mush % 2), p, Rand(0f, 360f), 1.1f);
                        Prop("MushB" + i, DecorFactory.Mushroom((mush + 1) % 2), p + new Vector3(0.16f, 0f, -0.1f), Rand(0f, 360f), 0.8f);
                        mush++;
                        circles.Add(new Vector4(s.x, s.y, 0.35f, 0f));
                        break;
                }
            }
            // low ferns tucked along both sides of the quilt
            for (float z = rug.yMin + 0.6f; z < rug.yMax + 0.4f; z += 1.55f)
            {
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    float x = sgn < 0 ? Mathf.Min(rug.xMin - 0.55f, V.xMin - 0.18f) : Mathf.Max(rug.xMax + 0.55f, V.xMax + 0.18f);
                    var s = new Vector2(x, z + (sgn > 0 ? 0.7f : 0f));
                    if (Blocked(s, new List<Rect> { Grow(blanket, 0.2f) }, circles)) continue;
                    Prop("SideFern", DecorFactory.Fern(3 + (int)(z * 7f) % 4), new Vector3(s.x, fy, s.y), Rand(0f, 360f), Rand(0.85f, 1.1f));
                    circles.Add(new Vector4(s.x, s.y, 0.6f, 0f));
                }
            }

            // pine cones and pebbles scattered loosely
            for (int k = 0; k < 40; k++)
            {
                var s = new Vector2(Rand(V.xMin - 0.2f, V.xMax + 0.2f), Rand(V.yMin - 0.2f, V.yMax + 0.6f));
                if (Blocked(s, keepOut, circles)) continue;
                Prop("Cone" + k, DecorFactory.PineCone(), new Vector3(s.x, fy, s.y), Rand(0f, 360f), Rand(0.9f, 1.3f), null, false);
                circles.Add(new Vector4(s.x, s.y, 0.6f, 0f));
            }

            // ---- grass tufts over the open ground
            var tufts = new List<Vector3>();
            float stepT = 0.42f;
            for (float x = V.xMin - 0.4f; x < V.xMax + 0.4f; x += stepT)
                for (float z = V.yMin - 0.4f; z < V.yMax + 1.2f; z += stepT)
                {
                    var s = new Vector2(x + Rand(-0.18f, 0.18f), z + Rand(-0.18f, 0.18f));
                    if (Rand(0f, 1f) < 0.35f) continue;
                    if (Blocked(s, keepOut, circles)) continue;
                    tufts.Add(new Vector3(s.x, 0f, s.y));
                }
            if (tufts.Count > 0)
                Prop("GrassTufts", DecorFactory.GrassTufts(tufts, 5, 1.1f), new Vector3(0f, fy, 0f), 0f, 1f, null, false);
        }

        // firelight, the tent's glow and lantern pools on the light mask
        void CampLight(float[] m, int N, Rect world)
        {
            // baked in Blender: the fire burns low in its ring of stones, so the stones shade a ring of ground round
            // the pit and the light streams out between them; each lantern's four posts throw soft spokes
            var fire = new Vector2(_firePos.x, _firePos.z);
            if (!LightStamps.Apply(m, N, world, "firering", fire, 1.1f, 0f, false, LightStamps.Mode.Max, 1f, 8.8f))
                Radial(m, N, world, fire, 8.8f, 1f);
            foreach (var s in _lanternSpots)
                if (!_lanternPosts.Contains(s) || !LightStamps.Apply(m, N, world, "lantern", s, 1.2f, 0f, false, LightStamps.Mode.Max, 0.88f, 3.6f))
                    Radial(m, N, world, s, 3.6f, 0.88f);
        }

        void UpdateCamp(float t)
        {
            for (int i = 0; i < _flameBoards.Count; i++)
            {
                if (_flameBoards[i] == null) continue;
                float k = 1f + 0.14f * Mathf.Sin(t * (8.7f + i * 1.9f) + i * 2.1f) + 0.07f * Mathf.Sin(t * (21.3f + i * 3.1f) + i);
                var s0 = _flameBoardScale[i];
                _flameBoards[i].localScale = new Vector3(s0.x * (1.06f - 0.06f * k), s0.y * k, s0.z);
                _flameBoards[i].rotation = _camRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * (3.1f + i) + i * 1.7f) * 6f);
            }
            for (int i = 0; i < _bulbGlows.Count; i++)
            {
                if (_bulbGlows[i] == null) continue;
                float k = 0.88f + 0.12f * Mathf.Sin(t * (1.3f + (i % 5) * 0.37f) + i * 1.7f);
                _bulbGlows[i].localScale = _bulbScale[i] * k;
            }
        }

        // fireflies: soft green-gold lights drifting over the whole visible clearing
        void SpawnFirefly()
        {
            Rect v = _hasView ? _view : new Rect(_rug.xMin - 2f, _rug.yMin - 3f, _rug.width + 4f, _rug.height + 5f);
            Vector3 p = new Vector3(Random.Range(v.xMin, v.xMax), Random.Range(0.35f, 1.5f), Random.Range(v.yMin, v.yMax));
            var c = Palette.Hex(Random.value < 0.7f ? "#E9FF8A" : "#FFE27A");
            Fx.I.Emit(p, new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.05f, 0.08f), Random.Range(-0.12f, 0.12f)), Random.Range(2.6f, 4.6f),
                0.11f, 0.05f, c, Palette.WithAlpha(c, 0f), TexGen.Icon.Puff, true, 0f, 0f, 0f, 0.9f);
        }
    }
}
