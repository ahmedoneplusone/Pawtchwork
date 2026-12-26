using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The Helping Paws label under the level title: a little fabric patch sewn on at a tilt, with a round paw button
    // for every Helping Paw of the level. A spent paw leaves an empty, sunken button; it fills again when the paw is
    // taken back. Tapping the patch says what the paws are for.
    public partial class GameUI
    {
        const float PawBadgeH = 78f, PawTokenD = 54f, PawTokenGap = 9f, PawBadgePad = 22f, PawBadgeTilt = -3f;
        static readonly Color PawTokenOn = Palette.Hex("#FF9F1C");
        static readonly Color PawPatch = Palette.Hex("#3CC6B4");
        readonly List<RectTransform> _pawTokens = new List<RectTransform>();
        readonly List<bool> _pawTokenFull = new List<bool>();
        RectTransform _pawsRow;
        float _pawsLabelW;

        void BuildPawsBadge()
        {
            var root = UiKit.Rect("Paws", _hud);
            UiKit.Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-70, -180), new Vector2(400, PawBadgeH));
            root.localRotation = Quaternion.Euler(0f, 0f, PawBadgeTilt);
            var sh = UiKit.Image(root, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.3f), UiKit.Shadow);
            UiKit.Stretch(sh.rectTransform, -10, 4, -10, -18);
            var line = UiKit.Image(root, "Outline", UiKit.Line, UiKit.RoundSmall, true);
            UiKit.Stretch(line.rectTransform);
            var face = UiKit.Image(root, "Face", PawPatch, UiKit.RoundSmall, false, 22f / 16f);
            UiKit.Stretch(face.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var gl = UiKit.Image(root, "Gloss", Palette.WithAlpha(Color.white, 0.2f), UiKit.RoundSmall);
            UiKit.Stretch(gl.rectTransform, UiKit.Outline + 14f, UiKit.Outline + 4f, UiKit.Outline + 14f, PawBadgeH * 0.56f);
            Stitches.Add(root, Palette.WithAlpha(Color.white, 0.62f), 22f, UiKit.Outline + 6f, 0.8f);

            _pawsText = UiKit.Sticker(root, "Text", "Helping Hands", 36, TextAlignmentOptions.Left);
            _pawsText.textWrappingMode = TextWrappingModes.NoWrap;
            _pawsText.enableAutoSizing = true; _pawsText.fontSizeMin = 20; _pawsText.fontSizeMax = 36;
            UiKit.Place(_pawsText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(PawBadgePad, 1f), new Vector2(300, PawBadgeH - 12f));

            _pawsRow = UiKit.Rect("Tokens", root);
            UiKit.Place(_pawsRow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PawBadgePad + 8f, 0f), new Vector2(PawTokenD, PawTokenD));

            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = line;
            btn.onClick.AddListener(() =>
            {
                GameAudio.I?.Click();
                StartCoroutine(UiFx.Swing(root, PawBadgeTilt, 7f, 0.8f));
                ShowTip(Loc.T("Helping Hands tidy a mess or unfold the blanket, one hand each. Tap a tidied spot or a fold tab to get it back."));
            });
            _pawsChip = root;
        }

        // the label without its number: "Helping Hands: {0}" ends in the count in every language
        static string PawsLabel()
        {
            string f = Loc.T("Helping Hands: {0}");
            int i = f.IndexOf("{0}", System.StringComparison.Ordinal);
            if (i >= 0) f = f.Remove(i, 3);
            return f.Trim().TrimEnd(':', '：').Trim();
        }

        public void SetPaws(int left, int total)
        {
            _pawsChip.gameObject.SetActive(total > 0);
            if (total <= 0) return;
            int shown = Mathf.Min(total, 6);
            string label = PawsLabel();
            if (_pawsText.text != label || _pawTokens.Count != shown)
            {
                _pawsText.text = label;
                _pawsLabelW = Mathf.Ceil(_pawsText.GetPreferredValues(label).x);
            }
            while (_pawTokens.Count < shown) { _pawTokens.Add(MakePawToken(_pawsRow, _pawTokens.Count)); _pawTokenFull.Add(true); }
            while (_pawTokens.Count > shown)
            {
                int k = _pawTokens.Count - 1;
                Destroy(_pawTokens[k].gameObject);
                _pawTokens.RemoveAt(k); _pawTokenFull.RemoveAt(k);
            }
            float rowW = shown * PawTokenD + (shown - 1) * PawTokenGap;
            _pawsRow.sizeDelta = new Vector2(rowW, PawTokenD);
            for (int k = 0; k < shown; k++)
                UiKit.Place(_pawTokens[k], new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(PawTokenD * 0.5f + k * (PawTokenD + PawTokenGap), 0f), new Vector2(PawTokenD, PawTokenD));
            _pawsLabelW = Mathf.Min(_pawsLabelW, 340f);     // a long language: the label shrinks
            float w = PawBadgePad + _pawsLabelW + 18f + rowW + PawBadgePad - 8f;
            w = Mathf.Max(w, 260f);
            _pawsChip.sizeDelta = new Vector2(w, PawBadgeH);
            // a wide badge grows away from the cat faces, never under them
            float px = w > 460f ? 1f - 230f / w : 0.5f;
            _pawsChip.pivot = new Vector2(_handedNow ? 1f - px : px, 1f);
            _pawsText.rectTransform.sizeDelta = new Vector2(_pawsLabelW + 4f, PawBadgeH - 12f);

            // full buttons first, empty ones after; a button that changes pops, and a spent paw puffs away
            bool animate = _pawsChip.gameObject.activeInHierarchy;
            for (int k = 0; k < shown; k++)
            {
                bool full = k < left;
                if (_pawTokenFull[k] != full && animate)
                {
                    StartCoroutine(Pop(_pawTokens[k], 0.35f, full ? 1.5f : 0.55f));
                    if (!full) UiFx.Burst(this, _pawsRow, _pawTokens[k].anchoredPosition, 6, 22f, PawTokenOn, Color.white);
                    StartCoroutine(UiFx.Swing(_pawsChip, PawBadgeTilt, 6f, 0.7f));
                }
                _pawTokenFull[k] = full;
                PaintPawToken(_pawTokens[k], full);
            }
        }

        // a round sewing button with a paw on it
        static RectTransform MakePawToken(RectTransform row, int k)
        {
            var tok = UiKit.Rect("Paw" + k, row);
            var ring = UiKit.Image(tok, "Ring", UiKit.Line, UiKit.Circle);
            UiKit.Stretch(ring.rectTransform);
            var face = UiKit.Image(tok, "Face", PawTokenOn, UiKit.Circle);
            UiKit.Stretch(face.rectTransform, UiKit.Outline - 1f, UiKit.Outline - 1f, UiKit.Outline - 1f, UiKit.Outline - 1f);
            var gl = UiKit.Image(tok, "Gloss", Palette.WithAlpha(Color.white, 0.32f), UiKit.Circle);
            UiKit.Place(gl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(PawTokenD * 0.52f, PawTokenD * 0.26f));
            var seam = Stitches.Add(tok, Palette.WithAlpha(Color.white, 0.7f), 999f, 9f, 0.5f);
            seam.name = "Seam";
            var ic = UiKit.Image(tok, "Icon", Color.white, UiKit.Icon("hand"));
            UiKit.Stretch(ic.rectTransform, 13f, 12f, 13f, 14f);
            ic.preserveAspect = true;
            return tok;
        }

        static void PaintPawToken(RectTransform tok, bool full)
        {
            tok.Find("Ring").GetComponent<Image>().color = full ? UiKit.Line : Palette.WithAlpha(UiKit.Line, 0.5f);
            tok.Find("Face").GetComponent<Image>().color = full ? PawTokenOn : UiKit.Shade(PawPatch, -0.3f);
            tok.Find("Gloss").gameObject.SetActive(full);
            tok.Find("Seam").gameObject.SetActive(full);
            tok.Find("Icon").GetComponent<Image>().color = full ? Color.white : Palette.WithAlpha(UiKit.Line, 0.32f);
        }

        public void PulsePaws()
        {
            if (_pawsChip.gameObject.activeSelf) StartCoroutine(UiFx.Swing(_pawsChip, PawBadgeTilt, 8f, 0.8f));
        }
    }
}
