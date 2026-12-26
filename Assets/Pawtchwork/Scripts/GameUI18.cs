using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The title screen: the logo, one big Play button that carries on where you left off, and one tidy row for
    // everything else (levels, your cats, the daily, the show, the home, the studio). Also redo and the pause card's
    // two extras (the third-paw goal, skipping a level).
    public sealed partial class GameUI
    {
        TextMeshProUGUI _playSub, _dockDay;
        GameObject _dockTick;
        RectTransform _dock;
        float _dockX;
        const float DockW = 936f, DockStep = 151f;       // a tall phone is about 975 units wide

        void BuildDock()
        {
            var play = UiKit.Button(_title, "Play", null, Palette.Hex("#FF8FB1"), new Vector2(760, 204), 84);
            _playBtn = RT(play);
            UiKit.Place(_playBtn, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 432), new Vector2(760, 204));
            var top = play.transform.Find("Top");
            var big = UiKit.Title(top, "PlayText", "Play", 104);
            UiKit.Place(big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 34), new Vector2(680, 116));
            _playSub = UiKit.Sticker(top, "Sub", "", 42);
            _playSub.textWrappingMode = TextWrappingModes.NoWrap;
            _playSub.enableAutoSizing = true; _playSub.fontSizeMin = 24; _playSub.fontSizeMax = 42;
            UiKit.Place(_playSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(680, 56));
            play.onClick.AddListener(() =>
            {
                GameAudio.I?.StartGame();
                Haptics.Light();
                int i = GameController.ContinueIndex();
                // everything finished: Play opens the levels
                if (SaveData.DoneCount() >= LevelData.All.Length) GameController.I.GoToLevelSelect();
                else GameController.I.StartLevel(i);
            });
            play.GetComponent<PressFx>().Sound = false;
            UiKit.Feature(play);

            _dock = UiKit.Card(_title, "Dock", Palette.UiPaper, out _, true);
            UiKit.Place(_dock, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 62), new Vector2(DockW, 224));
            _dockX = -DockStep * 2.5f;
            DockItem("Levels", "Levels", "grid", Palette.UiButton, () => GameController.I.GoToLevelSelect());
            var cats = DockItem("Album", "Cats", "cats", Palette.Hex("#FF8FB1"), () => ShowAlbum(true));
            _albumDot = NewDot(cats, new Vector2(100, -10), 34f);
            var daily = DockItem("Daily", "Daily", null, Palette.Hex("#FFB020"), () => ShowDaily(true));
            _dockDay = UiKit.Title(daily.Find("Top"), "Day", "1", 50);
            UiKit.Stretch(_dockDay.rectTransform, 0, 0, 0, 6);
            var tick = UiKit.Image(daily, "Tick", Green, UiKit.Circle);
            tick.type = Image.Type.Simple; tick.raycastTarget = false;
            UiKit.Place(tick.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(98, -14), new Vector2(42, 42));
            var tickIcon = UiKit.Image(tick.transform, "Icon", Color.white, UiKit.Icon("check")); tickIcon.raycastTarget = false;
            UiKit.Stretch(tickIcon.rectTransform, 5, 5, 5, 5);
            _dockTick = tick.gameObject;
            var show = DockItem("CatShow", "Show", "rosette", Palette.Hex("#A98BEA"), () => ShowCatShow(true));
            _showDot = NewDot(show, new Vector2(100, -10), 34f);
            var home = DockItem("Home", "Home", "house", Apricot, () => GameController.I.GoHome());
            _homeDot = NewDot(home, new Vector2(100, -10), 34f);
            DockItem("Studio", "Studio", "palette", Mint, () => ShowStudio(true));

            // all the paws won so far
            var chip = UiKit.Chip(_title, "Paws", "star", Color.white, "0", out _titleStars, 76);
            chip.Find("Icon").GetComponent<Image>().sprite = PawSprite(true);
            UiKit.Place(chip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -56), new Vector2(270, 76));
            _titleStars.enableAutoSizing = true; _titleStars.fontSizeMin = 22; _titleStars.fontSizeMax = 38;
        }

        Transform DockItem(string name, string label, string icon, Color color, Action tap)
        {
            var b = UiKit.Button(_dock, name, null, color, new Vector2(116, 116), 50, icon, Color.white, true);
            UiKit.Place(RT(b), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(_dockX, -28), new Vector2(116, 116));
            b.onClick.AddListener(() => tap());
            var t = UiKit.Label(_dock, name + "Label", label, 32, UiKit.Line);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 32;
            UiKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(_dockX, -152), new Vector2(DockStep - 6f, 46));
            _dockX += DockStep;
            return b.transform;
        }

        void RefreshDock()
        {
            if (_dock == null) return;
            _titleStars.text = SaveData.TotalStars() + " / " + LevelData.All.Length * 3;
            _dockDay.text = DateTime.Now.Day.ToString();
            _dockTick.SetActive(SaveData.DailyStars(DateTime.Now) > 0);
            bool all = SaveData.DoneCount() >= LevelData.All.Length;
            var l = LevelData.All[Mathf.Clamp(GameController.ContinueIndex(), 0, LevelData.All.Length - 1)];
            _playSub.text = all ? Loc.T("All levels") : l.id + "  ·  " + Loc.T(l.title);
        }

        // ------------------------------------------------------------------ redo: beside the bulb, there only when an undo can be taken back
        Button _redoBtn;
        void BuildRedo()
        {
            _redoBtn = UiKit.RoundButton(_hud, "Redo", "undo", Palette.UiSage, 124);
            UiKit.Place(RT(_redoBtn), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-304, -28), new Vector2(124, 124));
            var icon = _redoBtn.transform.Find("Top/Content/Icon") ?? _redoBtn.transform.Find("Top/Icon");
            if (icon == null) foreach (var im in _redoBtn.GetComponentsInChildren<Image>()) if (im.name == "Icon") icon = im.transform;
            if (icon != null) icon.localScale = new Vector3(-1f, 1f, 1f);
            _redoBtn.onClick.AddListener(() => GameController.I.Redo());
            _redoBtn.gameObject.SetActive(false);
        }

        public void SetRedo(bool can)
        {
            if (_redoBtn == null || _titleCard == null) return;
            if (GameController.I != null && GameController.I.IsStudio) can = false;      // the studio's camera button sits there
            if (_redoBtn.gameObject.activeSelf == can) return;
            _redoBtn.gameObject.SetActive(can);
            if (can) StartCoroutine(Pop(RT(_redoBtn), 0.35f, 0.4f));
            // the title card moves over and gets a little narrower for it
            float side = SaveData.LeftHanded ? 1f : -1f;
            Vector2 at = UiFx.Home(_titleCard);
            float room = _hud.rect.width - 28f - 124f - 14f - (304f + 124f + 14f);      // between the pause button and redo
            float w = can ? Mathf.Min(480f, room) : 480f;
            float at0 = 28f + 124f + 14f + room * 0.5f - _hud.rect.width * 0.5f;
            _titleCard.anchoredPosition = new Vector2(can ? -side * at0 : side * 70f, at.y);
            _titleCard.sizeDelta = new Vector2(w, _titleCard.sizeDelta.y);
            _hudTitle.rectTransform.sizeDelta = new Vector2(w - 30f, 70f);
            _hudId.rectTransform.sizeDelta = new Vector2(w - 30f, 42f);
            UiFx.Rehome(_titleCard);
            ClaimSlot(null);
        }

        // ------------------------------------------------------------------ the pause card
        RectTransform _goalRow;
        TextMeshProUGUI _goalText;
        Image _goalPaw;
        Button _skipBtn, _pauseLevelsBtn;

        void BuildPause()
        {
            var card = Modal("Pause", "Paused", Grape, 1190, out _pause);
            // the third-paw goal of this level
            _goalRow = UiKit.Rect("Goal", card);
            UiKit.Place(_goalRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -92), new Vector2(720, 104));
            var gbg = UiKit.Image(_goalRow, "Bg", Palette.Hex("#FFEBD2"), UiKit.RoundSmall);
            UiKit.Stretch(gbg.rectTransform);
            _goalPaw = UiKit.Image(_goalRow, "Paw", Color.white, PawSprite(false));
            UiKit.Place(_goalPaw.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20, 0), new Vector2(76, 76));
            _goalText = UiKit.Label(_goalRow, "Text", "", 34, UiKit.Line, true, TextAlignmentOptions.Left);
            _goalText.enableAutoSizing = true; _goalText.fontSizeMin = 20; _goalText.fontSizeMax = 34;
            UiKit.Stretch(_goalText.rectTransform, 112, 8, 20, 8);

            var resume = UiKit.Button(card, "Resume", "Resume", Green, new Vector2(640, 140), 60, "play");
            UiKit.Place(RT(resume), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -216), new Vector2(640, 140));
            resume.onClick.AddListener(() => GameController.I.Resume());
            resume.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
            var restart = UiKit.Button(card, "Restart", "Start over", Palette.UiSage, new Vector2(640, 128), 54, "restart");
            UiKit.Place(RT(restart), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -376), new Vector2(640, 128));
            restart.onClick.AddListener(() => { GameController.I.Resume(); GameController.I.RestartLevel(); });
            var levels = UiKit.Button(card, "Levels", "All levels", Palette.UiButton, new Vector2(640, 128), 54, "grid");
            UiKit.Place(RT(levels), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -524), new Vector2(640, 128));
            levels.onClick.AddListener(() => { if (GameController.I.IsStudio) GameController.I.LeaveStudio(); else GameController.I.GoToLevelSelect(); });
            _pauseLevelsBtn = levels;
            _pauseLevels = levels.transform.Find("Top/Content/Label")?.GetComponent<TextMeshProUGUI>();
            _skipBtn = UiKit.Button(card, "Skip", "Skip for now", Palette.Hex("#A98BEA"), new Vector2(312, 128), 42, "next");
            UiKit.Place(RT(_skipBtn), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(164, -524), new Vector2(312, 128));
            _skipBtn.onClick.AddListener(() => { GameController.I.Resume(); GameController.I.SkipLevel(); });
            AddToggles(card, -706);
        }

        void RefreshPauseExtras()
        {
            var gc = GameController.I;
            if (gc == null || _goalRow == null) return;
            bool goal = !gc.IsStudio && gc.Level != null;
            _goalRow.gameObject.SetActive(goal);
            if (goal)
            {
                int st = gc.BonusState;
                _goalPaw.sprite = PawSprite(st == 1);
                _goalPaw.color = Palette.WithAlpha(Color.white, st == 2 ? 0.45f : 1f);
                _goalText.text = Loc.T("Third paw:") + " " + gc.BonusText() + (st == 2 ? "\n<size=78%>" + Loc.T("Not this time. Start over to try again.") + "</size>" : "");
                _goalText.alpha = st == 2 ? 0.6f : 1f;
            }
            bool skip = gc.CanSkip;
            _skipBtn.gameObject.SetActive(skip);
            var rt = RT(_pauseLevelsBtn);
            rt.anchoredPosition = new Vector2(skip ? -164f : 0f, rt.anchoredPosition.y);
            rt.sizeDelta = new Vector2(skip ? 312f : 640f, 128f);
        }

        // ------------------------------------------------------------------ the row of cat faces: two short rows when there are many
        static int FacesPerRow(int n, float avail)
        {
            int one = Mathf.FloorToInt((avail + 6f) / 72f);
            return n <= one ? n : (n + 1) / 2;
        }

        // how much further down the HUD reaches when the faces need a second row
        public float ExtraHud()
        {
            var gc = GameController.I;
            if (gc == null || gc.Level == null || gc.Cats == null) return 0f;
            int n = gc.Level.cats.Length;
            float avail = gc.Level.paws > 0 || gc.IsStudio ? 330f : 620f;
            return FacesPerRow(n, avail) < n ? 70f : 0f;
        }
    }
}
