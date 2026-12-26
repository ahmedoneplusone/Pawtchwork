using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Two more places: the cat café (tiled floor, little tables, a cat tree) and the snowy balcony (a deck with drifts of
    // snow, a cat snowman, a fir in a pot with lights, falling snow). Every prop is a picture rendered in Blender
    // (DevTools/blender/props.py: cafe, balcony). Also the storybook flames every fire uses.
    public sealed partial class RoomView
    {
        void BuildCafe(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            Baked("cafe", "cafetable", new Vector3(L - 0.35f, fy, T + 1.35f), 0f, 1.12f);
            Baked("cafe", "stool_a", new Vector3(L + 0.95f, fy, T + 0.85f), 0f, 1.05f);
            Baked("cafe", "cattree", new Vector3(R + 0.35f, fy, T + 1.25f), -12f, 1.2f);
            Baked("cafe", "cakestand", new Vector3(R - 1.35f, fy, T + 0.95f), 0f, 1.05f);
            Baked("cafe", "stool_b", new Vector3(R + 0.85f, fy, midZ - 0.1f), 0f, 1.05f);
            Baked("cafe", "latte", new Vector3(L - 0.55f, fy, midZ + 0.35f), 14f, 1.1f);
            Baked("cafe", "croissant", new Vector3(L - 0.65f, fy, _rug.yMax - 1.3f), -20f, 1.1f);
            Baked("cafe", "beansack", new Vector3(R + 0.6f, fy, _rug.yMax - 1.6f), 0f, 1.15f);
            Baked("cafe", "stool_a", new Vector3(L - 0.75f, fy, B - 0.6f), 0f, 1.05f);
            Baked("den", "succulent", new Vector3(R - 0.2f, fy, B - 0.95f), 0f, 1.2f);
            Baked("den", "yarn", new Vector3(L + 0.7f, fy, B - 1.1f), 30f, 0.95f);
            if (_set.Night)
            {
                // a candle on the table keeps it cosy
                Glow(new Vector3(L - 0.2f, fy, T + 1.3f), 4.4f, Palette.Lamp, 0.4f, true);
                Glow(new Vector3(R + 0.2f, fy, midZ), 3.4f, Palette.Lamp, 0.26f, false);
            }
        }

        void BuildBalcony(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            Baked("balcony", "planter", new Vector3(_rug.center.x - 1.5f, fy, T + 0.75f), 0f, 1.12f);
            Baked("balcony", "planter", new Vector3(_rug.center.x + 0.75f, fy, T + 0.75f), 180f, 1.12f);
            Baked("balcony", "snowpile_a", new Vector3(L - 0.9f, fy, T + 0.9f), 0f, 1.25f);
            Baked("balcony", "firpot", new Vector3(R + 0.2f, fy, T + 1.25f), 0f, 1.2f);
            Baked("balcony", "snowman", new Vector3(L - 0.65f, fy, _rug.yMax - 0.95f), 0f, 1.2f);
            Baked("balcony", "sled", new Vector3(R + 0.85f, fy, midZ + 0.25f), -16f, 1.0f);
            Baked("balcony", "snowpile_b", new Vector3(R + 0.9f, fy, _rug.yMax - 1.9f), 30f, 1.0f);
            Baked("balcony", "mittens", new Vector3(L - 0.5f, fy, midZ + 0.15f), 22f, 1.1f);
            Baked("cabin", "cocoa", new Vector3(L - 0.35f, fy, midZ + 1.1f), 40f, 1.25f);
            Baked("balcony", "snowpile_b", new Vector3(L - 0.9f, fy, B - 0.5f), 200f, 1.15f);
            Baked("balcony", "snowpile_a", new Vector3(R + 0.6f, fy, B - 1.0f), 120f, 1.1f);
            var lantern = new Vector3(R - 0.75f, fy, T + 0.55f);
            Prop("Lantern", DecorFactory.Lantern(), lantern, 0f, 1.1f);
            Prop("LanternGlow", DecorFactory.LanternGlass(), lantern, 0f, 1.11f, Emissive("lanternGlass", Palette.Lamp, 1.1f), false);
            Glow(lantern, _set.Night ? 4.2f : 2f, Palette.Lamp, _set.Night ? 0.46f : 0.22f, true);
            if (_set.Night) Glow(new Vector3(R + 0.2f, fy, T + 1.25f), 3f, Palette.Hex("#FFD9A0"), 0.3f, true);
            _snowing = true;
        }

        // ------------------------------------------------------------------ falling snow
        bool _snowing;
        float _snowTimer;
        void UpdateSnow(float dt)
        {
            if (!_snowing || Fx.I == null) return;
            _snowTimer -= dt;
            if (_snowTimer > 0f) return;
            _snowTimer = SaveData.Calm || Perf.Lite ? 0.5f : 0.16f;
            var p = new Vector3(_rug.center.x + Random.Range(-6f, 6f), 4.5f, _rug.center.y + Random.Range(-9f, 6f));
            Fx.I.Snowflake(p, Random.Range(0.07f, 0.14f));
        }

        // ------------------------------------------------------------------ flames
        static readonly Material[] _flameMats = new Material[3];

        // three painted flames facing the camera, over the pictures of the hearth (which are drawn late, so a flame has to
        // be drawn later still)
        void Flames(Vector3 pos, float scale)
        {
            var gc = GameController.I;
            _camRot = Quaternion.Euler(gc != null ? gc.CameraPitch : 80f, 0f, 0f);
            _flameBoards.Clear(); _flameBoardScale.Clear();
            Vector3[] offs = { new Vector3(-0.26f, 0f, 0.05f), new Vector3(0.27f, 0f, 0.03f), new Vector3(0f, 0f, -0.05f) };
            float[] sizes = { 0.7f, 0.76f, 1.08f };
            for (int i = 0; i < 3; i++)
            {
                if (_flameMats[i] == null)
                {
                    var tex = Art.Tex("Env/fire/flame_" + i);
                    _flameMats[i] = Look.Sprite("flame_" + i, tex != null ? tex : TexGen.FlameSprite, false, 3072 + i);
                }
                var mb = new MeshBuilder();
                float w = 0.6f * sizes[i] * scale, h = 0.92f * sizes[i] * scale;
                int a = mb.Vert(new Vector3(-w * 0.5f, 0f, 0f), Vector3.back, Color.white, new Vector2(0f, 0f));
                int b = mb.Vert(new Vector3(w * 0.5f, 0f, 0f), Vector3.back, Color.white, new Vector2(1f, 0f));
                int c = mb.Vert(new Vector3(w * 0.5f, h, 0f), Vector3.back, Color.white, new Vector2(1f, 1f));
                int d = mb.Vert(new Vector3(-w * 0.5f, h, 0f), Vector3.back, Color.white, new Vector2(0f, 1f));
                mb.Tri(a, d, c); mb.Tri(a, c, b);
                var go = PropFactory.Spawn("Flame" + i, mb.ToMesh("FlameBoard"), _flameMats[i], transform, pos + offs[i] * scale + Vector3.up * 0.1f, 0f, false);
                go.GetComponent<MeshRenderer>().sortingOrder = -100 + i;
                go.transform.rotation = _camRot;
                _flameBoards.Add(go.transform); _flameBoardScale.Add(go.transform.localScale);
            }
        }
    }
}
