using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The cat home (GameController7.cs): a house button on the title under the Cat Show (a dot when new furniture is
    // unlocked); in the home a back button, the home's sign, your stars, and the Memory Box, Decorate and the rosettes
    // along the bottom. Decorate lists the furniture (HomeDecor.cs): set out or put away what is unlocked, see how many
    // stars the rest needs.
    public sealed partial class GameUI
    {
        RectTransform _homeBar, _decor, _decorGrid;
        TextMeshProUGUI _homeStars, _decorStars, _homeKeepCount, _homeRoseCount;
        GameObject _homeDot;
        bool _decorChanged;
        static readonly Color Apricot = Palette.Hex("#F29E5C");

        // ------------------------------------------------------------------ the title's house button
        void BuildHomeButton()
        {
            var b = UiKit.RoundButton(_title, "Home", "house", Apricot, 112);
            UiKit.Place(RT(b), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -330), new Vector2(112, 112));
            b.onClick.AddListener(() => GameController.I.GoHome());
            _homeDot = NewDot(b.transform, new Vector2(98, -14), 34f);
        }

        void RefreshHomeDot()
        {
            if (_homeDot != null) _homeDot.SetActive(HomeDecor.NewCount() > 0);
        }

        // ------------------------------------------------------------------ in the home
        public void ShowHome(bool show)
        {
            if (_homeBar == null) BuildHomeBar();
            if (!show) { _homeBar.gameObject.SetActive(false); return; }
            HideAll();
            _homeBar.gameObject.SetActive(true);
            _homeStars.text = HomeDecor.Stars.ToString();
            int keep = Memories.FoundCount(), roses = 0;
            for (int w = 0, last = GameController.ShowWeek(DateTime.Now); w <= last; w++) if (SaveData.ShowStars(w) > 0) roses++;
            _homeKeepCount.text = keep.ToString();
            _homeKeepCount.transform.parent.gameObject.SetActive(keep > 0);
            _homeRoseCount.text = roses.ToString();
            _homeRoseCount.transform.parent.gameObject.SetActive(roses > 0);
            foreach (RectTransform b in _homeBar)
                StartCoroutine(UiFx.DropIn(b, 0.1f, b.anchorMin.y > 0.5f ? 230f : -160f, 0.45f));
        }

        void BuildHomeBar()
        {
            _homeBar = UiKit.Rect("HomeBar", _safe);
            UiKit.Stretch(_homeBar);
            var back = UiKit.RoundButton(_homeBar, "Back", "back", Palette.UiButton, 124);
            UiKit.Place(RT(back), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(124, 124));
            back.onClick.AddListener(() => GameController.I.LeaveHome());
            back.GetComponent<PressFx>().Kind = PressFx.Voice.Back;

            // the sign: "Cat Home", and how to pet them
            var sign = UiKit.Card(_homeBar, "Sign", Pink, out _, false);
            UiKit.Place(sign, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-30, -28), new Vector2(520, 132));
            var sub = UiKit.Sticker(sign, "Line", "Press and hold a cat to pet it.", 28);
            sub.color = Palette.Hex("#FFF1B8");
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.enableAutoSizing = true; sub.fontSizeMin = 18; sub.fontSizeMax = 28;
            UiKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(490, 42));
            var title = UiKit.Title(sign, "Title", "Cat Home", 54);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(490, 70));
            title.enableAutoSizing = true; title.fontSizeMin = 30; title.fontSizeMax = 54;
            title.textWrappingMode = TextWrappingModes.NoWrap;

            // your stars (they unlock the furniture)
            var stars = UiKit.Chip(_homeBar, "Stars", "star", Palette.Hex("#F0B232"), "0", out _homeStars, 96, Color.white);
            UiKit.Place(stars, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -44), new Vector2(190, 96));

            // along the bottom: the Memory Box, Decorate, the rosettes
            var keep = UiKit.RoundButton(_homeBar, "Keepsakes", "box", Palette.Hex("#FF8FB1"), 124);
            UiKit.Place(RT(keep), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-306, 132), new Vector2(124, 124));
            keep.onClick.AddListener(() => ShowMemories(true));
            _homeKeepCount = CountBadge(keep.transform);
            var deco = UiKit.Button(_homeBar, "Decorate", "Decorate", Apricot, new Vector2(420, 128), 52, "sofa");
            UiKit.Place(RT(deco), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 132), new Vector2(420, 128));
            deco.onClick.AddListener(() => ShowDecor(true));
            UiKit.Feature(deco);
            var roses = UiKit.RoundButton(_homeBar, "Rosettes", "rosette", Palette.Hex("#A98BEA"), 124);
            UiKit.Place(RT(roses), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(306, 132), new Vector2(124, 124));
            roses.onClick.AddListener(() => ShowCatShow(true));
            _homeRoseCount = CountBadge(roses.transform);
        }

        // a little number on a button's corner
        TextMeshProUGUI CountBadge(Transform button)
        {
            var dot = UiKit.Image(button, "Count", UiKit.Line, UiKit.Circle);
            dot.type = Image.Type.Simple;
            UiKit.Place(dot.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14, -14), new Vector2(54, 54));
            var face = UiKit.Image(dot.transform, "Face", Color.white, UiKit.Circle);
            face.type = Image.Type.Simple;
            UiKit.Stretch(face.rectTransform, 4, 4, 4, 4);
            var t = UiKit.Label(dot.transform, "N", "0", 30, UiKit.Line, true);
            UiKit.Stretch(t.rectTransform);
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 30;
            return t;
        }

        // ------------------------------------------------------------------ Decorate
        public void ShowDecor(bool show)
        {
            if (_decor == null) BuildDecor();
            if (show)
            {
                _decorChanged = false;
                _decor.SetAsLastSibling();
                RefreshDecor();
                SaveData.HomeSeen = HomeDecor.UnlockedCount();
                RefreshHomeDot();
            }
            AnimateModal(_decor, show);
            if (!show && _decorChanged) GameController.I.RefreshHome();
        }

        void BuildDecor()
        {
            var card = Modal("Decor", "Decorate", Apricot, 1420, out _decor);
            _decorStars = UiKit.Label(card, "Stars", "", 32, Palette.InkSoft, false);
            UiKit.Place(_decorStars.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(740, 84));
            _decorStars.enableAutoSizing = true; _decorStars.fontSizeMin = 22; _decorStars.fontSizeMax = 32;
            _decorGrid = UiKit.Rect("Items", card);
            UiKit.Place(_decorGrid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -164), new Vector2(720, 1060));
            var done = UiKit.Button(card, "Done", "Done", Green, new Vector2(360, 124), 52, "check");
            UiKit.Place(RT(done), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(360, 124));
            done.onClick.AddListener(() => ShowDecor(false));
            done.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
        }

        void RefreshDecor()
        {
            foreach (Transform c in _decorGrid) Destroy(c.gameObject);
            int stars = HomeDecor.Stars;
            _decorStars.text = Loc.F("Your stars: {0}", stars) + "\n" + Loc.T("Earn more stars to unlock more furniture.");
            for (int i = 0; i < HomeDecor.All.Length; i++)
            {
                var it = HomeDecor.All[i];
                bool open = stars >= it.stars, on = open && SaveData.HomeOut(it.id);
                var cell = UiKit.Card(_decorGrid, "Item" + i, on ? Palette.Hex("#FFE9D6") : Color.white, out var face, true);
                int col = i % 3, row = i / 3;
                UiKit.Place(cell, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 1) * 238f, -row * 262f), new Vector2(222, 246));
                var pgo = new GameObject("Pic", typeof(RectTransform));
                pgo.layer = 5;
                pgo.transform.SetParent(cell, false);
                var pic = pgo.AddComponent<RawImage>();
                pic.texture = Resources.Load<Texture2D>("Env/" + it.pic);
                pic.raycastTarget = false;
                pic.color = open ? Color.white : new Color(0.62f, 0.56f, 0.68f, 0.5f);
                UiKit.Place(pic.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(170, 170));
                var name = UiKit.Label(cell, "Name", it.name, 28, UiKit.Line, true);
                UiKit.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(206, 40));
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 28;
                if (open)
                {
                    // set out: a tick; put away: none
                    var tick = UiKit.Image(cell, "Tick", on ? Green : Palette.WithAlpha(UiKit.Line, 0.18f), UiKit.Circle);
                    tick.type = Image.Type.Simple;
                    UiKit.Place(tick.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(40, 40));
                    if (on)
                    {
                        var ck = UiKit.Image(tick.transform, "Check", Color.white, UiKit.Icon("check"));
                        UiKit.Stretch(ck.rectTransform, 7, 7, 7, 7);
                    }
                }
                else
                {
                    // what it takes: the stars, under a little lock
                    var lockIc = UiKit.Image(cell, "Lock", UiKit.Line, UiKit.Icon("lock"));
                    UiKit.Place(lockIc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -92), new Vector2(64, 64));
                    var need = UiKit.Chip(cell, "Need", "star", Palette.Hex("#F0B232"), it.stars.ToString(), out var needText, 54, Palette.Hex("#FFF4D8"));
                    UiKit.Place(need, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(150, 54));
                    needText.color = UiKit.Line;
                }
                var b = cell.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = face;
                var item = it;
                var rt = cell;
                b.onClick.AddListener(() => ToggleDecor(item, rt));
            }
        }

        void ToggleDecor(HomeDecor.Item it, RectTransform cell)
        {
            if (!HomeDecor.Unlocked(it))
            {
                StartCoroutine(StudioShake(cell));
                TopToast(Loc.F("Stars needed: {0}", it.stars));
                return;
            }
            SaveData.SetHomeOut(it.id, !SaveData.HomeOut(it.id));
            _decorChanged = true;
            GameAudio.I?.Pop();
            Haptics.Light();
            RefreshDecor();
        }
    }
}
