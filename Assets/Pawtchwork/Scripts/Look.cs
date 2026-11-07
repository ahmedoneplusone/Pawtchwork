using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pawtchwork
{
    // Materials, global lighting and post-processing — all derived from the Palette (art bible).
    public static class Look
    {
        static Shader _lit, _sprite;
        static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        public static Shader LitShader
        {
            get
            {
                if (_lit == null) _lit = Resources.Load<Shader>("Shaders/PawSoftLit");
                if (_lit == null) _lit = Shader.Find("Pawtchwork/SoftLit");
                if (_lit == null) Debug.LogError("[Pawtchwork] SoftLit shader missing");
                return _lit;
            }
        }

        public static Shader SpriteShader
        {
            get
            {
                if (_sprite == null) _sprite = Resources.Load<Shader>("Shaders/PawSprite");
                if (_sprite == null) _sprite = Shader.Find("Pawtchwork/Sprite");
                if (_sprite == null) Debug.LogError("[Pawtchwork] Sprite shader missing");
                return _sprite;
            }
        }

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

        // Standard materials used across the game
        public static Material VertexLit => Lit("vertex");
        public static Material Fur => Lit("fur", null, 0f, 0.28f, 0.55f, 0.7f);
        public static Material Glossy => Lit("gloss", null, 0.85f, 0.1f, 0.3f, 0.45f);
        public static Material Quilt => Lit("quilt", TexGen.Quilt, 0f, 0.12f, 0.5f, 0.65f);
        public static Material FloorMat => Lit("floor", TexGen.Floor, 0.05f, 0.05f, 0.4f, 0.6f, new Vector2(0.25f, 0.25f));
        public static Material RugMat => Lit("rug", TexGen.Rug, 0f, 0.08f, 0.5f, 0.6f);
        public static Material WallMat => Lit("wall", TexGen.Wall, 0f, 0.05f, 0.5f, 0.6f, new Vector2(2f, 1.5f));
        public static Material IconAlpha => Sprite("icons", TexGen.Icons, false, 3100);
        public static Material IconOnTop => Sprite("iconsTop", TexGen.Icons, false, 3200, true);
        public static Material FxAlpha => Sprite("fx", TexGen.Icons, false, 3150);
        public static Material FxAdd => Sprite("fxAdd", TexGen.Icons, true, 3160);
        public static Material SunPatch => Sprite("sun", TexGen.SoftSquare, true, 3006);
        public static Material SunTintMat => Sprite("sunTint", TexGen.SoftSquare, false, 3004);
        public static Material Highlight => Sprite("hl", TexGen.SoftSquare, false, 3010);
        public static Material Beam => Sprite("beam", TexGen.Beam, true, 3050);
        public static Material SunColumn => Sprite("sunColumn", TexGen.BeamUp, true, 3060);
        public static Material ContactShadow => Sprite("contact", TexGen.Icons, false, 3001);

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
            _bloom.intensity.Override(0.32f);
            _bloom.threshold.Override(1.05f);
            _bloom.scatter.Override(0.65f);
            _bloom.tint.Override(Palette.Lamp);
            _vig = profile.Add<Vignette>(true);
            _vig.intensity.Override(0.24f);
            _vig.smoothness.Override(0.45f);
            _vig.color.Override(Palette.Shadow * 0.35f);
            _ca = profile.Add<ColorAdjustments>(true);
            _ca.saturation.Override(9f);
            _ca.contrast.Override(6f);
            _ca.postExposure.Override(0.05f);
            _wb = profile.Add<WhiteBalance>(true);
            _wb.temperature.Override(8f);
        }

        public static void ApplyMood(Palette.Mood m, Light key)
        {
            if (key != null)
            {
                key.color = m.key;
                key.intensity = m.intensity;
                key.transform.rotation = Quaternion.Euler(m.angles.x, m.angles.y, 0f);
            }
            Shader.SetGlobalColor("_PawShadowTint", new Color(
                Mathf.Lerp(0.42f, m.shadowTint.r, 0.55f), Mathf.Lerp(0.42f, m.shadowTint.g, 0.55f), Mathf.Lerp(0.42f, m.shadowTint.b, 0.55f), 1f).linear);
            Shader.SetGlobalColor("_PawAmbSky", m.sky.linear);
            Shader.SetGlobalColor("_PawAmbEquator", m.equator.linear);
            Shader.SetGlobalColor("_PawAmbGround", m.ground.linear);
            Shader.SetGlobalColor("_PawRimColor", Color.Lerp(m.key, Palette.Sun, 0.5f).linear);
            Shader.SetGlobalFloat("_PawAmbStrength", 0.32f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.sky;
            RenderSettings.ambientEquatorColor = m.equator;
            RenderSettings.ambientGroundColor = m.ground;
            RenderSettings.fog = false;
            if (_wb != null) _wb.temperature.Override(m.temperature);
            if (_bloom != null) _bloom.tint.Override(Color.Lerp(m.key, Color.white, 0.4f));
        }
    }
}
