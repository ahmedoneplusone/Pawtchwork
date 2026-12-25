using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The weekly Cat Show (GameController5.cs): a rosette button on the title under the settings (a red dot while this
    // week's show is still to win), a card with this week's show, when the next one opens and the rosettes won so far,
    // and the rosette pinned on the result card after a show.
    public sealed partial class GameUI
    {
        RectTransform _show, _showGrid;
        TextMeshProUGUI _showName, _showInfo, _showNext, _showCount, _showPlayLabel, _showEmpty;
        Image _showBig;
        GameObject _showDot;

        void BuildShowButton()
        {
            var b = UiKit.RoundButton(_title, "CatShow", "rosette", Palette.Hex("#A98BEA"), 112);
            UiKit.Place(RT(b), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -186), new Vector2(112, 112));
            b.onClick.AddListener(() => ShowCatShow(true));
            _showDot = NewDot(b.transform, new Vector2(98, -14), 34f);
        }

        void RefreshShowDot()
        {
            if (_showDot != null) _showDot.SetActive(SaveData.ShowStars(GameController.ShowWeek(DateTime.Now)) == 0);
        }

        public void ShowCatShow(bool show)
        {
            if (_show == null) BuildCatShow();
            AnimateModal(_show, show);
            if (show) RefreshCatShow();
        }

        void BuildCatShow()
        {
            var card = Modal("CatShow", "Cat Show", Palette.Hex("#A98BEA"), 1330, out _show);
            _showBig = UiKit.Image(card, "Rosette", Color.white, UiKit.Icon("rosette"));
            _showBig.preserveAspect = true;
            UiKit.Place(_showBig.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -92), new Vector2(250, 250));
            _showName = UiKit.Label(card, "Name", "", 64, UiKit.Line, true);
            _showName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            UiKit.Place(_showName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -350), new Vector2(760, 84));
            _showInfo = UiKit.Label(card, "Info", "", 40, UiKit.Line, false);
            UiKit.Place(_showInfo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -436), new Vector2(760, 60));
            var play = UiKit.Button(card, "Enter", "Enter the show", Green, new Vector2(640, 140), 56, "play");
            UiKit.Place(RT(play), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -516), new Vector2(640, 140));
            _showPlayLabel = play.transform.Find("Top/Content/Label").GetComponent<TextMeshProUGUI>();
            play.onClick.AddListener(() => { ShowCatShow(false); GameController.I.StartShow(); });
            play.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
            UiKit.Feature(play);
            _showNext = UiKit.Label(card, "Next", "", 34, Palette.InkSoft, false);
            UiKit.Place(_showNext.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -678), new Vector2(760, 56));
            _showCount = UiKit.Label(card, "Count", "", 44, UiKit.Line, true);
            UiKit.Place(_showCount.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -760), new Vector2(760, 66));
            _showGrid = UiKit.Rect("Rosettes", card);
            UiKit.Place(_showGrid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -840), new Vector2(732, 260));
            _showEmpty = UiKit.Label(card, "Empty", "Win this week's show for your first rosette!", 36, Palette.InkSoft, false);
            UiKit.Place(_showEmpty.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -976), new Vector2(700, 120));
            var back = UiKit.Button(card, "Back", "Back", Palette.UiButton, new Vector2(320, 120), 52, "back");
            UiKit.Place(RT(back), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(320, 120));
            back.onClick.AddListener(() => ShowCatShow(false));
        }

        void RefreshCatShow()
        {
            var now = DateTime.Now;
            int week = GameController.ShowWeek(now);
            int index = GameController.ShowBase + GameController.ShowNumber(week);
            var def = LevelData.Get(index);
            int stars = SaveData.ShowStars(week);
            _showBig.sprite = UiKit.Icon(stars > 0 ? "rosette" + stars : "rosette");
            _showName.text = def.title;
            var set = Setting.ForIndex(index);
            _showInfo.text = Loc.T(Setting.PlaceName(set.place)) + "  ·  " + Loc.F("{0} cats", def.cats.Length);
            _showPlayLabel.text = Loc.T(stars > 0 ? "Show again" : "Enter the show");
            int days = GameController.DaysToNextShow(now);
            _showNext.text = days <= 1 ? Loc.T("A new show opens tomorrow.") : Loc.F("A new show opens in {0} days.", days);
            // the collection, newest first (twelve fit on the card)
            foreach (Transform c in _showGrid) Destroy(c.gameObject);
            var won = new List<int>();
            int count = 0;
            for (int w = week; w >= 0; w--)
            {
                int s = SaveData.ShowStars(w);
                if (s <= 0) continue;
                count++;
                if (won.Count < 12) won.Add(s);
            }
            _showCount.text = Loc.F("Your rosettes: {0}", count);
            _showEmpty.gameObject.SetActive(count == 0);
            // won rosettes, then faded empty places to the end of the row (a whole row of them before the first win)
            int slots = Mathf.Min(12, Mathf.Max(6, (won.Count + 5) / 6 * 6));
            for (int i = 0; i < slots; i++)
            {
                bool got = i < won.Count;
                var img = UiKit.Image(_showGrid, "Rosette" + i, got ? Color.white : new Color(0.52f, 0.46f, 0.6f, 0.22f), UiKit.Icon(got ? "rosette" + won[i] : "rosette"));
                img.preserveAspect = true;
                int col = i % 6, row = i / 6;
                UiKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 2.5f) * 120f, -row * 128f), new Vector2(112, 112));
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, ((i * 37) % 13) - 6f);
            }
        }

        // the rosette pinned on the result card: gold for three paws, blue for two, pink for one; tap it for the show card
        public void ShowRosette(int stars)
        {
            if (_keep != null) Destroy(_keep.gameObject);
            _keep = UiKit.Rect("Keepsakes", _win);
            UiKit.Stretch(_keep);
            StartCoroutine(RosetteRoutine(_keep, stars));
        }

        IEnumerator RosetteRoutine(RectTransform root, int stars)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (root == null) yield break;
            string line = Loc.T(stars >= 3 ? "Best in Show!" : stars == 2 ? "Blue ribbon!" : "Pink ribbon!");
            var sticker = Sticker(root, "Rosette", 884f, "rosette" + Mathf.Clamp(stars, 1, 3), Loc.T("A rosette for your collection!"), line, () => ShowCatShow(true));
            StartCoroutine(Pop(sticker, 0.5f, 0.2f));
            var icon = sticker.Find("Icon") as RectTransform;
            if (icon != null) UiFx.Burst(this, root, root.InverseTransformPoint(icon.position), 12, 80f, Palette.Hex("#FFC93C"), Palette.Heart, Color.white);
            GameAudio.I?.Trill(1.12f);
            Haptics.Medium();
            RefreshShowDot();
        }
    }
}
