using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The title screen through the year (Days.cs), drawn over the room but under the logo and the buttons:
    //  - Ramadan: lanterns and a crescent hanging down both sides, swaying; the subtitle says "Ramadan Kareem!"
    //  - Eid: stars and a crescent hanging, a little confetti drifting down; "Eid Mubarak!"
    //  - winter (December to February): snowflakes; spring (20 March to May): blossom petals
    //  - a cat's birthday: a note under the subtitle with its face in a party hat (a tap opens the Cat Album)
    public sealed partial class GameUI
    {
        const string Subtitle = "a cozy cat-napping puzzle";
        RectTransform _season, _bday;
        TextMeshProUGUI _subtitle, _bdayText;
        Days.Season _seasonOn = (Days.Season)(-1);
        int _bdayOn = -2;

        sealed class Bit { public RectTransform rt; public Vector2 pos, vel; public float spin, sway, ph, flip; }
        sealed class Hanger { public RectTransform rt; public float ph, amp; }
        readonly List<Bit> _bits = new List<Bit>();
        readonly List<Hanger> _hangers = new List<Hanger>();

        void BuildSeason()
        {
            _season = UiKit.Rect("Season", _title);
            UiKit.Stretch(_season);
            _season.SetAsFirstSibling();
            var sub = _title.Find("Subtitle/Text");
            if (sub != null) _subtitle = sub.GetComponent<TextMeshProUGUI>();
        }

        void RefreshSeason()
        {
            if (_season == null) return;
            var s = Days.Now;
            if (s != _seasonOn)
            {
                _seasonOn = s;
                foreach (Transform c in _season) Destroy(c.gameObject);
                _bits.Clear();
                _hangers.Clear();
                switch (s)
                {
                    case Days.Season.Ramadan:
                        Hang(new[] { "lantern", "crescent", "lanternTeal", "lanternPink" });
                        break;
                    case Days.Season.Eid:
                        Hang(new[] { "starOrn", "crescent", "lantern", "starOrn" });
                        Fall(16, 2);
                        break;
                    case Days.Season.Winter: Fall(34, 0); break;
                    case Days.Season.Spring: Fall(22, 1); break;
                }
                if (_subtitle != null)
                    _subtitle.text = s == Days.Season.Ramadan ? "Ramadan Kareem!" : s == Days.Season.Eid ? "Eid Mubarak!" : Subtitle;
            }
            RefreshBirthday();
        }

        // ornaments on cords from the top of the screen, two down each side, at different lengths
        void Hang(string[] icons)
        {
            var spots = new[] { (0f, 70f, 240f), (0f, 112f, 460f), (1f, -70f, 300f), (1f, -112f, 520f) };
            for (int i = 0; i < spots.Length && i < icons.Length; i++)
            {
                var (ax, x, len) = spots[i];
                var root = UiKit.Rect("Hang" + i, _season);
                UiKit.Place(root, new Vector2(ax, 1f), new Vector2(0.5f, 1f), new Vector2(x, 6f), new Vector2(12f, len));
                var cord = UiKit.Image(root, "Cord", Palette.Hex("#A9784A"));
                UiKit.Place(cord.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(5f, len + 8f));
                var glow = UiKit.Image(root, "Glow", Palette.WithAlpha(Palette.Hex("#FFD27A"), 0.55f), UiKit.Icon("glow"));
                UiKit.Place(glow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(260f, 260f));
                var orn = UiKit.Image(root, "Ornament", Color.white, UiKit.Icon(icons[i]));
                orn.preserveAspect = true;
                UiKit.Place(orn.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(140f, 140f));
                _hangers.Add(new Hanger { rt = root, ph = i * 1.9f, amp = 2.4f + (i % 2) * 1.2f });
            }
        }

        // kind 0: snow, 1: petals, 2: confetti; scattered over the whole screen to begin with
        void Fall(int n, int kind)
        {
            Color[] petals = { Palette.Hex("#FF9DBD"), Palette.Hex("#FFB9CF"), Palette.Hex("#FFE0EA") };
            Color[] confetti = { Palette.Hex("#FF8FB1"), Palette.Hex("#FFC93C"), Palette.Hex("#7FD6C2"), Palette.Hex("#8CB8FF"), Palette.Hex("#C7A6F7") };
            var r = _season.rect;
            float W = r.width > 10f ? r.width : 1080f, H = r.height > 10f ? r.height : 1920f;
            for (int i = 0; i < n; i++)
            {
                Image img;
                float s;
                var b = new Bit();
                if (kind == 0)
                {
                    s = Random.Range(16f, 38f);
                    img = UiKit.Image(_season, "Snow", Palette.WithAlpha(Color.white, Random.Range(0.7f, 0.95f)), UiKit.Icon("snow"));
                    UiKit.Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                    b.vel = new Vector2(Random.Range(-12f, 12f), Random.Range(55f, 120f) * (0.6f + s / 60f));
                    b.spin = Random.Range(-30f, 30f); b.sway = Random.Range(10f, 26f);
                }
                else if (kind == 1)
                {
                    s = Random.Range(36f, 58f);
                    img = UiKit.Image(_season, "Petal", petals[i % petals.Length], UiKit.Icon("petal"));
                    UiKit.Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s * 0.8f, s));
                    b.vel = new Vector2(Random.Range(18f, 55f), Random.Range(70f, 130f));
                    b.spin = Random.Range(-120f, 120f); b.sway = Random.Range(20f, 40f); b.flip = Random.Range(1.5f, 3f);
                }
                else
                {
                    s = Random.Range(22f, 32f);
                    img = UiKit.Image(_season, "Confetti", confetti[i % confetti.Length], UiKit.Pill);
                    UiKit.Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s * 0.46f));
                    b.vel = new Vector2(Random.Range(-15f, 15f), Random.Range(80f, 140f));
                    b.spin = Random.Range(-200f, 200f); b.sway = Random.Range(14f, 30f); b.flip = Random.Range(3f, 6f);
                }
                b.rt = img.rectTransform;
                b.ph = Random.Range(0f, 6.28f);
                b.pos = new Vector2(Random.Range(0f, W), Random.Range(0f, H));
                b.rt.anchoredPosition = new Vector2(b.pos.x, -b.pos.y);
                _bits.Add(b);
            }
        }

        // every frame while the title shows
        void SeasonTick()
        {
            if (_season == null) return;
            float t = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            foreach (var h in _hangers)
                if (h.rt != null) h.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.25f + h.ph) * h.amp);
            if (_bits.Count > 0)
            {
                var r = _season.rect;
                float W = Mathf.Max(10f, r.width), H = Mathf.Max(10f, r.height);
                foreach (var b in _bits)
                {
                    if (b.rt == null) continue;
                    b.pos += b.vel * dt;
                    if (b.pos.y > H + 40f) { b.pos.y = -40f; b.pos.x = Random.Range(0f, W); }
                    if (b.pos.x > W + 40f) b.pos.x = -40f;
                    else if (b.pos.x < -40f) b.pos.x = W + 40f;
                    float sx = Mathf.Sin(t * 0.9f + b.ph) * b.sway;
                    b.rt.anchoredPosition = new Vector2(b.pos.x + sx, -b.pos.y);
                    b.rt.localRotation = Quaternion.Euler(0f, 0f, b.spin * t + b.ph * 57f);
                    if (b.flip > 0f) b.rt.localScale = new Vector3(Mathf.Cos(t * b.flip + b.ph), 1f, 1f);
                }
            }
            if (_bday != null) _bday.anchoredPosition = new Vector2(0f, -560f + Mathf.Sin(t * 1.6f) * 5f);
        }

        // a cat's birthday: a note under the subtitle with its face, a party hat and a cake
        void RefreshBirthday()
        {
            // your own cat's birthday first (GameUI13.cs), then the cast's
            bool own = Days.OwnBirthday();
            int c = own ? 100 : Days.BirthdayCat();
            if (c != _bdayOn)
            {
                _bdayOn = c;
                if (_bday != null) { Destroy(_bday.gameObject); _bday = null; _bdayText = null; }
                if (own || c >= 0) BuildBirthday(own ? -1 : c);
            }
            if (_bday == null) return;
            _bdayText.text = Loc.F("It's {0}'s birthday today!", own ? SaveData.OwnName : Cast.All[c].name);
            StartCoroutine(Pop(_bday, 0.55f, 0.3f, 0.45f));
            var r = _title.rect;
            UiFx.Burst(this, _title, new Vector2(0f, r.height * 0.5f - 560f), 14, 90f, Palette.Heart, Palette.Hex("#FFC93C"), Palette.Hex("#8DB8F2"));
        }

        void BuildBirthday(int c)
        {
            _bday = UiKit.Rect("Birthday", _title);
            UiKit.Place(_bday, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -560f), new Vector2(680f, 108f));
            var edge = UiKit.Image(_bday, "Edge", UiKit.Line, UiKit.Pill, true);
            UiKit.Stretch(edge.rectTransform);
            var face = UiKit.Image(_bday, "Face", Palette.Hex("#FFF3E6"), UiKit.Pill);
            UiKit.Stretch(face.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            Stitches.Add(_bday, Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f), 999f, UiKit.Outline + 7f, 0.75f);
            // the cat in a gold ring, a party hat on top
            var ring = UiKit.Image(_bday, "Ring", UiKit.Line, UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(56f, 2f), new Vector2(126f, 126f));
            var gold = UiKit.Image(ring.transform, "Gold", Palette.Hex("#FFC93C"), UiKit.Circle);
            gold.type = Image.Type.Simple;
            UiKit.Stretch(gold.rectTransform, 5, 5, 5, 5);
            var pgo = new GameObject("Cat", typeof(RectTransform));
            pgo.layer = 5;
            pgo.transform.SetParent(ring.transform, false);
            var pic = pgo.AddComponent<RawImage>();
            UiKit.Stretch(pic.rectTransform, 11, 11, 11, 11);
            pic.texture = c < 0 ? OwnLook.Face() : TexGen.CatFace(c);
            pic.raycastTarget = false;
            var hat = UiKit.Image(ring.transform, "Hat", Color.white, UiKit.Icon("partyhat"));
            UiKit.Place(hat.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -4f), new Vector2(66f, 66f));
            hat.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
            _bdayText = UiKit.Label(_bday, "Text", "", 38, UiKit.Line, true);
            _bdayText.enableAutoSizing = true; _bdayText.fontSizeMin = 20; _bdayText.fontSizeMax = 36;
            _bdayText.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(_bdayText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 1f), new Vector2(430f, 84f));
            var cake = UiKit.Image(_bday, "Cake", Color.white, UiKit.Icon("cake"));
            UiKit.Place(cake.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62f, 4f), new Vector2(86f, 86f));
            var b = _bday.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = edge;
            b.onClick.AddListener(() => { GameAudio.I?.Trill(1.05f); ShowAlbum(true); });
        }
    }
}
