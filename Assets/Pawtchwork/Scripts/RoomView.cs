using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    public static class Layout
    {
        public const float FloorY = -0.06f;
        public const float TrayGap = 0.42f;      // floor space between the rug and the first row of waiting cats
    }

    // The diorama around the quilt, rebuilt per level from its Setting: the floor (oak, honey or walnut boards, sand,
    // lawn, tatami), the props cropped by the frame, the light mask that paints window panes, shoji grids, palm or
    // tree shade and firelight over everything, plus living details: dust motes, embers, fireflies, flickering fire.
    public sealed partial class RoomView : MonoBehaviour
    {
        Palette.Mood _mood;
        Setting _set;
        Rect _rug;
        float _moteTimer, _fxTimer;
        Texture2D _mask;
        Transform _water;
        float _shoreZ;
        readonly List<Transform> _flames = new List<Transform>();
        readonly List<Vector3> _flameScale = new List<Vector3>();
        readonly List<Transform> _glows = new List<Transform>();
        readonly List<Vector3> _glowScale = new List<Vector3>();
        Light _key;
        float _trayBottom;
        Vector3 _firePos;
        bool _hasFire;
        // for the light baked in Blender (LightStamps): the houseplant whose leaves shade the window light, the
        // hearth's size, the cabin lantern
        Vector2 _plantSpot, _cabinLantern;
        float _plantScale = 1f, _hearthScale = 1f;
        bool _hasPlant;
        public Bounds FrameBounds { get; private set; }

        public void Build(Board board, QuiltView quilt, Setting set, Palette.Mood mood, Rect tray, Light key)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            _mood = mood; _set = set; _key = key;
            _rug = quilt.RugRect;
            _water = null; _hasFire = false; _seaUp = false; _snowing = false;
            foreach (var g in _gulls) if (g != null) Destroy(g.gameObject);
            _gulls.Clear(); _gullPath.Clear();
            _shaftSpots.Clear(); _shaftWidth.Clear();
            _bakedLayer = 0;
            _hasPlant = false; _hearthScale = 1f;
            _hasView = false; _lanternSpots.Clear(); _lanternPosts.Clear(); _bulbGlows.Clear(); _bulbScale.Clear(); _flameBoards.Clear(); _flameBoardScale.Clear();
            _flames.Clear(); _flameScale.Clear(); _glows.Clear(); _glowScale.Clear();
            float fy = Layout.FloorY;

            // floor
            var mb = new MeshBuilder();
            float half = 40f;
            Color ft = mood.floorTint;
            int a = mb.Vert(new Vector3(-half, fy, -half), Vector3.up, ft, new Vector2(-half, -half));
            int b = mb.Vert(new Vector3(half, fy, -half), Vector3.up, ft, new Vector2(half, -half));
            int d = mb.Vert(new Vector3(half, fy, half), Vector3.up, ft, new Vector2(half, half));
            int e = mb.Vert(new Vector3(-half, fy, half), Vector3.up, ft, new Vector2(-half, half));
            mb.Quad(a, b, d, e, Vector3.up);
            var floor = PropFactory.Spawn("Floor", mb.ToMesh("Floor"), FloorMaterial(mood.floor), transform, Vector3.zero, 0f, false);
            floor.GetComponent<MeshRenderer>().receiveShadows = true;

            float L = Mathf.Min(_rug.xMin, tray.xMin), R = Mathf.Max(_rug.xMax, tray.xMax);
            float T = _rug.yMax, B = Mathf.Min(tray.yMin, _rug.yMin);
            float midZ = (_rug.yMin + tray.yMax) * 0.5f;
            _trayBottom = tray.yMin;
            if (HomeDecor != null) BuildHome(L, R, T, B, midZ);      // RoomHome.cs: the cat home
            else switch (set.place)
            {
                case Place.Bedroom: BuildBedroom(L, R, T, B, midZ, tray); break;
                case Place.Beach: BuildBeach(L, R, T, B, midZ); break;
                case Place.Picnic: BuildPicnic(L, R, T, B, midZ); break;
                case Place.Tatami: BuildTatami(L, R, T, B, midZ); break;
                case Place.Cabin: BuildCabin(L, R, T, B, midZ); break;
                case Place.Campfire: BuildCampfire2(L, R, T, B, midZ, tray); break;
                case Place.Cafe: BuildCafe(L, R, T, B, midZ); break;
                case Place.Balcony: BuildBalcony(L, R, T, B, midZ); break;
                default: BuildDen(L, R, T, B, midZ); break;
            }

            // light mask over the visible floor
            var world = new Rect(_rug.center.x - 13f, (_rug.center.y + B) * 0.5f - 13f, 26f, 26f);
            _mask = BuildLightMask(board, quilt, mood, world);
            Look.SetLightMask(_mask, world, key);
            BuildRoomShafts();

            var fb = new Bounds(new Vector3(_rug.center.x, 0f, _rug.center.y), new Vector3(_rug.width, 0.3f, _rug.height));
            fb.Encapsulate(new Vector3(tray.xMin, fy, tray.yMin));
            fb.Encapsulate(new Vector3(tray.xMax, fy, tray.yMax));
            if (_hasFire) fb.Encapsulate(new Vector3(_firePos.x, fy, _firePos.z + 0.35f));   // keep the hearth in view
            if (set.place == Place.Beach) fb.Encapsulate(new Vector3(_rug.center.x, fy, _shoreZ + 0.9f));   // keep the sea in view
            if (HomeDecor != null)
            {
                // the cat home: the furniture round the rug in view too
                fb.Encapsulate(new Vector3(L - 1.0f, fy, T + 2.4f));
                fb.Encapsulate(new Vector3(R + 1.0f, fy, B - 1.6f));
            }
            FrameBounds = fb;
        }

        static Material FloorMaterial(Palette.FloorKind k)
        {
            // the floors rendered in Blender (Resources/Floors, Tools: blender/work/floors.py), when they are there
            Material bl = null;
            switch (k)
            {
                case Palette.FloorKind.Honey: bl = BlenderFloor("honey", 8f, 0.14f, 0.04f, 0.42f, 0.6f); break;
                case Palette.FloorKind.LightPlanks: bl = BlenderFloor("honey", 8f, 0.12f, 0.04f, 0.4f, 0.6f); break;
                case Palette.FloorKind.DarkPlanks: bl = BlenderFloor("walnut", 8f, 0.16f, 0.04f, 0.4f, 0.6f); break;
                case Palette.FloorKind.Tatami: bl = BlenderFloor("tatami", 4f, 0.06f, 0.04f, 0.45f, 0.6f); break;
                case Palette.FloorKind.Sand: bl = BlenderFloor("sand", 6f, 0f, 0.03f, 0.5f, 0.6f); break;
                case Palette.FloorKind.Grass: bl = BlenderFloor("grass", 6f, 0f, 0.03f, 0.5f, 0.6f); break;
                case Palette.FloorKind.Tiles: bl = BlenderFloor("cafe", 6f, 0.16f, 0.04f, 0.42f, 0.6f); break;
                case Palette.FloorKind.Deck: bl = BlenderFloor("deck", 7f, 0.04f, 0.04f, 0.45f, 0.6f); break;
                case Palette.FloorKind.Forest: bl = BlenderFloor("forest", 6f, 0f, 0.03f, 0.5f, 0.6f); break;
            }
            if (bl != null) return bl;
            var tile = new Vector2(0.25f, 0.25f);
            switch (k)
            {
                case Palette.FloorKind.Sand: return Look.SandMat;
                case Palette.FloorKind.Grass: return Look.Lit("grass", TexGen.Grass, 0f, 0.03f, 0.5f, 0.6f, tile);
                case Palette.FloorKind.Tatami: return Look.Lit("tatami", TexGen.Tatami, 0.06f, 0.04f, 0.45f, 0.6f, tile);
                case Palette.FloorKind.LightPlanks: return Look.Lit("oak", TexGen.LightPlanks, 0.12f, 0.04f, 0.4f, 0.6f, tile);
                case Palette.FloorKind.DarkPlanks: return Look.Lit("walnut", TexGen.DarkPlanks, 0.16f, 0.04f, 0.4f, 0.6f, tile);
                case Palette.FloorKind.Honey: return Look.Lit("honey", TexGen.HoneyPlanks, 0.14f, 0.04f, 0.42f, 0.6f, new Vector2(0.125f, 0.125f));
                case Palette.FloorKind.Forest: return Look.Lit("forest", TexGen.ForestFloor, 0f, 0.03f, 0.5f, 0.6f, tile);
                default: return Look.FloorMat;
            }
        }

        static Material BlenderFloor(string name, float units, float spec, float rim, float a, float b)
        {
            var tex = Art.Tex("Floors/" + name);
            return tex == null ? null : Look.Lit("bfloor_" + name, tex, spec, rim, a, b, new Vector2(1f / units, 1f / units));
        }

        GameObject Prop(string name, Mesh mesh, Vector3 pos, float yaw, float scale = 1f, Material mat = null, bool shadows = true)
        {
            // a Blender-rendered picture stands in for this prop when there is one (RoomBaked.cs)
            if (BakedFor(name, out string bPlace, out string bName, out float bMul, out float bTurn, out bool bSkip))
            {
                if (bSkip) { var none = new GameObject(name); none.transform.SetParent(transform, false); return none; }
                var pic = Baked(bPlace, bName, new Vector3(pos.x, Layout.FloorY, pos.z), yaw + bTurn, scale * bMul);
                if (pic != null) return pic;
            }
            var go = PropFactory.Spawn(name, mesh, mat != null ? mat : Look.VertexLit, transform, pos, yaw, shadows);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            // anything with some height gets the drawn ink line
            if (shadows && mesh != null && mesh.bounds.size.y > 0.06f) Look.Inked(go);
            // soft ambient-occlusion pool under anything that stands on the floor (a baked-light feel)
            if (shadows && mesh != null && pos.y < Layout.FloorY + 0.2f)
            {
                var bnd = mesh.bounds;
                if (bnd.size.y > 0.08f)
                {
                    var ao = new MeshBuilder();
                    Vector2 sz = new Vector2(bnd.size.x, bnd.size.z) * scale * 1.3f + Vector2.one * 0.25f;
                    ao.FlatQuad(new Vector3(bnd.center.x * scale, 0f, bnd.center.z * scale), sz, Palette.WithAlpha(Palette.Hex("#4A2C2A"), 0.26f), new Vector4(0, 0, 1, 1), Vector3.up);
                    PropFactory.Spawn(name + "AO", ao.ToMesh(name + "AO"), Look.ContactShadow, transform, new Vector3(pos.x, Layout.FloorY + 0.004f, pos.z), yaw, false);
                }
            }
            return go;
        }

        readonly List<Vector3> _shaftSpots = new List<Vector3>();
        readonly List<float> _shaftWidth = new List<float>();

        // big soft sun rays standing on the window light, leaning up towards the sun, with dust drifting in them
        void BuildRoomShafts()
        {
            if (_shaftSpots.Count == 0) return;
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
            Color c = Palette.WithAlpha(Color.Lerp(_mood.beam, Color.white, 0.25f), _set.Night ? 0.08f : 0.14f);
            for (int i = 0; i < _shaftSpots.Count; i++)
            {
                Vector3 p = _shaftSpots[i];
                float w = _shaftWidth[i], len = 6f;
                Vector3 a = p - side * w * 0.5f, b = p + side * w * 0.5f;
                int i0 = mb.Vert(a, toCam, c, new Vector2(0f, 0f)), i1 = mb.Vert(b, toCam, c, new Vector2(1f, 0f));
                int i2 = mb.Vert(b + toLight * len, toCam, c, new Vector2(1f, 1f)), i3 = mb.Vert(a + toLight * len, toCam, c, new Vector2(0f, 1f));
                mb.Quad(i0, i1, i2, i3, toCam);
            }
            PropFactory.Spawn("SunRays", mb.ToMesh("SunRays"), Look.SunColumn, transform, Vector3.zero, 0f, false);
            _shaftDir = toLight;
        }

        Vector3 _shaftDir;

        static Material Emissive(string key, Color c, float strength)
        {
            var m = Look.Lit(key, null, 0f, 0f);
            m.SetColor("_Emission", (c * strength).linear);
            return m;
        }

        // a soft additive pool of light on the floor; flickers when it belongs to a fire
        void Glow(Vector3 pos, float size, Color c, float alpha, bool flicker)
        {
            var glow = new MeshBuilder();
            glow.FlatQuad(Vector3.zero, new Vector2(size, size), Palette.WithAlpha(c, alpha), TexGen.IconRect(TexGen.Icon.Puff), Vector3.up);
            var go = PropFactory.Spawn("Glow", glow.ToMesh("Glow"), Look.FxAdd, transform, new Vector3(pos.x, Layout.FloorY + 0.03f, pos.z), 0f, false);
            if (flicker) { _glows.Add(go.transform); _glowScale.Add(go.transform.localScale); }
        }

        void Lamp(Mesh body, Vector3 pos, float yaw, float scale, Vector3 glowOffset, float glowSize)
        {
            Prop("Lamp", body, pos, yaw, scale);
            Prop("LampShine", body, pos, yaw, scale * 1.002f, Emissive("lampShade", Color.Lerp(Palette.Lamp, Palette.Hex("#FFB868"), 0.5f), 0.42f), false);
            Glow(pos + glowOffset, glowSize, Palette.Lamp, 0.42f, false);
            Glow(pos + glowOffset, glowSize * 0.4f, Palette.Hex("#FFE3B0"), 0.4f, false);
        }

        void Fire(Vector3 pos, float scale, float glowSize)
        {
            Flames(pos, scale);     // RoomPlaces.cs
            Glow(pos, glowSize, Palette.Hex("#FFB25A"), 0.5f, true);
            Glow(pos, glowSize * 0.45f, Palette.Hex("#FFD27A"), 0.55f, true);
            _firePos = pos; _hasFire = true;
        }

        // ------------------------------------------------------------------ settings
        void BuildDen(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            if (HasBaked("den"))
            {
                // the living room rendered in Blender: every prop a picture on the floor with its own soft shadow
                Baked("den", "armchair", new Vector3(L - 0.75f, fy, T + 1.5f), -40f, 1.1f);
                Baked("den", "sidetable", new Vector3(R + 0.25f, fy, T + 1.05f), 20f, 1.1f);
                Baked("den", "succulent", new Vector3(L + 1.3f, fy, T + 0.75f), 0f, 1.25f);
                Baked("den", "books4", new Vector3(L - 0.55f, fy, _rug.center.y + 1.5f), 20f, 1.15f);
                Baked("den", "catbed", new Vector3(L - 1.0f, fy, midZ + 0.6f), 0f, 1.05f);
                Baked("den", "mouse", new Vector3(R + 0.45f, fy, _rug.yMax - 1.7f), 200f, 1.2f);
                Baked("den", "cactus", new Vector3(R + 0.7f, fy, _rug.center.y + 1.2f), 0f, 1.25f);
                Baked("den", "pouf", new Vector3(R + 0.95f, fy, midZ - 0.4f), 0f, 1.1f);
                Baked("den", "yarn", new Vector3(R + 0.4f, fy, _rug.yMin - 0.25f), 40f, 1f);
                Baked("den", "knitbasket", new Vector3(L + 0.2f, fy, B - 0.8f), -20f, 1.15f);
                Baked("den", "slipper", new Vector3(R - 0.5f, fy, B - 1.05f), 70f, 1.1f);
                Baked("den", "slipper", new Vector3(R - 0.1f, fy, B - 1.25f), 98f, 1.1f);
                Baked("den", "monstera", new Vector3(R + 1.15f, fy, B - 1.0f), 15f, 1f);
                _plantSpot = new Vector2(R + 1.15f, B - 1.0f); _plantScale = 1f; _hasPlant = true;
                if (_set.Night) Lamp(DecorFactory.FloorLamp(true), new Vector3(L - 0.75f, fy, _rug.center.y - 0.6f), 0f, 1f, new Vector3(0.4f, 0f, 0f), 4.2f);
                return;
            }
            Prop("Armchair", DecorFactory.Armchair(), new Vector3(L - 0.55f, fy, T + 1.55f), 150f, 1.15f);
            Prop("SideTable", DecorFactory.SideTable(), new Vector3(R + 0.15f, fy, T + 1.05f), 20f, 1.1f);
            Prop("Succulent", DecorFactory.Succulent(0), new Vector3(L + 1.3f, fy, T + 0.75f), 0f, 1.25f);
            Prop("KnitBasket", DecorFactory.KnitBasket(), new Vector3(L + 0.35f, fy, B - 0.7f), -20f, 1.15f);
            Prop("Monstera", DecorFactory.Monstera(), new Vector3(R + 0.25f, fy, B - 0.45f), 15f, 1.35f);
            _plantSpot = new Vector2(R + 0.25f, B - 0.45f); _plantScale = 1f; _hasPlant = true;
            Prop("CatBed", DecorFactory.CatBed(), new Vector3(L - 0.95f, fy, midZ + 0.6f), 0f, 1.1f);
            Prop("Pouf", DecorFactory.Pouf(), new Vector3(R + 0.9f, fy, midZ - 0.4f), 0f, 1.1f);
            Prop("Yarn", PropFactory.Yarn(Palette.Fabric[3], Palette.Hex("#E2557E")), new Vector3(R + 0.35f, fy, _rug.yMin - 0.25f), 40f, 0.9f);
            Prop("Mouse", DecorFactory.ToyMouse(), new Vector3(L - 0.25f, fy, _rug.yMin + 0.6f), 120f, 1.2f);
            Prop("Slipper", PropFactory.Clutter(1), new Vector3(R - 0.45f, fy, B - 1.05f), 70f, 1.1f);
            Prop("Slipper2", PropFactory.Clutter(1), new Vector3(R - 0.1f, fy, B - 1.25f), 98f, 1.1f);
            Prop("Books", PropFactory.Books(4), new Vector3(L - 0.45f, fy, _rug.center.y + 1.6f), 20f, 1.15f);
            Prop("Plant2", DecorFactory.Succulent(1), new Vector3(R + 0.65f, fy, _rug.center.y + 1.2f), 0f, 1.2f);
            if (_set.Night) Lamp(DecorFactory.FloorLamp(true), new Vector3(L - 0.75f, fy, _rug.center.y - 0.6f), 0f, 1f, new Vector3(0.4f, 0f, 0f), 4.2f);
        }

        void BuildBedroom(float L, float R, float T, float B, float midZ, Rect tray)
        {
            float fy = Layout.FloorY;
            Rect r = _rug;
            float rugR = Mathf.Max(1.6f, tray.width * 0.42f);
            if (Baked("bedroom", "roundrug", new Vector3(tray.center.x, fy, tray.center.y), 0f, rugR / 2f) == null)
                Prop("RoundRug", DecorFactory.RoundRug(rugR, Palette.Hex("#EBD9F7"), Palette.Hex("#D9C2EE")), new Vector3(tray.center.x, fy, tray.center.y), 0f, 1f, null, false);
            Prop("BedFrame", DecorFactory.BedFrame(r.width, r.height), new Vector3(r.center.x, fy, r.center.y), 0f);
            Prop("Headboard", DecorFactory.Headboard(r.width), new Vector3(r.center.x, fy, T + 0.62f), 0f);
            float pw = Mathf.Min(1.35f, r.width * 0.5f - 0.16f);
            // the pillows rendered in Blender lie a little up, over the blanket's top edge
            var p1 = new Vector3(r.center.x - pw * 0.5f - 0.05f, fy, T + 0.16f);
            var p2 = new Vector3(r.center.x + pw * 0.5f + 0.05f, fy, T + 0.18f);
            if (Baked("bedroom", "pillow_a", p1, -3f, pw / 1.35f, 0.1f) == null) Prop("Pillow", DecorFactory.BedPillow(pw, 0), p1, -3f);
            if (Baked("bedroom", "pillow_b", p2, 4f, pw / 1.35f, 0.1f) == null) Prop("Pillow2", DecorFactory.BedPillow(pw, 1), p2, 4f);
            var stand = new Vector3(L - 0.75f, fy, T + 0.1f);
            if (_set.Night) Lamp(DecorFactory.Nightstand(true), stand, 8f, 1.05f, new Vector3(0.3f, 0f, -0.2f), 3.6f);
            else Prop("Nightstand", DecorFactory.Nightstand(false), stand, 8f, 1.05f);
            Prop("Teddy", DecorFactory.Teddy(), new Vector3(R + 0.6f, fy, T - 0.35f), -25f, 1.25f);
            Prop("Monstera", DecorFactory.Monstera(), new Vector3(R + 0.55f, fy, T + 1.3f), 40f, 1.25f);
            _plantSpot = new Vector2(R + 0.55f, T + 1.3f); _plantScale = 1f; _hasPlant = true;
            Prop("Books", PropFactory.Books(3), new Vector3(L - 0.6f, fy, midZ + 0.5f), -15f, 1.1f);
            Prop("Slipper", PropFactory.Clutter(1), new Vector3(L + 0.2f, fy, B - 0.95f), 80f, 1.1f);
            Prop("Slipper2", PropFactory.Clutter(1), new Vector3(L + 0.55f, fy, B - 1.1f), 100f, 1.1f);
            Prop("Yarn", PropFactory.Yarn(Palette.Hex("#9CC8FF"), Palette.Hex("#6FA5E6")), new Vector3(R + 0.45f, fy, midZ - 0.5f), 10f, 0.8f);
            Prop("Mouse", DecorFactory.ToyMouse(), new Vector3(R - 0.2f, fy, B - 0.85f), 200f, 1.2f);
        }

        void BuildBeach(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            // a fresh morning beach: the sea along the top with its foam line just above the towel, beach things
            // round the edges, gulls gliding over (their shadows) and calling. No palm tree.
            // a strip of open sand between the towel and the water, where the castle stands
            float shore = T + 1.35f;
            _shoreZ = shore; _seaUp = true;
            Prop("Castle", DecorFactory.SandCastle(), new Vector3(L + 0.95f, fy, T + 0.66f), 15f, 0.95f);
            Prop("Ball", DecorFactory.BeachBall(), new Vector3(R + 0.45f, fy, B + 0.6f), 0f, 1.05f);
            Prop("Surfboard", DecorFactory.Surfboard(), new Vector3(R + 0.45f, fy, midZ - 1.3f), 8f, 1.1f, Look.Plastic);
            Prop("DeckChair", DecorFactory.DeckChair(), new Vector3(R + 1.05f, fy, midZ + 0.9f), -96f, 1.2f);
            Prop("Crab", DecorFactory.Crab(), new Vector3(L - 0.55f, fy, midZ - 0.4f), 30f, 1.15f, Look.Plastic);
            Prop("Star1", DecorFactory.Starfish(0), new Vector3(L - 0.3f, fy, B + 0.35f), 15f, 1.1f);
            Prop("Star2", DecorFactory.Starfish(2), new Vector3(R + 0.25f, fy, B - 0.25f), 50f, 1.0f);
            Prop("Star3", DecorFactory.Starfish(1), new Vector3(L + 2.6f, fy, shore - 0.42f), 80f, 0.85f);
            Prop("Shell1", DecorFactory.Shell(0), new Vector3(R - 0.9f, fy, shore - 0.35f), 200f, 1.1f);
            Prop("Shell2", DecorFactory.Shell(1), new Vector3(L - 0.55f, fy, _rug.yMin - 0.3f), 40f, 1.2f);
            Prop("Bucket", DecorFactory.Bucket(), new Vector3(R - 0.35f, fy, B - 0.7f), -20f, 1.0f);
            Prop("Melon", DecorFactory.Watermelon(), new Vector3(L + 0.4f, fy, B - 0.5f), 120f, 1.1f);

            // the sea, and a foam band from the wet sand into the water
            var sea = new MeshBuilder();
            // (it lies just above the sand, or the sand would hide it)
            Color seaC = _set.Night ? Color.Lerp(Palette.Sea, Palette.Hex("#1B2850"), 0.62f) : Palette.Sea;   // a dark sea under the moon
            sea.FlatQuad(new Vector3(_rug.center.x, fy + 0.004f, shore + 0.6f + 10f), new Vector2(40f, 20f), seaC, new Vector4(0, 0, 1, 1), Vector3.up);
            var seaMat = Look.Lit("sea", null, 0.9f, 0.1f, 0.6f, 0.7f);
            Prop("Sea", sea.ToMesh("Sea"), Vector3.zero, 0f, 1f, seaMat, false);
            var foam = new MeshBuilder();
            float w = 40f;
            int a = foam.Vert(new Vector3(-w * 0.5f, fy + 0.01f, shore - 0.25f), Vector3.up, Color.white, new Vector2(0f, 1f));
            int b = foam.Vert(new Vector3(w * 0.5f, fy + 0.01f, shore - 0.25f), Vector3.up, Color.white, new Vector2(w / 3f, 1f));
            int c = foam.Vert(new Vector3(w * 0.5f, fy + 0.01f, shore + 1.4f), Vector3.up, Color.white, new Vector2(w / 3f, 0f));
            int d = foam.Vert(new Vector3(-w * 0.5f, fy + 0.01f, shore + 1.4f), Vector3.up, Color.white, new Vector2(0f, 0f));
            foam.Quad(a, b, c, d, Vector3.up);
            _water = Prop("Foam", foam.ToMesh("Foam"), new Vector3(_rug.center.x, 0f, 0f), 0f, 1f, Look.Water, false).transform;
            _water.GetComponent<MeshRenderer>().sortingOrder = -900;
            // the damp sand the waves leave behind: a darker band along the whole shore, right from the water's edge (it
            // runs on under the foam, so no dry gap shows as the waves draw back) up to a wavy line where they reached.
            // Its colour is not lit by the scene, so at night it is a dark, moonlit damp band, not daytime sand.
            var wet = new MeshBuilder();
            Color wetC = _set.Night ? Palette.WithAlpha(Palette.Hex("#141A33"), 0.6f) : Palette.WithAlpha(Palette.Hex("#9A7A4E"), 0.5f);
            wet.FlatQuad(new Vector3(_rug.center.x, fy + 0.004f, shore - 0.3f), new Vector2(40f, 1.8f), wetC, new Vector4(0f, 0f, 40f / 3.2f, 1f), Vector3.up);
            Prop("WetSand", wet.ToMesh("WetSand"), Vector3.zero, 0f, 1f, Look.WetSand, false).GetComponent<MeshRenderer>().sortingOrder = -1000;
        }

        // ------------------------------------------------------------------ gulls gliding over the beach (their shadows)
        bool _seaUp;
        float _gullTimer = 2f;
        readonly List<Transform> _gulls = new List<Transform>();
        readonly List<Vector4> _gullPath = new List<Vector4>();   // start x, start z, heading (deg), age
        static Material _gullMat;
        static Mesh _gullMesh;
        void UpdateGulls(float dt)
        {
            if (_gullMat == null) { _gullMat = Look.Sprite("gullShadow", TexGen.GullShadow, false, 3003); _gullMat.SetColor("_Color", new Color(0.18f, 0.2f, 0.28f, 0.22f)); }
            if (_gullMesh == null) { var mb = new MeshBuilder(); mb.FlatQuad(Vector3.zero, new Vector2(1.2f, 0.6f), Color.white, new Vector4(0, 0, 1, 1), Vector3.up); _gullMesh = mb.ToMesh("Gull"); }
            _gullTimer -= dt;
            if (_gullTimer <= 0f && _gulls.Count < 3)
            {
                _gullTimer = Random.Range(5f, 11f);
                bool fromLeft = Random.value < 0.5f;
                float z = Random.Range(_rug.yMin - 1f, _shoreZ + 1f);
                var go = PropFactory.Spawn("GullShadow", _gullMesh, _gullMat, transform, new Vector3(fromLeft ? _rug.xMin - 6f : _rug.xMax + 6f, Layout.FloorY + 0.03f, z), 0f, false);
                _gulls.Add(go.transform);
                _gullPath.Add(new Vector4(go.transform.position.x, z, fromLeft ? Random.Range(-15f, 15f) : 180f + Random.Range(-15f, 15f), 0f));
            }
            for (int i = _gulls.Count - 1; i >= 0; i--)
            {
                var g = _gulls[i]; var p = _gullPath[i];
                if (g == null) { _gulls.RemoveAt(i); _gullPath.RemoveAt(i); continue; }
                p.w += dt;
                float head = p.z + Mathf.Sin(p.w * 0.9f) * 12f;
                Vector3 dir = Quaternion.Euler(0f, 90f - head, 0f) * Vector3.forward;
                g.position += dir * (2.6f * dt);
                g.rotation = Quaternion.LookRotation(dir, Vector3.up);
                float flap = p.w % 3.2f < 0.9f ? 0.82f + 0.18f * Mathf.Abs(Mathf.Sin(p.w * 9f)) : 1f;   // a few wing beats, then a long glide
                g.localScale = new Vector3(flap, 1f, 1f);
                _gullPath[i] = p;
                if (p.w > 14f) { Destroy(g.gameObject); _gulls.RemoveAt(i); _gullPath.RemoveAt(i); }
            }
        }

        void BuildPicnic(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            Prop("Basket", DecorFactory.PicnicBasket(), new Vector3(L - 0.25f, fy, T + 0.95f), 15f, 1.15f);
            Prop("Pitcher", DecorFactory.Pitcher(), new Vector3(L + 1.0f, fy, T + 0.7f), 0f, 1.2f);
            Prop("Teapot", PropFactory.Teapot(), new Vector3(R - 0.9f, fy, T + 0.75f), -30f, 0.9f, Look.Glossy);
            Prop("Melon", DecorFactory.Watermelon(), new Vector3(R + 0.2f, fy, T + 0.4f), -60f, 1.15f);
            Prop("Cupcake", DecorFactory.Cupcake(0), new Vector3(R + 0.55f, fy, T + 1.05f), 0f, 1.2f);
            Prop("Cupcake2", DecorFactory.Cupcake(1), new Vector3(R + 0.95f, fy, T + 0.7f), 40f, 1.2f);
            Prop("Apple", DecorFactory.Apple(false), new Vector3(L - 0.55f, fy, midZ + 0.35f), 30f, 1.2f);
            Prop("Apple2", DecorFactory.Apple(true), new Vector3(L - 0.3f, fy, midZ - 0.05f), 110f, 1.2f);
            Prop("Hat", DecorFactory.SunHat(), new Vector3(R + 0.75f, fy, midZ - 0.15f), 25f, 1.1f);
            Prop("Daisies1", DecorFactory.Daisies(1), new Vector3(L - 0.95f, fy, T + 0.05f), 0f, 1.3f);
            Prop("Daisies2", DecorFactory.Daisies(2), new Vector3(R + 1.0f, fy, T + 1.7f), 60f, 1.3f);
            Prop("Daisies3", DecorFactory.Daisies(3), new Vector3(L + 0.3f, fy, B - 0.85f), 20f, 1.3f);
            Prop("Daisies4", DecorFactory.Daisies(4), new Vector3(R - 0.25f, fy, B - 1.1f), 150f, 1.3f);
            Prop("Daisies5", DecorFactory.Daisies(5), new Vector3(L - 0.8f, fy, B + 0.25f), 80f, 1.2f);
            Prop("Bush", DecorFactory.Bush(0), new Vector3(L - 1.5f, fy, T + 1.9f), 0f, 1.3f);
            Prop("Bush2", DecorFactory.Bush(1), new Vector3(R + 1.6f, fy, B - 0.3f), 0f, 1.2f);
        }

        void BuildTatami(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            Prop("LowTable", DecorFactory.LowTable(), new Vector3(R + 0.3f, fy, T + 1.05f), 10f, 1.15f);
            Prop("Zabuton", DecorFactory.Zabuton(0), new Vector3(R + 0.95f, fy, T + 0.05f), 12f, 1.05f);
            Prop("Zabuton2", DecorFactory.Zabuton(1), new Vector3(L - 0.55f, fy, T + 1.35f), -8f, 1.05f);
            Prop("Bonsai", DecorFactory.Bonsai(), new Vector3(L + 0.6f, fy, T + 0.85f), 20f, 1.2f);
            Prop("Fan", DecorFactory.FoldingFan(), new Vector3(L + 0.4f, fy, B - 0.75f), 200f, 1.3f);
            Prop("Blossom", DecorFactory.BlossomVase(), new Vector3(R + 0.55f, fy, midZ - 0.3f), -30f, 1.2f);
            Prop("Zabuton3", DecorFactory.Zabuton(0), new Vector3(R - 0.1f, fy, B - 1.0f), 30f, 0.95f);
            var andon = new Vector3(L - 0.75f, fy, midZ + 0.45f);
            if (_set.Night) Lamp(DecorFactory.Andon(), andon, 10f, 1.1f, Vector3.zero, 3.8f);
            else Prop("Andon", DecorFactory.Andon(), andon, 10f, 1.1f);
        }

        void BuildCabin(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            float fw = Mathf.Clamp(_rug.width * 0.75f, 2.6f, 3.6f);
            _hearthScale = fw / 3f;
            // the hearth rendered in Blender (logs laid in it), else the built one with its logs
            if (Baked("cabin", "fireplace", new Vector3(_rug.center.x, fy, T + 1.6f), 0f, fw / 3f) == null)
            {
                Prop("Fireplace", DecorFactory.Fireplace(fw), new Vector3(_rug.center.x, fy, T + 1.6f), 0f, 1f);
                Prop("Logs", DecorFactory.Logs(), new Vector3(_rug.center.x, fy, T + 1.08f), 0f, 1f);
            }
            Fire(new Vector3(_rug.center.x, fy + 0.08f, T + 1.08f), 1.25f, 5.2f);
            Prop("Firewood", DecorFactory.FirewoodStack(), new Vector3(L - 0.35f, fy, T + 1.0f), 5f, 1.05f);
            Prop("Armchair", DecorFactory.Armchair(), new Vector3(R + 0.65f, fy, T + 0.75f), -150f, 1.1f);
            Prop("KnitBasket", DecorFactory.KnitBasket(), new Vector3(L - 0.65f, fy, midZ + 0.45f), 20f, 1.15f);
            Prop("Mug", PropFactory.Mug(), new Vector3(R + 0.55f, fy, midZ - 0.25f), 60f, 1.2f);
            var lantern = new Vector3(R - 0.2f, fy, B - 0.85f);
            Prop("Lantern", DecorFactory.Lantern(), lantern, 0f, 1.2f);
            Prop("LanternGlow", DecorFactory.LanternGlass(), lantern, 0f, 1.21f, Emissive("lanternGlass", Palette.Lamp, 2f), false);
            Glow(lantern, 2.6f, Palette.Lamp, 0.4f, false);
            _cabinLantern = new Vector2(lantern.x, lantern.z);
            Prop("Slipper", PropFactory.Clutter(1), new Vector3(L + 0.4f, fy, B - 1.0f), 75f, 1.1f);
        }

        void BuildCampfire(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            var pit = new Vector3(R - 0.45f, fy, T + 0.95f);
            Prop("FirePit", DecorFactory.FirePit(), pit, 0f, 1.1f);
            Fire(pit + new Vector3(0f, 0.12f, 0f), 1.15f, 6.5f);
            Prop("Marshmallow", DecorFactory.Marshmallow(), pit + new Vector3(-0.95f, 0f, -0.35f), 20f, 1.1f);
            Prop("Tent", DecorFactory.Tent(), new Vector3(L - 0.2f, fy, T + 1.75f), 22f, 1.05f);
            Prop("LogSeat", DecorFactory.LogSeat(1.4f), new Vector3(R + 1.2f, fy, T - 0.25f), 75f, 1f);
            Prop("LogSeat2", DecorFactory.LogSeat(1.2f), new Vector3(L + 1.6f, fy, T + 0.95f), -8f, 1f);
            var lantern = new Vector3(L - 0.6f, fy, midZ + 0.25f);
            Prop("Lantern", DecorFactory.Lantern(), lantern, 0f, 1.2f);
            Prop("LanternGlow", DecorFactory.LanternGlass(), lantern, 0f, 1.21f, Emissive("lanternGlass", Palette.Lamp, 2f), false);
            Glow(lantern, 2.8f, Palette.Lamp, 0.42f, false);
            Prop("Mushroom", DecorFactory.Mushroom(0), new Vector3(L - 0.9f, fy, T + 0.25f), 0f, 1.3f);
            Prop("Mushroom2", DecorFactory.Mushroom(1), new Vector3(R + 0.7f, fy, B - 0.55f), 40f, 1.2f);
            Prop("Mushroom3", DecorFactory.Mushroom(0), new Vector3(L + 0.15f, fy, B - 1.0f), 80f, 1.1f);
            Prop("Pine", DecorFactory.PineTree(), new Vector3(L - 1.7f, fy, B + 0.2f), 0f, 1.2f);
            Prop("Pine2", DecorFactory.PineTree(), new Vector3(R + 1.7f, fy, T + 2.5f), 40f, 1.4f);
            Prop("Pine3", DecorFactory.PineTree(), new Vector3(L - 1.9f, fy, T + 2.9f), 70f, 1.3f);
            Prop("Pine4", DecorFactory.PineTree(), new Vector3(R + 1.5f, fy, B - 1.2f), 10f, 1.1f);
        }

        // ------------------------------------------------------------------ light mask
        Texture2D BuildLightMask(Board b, QuiltView q, Palette.Mood mood, Rect world)
        {
            const int N = 1024;
            var m = new float[N * N];
            for (int i = 0; i < m.Length; i++) m[i] = mood.floorShade;
            Rect rug = q.RugRect;
            bool morning = _set.time == DayTime.Morning;
            float ang = morning ? 24f : -24f, shear = morning ? -0.55f : (_set.Night ? 0.32f : 0.55f);
            float mx = morning ? -1f : 1f; // mirror window positions for the morning sun

            switch (_set.place)
            {
                case Place.Beach:
                    break;      // an open sunny beach: no palm shade
                case Place.Picnic:
                {
                    // two trees overhead (baked in Blender): leaf clumps in shade, sun flecks shining between them
                    // (deep, so the shade reads on the bright lawn)
                    float shade = _set.Night ? 0.4f : 0.05f;
                    Vector2 ta = new Vector2(rug.xMin - 1.2f, rug.yMax + 1.4f), tb = new Vector2(rug.xMax + 1.6f, rug.yMin - 2.6f);
                    if (!LightStamps.Apply(m, N, world, "canopy_a", ta, 1f, 0f, morning, LightStamps.Mode.Multiply, shade)) Dapple(m, N, world, ta, 3.6f, 31);
                    if (!LightStamps.Apply(m, N, world, "canopy_b", tb, 1f, 0f, morning, LightStamps.Mode.Multiply, shade)) Dapple(m, N, world, tb, 2.6f, 32);
                    break;
                }
                case Place.Balcony:
                    break;      // open sky
                case Place.Campfire:
                    CampLight(m, N, world);
                    break;
                case Place.Cabin:
                {
                    // baked in Blender: the firelight fans out of the hearth (the logs shade the hearth stones just in
                    // front), the little window throws its panes, curtains and sill plant, the lantern its four posts
                    var fire = new Vector2(_firePos.x, _firePos.z);
                    if (!LightStamps.Apply(m, N, world, "fireplace", fire, _hearthScale, 0f, false, LightStamps.Mode.Max, 0.95f, 6.5f))
                        Radial(m, N, world, fire, 6.5f, 0.95f);
                    var win = new Vector2(rug.xMax + 0.6f, rug.yMin - 1.4f);
                    if (!LightStamps.Apply(m, N, world, "cabinwindow", win, 1f, 0f, morning, LightStamps.Mode.Max, _set.Night ? 0.55f : 0.8f))
                        Window(m, N, world, win, ang, shear, 2, 3, 1.05f, 0.8f, 0.13f, 0.8f);
                    LightStamps.Apply(m, N, world, "lantern", _cabinLantern, 1.2f, 0f, false, LightStamps.Mode.Max, 0.72f, 2.6f);
                    break;
                }
                case Place.Tatami:
                {
                    // baked in Blender: a shoji lattice and a round window, bamboo leaves swaying outside both
                    float lv = _set.Night ? 0.8f : 1f;
                    Vector2 w1 = new Vector2(rug.center.x - mx * 1.3f, rug.yMax + 0.3f), w2 = new Vector2(rug.center.x + mx * 1.9f, rug.yMin - 1.4f);
                    if (!LightStamps.Apply(m, N, world, "lattice", w1, 1f, 0f, morning, LightStamps.Mode.Max, lv))
                        Window(m, N, world, w1, ang, shear, 4, 3, 0.55f, 0.62f, 0.08f, 1f);
                    if (!LightStamps.Apply(m, N, world, "marumado", w2, 1f, 0f, morning, LightStamps.Mode.Max, lv))
                        Window(m, N, world, w2, ang, shear, 4, 3, 0.55f, 0.62f, 0.08f, 1f);
                    _shaftSpots.Add(new Vector3(rug.center.x + mx * 1.9f, Layout.FloorY + 0.02f, rug.yMin - 1.4f));
                    _shaftWidth.Add(2.2f);
                    break;
                }
                default:
                {
                    // the Blender look: one big window throws its light across the whole room, wide bright panes
                    // crossed by soft mullion shadows, with a houseplant's leaves breaking into it (night: moonlight)
                    float wang = morning ? 30f : -30f, wsh = morning ? -0.28f : (_set.Night ? 0.14f : 0.28f);
                    Vector2 wc = new Vector2(rug.center.x - mx * 0.35f, (rug.center.y + _trayBottom) * 0.5f);
                    bool baked = LightStamps.Has("window");
                    if (baked)
                    {
                        // baked in Blender: the panes with soft bar shadows, a sheer curtain gathered at one side, and
                        // the houseplant's leaves and pot breaking into the light (the same sun)
                        var light = new float[N * N];
                        LightStamps.Apply(light, N, world, "window", wc, 1f, 0f, morning, LightStamps.Mode.Max, _set.Night ? 0.8f : 1f);
                        if (_hasPlant) LightStamps.Apply(light, N, world, "plant", _plantSpot, _plantScale, 0f, morning, LightStamps.Mode.Multiply, 0f);
                        for (int i = 0; i < m.Length; i++) if (light[i] > m[i]) m[i] = light[i];
                    }
                    else Window(m, N, world, wc, wang, wsh, 7, 7, 1.62f, 1.62f, 0.3f, _set.Night ? 0.8f : 1f);
                    float wr = wang * Mathf.Deg2Rad;
                    Vector2 along = new Vector2(Mathf.Cos(wr), -Mathf.Sin(wr));
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 sp = new Vector2(rug.center.x, _trayBottom + 1.2f) + along * (k * 1.9f);
                        _shaftSpots.Add(new Vector3(sp.x, Layout.FloorY + 0.02f, sp.y));
                        _shaftWidth.Add(1.3f);
                    }
                    if (!_set.Night && !baked)
                    {
                        var rnd = new System.Random(7);
                        for (int f = 0; f < 6; f++)
                        {
                            Vector2 c = new Vector2(rug.xMax + 0.6f + (float)rnd.NextDouble() * 1.4f, rug.yMax - (float)rnd.NextDouble() * 2.2f);
                            if (morning) c.x = rug.xMin - 0.6f - (float)rnd.NextDouble() * 1.4f;
                            float a = (float)rnd.NextDouble() * 6.283f;
                            Leaflet(m, N, world, c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 0.42f, 0.22f, 0.32f);
                        }
                    }
                    break;
                }
            }

            // bounce light: a warm halo spills around every pool of light, like light bouncing off the floor
            if (!_set.Outdoor || _set.place == Place.Campfire)
            {
                var halo = (float[])m.Clone();
                Blur(halo, N, 22);
                Blur(halo, N, 22);
                float baseShade = mood.floorShade;
                // the big window of the living room and bedroom keeps crisp mullion shadows (only a little bounce)
                float bounce = (_set.place == Place.Den || _set.place == Place.Bedroom) ? 0.3f : 0.9f;
                for (int i = 0; i < m.Length; i++) m[i] = Mathf.Max(m[i], baseShade + (halo[i] - baseShade) * bounce);
            }

            // the grid itself: even light, with bright sunbeam cells
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!b.Exists(c)) continue;
                    Vector3 p = q.Cell(c);
                    FillRect(m, N, world, new Rect(p.x - 0.56f, p.z - 0.56f, 1.12f, 1.12f), mood.boardShade * 0.72f, false);
                }
            for (int x = 0; x < b.W; x++)
                for (int z = 0; z < b.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!b.Exists(c) || !b.sun[x, z]) continue;
                    Vector3 p = q.Cell(c);
                    // sunbeam cells read as window panes: a thin mullion shadow between neighbours
                    FillRect(m, N, world, new Rect(p.x - 0.455f, p.z - 0.455f, 0.91f, 0.91f), 1f, false);
                }

            Blur(m, N, 2);

            bool r8 = SystemInfo.SupportsTextureFormat(TextureFormat.R8);
            var tex = new Texture2D(N, N, r8 ? TextureFormat.R8 : TextureFormat.RGBA32, false, true)
            {
                name = "LightMask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var px32 = new Color32[N * N];
            for (int i = 0; i < m.Length; i++)
            {
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(m[i] * 255f), 0, 255);
                px32[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px32);
            tex.Apply(false, true);
            return tex;
        }

        static void FillRect(float[] m, int N, Rect world, Rect r, float v, bool max)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - world.x) / world.width * N), 0, N - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((r.xMax - world.x) / world.width * N), 0, N - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - world.y) / world.height * N), 0, N - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((r.yMax - world.y) / world.height * N), 0, N - 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = z * N + x;
                    m[i] = max ? Mathf.Max(m[i], v) : v;
                }
        }

        // a window of cols x rows panes projected on the floor, rotated and sheared
        static void Window(float[] m, int N, Rect world, Vector2 center, float angle, float shear, int cols, int rows, float pw, float ph, float gap, float level)
        {
            float tw = cols * pw + (cols - 1) * gap, th = rows * ph + (rows - 1) * gap;
            float ca = Mathf.Cos(angle * Mathf.Deg2Rad), sa = Mathf.Sin(angle * Mathf.Deg2Rad);
            float ext = Mathf.Max(tw, th) * 1.6f + 1f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - ext - world.x) / world.width * N), 0, N - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((center.x + ext - world.x) / world.width * N), 0, N - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((center.y - ext - world.y) / world.height * N), 0, N - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((center.y + ext - world.y) / world.height * N), 0, N - 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float wx = world.x + (x + 0.5f) / N * world.width - center.x;
                    float wz = world.y + (z + 0.5f) / N * world.height - center.y;
                    float lx = wx * ca + wz * sa, lz = -wx * sa + wz * ca;
                    lx -= lz * shear;
                    float ux = lx + tw * 0.5f, uz = lz + th * 0.5f;
                    if (ux < 0f || uz < 0f || ux > tw || uz > th) continue;
                    float cx = ux % (pw + gap), cz = uz % (ph + gap);
                    if (cx > pw || cz > ph) continue;
                    int i = z * N + x;
                    m[i] = Mathf.Max(m[i], level);
                }
        }

        // tree canopy overhead: soft shade blobs with sun flecks shining through
        static void Dapple(float[] m, int N, Rect world, Vector2 center, float radius, int seed)
        {
            var rnd = new System.Random(seed);
            for (int k = 0; k < 26; k++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rnd.NextDouble()) * radius;
                Vector2 c = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Blob(m, N, world, c, 0.6f + (float)rnd.NextDouble() * 0.7f, 0.42f, true);
            }
            for (int k = 0; k < 22; k++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rnd.NextDouble()) * radius * 0.9f;
                Vector2 c = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Blob(m, N, world, c, 0.1f + (float)rnd.NextDouble() * 0.16f, 0.95f, false);
            }
        }

        static void Blob(float[] m, int N, Rect world, Vector2 c, float rad, float v, bool multiply)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - rad - world.x) / world.width * N), 0, N - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + rad - world.x) / world.width * N), 0, N - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - rad - world.y) / world.height * N), 0, N - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + rad - world.y) / world.height * N), 0, N - 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float wx = world.x + (x + 0.5f) / N * world.width - c.x, wz = world.y + (z + 0.5f) / N * world.height - c.y;
                    if (wx * wx + wz * wz > rad * rad) continue;
                    int i = z * N + x;
                    m[i] = multiply ? Mathf.Min(m[i], Mathf.Max(0.12f, m[i] * v)) : Mathf.Max(m[i], v);
                }
        }

        // warm pool of firelight fading out with distance
        static void Radial(float[] m, int N, Rect world, Vector2 c, float radius, float strength)
        {
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    float wx = world.x + (x + 0.5f) / N * world.width - c.x, wz = world.y + (z + 0.5f) / N * world.height - c.y;
                    float t = 1f - Mathf.Sqrt(wx * wx + wz * wz) / radius;
                    if (t <= 0f) continue;
                    int i = z * N + x;
                    m[i] = Mathf.Max(m[i], strength * t * t * (3f - 2f * t));
                }
        }

        static void Frond(float[] m, int N, Rect world, Vector2 origin, float angle, float length, float shade)
        {
            float ca = Mathf.Cos(angle * Mathf.Deg2Rad), sa = Mathf.Sin(angle * Mathf.Deg2Rad);
            Vector2 dir = new Vector2(ca, sa), perp = new Vector2(-sa, ca);
            for (int i = 2; i <= 16; i++)
            {
                float t = i / 16f;
                Vector2 c = origin + dir * (t * length) + perp * (Mathf.Sin(t * 2f) * 0.3f);
                float len = Mathf.Lerp(0.95f, 0.4f, t);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 ld = (dir * 0.45f + perp * s).normalized;
                    Leaflet(m, N, world, c + ld * len * 0.5f, ld, len * 0.5f, 0.09f, shade);
                }
            }
        }

        static void Leaflet(float[] m, int N, Rect world, Vector2 c, Vector2 dir, float rl, float rw, float shade)
        {
            float ext = rl + 0.1f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - ext - world.x) / world.width * N), 0, N - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + ext - world.x) / world.width * N), 0, N - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - ext - world.y) / world.height * N), 0, N - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + ext - world.y) / world.height * N), 0, N - 1);
            Vector2 perp = new Vector2(-dir.y, dir.x);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(world.x + (x + 0.5f) / N * world.width, world.y + (z + 0.5f) / N * world.height) - c;
                    float u = Vector2.Dot(p, dir) / rl, v = Vector2.Dot(p, perp) / rw;
                    if (u * u + v * v > 1f) continue;
                    int i = z * N + x;
                    m[i] = Mathf.Min(m[i], m[i] * shade);
                }
        }

        static void Blur(float[] m, int N, int r)
        {
            var tmp = new float[m.Length];
            float inv = 1f / (2 * r + 1);
            for (int z = 0; z < N; z++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++) acc += m[z * N + Mathf.Clamp(k, 0, N - 1)];
                for (int x = 0; x < N; x++)
                {
                    tmp[z * N + x] = acc * inv;
                    acc += m[z * N + Mathf.Min(x + r + 1, N - 1)] - m[z * N + Mathf.Max(x - r, 0)];
                }
            }
            for (int x = 0; x < N; x++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++) acc += tmp[Mathf.Clamp(k, 0, N - 1) * N + x];
                for (int z = 0; z < N; z++)
                {
                    m[z * N + x] = acc * inv;
                    acc += tmp[Mathf.Min(z + r + 1, N - 1) * N + x] - tmp[Mathf.Max(z - r, 0) * N + x];
                }
            }
        }

        public void OrientBeams(Camera cam) { }

        void Update()
        {
            float t = Time.time;
            UpdateSnow(Time.deltaTime);
            if (_set.place == Place.Beach && !_set.Night) UpdateGulls(Time.deltaTime);
            if (_hasFire)
            {
                for (int i = 0; i < _flames.Count; i++)
                {
                    if (_flames[i] == null) continue;
                    float k = 1f + 0.13f * Mathf.Sin(t * 9.1f + i) + 0.07f * Mathf.Sin(t * 23.7f + i * 2f);
                    var s = _flameScale[i];
                    _flames[i].localScale = new Vector3(s.x * (2f - k) * 0.5f + s.x * 0.5f, s.y * k, s.z * (2f - k) * 0.5f + s.z * 0.5f);
                    _flames[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 5.3f + i) * 4f, t * 20f, Mathf.Sin(t * 4.1f) * 4f);
                }
                float g = 1f + 0.05f * Mathf.Sin(t * 7.3f) + 0.035f * Mathf.Sin(t * 17.9f) + 0.02f * Mathf.Sin(t * 31f);
                for (int i = 0; i < _glows.Count; i++) if (_glows[i] != null) _glows[i].localScale = _glowScale[i] * g;
                if (_key != null) _key.intensity = _mood.intensity * (0.97f + 0.03f * g);
            }
            if (_bulbGlows.Count > 0 || _flameBoards.Count > 0) UpdateCamp(t);

            if (Fx.I == null) return;
            _moteTimer -= Time.deltaTime;
            if (_moteTimer <= 0f && _mood.beamStrength > 0.2f && !_set.Outdoor && !_set.Fire)
            {
                _moteTimer = 0.12f;
                Vector3 p;
                if (_shaftSpots.Count > 0 && Random.value < 0.75f)
                {
                    // dust drifting inside the sun rays
                    int k = Random.Range(0, _shaftSpots.Count);
                    float t2 = Random.Range(0.15f, 2.4f);
                    p = _shaftSpots[k] + _shaftDir * t2 + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f)) * _shaftWidth[k];
                }
                else p = new Vector3(Random.Range(_rug.xMin - 1f, _rug.xMax + 1f), Random.Range(0.2f, 1.6f), Random.Range(_rug.yMin - 2f, _rug.yMax + 1f));
                Fx.I.Mote(p, _mood.beam);
            }
            _fxTimer -= Time.deltaTime;
            if (_fxTimer <= 0f)
            {
                if (_hasFire)
                {
                    // embers drifting up from the fire
                    _fxTimer = 0.22f;
                    Vector3 p = _firePos + new Vector3(Random.Range(-0.2f, 0.2f), 0.4f, Random.Range(-0.15f, 0.15f));
                    var c = Palette.Hex(Random.value < 0.5f ? "#FFB347" : "#FF7A2A");
                    Fx.I.Emit(p, new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.5f, 0.9f), Random.Range(-0.1f, 0.1f)), Random.Range(1f, 1.8f),
                        0.06f, 0.015f, c, Palette.WithAlpha(c, 0f), TexGen.Icon.Puff, true, -0.1f, 0.6f, 0f, 0.4f);
                }
                if (_set.place == Place.Campfire && Random.value < 0.85f)
                {
                    // fireflies drifting over the whole clearing
                    _fxTimer = Mathf.Min(_fxTimer > 0f ? _fxTimer : 0.2f, 0.2f);
                    SpawnFirefly();
                    if (Random.value < 0.5f) SpawnFirefly();
                }
                if (!_hasFire && _set.place != Place.Campfire) _fxTimer = 0.5f;
            }
            if (_water != null)
            {
                _water.localPosition = new Vector3(Mathf.Sin(t * 0.35f) * 0.4f + _rug.center.x, 0f, Mathf.Sin(t * 0.8f) * 0.12f);
                if (Random.value < Time.deltaTime * 6f)
                {
                    Vector3 sp = new Vector3(_rug.center.x + Random.Range(-5f, 5f), 0.02f, _shoreZ + (_seaUp ? 1f : -1f) * Random.Range(0.5f, 2.6f));
                    Fx.I.Sparkles(sp, 1, Color.white, 0.05f);
                }
            }
        }
    }
}
