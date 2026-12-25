using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Two kinds of in-level help that never cover the quilt:
    //  - the level's tip (and other cat tips) sit in the HUD row, in place of the level's title card, for as long as
    //    they show; the title card comes back when the tip goes;
    //  - coach notes for the first level: a small paper note with a tail that points at one cat (and follows it on the
    //    screen) or at a HUD button, with a soft ring pulsing on what to tap. A tap on the note closes it.
    public sealed partial class GameUI
    {
        RectTransform _titleCard;
        bool _titleHiddenByTip;
        Coroutine _tipLaterCo;

        RectTransform _coach, _coachNote, _coachTail, _coachTailLine, _coachRing;
        TextMeshProUGUI _coachText;
        CatView _coachCat;
        RectTransform _coachTarget;
        float _coachUntil, _coachShownAt;
        Renderer[] _coachRenderers;

        const float TopTipW = 624f, TopTipH = 152f, CoachMaxW = 560f;

        // ------------------------------------------------------------------ the tip in the HUD row
        RectTransform BuildTopTip(out TextMeshProUGUI text, out Image avatar)
        {
            var root = UiKit.Rect("Tip", _hud);
            UiKit.Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-70, -22), new Vector2(TopTipW, TopTipH));
            UiKit.Card(root, "Bubble", Palette.UiPaper, out _, true);
            UiKit.Stretch((RectTransform)root.Find("Bubble"));
            // the talking cat in a round frame at the left of the note
            var ring = UiKit.Image(root, "Ring", UiKit.Line, UiKit.Circle);
            UiKit.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16, 0), new Vector2(112, 112));
            var bg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            UiKit.Stretch(bg.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            Stitches.Add(ring.transform, Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f), 999f, 10f, 0.6f);
            avatar = UiKit.Image(ring.transform, "Avatar", Color.white, null);
            UiKit.Stretch(avatar.rectTransform, 12, 12, 12, 12);
            avatar.preserveAspect = true;
            text = UiKit.Label(root, "Text", "", 34, UiKit.Line, false, TextAlignmentOptions.Left);
            text.font = UiKit.BodyBold;
            text.enableAutoSizing = true; text.fontSizeMin = 21; text.fontSizeMax = 34;
            UiKit.Stretch(text.rectTransform, 16 + 112 + 18, 14, 24, 14);
            return root;
        }

        // the level's tip waits a moment, so the level's title card is seen first
        void TipLater(string text, float delay)
        {
            if (_tipLaterCo != null) StopCoroutine(_tipLaterCo);
            _tipLaterCo = StartCoroutine(TipLaterCo(text, delay));
        }

        IEnumerator TipLaterCo(string text, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _tipLaterCo = null;
            if (_hud != null && _hud.gameObject.activeInHierarchy) ShowTip(text);
        }

        void HideTitleCardForTip(bool hide)
        {
            if (_titleCard == null) return;
            if (hide)
            {
                if (!_titleCard.gameObject.activeSelf) return;
                _titleCard.gameObject.SetActive(false);
                _titleHiddenByTip = true;
            }
            else if (_titleHiddenByTip)
            {
                _titleHiddenByTip = false;
                _titleCard.gameObject.SetActive(true);
                if (_hud != null && _hud.gameObject.activeInHierarchy) StartCoroutine(Pop(_titleCard, 0.35f, 0.6f));
            }
        }

        // progress arrived from the cloud (CloudSave): redraw the screens that show it
        public void OnProgressMerged()
        {
            if (_title != null && _title.gameObject.activeInHierarchy) RefreshTitle();
            if (_select != null && _select.gameObject.activeInHierarchy) RefreshSelect();
        }

        // ------------------------------------------------------------------ coach notes
        void BuildCoach()
        {
            _coach = UiKit.Rect("Coach", _hud);
            UiKit.Stretch(_coach);
            // the ring goes under the note and never takes a tap: the cat under it must still be tappable
            var ring = UiKit.Image(_coach, "Ring", Palette.WithAlpha(Palette.Hex("#FFF4C2"), 0.55f), UiKit.Circle);
            ring.type = Image.Type.Simple;      // a round dot at any size (the sliced sprite turns into a rounded square)
            ring.raycastTarget = false;
            _coachRing = ring.rectTransform;
            _coachRing.anchorMin = _coachRing.anchorMax = new Vector2(0.5f, 0.5f);
            _coachRing.sizeDelta = new Vector2(150, 150);

            _coachTailLine = UiKit.Image(_coach, "TailLine", UiKit.Line, UiKit.BubbleTail(true)).rectTransform;
            _coachNote = UiKit.Card(_coach, "Note", Palette.UiPaper, out _, true);
            _coachNote.anchorMin = _coachNote.anchorMax = new Vector2(0.5f, 0.5f);
            _coachTail = UiKit.Image(_coach, "Tail", Palette.UiPaper, UiKit.BubbleTail(false)).rectTransform;
            foreach (var t in new[] { _coachTailLine, _coachTail })
            {
                t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
                t.pivot = new Vector2(1f, 0.5f);
                t.sizeDelta = new Vector2(72, 72);
            }
            _coachText = UiKit.Label(_coachNote, "Text", "", 36, UiKit.Line, false);
            _coachText.font = UiKit.BodyBold;
            UiKit.Stretch(_coachText.rectTransform, 28, 18, 28, 18);
            var btn = _coachNote.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = _coachNote.Find("Outline").GetComponent<Image>();
            btn.onClick.AddListener(HideCoach);
            _coach.gameObject.SetActive(false);
        }

        // a note on one cat; it follows the cat until it is hidden (seconds <= 0: no time limit)
        public void CoachCat(CatView cat, string text, float seconds = 0f)
        {
            if (_coach == null || cat == null) return;
            _coachCat = cat; _coachTarget = null;
            _coachRenderers = cat.GetComponentsInChildren<Renderer>();
            OpenCoach(text, seconds);
        }

        // a note under a HUD button (by its name in the HUD, e.g. "Hint")
        public void CoachButton(string button, string text, float seconds = 7f)
        {
            if (_coach == null) return;
            var b = _hud.Find(button) as RectTransform;
            if (b == null) return;
            HideTip();
            _coachCat = null; _coachTarget = b; _coachRenderers = null;
            OpenCoach(text, seconds);
        }

        public bool CoachOn(CatView cat) => _coach != null && _coach.gameObject.activeSelf && cat != null && _coachCat == cat;
        public bool CoachShowing => _coach != null && _coach.gameObject.activeSelf;

        void OpenCoach(string text, float seconds)
        {
            _coachText.text = text;
            // the note hugs its text: up to CoachMaxW wide, as tall as the lines need
            Vector2 pref = _coachText.GetPreferredValues(text, CoachMaxW - 56f, 0f);
            var l = Loc.Current;
            bool plain = l == null || (!l.rtl && !l.shaped);
            float w = plain ? Mathf.Clamp(pref.x + 60f, 240f, CoachMaxW) : CoachMaxW;
            float h = Mathf.Max(100f, pref.y + 40f + (plain ? 0f : 24f));
            _coachNote.sizeDelta = new Vector2(w, h);
            _coachUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
            _coachShownAt = Time.unscaledTime;
            _coach.gameObject.SetActive(true);
            _coach.SetAsLastSibling();
            UpdateCoach();
            StartCoroutine(Pop(_coachNote, 0.35f, 0.6f));
            GameAudio.I?.Blip();
        }

        public void HideCoach()
        {
            if (_coach == null) return;
            _coach.gameObject.SetActive(false);
            _coachCat = null; _coachTarget = null; _coachRenderers = null;
        }

        // screen point -> local point in the coach layer
        Vector2 CoachLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_coach, screen, null, out var p);
            return p;
        }

        void UpdateCoach()
        {
            if (_coach == null || !_coach.gameObject.activeInHierarchy) return;
            if (Time.unscaledTime > _coachUntil) { HideCoach(); return; }
            Vector2 center, top, bottom;
            if (_coachCat != null)
            {
                var cam = GameController.I != null ? GameController.I.Cam : null;
                if (cam == null || _coachCat == null) { HideCoach(); return; }
                // the cat's box on screen (the camera looks down, so +z on the floor is up on the screen)
                Bounds b = new Bounds(_coachCat.Position, Vector3.one * 0.2f);
                bool any = false;
                if (_coachRenderers != null)
                    foreach (var r in _coachRenderers)
                    {
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                center = CoachLocal(cam.WorldToScreenPoint(b.center));
                top = CoachLocal(cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.max.z)));
                bottom = CoachLocal(cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.min.z)));
                _coachRing.sizeDelta = Vector2.one * Mathf.Clamp(Mathf.Abs(top.y - bottom.y) * 0.75f, 120f, 240f);
            }
            else if (_coachTarget != null)
            {
                var c = new Vector3[4];
                _coachTarget.GetWorldCorners(c);      // an overlay canvas: world corners are screen pixels
                Vector2 a = CoachLocal(c[0]), d = CoachLocal(c[2]);
                center = (a + d) * 0.5f; top = new Vector2(center.x, d.y); bottom = new Vector2(center.x, a.y);
                _coachRing.sizeDelta = Vector2.one * (d.x - a.x) * 1.15f;
            }
            else { HideCoach(); return; }

            Rect area = _coach.rect;
            Vector2 size = _coachNote.sizeDelta;
            const float tailH = 40f, gap = 6f;
            // above the target when it fits under the HUD row, else below it
            bool above = _coachTarget == null && top.y + gap + tailH + size.y < area.yMax - 200f;
            float ny = above ? top.y + gap + tailH + size.y * 0.5f : bottom.y - gap - tailH - size.y * 0.5f;
            float nx = Mathf.Clamp(center.x, area.xMin + size.x * 0.5f + 20f, area.xMax - size.x * 0.5f - 20f);
            _coachNote.anchoredPosition = new Vector2(nx, ny);
            float tx = Mathf.Clamp(center.x, nx - size.x * 0.5f + 46f, nx + size.x * 0.5f - 46f);
            float ty = above ? ny - size.y * 0.5f + 12f : ny + size.y * 0.5f - 12f;
            foreach (var t in new[] { _coachTailLine, _coachTail })
            {
                t.anchoredPosition = new Vector2(tx, ty);
                t.localRotation = Quaternion.Euler(0f, 0f, above ? 90f : -90f);   // the tail sprite points left
            }
            // a soft ring pulsing on what to tap
            float k = Mathf.Repeat((Time.unscaledTime - _coachShownAt) * 0.9f, 1f);
            _coachRing.anchoredPosition = center;
            _coachRing.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.15f, k);
            var img = _coachRing.GetComponent<Image>();
            var col = img.color; col.a = 0.6f * (1f - k) * (1f - k); img.color = col;
        }
    }
}
