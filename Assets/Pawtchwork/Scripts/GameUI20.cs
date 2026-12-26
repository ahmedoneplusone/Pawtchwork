using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The win card: a photo of the finished nap on top (tap Share to keep it), and under it a plain list of the three
    // goals, a paw stamped on each one reached.
    public sealed partial class GameUI
    {
        readonly TextMeshProUGUI[] _winGoal = new TextMeshProUGUI[3];
        RectTransform _polaroid;
        RawImage _polaroidPic;
        TextMeshProUGUI _polaroidName;
        Texture2D _photoTex;

        void BuildWin()
        {
            _win = UiKit.Rect("Win", _safe);
            UiKit.Stretch(_win);
            UiKit.Scrim(_win, 0.3f).rectTransform.offsetMin = new Vector2(-400, -400);

            _polaroid = UiKit.Rect("Polaroid", _win);
            UiKit.Place(_polaroid, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 1290), new Vector2(680, 780));
            var sh = UiKit.Image(_polaroid, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.4f), UiKit.Shadow);
            UiKit.Stretch(sh.rectTransform, -16, 0, -16, -34);
            var paper = UiKit.Image(_polaroid, "Paper", Palette.Hex("#FFFDF8"), UiKit.RoundSmall, false, 2f);
            UiKit.Stretch(paper.rectTransform);
            var pg = UiKit.Rect("Photo", _polaroid);
            UiKit.Place(pg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(616, 616));
            _polaroidPic = pg.gameObject.AddComponent<RawImage>();
            _polaroidPic.raycastTarget = false;
            _polaroidName = UiKit.Title(_polaroid, "Name", "", 50, UiKit.Line);
            _polaroidName.fontSharedMaterial = UiKit.Display.material;
            _polaroidName.enableAutoSizing = true; _polaroidName.fontSizeMin = 26; _polaroidName.fontSizeMax = 50;
            _polaroidName.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(_polaroidName.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34, 26), new Vector2(390, 84));
            BuildShareButton();     // GameUI6.cs

            _winCard = UiKit.Card(_win, "Card", Palette.UiPaper, out _, true, true);
            UiKit.Place(_winCard, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(900, 740));
            _winRibbon = UiKit.Ribbon(_winCard, "Ribbon", "Purrfect!", Pink, 640, 140, 84);
            UiKit.Place(_winRibbon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(640, 140));
            _winRibbonText = _winRibbon.Find("Text").GetComponent<TextMeshProUGUI>();
            for (int s = 0; s < 3; s++)
            {
                float y = -132f - s * 88f;
                _winStars[s] = UiKit.Star(_winCard, "Paw" + s, false, 84);
                _winStars[s].sprite = PawSprite(false);
                UiKit.Place(_winStars[s].rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(112, y), new Vector2(84, 84));
                _winGoal[s] = UiKit.Label(_winCard, "Goal" + s, "", 38, UiKit.Line, true, TextAlignmentOptions.Left);
                _winGoal[s].enableAutoSizing = true; _winGoal[s].fontSizeMin = 22; _winGoal[s].fontSizeMax = 38;
                UiKit.Place(_winGoal[s].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(178, y), new Vector2(670, 84));
            }
            _winSub = UiKit.Label(_winCard, "Sub", "", 32, Palette.InkSoft, false);
            _winSub.enableAutoSizing = true; _winSub.fontSizeMin = 20; _winSub.fontSizeMax = 32;
            UiKit.Place(_winSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -366), new Vector2(800, 80));

            _nextBtn = UiKit.Button(_winCard, "Next", "Next level", Green, new Vector2(620, 132), 62, "next");
            UiKit.Place(RT(_nextBtn), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(620, 132));
            _nextBtn.onClick.AddListener(() => GameController.I.NextLevel());
            _nextBtn.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
            UiKit.Feature(_nextBtn);
            var levels = UiKit.Button(_winCard, "Levels", "Levels", Palette.UiSage, new Vector2(298, 100), 44, "grid");
            UiKit.Place(RT(levels), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-161, 30), new Vector2(298, 100));
            levels.onClick.AddListener(() => GameController.I.GoToLevelSelect());
            var replay = UiKit.Button(_winCard, "Replay", "Again", Palette.UiButton, new Vector2(298, 100), 44, "restart");
            UiKit.Place(RT(replay), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(161, 30), new Vector2(298, 100));
            replay.onClick.AddListener(() => GameController.I.RestartLevel());
        }

        public void ShowWin(LevelDef def, bool hasNext, int catCount, bool noHints, bool bonusDone, string bonus, Texture2D photo)
        {
            HideCoach();
            _hud.gameObject.SetActive(false);
            _win.gameObject.SetActive(true);
            int stars = 1 + (noHints ? 1 : 0) + (noHints && bonusDone ? 1 : 0);
            bool everything = SaveData.DoneCount() >= LevelData.All.Length;
            bool show = def.id.StartsWith("S-"), daily = def.id.StartsWith("D-");
            string[] lines = { "Everyone found the perfect spot.", "All {0} cats are snoring happily.", "Nap time achieved!", "Snug as can be." };
            int pick = 0; foreach (char ch in def.id) pick += ch;
            _winGoal[0].text = Loc.F(lines[pick % lines.Length], catCount);
            _winGoal[1].text = Loc.T("No hints used");
            _winGoal[2].text = bonus;
            _winSub.text = show ? Loc.T("A new Cat Show opens every Monday.") : daily ? (GameController.I.DailyDate == System.DateTime.Now.Date ? Loc.T("You finished today's level. Come back tomorrow for a new one!") : "")
                : hasNext ? "" : everything ? Loc.T("You tucked in every cat in every level.\nThank you for playing!") : Loc.T("More levels are waiting for you!");
            _winRibbonText.text = Loc.T(show ? (stars == 3 ? "Best in Show!" : "Rosette won!") : hasNext || daily || !everything ? (stars == 3 ? "Purrfect!" : "Cozy!") : "All done!");
            _nextBtn.gameObject.SetActive(hasNext);
            // nothing to say under the list: the card is that much shorter
            bool tall = _winSub.text.Length > 0;
            _winCard.sizeDelta = new Vector2(900f, hasNext ? 680f : tall ? 620f : 500f);
            _winSub.rectTransform.anchoredPosition = new Vector2(0f, -360f);
            if (_photoTex != null) Destroy(_photoTex);
            _photoTex = photo;
            _polaroidPic.texture = photo;
            _polaroidName.text = daily ? GameController.I.DailyDate.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) : Loc.T(def.title);
            // the photo sits in the room above the card, smaller when there is little of it
            float cardTop = 60f + _winCard.sizeDelta.y + 70f, room = _win.rect.height - cardTop - 30f;
            float k = Mathf.Clamp((room - 40f) / 830f, 0.55f, 1.12f);
            _polaroid.anchoredPosition = new Vector2(0f, cardTop + room * 0.5f);
            _polaroidScale = k;
            if (_winCo != null) StopCoroutine(_winCo);
            _winCo = StartCoroutine(WinRoutine(noHints, noHints && bonusDone));
        }
        float _polaroidScale = 1f;

        IEnumerator WinRoutine(bool second, bool third)
        {
            bool[] won = { true, second, third };
            for (int s = 0; s < 3; s++)
            {
                _winStars[s].sprite = PawSprite(false);
                _winStars[s].transform.localScale = Vector3.one;
                _winGoal[s].alpha = 0.55f;
            }
            StartCoroutine(UiFx.ModalIn(_win, "Card", 0.45f));
            // the photo drops onto the table
            var pr = _polaroid;
            pr.localScale = Vector3.zero;
            GameAudio.I?.Pop();
            yield return Ease.Tween(0.45f, t =>
            {
                pr.localScale = Vector3.one * (_polaroidScale * Mathf.LerpUnclamped(1.5f, 1f, t));
                pr.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(9f, -3f, t));
            }, Ease.OutBack);
            yield return new WaitForSecondsRealtime(0.1f);
            for (int s = 0; s < 3; s++)
            {
                if (!won[s]) continue;
                var img = _winStars[s];
                var rt = img.rectTransform;
                Quaternion rest = Quaternion.Euler(0, 0, (1 - s) * 7f);
                img.sprite = PawSprite(true);
                // the stamp comes down big and tilted, lands with a squash, and puffs out stars and hearts
                yield return Ease.Tween(0.18f, t =>
                {
                    rt.localScale = Vector3.one * Mathf.Lerp(2.4f, 1.12f, t);
                    rt.localRotation = rest * Quaternion.Euler(0, 0, Mathf.Lerp(-28f, 0f, t));
                }, Ease.InCubic);
                _winGoal[s].alpha = 1f;
                GameAudio.I?.Star(s);
                Haptics.Medium();
                Vector2 at = _winCard.InverseTransformPoint(rt.position);
                UiFx.Burst(this, _winCard, new Vector2(rt.anchoredPosition.x - _winCard.rect.width * 0.5f, rt.anchoredPosition.y), 8, 54f, Pink, Palette.Hex("#FFC93C"), Color.white);
                yield return Ease.Tween(0.24f, t =>
                {
                    float sq = Mathf.Sin(t * Mathf.PI) * (1f - t) * 0.5f;
                    rt.localScale = new Vector3(1.12f + sq, 1.12f - sq * 0.8f, 1f);
                }, t => t);
                yield return new WaitForSecondsRealtime(0.1f);
            }
            _winCo = null;
        }
    }
}
