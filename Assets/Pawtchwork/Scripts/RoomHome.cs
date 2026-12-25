using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The cat home (GameController7.cs): the living room floor round the big rug with the furniture you have set out
    // (HomeDecor.cs), each piece in a spot of its own, plus the slippers, yarn and toy mouse that are always lying about.
    // The pieces stand up the screen and down it too, so the tall phone picture is a full room, not a rug on bare boards.
    public sealed partial class RoomView
    {
        public static HashSet<string> HomeDecor;       // set while the home is being built, null otherwise

        void BuildHome(float L, float R, float T, float B, float midZ)
        {
            float fy = Layout.FloorY;
            var on = HomeDecor;
            float cx = _rug.center.x, cy = _rug.center.y;
            Baked("den", "yarn", new Vector3(R + 0.4f, fy, _rug.yMin - 0.35f), 40f, 1f);
            Baked("den", "slipper", new Vector3(R - 0.5f, fy, B - 1.45f), 70f, 1.1f);
            Baked("den", "slipper", new Vector3(R - 0.1f, fy, B - 1.65f), 98f, 1.1f);
            Baked("den", "mouse", new Vector3(L - 0.25f, fy, _rug.yMin + 0.6f), 120f, 1.2f);
            if (on.Contains("catbed")) Baked("den", "catbed", new Vector3(L - 0.9f, fy, midZ + 0.4f), 0f, 1.05f);
            if (on.Contains("armchair")) Baked("den", "armchair", new Vector3(L - 0.5f, fy, T + 2.2f), -40f, 1.1f);
            if (on.Contains("monstera"))
            {
                var m = new Vector2(R + 1.0f, B - 1.5f);
                Baked("den", "monstera", new Vector3(m.x, fy, m.y), 15f, 1f);
                _plantSpot = m; _plantScale = 1f; _hasPlant = true;
            }
            if (on.Contains("books")) Baked("den", "books4", new Vector3(L - 0.6f, fy, cy + 1.2f), 20f, 1.15f);
            if (on.Contains("pouf")) Baked("den", "pouf", new Vector3(R + 0.8f, fy, midZ - 0.6f), 0f, 1.1f);
            if (on.Contains("andon"))
            {
                var p = new Vector3(R + 0.4f, fy, T + 1.3f);
                Baked("tatami", "andon", p, 10f, 1.1f);
                if (_set.Night || _set.time == DayTime.Sunset) Glow(p, 3.4f, Palette.Lamp, 0.4f, false);
            }
            if (on.Contains("bonsai")) Baked("tatami", "bonsai", new Vector3(L + 1.0f, fy, T + 0.8f), 20f, 1.2f);
            if (on.Contains("teddy")) Baked("bedroom", "teddy", new Vector3(R + 0.45f, fy, cy + 0.4f), 200f, 1.1f);
            if (on.Contains("fireplace"))
            {
                float fw = Mathf.Clamp(_rug.width * 0.6f, 2.4f, 3.2f);
                _hearthScale = fw / 3f;
                Baked("cabin", "fireplace", new Vector3(cx, fy, T + 2.0f), 0f, fw / 3f);
                Fire(new Vector3(cx, fy + 0.08f, T + 1.48f), 1.25f * fw / 3f, 5.2f);
            }
            if (on.Contains("basket")) Baked("picnic", "basket", new Vector3(L + 0.4f, fy, B - 1.3f), -20f, 1.15f);
            if (on.Contains("deckchair")) Baked("beach", "deckchair", new Vector3(L - 1.0f, fy, cy - 1.0f), 20f, 1f);
            if (on.Contains("tent")) Baked("camp", "tent", new Vector3(R + 1.0f, fy, T + 2.6f), -16f, 0.8f);
            if (_set.Night) Lamp(DecorFactory.FloorLamp(true), new Vector3(L - 1.2f, fy, T + 1.2f), 0f, 1f, new Vector3(0.4f, 0f, 0f), 4.2f);
        }
    }
}
