using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Pawtchwork
{
    // Props rendered in Blender (Cycles) from straight above: each is a picture with its own soft shadow, laid flat
    // on the floor and lit like the floor (shader Pawtchwork/Baked), so a sunbeam or the evening light falls on them
    // the same way. Pictures live in Resources/Env/<place>/<name>.png; Resources/Env/<place>/sizes.txt gives each
    // picture's width in game units (the pictures are square, the prop sits in the middle). A third number means the
    // prop was pictured from the game camera's angle (tall pieces: the fireplace, the tent) and is stretched up the
    // screen by that much, so the camera sees its front as if it stood there.
    public sealed partial class RoomView
    {
        static readonly Dictionary<string, Material> _bakedMats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, float>> _bakedSizes = new Dictionary<string, Dictionary<string, float>>();
        static readonly Dictionary<string, float> _bakedStretch = new Dictionary<string, float>();
        static Mesh _bakedQuad;
        static Shader _bakedShader;
        int _bakedLayer;

        static float BakedSize(string place, string name)
        {
            if (!_bakedSizes.TryGetValue(place, out var d))
            {
                d = new Dictionary<string, float>();
                string ta = Art.Text("Env/" + place + "/sizes");
                if (ta != null)
                    foreach (var line in ta.Split('\n'))
                    {
                        var p = line.Trim().Split(' ');
                        if (p.Length >= 2 && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) d[p[0]] = v;
                        if (p.Length >= 3 && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float st)) _bakedStretch[place + "/" + p[0]] = st;
                    }
                _bakedSizes[place] = d;
            }
            return d.TryGetValue(name, out var s) ? s : 0f;
        }

        static bool HasBaked(string place) { BakedSize(place, ""); return _bakedSizes[place].Count > 0; }

        // Which Blender picture draws a prop, by the name the Build functions give it ("Place/Name"). "a|b" picks a
        // variant by the number at the end of the name (Fern3, Rock7), "*0.8" scales the picture, "@90" turns it (its
        // front differs from the old mesh's), "-" means the prop
        // is already drawn as part of another picture (the mugs on the cocoa stump).
        static readonly Dictionary<string, string> _bakedMap = new Dictionary<string, string>
        {
            { "Bedroom/Nightstand", "bedroom/nightstand" }, { "Bedroom/Teddy", "bedroom/teddy" }, { "Bedroom/Monstera", "den/monstera" },
            { "Bedroom/Books", "den/books" }, { "Bedroom/Slipper", "den/slipper" }, { "Bedroom/Slipper2", "den/slipper" },
            { "Bedroom/Yarn", "bedroom/yarnblue" }, { "Bedroom/Mouse", "den/mouse" },

            { "Beach/Castle", "beach/castle" }, { "Beach/Ball", "beach/beachball" }, { "Beach/Surfboard", "beach/surfboard" },
            { "Beach/DeckChair", "beach/deckchair" }, { "Beach/Crab", "beach/crab" }, { "Beach/Star1", "beach/starfish_a" },
            { "Beach/Star2", "beach/starfish_b" }, { "Beach/Star3", "beach/starfish_c" }, { "Beach/Shell1", "beach/shell_a" },
            { "Beach/Shell2", "beach/shell_b" }, { "Beach/Bucket", "beach/bucket" }, { "Beach/Melon", "beach/melon" },

            { "Picnic/Basket", "picnic/basket" }, { "Picnic/Pitcher", "picnic/pitcher" }, { "Picnic/Teapot", "picnic/teapot" },
            { "Picnic/Melon", "beach/melon" }, { "Picnic/Cupcake", "picnic/cupcake_a" }, { "Picnic/Cupcake2", "picnic/cupcake_b" },
            { "Picnic/Apple", "picnic/apple_red" }, { "Picnic/Apple2", "picnic/apple_green" }, { "Picnic/Hat", "picnic/sunhat" },
            { "Picnic/Daisies1", "picnic/daisies_a" }, { "Picnic/Daisies2", "picnic/daisies_b" }, { "Picnic/Daisies3", "picnic/daisies_c" },
            { "Picnic/Daisies4", "picnic/daisies_a" }, { "Picnic/Daisies5", "picnic/daisies_b" }, { "Picnic/Bush", "picnic/bush_a" },
            { "Picnic/Bush2", "picnic/bush_b" },

            { "Tatami/LowTable", "tatami/lowtable" }, { "Tatami/Zabuton", "tatami/zabuton_a" }, { "Tatami/Zabuton2", "tatami/zabuton_b" },
            { "Tatami/Zabuton3", "tatami/zabuton_a" }, { "Tatami/Bonsai", "tatami/bonsai" }, { "Tatami/Fan", "tatami/fan" },
            { "Tatami/Blossom", "tatami/blossom" }, { "Tatami/Andon", "tatami/andon" },

            { "Cabin/Firewood", "cabin/firewood" }, { "Cabin/Armchair", "den/armchair" }, { "Cabin/KnitBasket", "den/knitbasket" },
            { "Cabin/Mug", "cabin/cocoa" }, { "Cabin/Slipper", "den/slipper" },

            { "Campfire/Kettle", "camp/kettle" }, { "Campfire/Marshmallow", "camp/marshmallow" }, { "Campfire/Marshmallow2", "camp/marshmallow" },
            { "Campfire/CampChair", "camp/campchair_a" }, { "Campfire/CampChair2", "camp/campchair_b" }, { "Campfire/LogSeat", "camp/logseat" },
            { "Campfire/Firewood", "cabin/firewood" }, { "Campfire/SleepingBag", "camp/sleepingbag" }, { "Campfire/Backpack", "camp/backpack" },
            { "Campfire/CocoaStump", "camp/stumpcocoa" }, { "Campfire/Cocoa", "-" }, { "Campfire/Cocoa2", "-" },
            { "Campfire/PineTL", "camp/pine_a" }, { "Campfire/PineTR", "camp/pine_b" }, { "Campfire/PineT", "camp/pine_c" },
            { "Campfire/PineL", "camp/pine_a" }, { "Campfire/PineR", "camp/pine_b" }, { "Campfire/PineBL", "camp/pine_c" },
            { "Campfire/PineBR", "camp/pine_a" }, { "Campfire/Fern#", "camp/fern_a|camp/fern_b" }, { "Campfire/SideFern", "camp/fern_b" },
            { "Campfire/Rock#", "camp/rock_a|camp/rock_b" }, { "Campfire/Mush#", "camp/mushroom_a" }, { "Campfire/MushB#", "-" },
            { "Campfire/Cone#", "camp/pinecone*0.7" }, { "Campfire/FirePit", "camp/firepit" }, { "Campfire/Clearing", "camp/clearing" },
            { "Campfire/Tent", "camp/tent@-16" },
        };

        // true when a picture stands in for this prop (or the prop is already part of one: skip)
        bool BakedFor(string name, out string place, out string sprite, out float mul, out float turn, out bool skip)
        {
            place = sprite = null; mul = 1f; turn = 0f; skip = false;
            string key = _set.place + "/" + name;
            int number = 0;
            if (!_bakedMap.TryGetValue(key, out var v))
            {
                string bare = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                if (bare == name || !_bakedMap.TryGetValue(_set.place + "/" + bare + "#", out v)) return false;
                int.TryParse(name.Substring(bare.Length), out number);
            }
            if (v == "-") { skip = true; return true; }
            var options = v.Split('|');
            v = options[Mathf.Abs(number) % options.Length];
            int at = v.IndexOf('@');
            if (at > 0) { float.TryParse(v.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out turn); v = v.Substring(0, at); }
            int star = v.IndexOf('*');
            if (star > 0) { float.TryParse(v.Substring(star + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out mul); v = v.Substring(0, star); }
            int slash = v.IndexOf('/');
            place = v.Substring(0, slash); sprite = v.Substring(slash + 1);
            return BakedSize(place, sprite) > 0f;
        }

        // lays a baked prop on the floor at pos, turned by yaw (lift: raised that far, e.g. pillows on the bed); null when
        // its picture is missing
        GameObject Baked(string place, string name, Vector3 pos, float yaw, float scale = 1f, float lift = 0f)
        {
            string key = place + "/" + name;
            float size = BakedSize(place, name);
            if (size <= 0f) return null;
            if (!_bakedMats.TryGetValue(key, out var m) || m == null)
            {
                var tex = Art.Tex("Env/" + key);
                if (_bakedShader == null) _bakedShader = Resources.Load<Shader>("Shaders/PawBaked");
                if (_bakedShader == null) _bakedShader = Shader.Find("Pawtchwork/Baked");
                if (tex == null || _bakedShader == null) return null;
                m = new Material(_bakedShader) { name = "Baked_" + name, mainTexture = tex };
                _bakedMats[key] = m;
            }
            if (_bakedQuad == null)
            {
                var mb = new MeshBuilder();
                mb.FlatQuad(Vector3.zero, Vector2.one, Color.white, new Vector4(0, 0, 1, 1), Vector3.up);
                _bakedQuad = mb.ToMesh("BakedQuad");
            }
            // each picture a hair above the one before, so overlapping shadows never fight
            _bakedLayer++;
            var go = PropFactory.Spawn("Baked_" + name, _bakedQuad, m, transform, new Vector3(pos.x, Layout.FloorY + lift + 0.002f + 0.00005f * _bakedLayer, pos.z), yaw, false);
            float stretch = _bakedStretch.TryGetValue(key, out float st) ? st : 1f;
            go.transform.localScale = new Vector3(size * scale, 1f, size * scale * stretch);
            var mr = go.GetComponent<MeshRenderer>();
            mr.receiveShadows = true;
            // the pictures sort among themselves, and below everything else that is see-through: the cats' shadows, the
            // light and above all the wish bubbles (order 0) must never disappear under a rug
            mr.sortingOrder = _bakedLayer - 500;
            return go;
        }
    }
}
