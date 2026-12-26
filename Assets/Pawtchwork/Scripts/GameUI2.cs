using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The newer screens: the journey map ("Your Journey", one patch per quilt), the Daily Quilt calendar and the
    // language list.
    public sealed partial class GameUI
    {
        // ------------------------------------------------------------------ journey map
        RectTransform _map, _mapContent;
        ScrollRect _mapScroll;
        TextMeshProUGUI _mapStars;
        readonly List<Patch> _patches = new List<Patch>();
        int _mapPulse = -1;
        float _mapHeight;

        sealed class Patch
        {
            public int index; public Button button; public TextMeshProUGUI num; public Image lockIcon, moon; public Image[] stars;
            public RawImage face; public RectTransform cell; public GameObject tag;
        }

        const float PatchSize = 162f;

        static Color PlaceColor(Place p)
        {
            switch (p)
            {
                case Place.Bedroom: return Palette.Hex("#FF8FA3");
                case Place.Den: return Palette.Hex("#2FC4B2");
                case Place.Beach: return Palette.Hex("#FFC23D");
                case Place.Picnic: return Palette.Hex("#F2665E");
                case Place.Tatami: return Palette.Hex("#86C96A");
                case Place.Cabin: return Palette.Hex("#D08A55");
                case Place.Cafe: return Palette.Hex("#E58A6A");
                case Place.Balcony: return Palette.Hex("#6FA8E8");
                default: return Palette.Hex("#9B7BFF");
            }
        }

        static Color ChapterTint(int ch)
        {
            // every chapter is one place, so it wears that place's colour
            return PlaceColor(Setting.PlaceOfChapter(ch));
        }

        void LateUpdate()
        {
            UpdateCoach();      // GameUI5.cs: the first-level coach note follows its cat
            UpdateSlot();       // GameUI17.cs: the title card makes room while somebody talks
            UpdateMap(Time.unscaledDeltaTime);      // GameUI19.cs
        }

        void HideExtra()
        {
            if (_map != null) _map.gameObject.SetActive(false);
            if (_daily != null) _daily.gameObject.SetActive(false);
            if (_langs != null) _langs.gameObject.SetActive(false);
            if (_unlock != null) _unlock.gameObject.SetActive(false);
            if (_album != null) _album.gameObject.SetActive(false);
            if (_catPage != null) _catPage.gameObject.SetActive(false);
            if (_walls != null) _walls.gameObject.SetActive(false);
            if (_wallBar != null) _wallBar.gameObject.SetActive(false);
            if (_memories != null) _memories.gameObject.SetActive(false);
            if (_letter != null) _letter.gameObject.SetActive(false);
            if (_own != null) _own.gameObject.SetActive(false);
            if (_show != null) _show.gameObject.SetActive(false);
            if (_studio != null) _studio.gameObject.SetActive(false);
            if (_homeBar != null) _homeBar.gameObject.SetActive(false);
            if (_decor != null) _decor.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Daily Quilt
        RectTransform _daily, _dailyGrid;
        TextMeshProUGUI _dailyMonth, _dailyPlayLabel, _dailyCount;
        DateTime _dailyShown;

        void BuildDaily()
        {
            var card = Modal("Daily", "Daily Level", Palette.Hex("#FFB020"), 1240, out _daily);
            _dailyMonth = UiKit.Label(card, "Month", "", 50, UiKit.Line);
            UiKit.Place(_dailyMonth.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(420, 70));
            var prev = UiKit.RoundButton(card, "Prev", "back", Palette.UiSage, 92);
            UiKit.Place(RT(prev), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-270, -98), new Vector2(92, 92));
            prev.onClick.AddListener(() => { _dailyShown = _dailyShown.AddMonths(-1); RefreshDaily(); });
            var next = UiKit.RoundButton(card, "Next", "next", Palette.UiSage, 92);
            UiKit.Place(RT(next), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(270, -98), new Vector2(92, 92));
            next.onClick.AddListener(() => { _dailyShown = _dailyShown.AddMonths(1); RefreshDaily(); });
            _dailyGrid = UiKit.Rect("Grid", card);
            UiKit.Place(_dailyGrid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -216), new Vector2(742, 640));
            _dailyCount = UiKit.Label(card, "Count", "", 36, Palette.InkSoft, false);
            UiKit.Place(_dailyCount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 330), new Vector2(760, 50));
            _dailyCount.enableAutoSizing = true; _dailyCount.fontSizeMin = 18; _dailyCount.fontSizeMax = 32;
            var play = UiKit.Button(card, "Play", "Play today's level", Green, new Vector2(680, 140), 56, "play");
            UiKit.Place(RT(play), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 176), new Vector2(680, 140));
            play.onClick.AddListener(() => { GameAudio.I?.StartGame(); GameController.I.StartDaily(); });
            play.GetComponent<PressFx>().Sound = false;
            UiKit.Feature(play);
            _dailyPlayLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(360, 104));
            close.onClick.AddListener(() => ShowDaily(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        public void ShowDaily(bool show)
        {
            if (_daily == null) BuildDaily();
            AnimateModal(_daily, show);
            if (!show) return;
            _dailyShown = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            RefreshDaily();
        }

        // one month: a paw stamp on every day whose quilt was finished (gold for three stars), a ring around today
        void RefreshDaily()
        {
            for (int i = _dailyGrid.childCount - 1; i >= 0; i--) Destroy(_dailyGrid.GetChild(i).gameObject);
            var first = _dailyShown;
            _dailyMonth.text = first.ToString("yyyy") + "  ·  " + first.Month.ToString("00");
            int days = DateTime.DaysInMonth(first.Year, first.Month);
            int lead = ((int)first.DayOfWeek + 6) % 7;          // weeks start on Monday
            var today = DateTime.Now.Date;
            int stamps = 0;
            for (int d = 1; d <= days; d++)
            {
                var date = new DateTime(first.Year, first.Month, d);
                int slot = lead + d - 1;
                var pos = new Vector2((slot % 7) * 106f + 53f, -(slot / 7) * 106f - 53f);
                int st = SaveData.DailyStars(date);
                bool isToday = date == today;
                var ring = UiKit.Image(_dailyGrid, "Day" + d, isToday ? UiKit.Line : Palette.WithAlpha(UiKit.Line, 0.12f), UiKit.Circle);
                UiKit.Place(ring.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), pos, new Vector2(94, 94));
                var face = UiKit.Image(ring.transform, "Face", st > 0 ? (st >= 3 ? Palette.Hex("#FFD766") : Palette.Hex("#BFE6C8")) : Palette.UiPaper, UiKit.Circle);
                UiKit.Stretch(face.rectTransform, isToday ? 6 : 3, isToday ? 6 : 3, isToday ? 6 : 3, isToday ? 6 : 3);
                if (date <= today && date.Year >= 2026)
                {
                    ring.raycastTarget = true;
                    var tap = ring.gameObject.AddComponent<Button>();
                    tap.transition = Selectable.Transition.None;
                    tap.targetGraphic = ring;
                    tap.onClick.AddListener(() => { GameAudio.I?.StartGame(); Haptics.Light(); GameController.I.StartDaily(date); });
                }
                if (st > 0)
                {
                    stamps++;
                    var paw = UiKit.Image(ring.transform, "Paw", st >= 3 ? Palette.Hex("#E08A1E") : Palette.Hex("#3E9A62"), UiKit.Icon("paw"));
                    UiKit.Stretch(paw.rectTransform, 20, 20, 20, 20);
                    paw.rectTransform.localRotation = Quaternion.Euler(0, 0, (d * 37 % 30) - 15);
                }
                else
                {
                    var num = UiKit.Label(ring.transform, "Num", d.ToString(), 36, date > today ? Palette.WithAlpha(UiKit.Line, 0.3f) : UiKit.Line);
                    UiKit.Stretch(num.rectTransform);
                }
            }
            _dailyCount.text = Loc.F("Levels this month: {0}", stamps) + "   ·   " + Loc.T("Tap a day to play its level");
            _dailyPlayLabel.text = Loc.T(SaveData.DailyStars(today) > 0 ? "Play it again" : "Play today's level");
        }

        // ------------------------------------------------------------------ languages
        RectTransform _langs;
        TextMeshProUGUI _langLabel;

        void BuildLanguageRow(RectTransform card, float y)
        {
            var b = UiKit.Button(card, "Language", Loc.Current.name, Palette.Hex("#8CB8FF"), new Vector2(660, 108), 46);
            UiKit.Place(RT(b), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(660, 108));
            b.onClick.AddListener(() => ShowLanguages(true));
            _langLabel = b.GetComponentInChildren<TextMeshProUGUI>();
            LocText.Keep(_langLabel);
        }

        void ShowLanguages(bool show)
        {
            if (_langs == null) BuildLanguages();
            AnimateModal(_langs, show);
        }

        void BuildLanguages()
        {
            var card = Modal("Languages", "Language", Sky, 1500, out _langs);
            var view = UiKit.Rect("Scroll", card);
            UiKit.Stretch(view, 30, 100, 30, 170);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 30f;
            var content = UiKit.Rect("Content", view);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
            scroll.content = content;
            int n = 0;
            foreach (var l in Loc.Langs)
            {
                if (!LocFonts.CanShow(l)) continue;         // no font for it on this device
                var lang = l;
                var b = UiKit.Button(content, "Lang_" + l.code, l.name, l == Loc.Current ? Green : Palette.UiButton, new Vector2(340, 104), 40);
                UiKit.Place(RT(b), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((n % 2 == 0 ? -1 : 1) * 182f, -(n / 2) * 122f - 10f), new Vector2(340, 104));
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.enableAutoSizing = true; label.fontSizeMin = 22; label.fontSizeMax = 40;
                LocText.Keep(label, lang);
                b.onClick.AddListener(() =>
                {
                    Loc.Choose(lang.code);
                    _langLabel.text = Loc.Current.name;
                    GameAudio.I?.Close();
                    _langs.gameObject.SetActive(false);
                    Destroy(_langs.gameObject); _langs = null;       // rebuilt next time with the new choice marked
                    RefreshTitle();
                });
                n++;
            }
            content.sizeDelta = new Vector2(0f, ((n + 1) / 2) * 122f + 20f);
            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(360, 104));
            close.onClick.AddListener(() => ShowLanguages(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }
    }
}
