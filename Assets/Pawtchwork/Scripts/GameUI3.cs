using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The unlock screen: what the one purchase opens, the buy button, restore, and "not now".
    public partial class GameUI
    {
        RectTransform _unlock;
        TextMeshProUGUI _unlockCount, _unlockBuyLabel, _unlockNote, _unlockSettingsLabel;
        Button _unlockBuy, _unlockRestore;
        bool _unlockBusy;

        void BuildUnlock()
        {
            var card = Modal("Unlock", "All the levels", Pink, 1230, out _unlock);
            // three promises, each with a tick
            string[] lines = { "", "Every cat and every toy", "No ads. No timers. Pay once." };
            for (int i = 0; i < 3; i++)
            {
                var row = UiKit.Rect("Line" + i, card);
                UiKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -150 - i * 124), new Vector2(700, 110));
                var badge = UiKit.Image(row, "Badge", UiKit.Line, UiKit.Circle);
                UiKit.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(88, 88));
                var face = UiKit.Image(badge.transform, "Face", Green, UiKit.Circle);
                UiKit.Stretch(face.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
                var ic = UiKit.Image(badge.transform, "Icon", Color.white, UiKit.Icon("check"));
                UiKit.Stretch(ic.rectTransform, 20, 20, 20, 20);
                var l = UiKit.Label(row, "Text", lines[i], 44, UiKit.Line, true, TextAlignmentOptions.Left);
                UiKit.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(112, 0), new Vector2(590, 104));
                l.enableAutoSizing = true; l.fontSizeMin = 26; l.fontSizeMax = 44;
                if (i == 0) _unlockCount = l;
            }
            var free = UiKit.Label(card, "Free", "Chapter 1 and the Daily Level stay free.", 34, Palette.InkSoft, false);
            UiKit.Place(free.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -530), new Vector2(740, 90));

            _unlockBuy = UiKit.Button(card, "Buy", "Unlock everything", Green, new Vector2(700, 150), 58, "star");
            UiKit.Place(RT(_unlockBuy), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 420), new Vector2(700, 150));
            _unlockBuyLabel = _unlockBuy.GetComponentInChildren<TextMeshProUGUI>();
            _unlockBuy.onClick.AddListener(() =>
            {
                if (_unlockBusy) return;
                _unlockBusy = true;
                Shop.Buy((ok, msg) => { _unlockBusy = false; UnlockResult(ok, msg, true); });
            });
            _unlockNote = UiKit.Label(card, "Note", "", 32, Palette.InkSoft, false);
            UiKit.Place(_unlockNote.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 316), new Vector2(740, 84));

            _unlockRestore = UiKit.Button(card, "Restore", "Restore purchase", Palette.UiSage, new Vector2(560, 108), 44);
            UiKit.Place(RT(_unlockRestore), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 178), new Vector2(560, 108));
            _unlockRestore.onClick.AddListener(() =>
            {
                if (_unlockBusy) return;
                _unlockBusy = true;
                Shop.Restore((ok, msg) => { _unlockBusy = false; UnlockResult(ok, msg, false); });
            });
            var close = UiKit.Button(card, "Close", "Not now", Palette.UiButton, new Vector2(400, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(400, 104));
            close.onClick.AddListener(() => ShowUnlock(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
            Shop.Changed += RefreshUnlock;
        }

        void UnlockResult(bool ok, string msg, bool bought)
        {
            if (ok)
            {
                _unlockNote.text = msg ?? "";
                Toast(Loc.T("Thank you! Every level is open."));
                RefreshUnlock();
                StartCoroutine(CloseUnlockSoon());
            }
            else _unlockNote.text = msg ?? Loc.T("The store is not available right now.");
        }

        IEnumerator CloseUnlockSoon()
        {
            yield return new WaitForSecondsRealtime(1.4f);
            ShowUnlock(false);
        }

        GameObject _unlockRow;
        void RefreshUnlock()
        {
            if (_unlockSettingsLabel != null) _unlockSettingsLabel.text = Shop.Owned ? Loc.T("All levels unlocked") : Loc.T("Unlock all levels");
            // once bought there is nothing to press: the row goes and the card closes up
            if (_unlockRow != null)
            {
                _unlockRow.SetActive(!Shop.Owned);
                if (_settingsCard != null) _settingsCard.sizeDelta = new Vector2(_settingsCard.sizeDelta.x, _settingsTall - (Shop.Owned ? 126f : 0f));
            }
            if (_unlock == null) return;
            _unlockCount.text = Loc.F("{0} more levels in {1} chapters", Shop.PaidLevels, Shop.PaidChapters);
            string price = Shop.Price;
            _unlockBuyLabel.text = Shop.Owned ? Loc.T("All levels unlocked") : (price.Length > 0 ? Loc.T("Unlock everything") + "  " + price : Loc.T("Unlock everything"));
            _unlockBuy.gameObject.SetActive(!Shop.Owned);
            if (Shop.Owned) _unlockNote.text = Loc.T("All levels unlocked") + "";
            _unlockRestore.gameObject.SetActive(!Shop.Owned);
        }

        public void ShowUnlock(bool show)
        {
            if (_unlock == null) { if (!show) return; BuildUnlock(); }
            AnimateModal(_unlock, show);
            if (!show) return;
            _unlock.SetAsLastSibling();
            _unlockNote.text = "";
            RefreshUnlock();

        }

        // the row in Settings that opens the unlock screen
        void BuildUnlockRow(RectTransform card, float bottom)
        {
            var b = UiKit.Button(card, "Unlock", "Unlock all levels", Pink, new Vector2(560, 112), 46, "star");
            UiKit.Place(RT(b), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, bottom), new Vector2(560, 112));
            _unlockRow = b.gameObject;
            _unlockSettingsLabel = b.GetComponentInChildren<TextMeshProUGUI>();
            b.onClick.AddListener(() => ShowUnlock(true));
            RefreshUnlock();
        }
    }
}
