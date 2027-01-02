using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Settings comforts:
    //  - music and sound volume sliders (in Settings and the pause card), saved when let go;
    //  - About: version, who made it, the fonts' licence and what happens with your data (the ads' share of it included);
    //  - Larger text: every label 15% bigger (labels made later are caught by a scan once a second);
    //  - Left-handed: the level's buttons, title card, tip, Helping Paws badge and cat strip change sides.
    public sealed partial class GameUI
    {
        sealed class SliderRow { public Slider slider; public Func<float> get; }
        readonly List<SliderRow> _sliders = new List<SliderRow>();
        RectTransform _about;
        TextMeshProUGUI _aboutVersion, _aboutFonts;
        readonly Dictionary<TMP_Text, Vector3> _textBase = new Dictionary<TMP_Text, Vector3>();
        float _textScanAt;
        bool _handedNow;

        const string AboutLove = "Made with love for cats and the people who love them.";
        const string PrivacyText = "Nyatto is free and shows ads from Google AdMob. We only ask for ads that suit all ages, and they are never picked from your interests. To show an ad, Google receives technical details such as your IP address and device type. The game itself collects no personal information. Your progress is saved on your device and, if you use them, in your own iCloud or Google backup.";

        // ------------------------------------------------------------------ volume sliders
        void AddSlider(RectTransform card, float y, string label, string icon, Func<float> get, Action<float> set)
        {
            var row = UiKit.Rect(label + "Row", card);
            UiKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(660, 112));
            var badge = UiKit.Image(row, "Badge", UiKit.Line, UiKit.Circle);
            UiKit.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(96, 96));
            var badgeFace = UiKit.Image(badge.transform, "Face", Palette.Hex("#FFE3C7"), UiKit.Circle);
            UiKit.Stretch(badgeFace.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var ic = UiKit.Image(badge.transform, "Icon", UiKit.Line, UiKit.Icon(icon));
            UiKit.Stretch(ic.rectTransform, 22, 22, 22, 22);
            var l = UiKit.Label(row, "Label", label, 50, UiKit.Line, true, TextAlignmentOptions.Left);
            l.enableAutoSizing = true; l.fontSizeMin = 28; l.fontSizeMax = 50;
            UiKit.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(116, 0), new Vector2(210, 90));

            // the track: an ink-outlined groove that fills with sage up to a paw-print knob
            var area = UiKit.Rect("Slider", row);
            UiKit.Place(area, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(320, 96));
            var trackOl = UiKit.Image(area, "TrackOutline", UiKit.Line, UiKit.RoundSmall);
            UiKit.Place(trackOl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 44));
            var track = UiKit.Image(trackOl.transform, "Track", Palette.Hex("#FFE3C7"), UiKit.RoundSmall);
            UiKit.Stretch(track.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var fillArea = UiKit.Rect("FillArea", trackOl.transform);
            UiKit.Stretch(fillArea, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var fill = UiKit.Image(fillArea, "Fill", Palette.UiSage, UiKit.RoundSmall);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            // the slider stretches the knob to its area's height: the area is exactly as tall as the knob is wide
            var handleArea = UiKit.Rect("HandleArea", area);
            UiKit.Stretch(handleArea, 36, 10, 36, 10);
            var knobOl = UiKit.Image(handleArea, "Knob", UiKit.Line, UiKit.Circle);
            knobOl.type = Image.Type.Simple;
            knobOl.rectTransform.sizeDelta = new Vector2(76, 0);
            var knobFace = UiKit.Image(knobOl.transform, "Face", Color.white, UiKit.Circle);
            knobFace.type = Image.Type.Simple;
            UiKit.Stretch(knobFace.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var knobPaw = UiKit.Image(knobOl.transform, "Paw", Palette.WithAlpha(UiKit.Line, 0.75f), UiKit.Icon("paw"));
            UiKit.Stretch(knobPaw.rectTransform, 18f, 17f, 18f, 19f);
            knobPaw.preserveAspect = true; knobPaw.raycastTarget = false;
            var hit = UiKit.Image(area, "Hit", new Color(0, 0, 0, 0), null, true);
            UiKit.Stretch(hit.rectTransform);
            hit.transform.SetAsFirstSibling();

            var s = area.gameObject.AddComponent<Slider>();
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f;
            s.fillRect = fill.rectTransform;
            s.handleRect = knobOl.rectTransform;
            s.targetGraphic = knobFace;
            s.transition = Selectable.Transition.None;
            s.SetValueWithoutNotify(get());
            s.onValueChanged.AddListener(v => { set(v); GameAudio.I?.Blip(); });
            // written to disk once the finger lets go
            var trig = area.gameObject.AddComponent<EventTrigger>();
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => { PlayerPrefs.Save(); Haptics.Light(); });
            trig.triggers.Add(up);
            _sliders.Add(new SliderRow { slider = s, get = get });
        }

        void RefreshSliders()
        {
            foreach (var r in _sliders) if (r.slider != null) r.slider.SetValueWithoutNotify(r.get());
        }

        // ------------------------------------------------------------------ About
        void ShowAbout(bool show)
        {
            if (_about == null) BuildAbout();
            if (show)
            {
                _aboutVersion.text = "Nyatto " + Application.version + "\n" + Loc.F("A game by {0}", Application.companyName);
                _aboutFonts.text = Loc.T("Fonts") + ": Lilita One, Fredoka, Sniglet (SIL Open Font License 1.1)";
            }
            AnimateModal(_about, show);
        }

        void BuildAbout()
        {
            // as tall as Settings, which it opens over, so only one card and one ribbon show
            var card = Modal("About", "About", Grape, 1530, out _about);
            var logoTex = Art.Tex("Art/Logo");
            float y = -110f;
            if (logoTex != null)
            {
                float lw = 600f, lh = lw * logoTex.height / logoTex.width;
                var lg = new GameObject("Logo", typeof(RectTransform));
                lg.transform.SetParent(card, false);
                var raw = lg.AddComponent<RawImage>();
                raw.texture = logoTex; raw.raycastTarget = false;
                UiKit.Place(raw.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(lw, lh));
                y -= lh + 16f;
            }
            _aboutVersion = UiKit.Label(card, "Version", "", 36, Palette.InkSoft, false);
            UiKit.Place(_aboutVersion.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(760, 100));
            y -= 112f;
            var love = UiKit.Label(card, "Love", AboutLove, 38, UiKit.Line, false);
            love.font = UiKit.BodyBold;
            UiKit.Place(love.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(740, 110));
            y -= 150f;
            var privH = UiKit.Label(card, "PrivacyTitle", "Privacy", 46, UiKit.Line, true);
            UiKit.Place(privH.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(740, 64));
            y -= 70f;
            var priv = UiKit.Label(card, "Privacy", PrivacyText, 32, UiKit.Line, false, TextAlignmentOptions.Top);
            priv.enableAutoSizing = true; priv.fontSizeMin = 22; priv.fontSizeMax = 32;
            UiKit.Place(priv.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(740, 450));
            _aboutFonts = UiKit.Label(card, "Fonts", "", 26, Palette.InkSoft, false);
            UiKit.Place(_aboutFonts.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(760, 76));
            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(360, 104));
            close.onClick.AddListener(() => ShowAbout(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        // ------------------------------------------------------------------ Larger text
        // every label's own size is remembered the first time it is seen, so the switch can go back and forth
        void ApplyTextScale(bool changed)
        {
            if (_canvas == null) return;
            float k = SaveData.BigText ? 1.15f : 1f;
            foreach (var t in _canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (!_textBase.TryGetValue(t, out var b))
                {
                    b = new Vector3(t.fontSize, t.fontSizeMin, t.fontSizeMax);
                    _textBase[t] = b;
                }
                else if (!changed) continue;
                t.fontSize = b.x * k;
                t.fontSizeMax = b.z * k;
            }
            // shaped scripts (Arabic, Hindi, Chinese...) are drawn by LocText at the label's size: have them drawn again
            if (changed && Loc.Current != null) Loc.Choose(Loc.Current.code);
        }

        // ------------------------------------------------------------------ Left-handed
        void ApplyHanded()
        {
            bool want = SaveData.LeftHanded;
            if (want == _handedNow || _hud == null) return;
            _handedNow = want;
            foreach (var n in new[] { "Menu", "Hint", "Undo", "Redo", "TitleCard", "Paws", "CatStrip", "Photo", "Scene" })     // Photo, Scene: the Nap Studio (GameUI15.cs)
                if (_hud.Find(n) is RectTransform rt)
                {
                    // from where it rests, not from the middle of its drop-in
                    rt.anchoredPosition = UiFx.Home(rt);
                    Mirror(rt);
                    UiFx.Rehome(rt);
                }
            SetupWishStrip();
            ClaimSlot(null);        // the speech slot is on the other side now
        }

        static void Mirror(RectTransform rt)
        {
            Vector2 a0 = rt.anchorMin, a1 = rt.anchorMax;
            rt.anchorMin = new Vector2(1f - a1.x, a0.y);
            rt.anchorMax = new Vector2(1f - a0.x, a1.y);
            rt.pivot = new Vector2(1f - rt.pivot.x, rt.pivot.y);
            rt.anchoredPosition = new Vector2(-rt.anchoredPosition.x, rt.anchoredPosition.y);
            var e = rt.localEulerAngles;
            rt.localEulerAngles = new Vector3(e.x, e.y, -e.z);
        }
    }
}
