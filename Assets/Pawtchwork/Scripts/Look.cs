using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pawtchwork
{
    // Materials, global lighting, the window light mask and post-processing — all derived from the Palette.
    public static class Look
    {
        static Shader _lit, _sprite, _cat, _outline, _fur, _ink;
        static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static Shader Load(ref Shader cache, string res, string find)
        {
            if (cache == null) cache = Resources.Load<Shader>(res);
            if (cache == null) cache = Shader.Find(find);
            if (cache == null) Debug.LogError("[Pawtchwork] shader missing: " + find);
            return cache;
        }

        public static Shader LitShader => Load(ref _lit, "Shaders/PawSoftLit", "Pawtchwork/SoftLit");
        public static Shader SpriteShader => Load(ref _sprite, "Shaders/PawSprite", "Pawtchwork/Sprite");
        public static Shader CatShader => Load(ref _cat, "Shaders/PawCat", "Pawtchwork/Cat");
        public static Shader OutlineShader => Load(ref _outline, "Shaders/PawOutline", "Pawtchwork/Outline");
        public static Shader FurShader => Load(ref _fur, "Shaders/PawFur", "Pawtchwork/Fur");
        public static Shader InkShader => Load(ref _ink, "Shaders/PawInk", "Pawtchwork/Ink");

        // ---- the drawn outline: everything that matters wears a dark ink line, like the logo and the buttons
        public static readonly Color InkColor = Palette.Hex("#3A2118");
        public const float PropInk = 0.028f;
        // cats: the line has to clear the fur, which is a fixed length whatever size the cat is shown at
        public static float CatInk(float scale) => (FurShells > 0 ? 0.05f : 0.028f) + 0.022f * Mathf.Max(0.5f, scale);

        static Material _inkMat, _inkFlat;
        public static Material Ink
        {
            get
            {
                if (_inkMat != null) return _inkMat;
                _inkMat = new Material(InkShader) { name = "PawInk", enableInstancing = false };
                _inkMat.SetColor("_OutlineColor", InkColor);
                _inkMat.SetFloat("_OutlineWidth", PropInk);
                return _inkMat;
            }
        }

        // flat ink for the border under rugs and mats
        public static Material InkFlat
        {
            get
            {
                if (_inkFlat != null) return _inkFlat;
                _inkFlat = new Material(SpriteShader) { name = "PawInkFlat", renderQueue = 2995 };
                _inkFlat.SetTexture(MainTex, Texture2D.whiteTexture);
                _inkFlat.SetColor(ColorId, InkColor);
                _inkFlat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                _inkFlat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                _inkFlat.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                return _inkFlat;
            }
        }

        // give a prop the ink line (a second material that draws its inflated back faces)
        public static GameObject Inked(GameObject go)
        {
            var mr = go != null ? go.GetComponent<MeshRenderer>() : null;
            if (mr == null || mr.sharedMaterial == null || mr.sharedMaterial.shader != LitShader) return go;
            mr.sharedMaterials = new[] { mr.sharedMaterial, Ink };
            return go;
        }

        // fur shells per furry part: none. The shell fur was taken out of the game on 14 Nov 2026 (it read as short,
        // fizzy and shimmery on phones), together with its "Fluffy fur" setting; the shader is kept in
        // _pawtools/fur_removed. Cats are drawn as their smooth plush body with the ink outline.
        public static int FurShells => 0;

        public static Material Lit(string key, Texture tex = null, float gloss = 0f, float rim = 0.2f, float wrap = 0.45f, float soft = 0.6f, Vector2? tiling = null)
        {
            if (_cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitShader) { name = "Paw_" + key, enableInstancing = false };
            if (tex != null) m.SetTexture(BaseMap, tex);
            if (tiling.HasValue) m.SetTextureScale(BaseMap, tiling.Value);
            m.SetColor(BaseColor, Color.white);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_Wrap", wrap);
            m.SetFloat("_Soft", soft);
            _cache[key] = m;
            return m;
        }

        public static Material Sprite(string key, Texture tex, bool additive, int queue = 3000, bool alwaysOnTop = false)
        {
            if (_cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(SpriteShader) { name = "PawFx_" + key, renderQueue = queue };
            m.SetTexture(MainTex, tex != null ? tex : Texture2D.whiteTexture);
            m.SetColor(ColorId, Color.white);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZTest", alwaysOnTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
            _cache[key] = m;
            return m;
        }

        // one material per cat (coat colours + live expression / jelly parameters)
        // every cat's eyes are drawn this much bigger than its character sheet says: big eyes read from far away
        public const float EyeBoost = 1.16f;

        public static Material NewCatMaterial(Palette.Coat coat, Persona who, int seed, int stencil)
        {
            var m = new Material(CatShader) { name = "PawCat_" + coat.label, enableInstancing = false };
            m.SetColor("_CoatBase", coat.baseC);
            m.SetColor("_CoatBelly", coat.belly);
            m.SetColor("_CoatMark", coat.mark);
            m.SetColor("_CoatMark2", coat.mark2);
            m.SetFloat("_Pattern", (int)coat.pattern);
            m.SetFloat("_Seed", (seed % 97) * 0.731f);
            m.SetFloat("_Stripes", coat.stripes > 0f ? coat.stripes : 3f);
            m.SetColor("_EyeColor", coat.eye.a > 0f ? coat.eye : Palette.Hex("#FFD23A"));
            m.SetFloat("_EyeStyle", coat.sclera || who.whites ? 1f : 0f);
            m.SetColor("_NoseColor", coat.nose);
            m.SetColor("_InnerEar", coat.darkFur ? Palette.Hex("#E8869A") : Palette.InnerEar);
            m.SetColor("_PadColor", coat.darkFur ? Palette.Hex("#E87C94") : Palette.Pads);
            m.SetColor("_Ink", Palette.Hex("#231A22"));
            m.SetFloat("_Gloss", coat.darkFur ? 0.45f : 0.3f);
            // the face rig: this character's fixed numbers (CatView animates lids, pupils, brows and mouth)
            m.SetVector("_Look", new Vector4(who.restL.x, who.restL.y, who.restR.x, who.restR.y));
            m.SetVector("_EyeA", new Vector4(who.eyeGap, who.eyeY, who.eyeSize * EyeBoost, who.eyeTall));
            m.SetVector("_EyeB", new Vector4(who.eyeLeft, who.pupil, who.slit, who.sparkle));
            m.SetVector("_EyeMode", new Vector4(0f, 0f, 1f, 0f));
            m.SetVector("_Lids", new Vector4(who.lid, who.lid, who.lidTilt, who.lowerLid));
            m.SetVector("_BrowA", new Vector4(who.brow, who.browSlope, 0f, who.lashes ? 1f : 0f));
            m.SetVector("_MouthA", new Vector4((float)who.mouth, 0f, who.tongue, (float)who.teeth));
            m.SetVector("_MouthB", new Vector4(0f, 0f, (float)who.mark, who.faceScale));
            CatFactory.EarInfo(who.Head, out var inL, out var inR, out float innerR, out float rootZ, out var pivot);
            m.SetVector("_EarInL", inL);
            m.SetVector("_EarInR", inR);
            // the fur keeps clear of the painted face: wide-set or large eyes need a wider clearing
            float faceRx = Mathf.Max(0.34f, (who.eyeGap + 0.1f * who.eyeSize * EyeBoost) * who.faceScale + 0.05f);
            m.SetVector("_HeadA", new Vector4(innerR, rootZ, faceRx, 0.27f));
            m.SetVector("_EarPivot", new Vector4(pivot.x, pivot.y, 0f, 0f));
            m.SetVector("_EarPose", Vector4.zero);
            m.SetVector("_BodyA", new Vector4(who.chestSpot ? 1f : 0f, who.blush, 0f, 0f));
            m.SetFloat("_StencilRef", stencil);
            return m;
        }

        public static Material NewFurMaterial(Material cat, float fluff = 1f)
        {
            var m = new Material(FurShader) { name = cat.name + "_Fur", enableInstancing = false };
            string[] cols = { "_CoatBase", "_CoatBelly", "_CoatMark", "_CoatMark2", "_EyeColor", "_NoseColor", "_InnerEar", "_PadColor", "_Ink" };
            foreach (var c in cols) m.SetColor(c, cat.GetColor(c));
            string[] floats = { "_Pattern", "_Seed", "_Stripes", "_EyeStyle" };
            foreach (var f in floats) m.SetFloat(f, cat.GetFloat(f));
            string[] vecs = { "_Look", "_EyeA", "_EyeB", "_EyeMode", "_Lids", "_BrowA", "_MouthA", "_MouthB", "_EarInL", "_EarInR", "_HeadA", "_EarPivot", "_BodyA" };
            foreach (var v in vecs) m.SetVector(v, cat.GetVector(v));
            m.SetFloat("_Gloss", 0.15f);
            bool dark = cat.GetColor("_CoatBase").grayscale < 0.25f;
            // long hair that lies along the body (see PawFur.shader): about 14 px of fur on a 1080-wide screen, drawn as
            // locks (22 per unit) that taper to a point, so it reads as long fur and doesn't fizz on a phone screen
            m.SetFloat("_FurLength", (dark ? 0.095f : 0.11f) * fluff);
            m.SetFloat("_FurDensity", 22f);
            return m;
        }

        static Material _nameTag;
        // sticker-style label material for world-space cat names (white fill, thick ink outline)
        public static Material NameTagMaterial(TMPro.TMP_FontAsset font)
        {
            if (_nameTag != null) return _nameTag;
            _nameTag = new Material(font.material) { name = "NameTag" };
            _nameTag.EnableKeyword("OUTLINE_ON");
            _nameTag.SetFloat("_OutlineWidth", 0.32f);
            _nameTag.SetColor("_OutlineColor", Palette.Ink);
            _nameTag.SetFloat("_FaceDilate", 0.2f);
            _nameTag.renderQueue = 3400;
            return _nameTag;
        }

        public static Material NewOutlineMaterial(int stencil)
        {
            var m = new Material(OutlineShader) { name = "PawOutline", enableInstancing = false };
            m.SetColor("_OutlineColor", Color.white);
            m.SetFloat("_OutlineWidth", 0f);
            m.SetFloat("_StencilRef", stencil);
            return m;
        }

        // Standard materials used across the game
        public static Material VertexLit => Lit("vertex", null, 0.3f, 0.3f, 0.5f, 0.65f);
        public static Material Fur => Lit("fur", null, 0f, 0.28f, 0.55f, 0.7f);
        public static Material Glossy => Lit("gloss", null, 0.85f, 0.12f, 0.4f, 0.55f);
        public static Material Plastic => Lit("plastic", null, 0.6f, 0.22f, 0.45f, 0.6f);
        public static Material Quilt => Lit("quilt", TexGen.Quilt, 0f, 0.12f, 0.5f, 0.65f);
        public static Material FloorMat => Lit("floor", TexGen.Floor, 0.12f, 0.04f, 0.4f, 0.6f, new Vector2(0.25f, 0.25f));
        public static Material SandMat => Lit("sand", TexGen.BeachSand, 0f, 0.03f, 0.5f, 0.6f, new Vector2(0.25f, 0.25f));
        public static Material RugMat => Lit("rug", TexGen.Rug, 0f, 0.06f, 0.5f, 0.6f);
        public static Material TowelMat => Lit("towel", TexGen.Towel, 0f, 0.06f, 0.5f, 0.6f);
        public static Material MatMat => Lit("mat", TexGen.MatStripes, 0f, 0.06f, 0.5f, 0.6f);
        public static Material WallMat => Lit("wall", TexGen.Wall, 0f, 0.05f, 0.5f, 0.6f, new Vector2(2f, 1.5f));
        public static Material IconAlpha => Sprite("icons", TexGen.Icons, false, 3100);
        public static Material IconOnTop => Sprite("iconsTop", TexGen.Icons, false, 3200, true);
        public static Material FxAlpha => Sprite("fx", TexGen.Icons, false, 3150);
        public static Material FxAdd => Sprite("fxAdd", TexGen.Icons, true, 3160);
        public static Material SunPatch => Sprite("sun", TexGen.SoftSquare, true, 3006);
        public static Material SunTintMat => Sprite("sunTint", TexGen.SoftSquare, false, 3004);
        public static Material Highlight => Sprite("hl", TexGen.SoftSquare, false, 3010);
        public static Material CellLines => Sprite("cells", TexGen.CellFrame, false, 3002);
        public static Material ContactShadow => Sprite("contact", TexGen.SoftSquare, false, 3001);
        public static Material Beam => Sprite("beam", TexGen.Beam, true, 3050);
        public static Material SunColumn => Sprite("sunColumn", TexGen.BeamUp, true, 3060);
        public static Material Water => Sprite("water", TexGen.Water, false, 2990);
        public static Material WetSand => Sprite("wetsand", TexGen.WetSand, false, 2985);   // under the foam

        static Volume _volume;
        static Bloom _bloom; static Tonemapping _tone; static Vignette _vig; static ColorAdjustments _ca; static WhiteBalance _wb;

        public static void SetupVolume(GameObject host)
        {
            _volume = host.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "PawtchworkLook";
            _volume.sharedProfile = profile;
            _tone = profile.Add<Tonemapping>(true);
            _tone.mode.Override(TonemappingMode.Neutral);
            _bloom = profile.Add<Bloom>(true);
            _bloom.intensity.Override(0.65f);
            _bloom.threshold.Override(0.93f);
            _bloom.scatter.Override(0.68f);
            _bloom.tint.Override(Palette.Lamp);
            _vig = profile.Add<Vignette>(true);
            _vig.intensity.Override(0.27f);
            _vig.smoothness.Override(0.5f);
            _vig.color.Override(Palette.Shadow * 0.5f);
            _ca = profile.Add<ColorAdjustments>(true);
            _ca.saturation.Override(20f);
            _ca.contrast.Override(15f);
            _ca.postExposure.Override(0.1f);
            _wb = profile.Add<WhiteBalance>(true);
            _wb.temperature.Override(10f);
        }

        // soft even daylight for the portraits (Portrait.cs), and back to the room's own light
        static Palette.Mood _moodNow; static Light _keyNow; static bool _hasMood;
        public static void PortraitLight(bool on)
        {
            if (on)
            {
                Apply(Palette.ChapterMood(1), _keyNow);
                Shader.SetGlobalTexture("_PawLightMask", Texture2D.whiteTexture);
                if (_keyNow != null)
                {
                    _keyNow.transform.rotation = Quaternion.LookRotation(new Vector3(0.12f, -1f, 0.32f));
                    _keyNow.intensity *= 0.94f;
                    Vector3 toLight = -_keyNow.transform.forward;
                    Shader.SetGlobalVector("_PawLightDir", new Vector4(toLight.x, toLight.y, toLight.z, 0f));
                }
                return;
            }
            if (_hasMood) Apply(_moodNow, _keyNow);
        }

        // the light goes down for a finished level (0: as the place has it)
        static float _exposure;
        public static float DimNow { get; private set; }
        public static void Dim(float k) { DimNow = k; if (_ca != null) _ca.postExposure.Override(_exposure - k); }

        public static void ApplyMood(Palette.Mood m, Light key)
        {
            _moodNow = m; _keyNow = key; _hasMood = true;
            Apply(m, key);
        }

        static void Apply(Palette.Mood m, Light key)
        {
            if (key != null)
            {
                key.color = m.key;
                key.intensity = m.intensity;
                key.transform.rotation = Quaternion.Euler(m.angles.x, m.angles.y, 0f);
                Vector3 toLight = -key.transform.forward;
                Shader.SetGlobalVector("_PawLightDir", new Vector4(toLight.x, toLight.y, toLight.z, Shader.GetGlobalVector("_PawLightDir").w));
            }
            Shader.SetGlobalColor("_PawShadowTint", m.shadowTint.linear);
            Shader.SetGlobalColor("_PawAmbSky", m.sky.linear);
            Shader.SetGlobalColor("_PawAmbEquator", m.equator.linear);
            Shader.SetGlobalColor("_PawAmbGround", m.ground.linear);
            Shader.SetGlobalColor("_PawRimColor", Color.Lerp(m.key, Palette.Sun, 0.5f).linear);
            Shader.SetGlobalFloat("_PawAmbStrength", m.night ? 0.36f : 0.3f);
            // the "vivid" look: colours drawn richer than painted, and shade that keeps each surface's hue
            Shader.SetGlobalFloat("_PawVivid", 1.12f);
            Shader.SetGlobalFloat("_PawShadeHue", 0.38f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.sky;
            RenderSettings.ambientEquatorColor = m.equator;
            RenderSettings.ambientGroundColor = m.ground;
            RenderSettings.fog = false;
            if (_wb != null) _wb.temperature.Override(m.temperature);
            if (_bloom != null)
            {
                _bloom.tint.Override(Color.Lerp(m.key, Color.white, 0.4f));
                _bloom.intensity.Override(m.night ? 0.8f : 0.65f);
            }
            if (_ca != null)
            {
                _exposure = m.exposure;
                _ca.postExposure.Override(m.exposure);
                _ca.saturation.Override(m.night ? 14f : 20f);
            }
        }

        // the window / sunbeam mask: texture covers `world` (x, z, width, depth)
        public static void SetLightMask(Texture2D mask, Rect world, Light key)
        {
            Shader.SetGlobalTexture("_PawLightMask", mask);
            Shader.SetGlobalVector("_PawLightMaskST", new Vector4(1f / world.width, 1f / world.height, -world.x / world.width, -world.y / world.height));
            Vector3 toLight = key != null ? -key.transform.forward : Vector3.up;
            Shader.SetGlobalVector("_PawLightDir", new Vector4(toLight.x, toLight.y, toLight.z, mask != null ? 1f : 0f));
        }
    }
}
