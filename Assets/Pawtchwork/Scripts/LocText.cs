using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace Pawtchwork
{
    // System fonts for the languages the game's own two fonts cannot write.
    public static class LocFonts
    {
        static readonly string[] Latin = { "roboto", "sfpro", "sfui", "helveticaneue", "helvetica", "segoeui", "arial", "notosans", "droidsans" };
        static string[] _installed, _norm;
        static readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();
        static readonly Dictionary<string, bool> _can = new Dictionary<string, bool>();

        static string Norm(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        static void Load()
        {
            if (_installed != null) return;
            try { _installed = Font.GetOSInstalledFontNames() ?? new string[0]; } catch { _installed = new string[0]; }
            _norm = new string[_installed.Length];
            for (int i = 0; i < _installed.Length; i++) _norm[i] = Norm(_installed[i]);
        }

        // installed fonts that can write this language, best first (plain weights before bold ones)
        static List<string> Match(Loc.Lang l)
        {
            Load();
            var res = new List<string>();
            var want = new List<string>();
            if (l.fonts != null) foreach (var f in l.fonts) want.Add(Norm(f));
            if (l.fonts == null || !l.shaped) want.AddRange(Latin);
            foreach (var w in want)
            {
                string best = null; int bestScore = int.MaxValue;
                for (int i = 0; i < _norm.Length; i++)
                {
                    if (!_norm[i].Contains(w)) continue;
                    string n = _norm[i];
                    bool fancy = n.Contains("italic") || n.Contains("oblique") || n.Contains("light") || n.Contains("thin") || n.Contains("black") || n.Contains("condensed") || n.Contains("mono") || n.Contains("serif") && !n.Contains("sans");
                    int score = (fancy ? 1000 : 0) + (n.Contains("bold") ? -500 : n.Contains("medium") ? -300 : 0)   // the game's lettering is chunky: a bold cut sits best beside it
                                + n.Length;
                    if (score < bestScore) { bestScore = score; best = _installed[i]; }
                }
                if (best != null && !res.Contains(best)) res.Add(best);
            }
            return res;
        }

        // a language is offered only when this device has a font that can write it
        public static bool CanShow(Loc.Lang l)
        {
            if (l.fonts == null) return true;
            if (_can.TryGetValue(l.code, out bool b)) return b;
            Load();
            b = false;
            foreach (var f in l.fonts)
            {
                string w = Norm(f);
                if (!l.shaped && System.Array.IndexOf(Latin, w) >= 0) continue;
                foreach (var n in _norm) if (n.Contains(w)) { b = true; break; }
                if (b) break;
            }
            if (!l.shaped && (l.code == "ru" || l.code == "tr" || l.code == "pl" || l.code == "vi")) b = Match(l).Count > 0;
            _can[l.code] = b;
            return b;
        }

        public static Font For(Loc.Lang l)
        {
            if (_fonts.TryGetValue(l.code, out var f) && f != null) return f;
            var names = Match(l);
            if (names.Count == 0) names.Add("Arial");
            f = Font.CreateDynamicFontFromOSFont(names.ToArray(), 48);
            _fonts[l.code] = f;
            return f;
        }
    }

    // Puts every label of the game into the chosen language. It watches all TextMeshPro labels: when one gets a
    // new text it looks the text up (English is the key) and swaps in the translation. Text the game's fonts
    // cannot write (Arabic, Hindi, Chinese, Polish letters...) is drawn by UI Toolkit's Advanced Text Generator,
    // which shapes and orders it properly, into one shared texture; a picture of that sits over the label.
    public sealed class LocText : MonoBehaviour
    {
        sealed class Entry
        {
            public TMP_Text t; public string source, shown, drawn; public int ver = -1;
            public bool keep; public Loc.Lang keepLang;
            public RawImage img; public Label label; public RectInt slot; public float size; public int fit; public Color color;
        }

        const int Atlas = 2048;
        static LocText _i;
        static readonly Dictionary<TMP_Text, Entry> _entries = new Dictionary<TMP_Text, Entry>();
        static readonly List<Entry> _list = new List<Entry>();
        static readonly List<TMP_Text> _keepQueue = new List<TMP_Text>();
        static readonly List<Loc.Lang> _keepLang = new List<Loc.Lang>();

        UIDocument _doc;
        RenderTexture _rt;
        float _scan;
        int _shelfX, _shelfY, _shelfH;
        float _k = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            _entries.Clear(); _list.Clear(); _keepQueue.Clear(); _keepLang.Clear();
            var go = new GameObject("LocText");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<LocText>();
        }

        // this label holds a language's own name (or other text that must stay as it is): never translated, and
        // written with that language's font
        public static void Keep(TMP_Text t, Loc.Lang l = null)
        {
            _keepQueue.Add(t); _keepLang.Add(l);
        }

        static bool Plain(string s)
        {
            foreach (char c in s) if (c > 0x7e) return false;
            return true;
        }

        void Panel()
        {
            if (_doc != null) return;
            _rt = new RenderTexture(Atlas, Atlas, 0, RenderTextureFormat.ARGB32) { name = "LocAtlas", filterMode = FilterMode.Bilinear };
            _rt.Create();
            var src = Resources.Load<PanelSettings>("Loc/LocPanel");
            var ps = src != null ? Instantiate(src) : ScriptableObject.CreateInstance<PanelSettings>();
            ps.targetTexture = _rt;
            ps.clearColor = true;
            ps.colorClearValue = new Color(0f, 0f, 0f, 0f);
            ps.scaleMode = PanelScaleMode.ConstantPixelSize;
            ps.scale = 1f;
            var go = new GameObject("LocPanel");
            DontDestroyOnLoad(go);
            _doc = go.AddComponent<UIDocument>();
            _doc.panelSettings = ps;
        }

        void Update()
        {
            // new labels appear when screens are built and when cats are spawned
            _scan -= Time.unscaledDeltaTime;
            if (_scan <= 0f)
            {
                _scan = 0.35f;
                foreach (var t in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!_entries.ContainsKey(t)) { var e = new Entry { t = t }; _entries[t] = e; _list.Add(e); }
                for (int i = 0; i < _keepQueue.Count; i++)
                    if (_keepQueue[i] != null && _entries.TryGetValue(_keepQueue[i], out var ke)) { ke.keep = true; ke.keepLang = _keepLang[i]; ke.ver = -1; }
                _keepQueue.RemoveAll(q => q == null || _entries.ContainsKey(q));
                _keepLang.Clear(); foreach (var q in _keepQueue) _keepLang.Add(null);
                for (int i = _list.Count - 1; i >= 0; i--)
                    if (_list[i].t == null) { Drop(_list[i]); _entries.Remove(_list[i].t); _list.RemoveAt(i); }
            }
            var canvas = GameUI.I != null ? GameUI.I.GetComponentInChildren<Canvas>() : null;
            _k = canvas != null ? Mathf.Clamp(canvas.scaleFactor, 1f, 1.6f) : 1f;
            foreach (var e in _list)
            {
                if (e.t == null) continue;
                if (!e.t.gameObject.activeInHierarchy)
                {
                    if (e.label != null) { Drop(e); e.ver = -1; }      // gives its place in the texture back
                    continue;
                }
                if (e.ver != Loc.Version || e.t.text != e.shown) Refresh(e);
                if (e.label != null) Follow(e);
            }
        }

        void Refresh(Entry e)
        {
            // the language changed and the label still shows what we put there: start again from its English
            if (e.ver != Loc.Version && e.source != null && e.t.text == e.shown) e.t.text = e.source;
            e.ver = Loc.Version;
            string src = e.t.text ?? "";
            e.source = src;
            var lang = e.keep ? (e.keepLang ?? Loc.Current) : Loc.Current;
            string text = e.keep ? src : Loc.T(src);
            bool draw = text.Length > 0 && !Plain(text) && (lang.shaped || !e.t.font.HasCharacters(Strip(text).Replace("\n", ""), out uint[] _, true, true));
            if (!draw)
            {
                Drop(e);
                if (e.t.text != text) e.t.text = text;
                e.shown = text;
                return;
            }
            // TextMeshPro steps aside (an empty label) and the shaped picture takes its place
            e.t.text = "";
            e.shown = "";
            Draw(e, text, lang);
        }

        // the letters of a text without its rich-text tags
        static string Strip(string s)
        {
            if (s.IndexOf('<') < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length);
            bool tag = false;
            foreach (char c in s)
            {
                if (c == '<') tag = true;
                else if (c == '>') tag = false;
                else if (!tag) sb.Append(c);
            }
            return sb.ToString();
        }

        // rich text the Advanced Text Generator does not know is taken out
        static string Tags(string s)
        {
            if (s.IndexOf("<size", System.StringComparison.Ordinal) < 0) return s;
            return System.Text.RegularExpressions.Regex.Replace(s, "</?size[^>]*>", "");
        }

        void Draw(Entry e, string text, Loc.Lang lang)
        {
            Panel();
            var rect = e.t.rectTransform.rect;
            int w = Mathf.Clamp(Mathf.CeilToInt(rect.width * _k), 24, Atlas - 4);
            int h = Mathf.Clamp(Mathf.CeilToInt(rect.height * _k), 24, 700);
            if (e.label == null || e.slot.width != w || e.slot.height != h)
            {
                if (e.label != null) { e.label.RemoveFromHierarchy(); e.label = null; }
                if (!Alloc(w, h, out e.slot)) { Repack(); if (!Alloc(w, h, out e.slot)) return; }
                e.label = new Label();
                e.label.style.position = Position.Absolute;
                e.label.style.unityTextGenerator = new StyleEnum<TextGeneratorType>(TextGeneratorType.Advanced);
                e.label.style.paddingLeft = 0; e.label.style.paddingRight = 0; e.label.style.paddingTop = 0; e.label.style.paddingBottom = 0;
                e.label.style.marginLeft = 0; e.label.style.marginRight = 0; e.label.style.marginTop = 0; e.label.style.marginBottom = 0;
                e.label.style.overflow = Overflow.Hidden;
                _doc.rootVisualElement.Add(e.label);
            }
            e.label.style.left = e.slot.x; e.label.style.top = e.slot.y; e.label.style.width = w; e.label.style.height = h;
            e.label.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(LocFonts.For(lang)));
            e.label.style.unityFontStyleAndWeight = FontStyle.Bold;
            bool wrap = e.t.textWrappingMode != TextWrappingModes.NoWrap;
            e.label.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            e.label.languageDirection = lang.rtl ? LanguageDirection.RTL : LanguageDirection.LTR;
            e.label.style.unityTextAlign = Align(e.t.alignment, lang.rtl);
            e.size = (e.t.enableAutoSizing ? e.t.fontSizeMax : e.t.fontSize) * _k;
            e.label.style.fontSize = e.size;
            e.color = new Color(e.t.color.r, e.t.color.g, e.t.color.b, 1f);
            e.label.style.color = e.color;
            e.label.text = Tags(text);
            e.drawn = text;
            e.fit = 8;      // the next frames shrink the letters until the text fits its box

            if (e.img == null)
            {
                var go = new GameObject("LocPicture", typeof(RectTransform));
                go.transform.SetParent(e.t.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                e.img = go.AddComponent<RawImage>();
                e.img.raycastTarget = false;
            }
            e.img.texture = _rt;
            e.img.uvRect = new Rect(e.slot.x / (float)Atlas, 1f - (e.slot.y + e.slot.height) / (float)Atlas, e.slot.width / (float)Atlas, e.slot.height / (float)Atlas);
            e.img.enabled = true;
        }

        static TextAnchor Align(TextAlignmentOptions a, bool rtl)
        {
            int ai = (int)a;
            // TextMeshPro packs the horizontal choice into the low bits and the vertical one into the high bits
            bool left = (ai & 0x1) != 0, right = (ai & 0x4) != 0;
            bool top = (ai & 0x100) != 0, bottom = (ai & 0x400) != 0;
            if (rtl) { bool s = left; left = right; right = s; }
            int col = left ? 0 : (right ? 2 : 1);
            int row = top ? 0 : (bottom ? 2 : 1);
            return (TextAnchor)(row * 3 + col);
        }

        // keeps the picture in step with its label: colour, fade, box size, and the shrink-to-fit of the first frames
        void Follow(Entry e)
        {
            var c = e.t.color;
            if (c.r != e.color.r || c.g != e.color.g || c.b != e.color.b)
            {
                e.color = new Color(c.r, c.g, c.b, 1f);
                e.label.style.color = e.color;
            }
            e.img.color = new Color(1f, 1f, 1f, c.a);
            var rect = e.t.rectTransform.rect;
            int w = Mathf.Clamp(Mathf.CeilToInt(rect.width * _k), 24, Atlas - 4), h = Mathf.Clamp(Mathf.CeilToInt(rect.height * _k), 24, 700);
            if (Mathf.Abs(w - e.slot.width) > 2 || Mathf.Abs(h - e.slot.height) > 2)
            {
                Draw(e, e.drawn, e.keep ? (e.keepLang ?? Loc.Current) : Loc.Current);
                return;
            }
            if (e.fit > 0)
            {
                e.fit--;
                bool wrap = e.t.textWrappingMode != TextWrappingModes.NoWrap;
                Vector2 need = e.label.MeasureTextSize(e.label.text, wrap ? e.slot.width : 0, wrap ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (need.y > e.slot.height + 1f || need.x > e.slot.width + 1f)
                {
                    float s = Mathf.Min(e.slot.height / Mathf.Max(1f, need.y), e.slot.width / Mathf.Max(1f, need.x));
                    e.size = Mathf.Max(10f, e.size * Mathf.Clamp(wrap ? Mathf.Sqrt(s) : s, 0.72f, 0.97f));
                    e.label.style.fontSize = e.size;
                }
                else e.fit = 0;
            }
        }

        void Drop(Entry e)
        {
            if (e.label != null) { e.label.RemoveFromHierarchy(); e.label = null; }
            if (e.img != null) e.img.enabled = false;
            e.slot = default;
        }

        // shelves, left to right and top to bottom
        bool Alloc(int w, int h, out RectInt slot)
        {
            const int pad = 3;
            if (_shelfX + w + pad > Atlas) { _shelfX = 0; _shelfY += _shelfH + pad; _shelfH = 0; }
            if (_shelfY + h + pad > Atlas) { slot = default; return false; }
            slot = new RectInt(_shelfX, _shelfY, w, h);
            _shelfX += w + pad;
            _shelfH = Mathf.Max(_shelfH, h);
            return true;
        }

        // the texture is full: lay out the labels that are on screen again from the top
        void Repack()
        {
            _shelfX = _shelfY = _shelfH = 0;
            foreach (var e in _list)
            {
                if (e.label == null) continue;
                if (!Alloc(e.slot.width, e.slot.height, out var s)) { Drop(e); e.ver = -1; continue; }
                e.slot = s;
                e.label.style.left = s.x; e.label.style.top = s.y;
                e.img.uvRect = new Rect(s.x / (float)Atlas, 1f - (s.y + s.height) / (float)Atlas, s.width / (float)Atlas, s.height / (float)Atlas);
            }
        }
    }
}
