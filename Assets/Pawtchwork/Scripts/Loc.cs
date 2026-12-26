using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Languages. English text is the key: Loc.T("Play") returns the line in the chosen language, or the English
    // itself when there is no translation. The tables live in LocData*.cs (generated from Tools/Loc/strings.json).
    public static partial class Loc
    {
        public sealed class Lang
        {
            public string code, name;       // "ar", and the language's own name for the picker
            public bool rtl, shaped;        // right-to-left; needs a shaping engine (drawn by LocText, not TextMeshPro)
            public string[] fonts;          // name fragments of system fonts that can draw it, best first
        }

        public static readonly Lang[] Langs =
        {
            new Lang { code = "en", name = "English" },
            new Lang { code = "ar", name = "العربية", rtl = true, shaped = true, fonts = new[] { "NotoNaskhArabic", "NotoSansArabic", "GeezaPro", "Geeza", "SegoeUI", "Arial" } },
            new Lang { code = "es", name = "Español" },
            new Lang { code = "pt", name = "Português (Brasil)" },
            new Lang { code = "fr", name = "Français" },
            new Lang { code = "de", name = "Deutsch" },
            new Lang { code = "it", name = "Italiano" },
            new Lang { code = "ru", name = "Русский", fonts = new[] { "Roboto-Regular", "Roboto", "SFNS", "Helvetica", "segoeui", "arial" } },
            new Lang { code = "tr", name = "Türkçe", fonts = new[] { "Roboto-Regular", "Roboto", "SFNS", "Helvetica", "segoeui", "arial" } },
            new Lang { code = "pl", name = "Polski", fonts = new[] { "Roboto-Regular", "Roboto", "SFNS", "Helvetica", "segoeui", "arial" } },
            new Lang { code = "zh-Hans", name = "简体中文", fonts = new[] { "NotoSansCJK", "NotoSansSC", "PingFangSC", "PingFang", "MicrosoftYaHei", "SimHei", "SimSun" } },
            new Lang { code = "zh-Hant", name = "繁體中文", fonts = new[] { "NotoSansCJK", "NotoSansTC", "PingFangTC", "PingFang", "MicrosoftJhengHei", "MingLiU", "MicrosoftYaHei" } },
            new Lang { code = "ja", name = "日本語", fonts = new[] { "NotoSansCJK", "NotoSansJP", "HiraginoSans", "Hiragino", "YuGothic", "Meiryo", "MSGothic" } },
            new Lang { code = "ko", name = "한국어", fonts = new[] { "NotoSansCJK", "NotoSansKR", "AppleSDGothicNeo", "MalgunGothic" } },
            new Lang { code = "hi", name = "हिन्दी", shaped = true, fonts = new[] { "NotoSansDevanagari", "Kohinoor", "KohinoorDevanagari", "NirmalaUI", "Mangal" } },
            new Lang { code = "bn", name = "বাংলা", shaped = true, fonts = new[] { "NotoSansBengali", "KohinoorBangla", "Kohinoor", "NirmalaUI", "Vrinda" } },
            new Lang { code = "ur", name = "اردو", rtl = true, shaped = true, fonts = new[] { "NotoNastaliqUrdu", "NotoNaskhArabic", "NotoSansArabic", "GeezaPro", "Geeza", "SegoeUI", "Arial" } },
            new Lang { code = "id", name = "Bahasa Indonesia" },
            new Lang { code = "ms", name = "Bahasa Melayu" },
            new Lang { code = "vi", name = "Tiếng Việt", fonts = new[] { "Roboto-Regular", "Roboto", "SFNS", "Helvetica", "segoeui", "arial" } },
            new Lang { code = "th", name = "ไทย", shaped = true, fonts = new[] { "NotoSansThai", "Thonburi", "LeelawadeeUI", "Leelawadee", "Tahoma" } },
        };

        static Lang _cur;
        static Dictionary<string, string> _table;
        public static int Version { get; private set; }      // goes up whenever the language changes

        public static Lang Current
        {
            get
            {
                if (_cur == null) Set(Pick());
                return _cur;
            }
        }

        static string Pick()
        {
            string saved = SaveData.Language;
            if (!string.IsNullOrEmpty(saved)) return saved;
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Indonesian: return "id";
                // the other languages are drawn with the phone's own fonts, a path not yet tried on real phones:
                // they are chosen by hand in Settings, never automatically
                default: return "en";
            }
        }

        public static Lang Find(string code)
        {
            foreach (var l in Langs) if (l.code == code) return l;
            return Langs[0];
        }

        public static void Set(string code)
        {
            var l = Find(code);
            if (!LocFonts.CanShow(l)) l = Langs[0];     // this device has no font for it: stay in English
            _cur = l;
            _table = LocData.Table(l.code);
            if (_table != null) LocData2.AddTo(_table, l.code);
            Version++;
        }

        public static void Choose(string code)
        {
            SaveData.Language = code;
            Set(code);
        }

        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            var c = Current;
            if (_table != null && _table.TryGetValue(en, out var s) && !string.IsNullOrEmpty(s)) return s;
            return en;
        }

        public static bool Has(string en) => _table != null && en != null && _table.ContainsKey(en);

        public static string F(string en, params object[] args) => string.Format(T(en), args);
    }
}
