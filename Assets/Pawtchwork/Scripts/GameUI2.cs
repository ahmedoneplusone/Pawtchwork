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
        readonly List<TextMeshProUGUI> _mapProgress = new List<TextMeshProUGUI>();
        int _mapPulse = -1;
        float _mapHeight;

        sealed class Patch
        {
            public int index; public Button button; public TextMeshProUGUI num; public Image lockIcon, moon; public Image[] stars;
            public RawImage face; public RectTransform cell;
        }

        const float PatchSize = 176f, PatchGap = 196f, ChapterHead = 150f, ChapterPad = 56f;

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
                default: return Palette.Hex("#9B7BFF");
            }
        }

        static Color ChapterTint(int ch)
        {
            // every chapter is one place, so it wears that place's colour
            return PlaceColor(Setting.PlaceOfChapter(ch));
        }

        void BuildMap()
        {
            _map = UiKit.Rect("Map", _safe);
            UiKit.Stretch(_map);
            var bg = UiKit.Image(_map, "Paper", Palette.Hex("#FFF3E4"), null, true);
            UiKit.Stretch(bg.rectTransform, -400, -400, -400, -400);
            UiKit.DotsOverlay(bg.transform, Palette.WithAlpha(Palette.Hex("#F0B98A"), 0.16f), 0f);

            var view = UiKit.Rect("Scroll", _map);
            UiKit.Stretch(view, 0, 210, 0, 0);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            _mapScroll = view.gameObject.AddComponent<ScrollRect>();
            _mapScroll.horizontal = false; _mapScroll.vertical = true;
            _mapScroll.movementType = ScrollRect.MovementType.Elastic;
            _mapScroll.scrollSensitivity = 30f;
            _mapContent = UiKit.Rect("Content", view);
            _mapContent.anchorMin = new Vector2(0f, 1f); _mapContent.anchorMax = new Vector2(1f, 1f);
            _mapContent.pivot = new Vector2(0.5f, 1f);
            _mapScroll.content = _mapContent;

            // the quilt: chapters from top to bottom, two rows of five patches each, sewn in one winding line
            int chapters = LevelData.ChapterNames.Length;
            float y = -40f;
            Vector2 prev = Vector2.zero; bool havePrev = false;
            for (int ch = 1; ch <= chapters; ch++)
            {
                var rib = UiKit.Ribbon(_mapContent, "Chapter" + ch, LevelData.ChapterNames[ch - 1], ChapterTint(ch), 640, 104, 54);
                UiKit.Place(rib, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, y - 60f), new Vector2(640, 104));
                var prog = UiKit.Label(_mapContent, "Progress" + ch, "0/10", 40, Palette.InkSoft, true, TextAlignmentOptions.Right);
                UiKit.Place(prog.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-40, y - 60f), new Vector2(160, 60));
                _mapProgress.Add(prog);
                y -= ChapterHead;
                int k = 0;
                for (int i = 0; i < LevelData.All.Length; i++)
                {
                    if (LevelData.All[i].chapter != ch) continue;
                    int row = k / 5, col = k % 5;
                    if (row % 2 == 1) col = 4 - col;            // the second row runs back the other way
                    var pos = new Vector2((col - 2) * PatchGap, y - row * (PatchGap + 30f) - PatchSize * 0.5f);
                    if (havePrev) Stitch(prev, pos);
                    prev = pos; havePrev = true;
                    AddPatch(i, pos, k);
                    k++;
                }
                int rows = Mathf.Max(1, (k + 4) / 5);
                y -= rows * (PatchGap + 30f) + ChapterPad;
            }
            _mapHeight = -y + 80f;
            _mapContent.sizeDelta = new Vector2(0f, _mapHeight);
            foreach (var p in _patches) p.cell.SetAsLastSibling();   // patches lie on top of the stitching
            // a pink paw print hops on the corner of the next level to play
            _mapMarker = UiKit.Image(_mapContent, "NextMark", Color.white, PawSprite(true));
            _mapMarker.rectTransform.anchorMin = _mapMarker.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _mapMarker.rectTransform.sizeDelta = new Vector2(80f, 80f);
            _mapMarker.gameObject.SetActive(false);

            // header drawn last so it sits above the scrolled quilt
            var header = UiKit.Rect("Header", _map);
            header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f);
            header.offsetMin = new Vector2(0f, -210f); header.offsetMax = Vector2.zero;
            var hbg = UiKit.Image(header, "Bg", Palette.Hex("#FFF3E4"), null, true);
            UiKit.Stretch(hbg.rectTransform, -400, -400, -400, 0);
            var back = UiKit.RoundButton(header, "Back", "back", Palette.UiButton, 120);
            UiKit.Place(RT(back), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 6), new Vector2(120, 120));
            back.onClick.AddListener(() => GameController.I.GoToTitle());
            back.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
            var ribbon = UiKit.Ribbon(header, "Ribbon", "Your Journey", Pink, 560, 116, 60);
            UiKit.Place(ribbon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(560, 116));
            var chip = UiKit.Chip(header, "Stars", "star", Color.white, "0", out _mapStars, 80);
            UiKit.Place(chip, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 6), new Vector2(190, 80));
        }

        // a row of little stitches from one patch to the next
        void Stitch(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 34f));
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 1; i < n; i++)
            {
                var s = UiKit.Image(_mapContent, "Stitch", Palette.WithAlpha(Palette.Hex("#C9A27E"), 0.9f), UiKit.Pill);
                UiKit.Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), a + d * (i / (float)n), new Vector2(20f, 8f));
                s.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        void AddPatch(int index, Vector2 pos, int step)
        {
            var def = LevelData.All[index];
            var cell = UiKit.Rect("Patch" + index, _mapContent);
            UiKit.Place(cell, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), pos, new Vector2(PatchSize, PatchSize + 40f));
            var b = UiKit.Button(cell, "Button", null, Palette.UiButton, new Vector2(PatchSize, PatchSize), 64);
            UiKit.Place(RT(b), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(PatchSize, PatchSize));
            b.GetComponent<PressFx>().Note = step;
            // every patch is cut from the fabric of its place (towel stripes for the beach, gingham for the picnic...)
            var faceImg = b.transform.Find("Top/Face");
            var fab = TexGen.PatchFabric(Setting.ForIndex(index).place, 164, 152, 34f);
            var fabric = UiKit.Image(b.transform.Find("Top"), "Fabric", Palette.WithAlpha(Color.white, 0.3f), Sprite.Create(fab, new Rect(0, 0, fab.width, fab.height), new Vector2(0.5f, 0.5f), 100f));
            UiKit.Stretch(fabric.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline + 12f);
            fabric.transform.SetSiblingIndex(faceImg.GetSiblingIndex() + 1);
            var content = b.transform.Find("Top/Content");
            var num = UiKit.Title(content, "Num", def.id.Split('-')[1], 76);
            UiKit.Stretch(num.rectTransform);
            var lockIcon = UiKit.Image(content, "Lock", Palette.WithAlpha(UiKit.Line, 0.5f), UiKit.Icon("lock"));
            UiKit.Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            // a finished quilt shows one of its cats, asleep on the patch
            var faceGo = UiKit.Rect("Cat", content);
            UiKit.Place(faceGo, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30, -30), new Vector2(84, 84));
            var face = faceGo.gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            var set = Setting.ForIndex(index);
            var moon = UiKit.Image(content, "Moon", Color.white, UiKit.Icon(set.time == DayTime.Night ? "moon" : (set.time == DayTime.Sunset ? "cloudsun" : "sun")));
            UiKit.Place(moon.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(30, 28), new Vector2(44, 44));
            moon.color = Palette.WithAlpha(Color.white, 0.85f);
            var stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                stars[s] = UiKit.Star(cell, "Star" + s, false, s == 1 ? 50 : 44);
                stars[s].sprite = PawSprite(false);
                UiKit.Place(stars[s].rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 44f, s == 1 ? -4f : 0f), new Vector2(s == 1 ? 50 : 44, s == 1 ? 50 : 44));
            }
            int idx = index;
            b.onClick.AddListener(() =>
            {
                if (SaveData.IsUnlocked(idx)) GameController.I.StartLevel(idx);
                else { GameAudio.I?.Bonk(); Toast(Loc.T("Finish the level before this one first!")); }
            });
            _patches.Add(new Patch { index = index, button = b, num = num, lockIcon = lockIcon, moon = moon, stars = stars, face = face, cell = cell });
        }

        void ShowMap()
        {
            if (_map == null) BuildMap();
            _mapPulse = -1;
            int first = SaveData.FirstUnfinished();
            float focusY = 0f;
            foreach (var p in _patches)
            {
                var def = LevelData.All[p.index];
                bool done = SaveData.IsDone(def.id);
                bool open = SaveData.IsUnlocked(p.index);
                Color c = PlaceColor(Setting.ForIndex(p.index).place);
                SetButtonColor(p.button, open ? (done ? c : Color.Lerp(c, Color.white, 0.38f)) : Palette.UiLocked);
                p.num.gameObject.SetActive(open);
                p.lockIcon.gameObject.SetActive(!open);
                p.moon.gameObject.SetActive(open);
                p.face.gameObject.SetActive(done);
                if (done && p.face.texture == null) p.face.texture = TexGen.CatFace(def.cats[0].coat);
                int st = SaveData.Stars(def.id);
                for (int s = 0; s < 3; s++)
                {
                    p.stars[s].sprite = PawSprite(s < st);
                    p.stars[s].gameObject.SetActive(open);
                }
                p.button.transform.localRotation = Quaternion.identity;
                p.button.transform.localScale = Vector3.one;
                if (open && !done && (_mapPulse < 0 || p.index == first)) { _mapPulse = p.index; focusY = -p.cell.anchoredPosition.y; }
            }
            for (int ch = 1; ch <= _mapProgress.Count; ch++)
            {
                int total = 0, done = 0;
                foreach (var l in LevelData.All) if (l.chapter == ch) { total++; if (SaveData.IsDone(l.id)) done++; }
                _mapProgress[ch - 1].text = done + "/" + total;
            }
            _mapStars.text = SaveData.TotalStars().ToString();
            _map.gameObject.SetActive(true);
            // open the map on the quilt to play next
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_mapScroll.transform).rect.height;
            float maxScroll = Mathf.Max(1f, _mapHeight - viewH);
            _mapContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(focusY - viewH * 0.45f, 0f, maxScroll));
            // the patches pop up in a ripple that spreads out from the level to play next
            Vector2 focus = Vector2.zero;
            foreach (var p in _patches) if (p.index == _mapPulse) focus = p.cell.anchoredPosition;
            if (_mapMarker != null)
            {
                _mapMarker.gameObject.SetActive(_mapPulse >= 0);
                _mapMarkerAt = focus + new Vector2(PatchSize * 0.46f, PatchSize * 0.56f);
                _mapMarker.rectTransform.anchoredPosition = _mapMarkerAt;
                _mapMarker.transform.SetAsLastSibling();
            }
            foreach (var p in _patches)
            {
                float d = Vector2.Distance(p.cell.anchoredPosition, focus);
                if (d > 1500f) continue;
                p.button.GetComponent<PressFx>()?.Pop(0.4f, 0.03f + d / 2400f);
            }
        }

        Image _mapMarker;
        Vector2 _mapMarkerAt;

        void LateUpdate()
        {
            UpdateCoach();      // GameUI5.cs: the first-level coach note follows its cat
            UpdateSlot();       // GameUI17.cs: the title card makes room while somebody talks
            if (_mapMarker != null && _mapMarker.gameObject.activeInHierarchy)
            {
                float tm = Time.unscaledTime;
                _mapMarker.rectTransform.anchoredPosition = _mapMarkerAt + new Vector2(0f, 14f * Mathf.Abs(Mathf.Sin(tm * 3.2f)));
                _mapMarker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -14f + 7f * Mathf.Sin(tm * 3.2f));
            }
            // the next quilt to play wobbles on the map
            if (_map != null && _map.gameObject.activeSelf && _mapPulse >= 0)
                foreach (var p in _patches)
                    if (p.index == _mapPulse)
                    {
                        float t = Time.unscaledTime;
                        p.button.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5f) * 3.5f);
                        p.button.transform.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(t * 5f + 1f));
                    }
        }

        void HideExtra()
        {
            if (_map != null) _map.gameObject.SetActive(false);
            if (_daily != null) _daily.gameObject.SetActive(false);
            if (_langs != null) _langs.gameObject.SetActive(false);
            if (_unlock != null) _unlock.gameObject.SetActive(false);
            if (_album != null) _album.gameObject.SetActive(false);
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
        TextMeshProUGUI _dailyLabel, _dailyMonth, _dailyPlayLabel, _dailyCount;
        Image _dailyTick;
        DateTime _dailyShown;

        // the Daily Level is a little tear-off calendar page showing today's date; a paw is stamped on it once
        // today's level is done
        void BuildDailyButton(RectTransform parent)
        {
            var size = new Vector2(204, 226);
            var b = UiKit.CalendarTile(parent, "Daily", Palette.Hex("#FF9F5A"), size, out _dailyLabel, out _dailyDay, out _dailyMon);
            UiKit.Place(RT(b), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-372, 250), size);
            b.onClick.AddListener(() => ShowDaily(true));
            _dailyLabel.text = "Daily Level";
            _dailyTick = UiKit.Image(b.transform.Find("Top"), "Stamp", Palette.WithAlpha(Palette.Hex("#FF6F9C"), 0.9f), PawSprite(true));
            UiKit.Place(_dailyTick.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-44, 52), new Vector2(84, 84));
            _dailyTick.rectTransform.localRotation = Quaternion.Euler(0, 0, -16);
        }

        TextMeshProUGUI _dailyDay, _dailyMon;

        void RefreshDailyButton()
        {
            if (_dailyTick != null) _dailyTick.gameObject.SetActive(SaveData.DailyStars(DateTime.Now) > 0);
            if (_dailyDay != null) _dailyDay.text = DateTime.Now.Day.ToString();
            if (_dailyMon != null)
            {
                System.Globalization.CultureInfo ci;
                try { ci = new System.Globalization.CultureInfo(Loc.Current != null ? Loc.Current.code : "en"); }
                catch { ci = System.Globalization.CultureInfo.InvariantCulture; }
                _dailyMon.text = DateTime.Now.ToString("MMM", ci);
            }
        }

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
            _dailyCount.text = Loc.F("Levels this month: {0}", stamps);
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
