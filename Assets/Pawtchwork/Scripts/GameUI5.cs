using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Two kinds of in-level help:
    //  - the level's tip (and what a cat wants) talks from the speech slot in the HUD row (GameUI17.cs);
    //  - coach notes for the first level: a small paper note with a tail that points at one cat (and follows it on the
    //    screen) or at a HUD button, with a soft ring pulsing on what to tap. A tap on the note closes it.
    public sealed partial class GameUI
    {
        RectTransform _titleCard;
        Coroutine _tipLaterCo;

        RectTransform _coach, _coachNote, _coachTail, _coachTailLine, _coachRing;
        TextMeshProUGUI _coachText;
        CatView _coachCat;
        RectTransform _coachTarget;
        float _coachUntil, _coachShownAt;
        Renderer[] _coachRenderers;

        const float CoachMaxW = 560f, CoachTail = 40f;

        // ------------------------------------------------------------------ the tip in the HUD row
        RectTransform BuildTopTip(string name, out TextMeshProUGUI text, out Image avatar)
        {
            var root = UiKit.Rect(name, _hud);
            UiKit.Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-70, -SlotTop - SlotRowH * 0.5f), new Vector2(598f, SlotRowH));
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
            UiKit.Stretch(text.rectTransform, SlotAvatar, SlotPadY, SlotPadR, SlotPadY);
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

        // a note beside a HUD button (by its name in the HUD, e.g. "Hint"), in the speech slot
        public void CoachButton(string button, string text, float seconds = 7f)
        {
            if (_coach == null) return;
            var b = _hud.Find(button) as RectTransform;
            if (b == null) return;
            HideTip();
            ClaimSlot(_coachNote);
            _coachCat = null; _coachTarget = b; _coachRenderers = null;
            OpenCoach(text, seconds);
        }

        public bool CoachOn(CatView cat) => _coach != null && _coach.gameObject.activeSelf && cat != null && _coachCat == cat;
        public bool CoachShowing => _coach != null && _coach.gameObject.activeSelf;

        void OpenCoach(string text, float seconds)
        {
            _coachText.text = text;
            // the note hugs its text: up to CoachMaxW wide, as tall as the lines need
            float maxW = CoachMaxW;
            if (_coachTarget != null) { SlotSpan(false, out float lo, out float hi); maxW = Mathf.Min(maxW, hi - lo - CoachTail); }
            Vector2 pref = _coachText.GetPreferredValues(text, maxW - 56f, 0f);
            var l = Loc.Current;
            bool plain = l == null || (!l.rtl && !l.shaped);
            float w = plain ? Mathf.Clamp(pref.x + 60f, 240f, maxW) : maxW;
            float h = Mathf.Max(100f, pref.y + 40f + (plain ? 0f : 24f));
            _coachNote.sizeDelta = new Vector2(w, h);
            _coachUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
            _coachShownAt = Time.unscaledTime;
            _coachPick = -1;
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
            Vector2 center, top, bottom, left = default;
            if (_coachCat != null)
            {
                var cam = GameController.I != null ? GameController.I.Cam : null;
                if (cam == null || _coachCat == null) { HideCoach(); return; }
                // the cat's box on screen (the camera looks down, so +z on the floor is up on the screen)
                Bounds b = CatBounds(_coachCat, _coachRenderers);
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
                center = (a + d) * 0.5f; top = new Vector2(center.x, d.y); bottom = new Vector2(center.x, a.y); left = new Vector2(a.x, center.y);
                _coachRing.sizeDelta = Vector2.one * (d.x - a.x) * 1.15f;
            }
            else { HideCoach(); return; }

            Rect area = _coach.rect;
            Vector2 size = _coachNote.sizeDelta;
            const float gap = 6f;
            Rect spot; Vector2 tail; float turn;
            if (_coachTarget != null)
            {
                // beside the button, on the title card's side, with the tail pointing sideways at it
                bool toRight = center.x > _titleCard.localPosition.x + _titleCard.rect.center.x;
                float half = Mathf.Abs(center.x - left.x);
                float x = toRight ? center.x - half - gap - CoachTail - size.x : center.x + half + gap + CoachTail;
                float y = Mathf.Min(center.y - size.y * 0.5f, area.yMax - SlotTop - size.y);
                spot = new Rect(x, y, size.x, size.y);
                tail = new Vector2(toRight ? spot.xMax - 12f : spot.xMin + 12f, Mathf.Clamp(center.y, spot.yMin + 46f, spot.yMax - 46f));
                turn = toRight ? 180f : 0f;     // the tail sprite points left
            }
            else
            {
                int pick = PickCoachSpot(GameController.I.Cam, center, top, bottom, size, area, gap + CoachTail);
                spot = CoachSpot(pick, center, top, bottom, size, area, gap + CoachTail, out bool above);
                tail = new Vector2(Mathf.Clamp(center.x, spot.xMin + 46f, spot.xMax - 46f), above ? spot.yMin + 12f : spot.yMax - 12f);
                turn = above ? 90f : -90f;
            }
            _coachNote.anchoredPosition = spot.center;
            foreach (var t in new[] { _coachTailLine, _coachTail })
            {
                t.anchoredPosition = tail;
                t.localRotation = Quaternion.Euler(0f, 0f, turn);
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
