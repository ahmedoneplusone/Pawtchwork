using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The speech slot: everything the game says during a level (the level's tip, what a cat wants, "that doesn't fit"
    // notes, the note about the bulb) shows in one place, where the title card sits between the pause button and the
    // bulb. It never lies on a button, the cat faces, the mat or the waiting cats.
    //  - a short text is one row high and takes the title card's place;
    //  - a long one reaches down over the Helping Paws badge (or the studio's "Change scene") too.
    // What it covers fades out while somebody talks and comes back after. The slot is measured from the buttons
    // themselves, so it follows left-handed mode, wide screens and any number of cat faces.
    public sealed partial class GameUI
    {
        const float SlotTop = 24f, SlotRowH = 144f, SlotTallH = 230f, SlotGap = 20f, SlotMaxW = 720f;
        const float SlotAvatar = 16f + 112f + 18f, SlotPadR = 24f, SlotPadY = 14f;

        CanvasGroup _titleGroup, _pawsGroup, _sceneGroup;
        bool _slotBusy, _slotTall;          // what is hidden now
        bool _toastInSlot;
        string _tipAgain;                   // a tip that a short note interrupted: it is shown once more after the note

        // the free width between the buttons, in the HUD's own space; tall: clear of the row of cat faces as well
        void SlotSpan(bool tall, out float lo, out float hi)
        {
            Rect hud = _hud.rect;
            float mid = _titleCard.localPosition.x + _titleCard.rect.center.x;
            lo = hud.xMin + 28f; hi = hud.xMax - 28f;
            foreach (var n in new[] { "Menu", "Hint", "Undo", "Redo", "Photo" })
                if (_hud.Find(n) is RectTransform b && b.gameObject.activeSelf)
                    SlotAvoid(b.localPosition.x + b.rect.xMin, b.localPosition.x + b.rect.xMax, mid, ref lo, ref hi);
            if (tall && _strip != null)
                foreach (var f in _stripFaces)
                    if (f.root != null)
                    {
                        float x = _strip.localPosition.x + f.root.localPosition.x;
                        SlotAvoid(x + f.root.rect.xMin, x + f.root.rect.xMax, mid, ref lo, ref hi);
                    }
            // on a wide screen the slot stays round the title card
            if (hi - lo > SlotMaxW)
            {
                float c = Mathf.Clamp(mid, lo + SlotMaxW * 0.5f, hi - SlotMaxW * 0.5f);
                lo = c - SlotMaxW * 0.5f; hi = c + SlotMaxW * 0.5f;
            }
        }

        static void SlotAvoid(float a, float b, float mid, ref float lo, ref float hi)
        {
            if ((a + b) * 0.5f < mid) lo = Mathf.Max(lo, b + SlotGap);
            else hi = Mathf.Min(hi, a - SlotGap);
        }

        // how tall the words are at their full size in this width
        static float WordsHeight(TextMeshProUGUI label, string text, float width)
        {
            float size = label.fontSize;
            label.enableAutoSizing = false;
            label.fontSize = label.fontSizeMax;
            float h = label.GetPreferredValues(text, width, 0f).y;
            label.fontSize = size;
            label.enableAutoSizing = true;
            return h;
        }

        // puts a card in the slot, as big as its words need
        void FitSlot(RectTransform card, TextMeshProUGUI label, string text, float insetX, float insetY)
        {
            SlotSpan(false, out float lo, out float hi);
            float h = SlotRowH;
            var l = Loc.Current;
            bool plain = l == null || (!l.rtl && !l.shaped);
            bool fits;
            if (plain) fits = WordsHeight(label, text, hi - lo - insetX) <= SlotRowH - insetY;
            else fits = text.Length * 700f <= (hi - lo - insetX) * (SlotRowH - insetY);     // system-font scripts: a guess by area
            if (!fits)
            {
                SlotSpan(true, out float lo2, out float hi2);
                // the taller card can be narrower (many cat faces): only worth it when it holds more
                if ((hi2 - lo2 - insetX) * (SlotTallH - insetY) > (hi - lo - insetX) * (SlotRowH - insetY))
                {
                    lo = lo2; hi = hi2; h = SlotTallH;
                    if (plain) h = Mathf.Clamp(WordsHeight(label, text, hi - lo - insetX) + insetY + 6f, SlotRowH, SlotTallH);
                }
            }
            PlaceInSlot(card, lo, hi, h);
        }

        void PlaceInSlot(RectTransform card, float lo, float hi, float h)
        {
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(hi - lo, h);
            card.anchoredPosition = new Vector2((lo + hi) * 0.5f - _hud.rect.center.x, -SlotTop - h * 0.5f);
        }

        // one voice at a time
        void ClaimSlot(RectTransform who)
        {
            if (who != _tipCard && _tipCard != null)
            {
                if (_tipCo != null) { StopCoroutine(_tipCo); _tipCo = null; }
                _tipTyping = false;
                _tipCard.gameObject.SetActive(false);
            }
            if (who != _wishCard && _wishCard != null)
            {
                if (_cardCo != null) { StopCoroutine(_cardCo); _cardCo = null; }
                _wishCard.gameObject.SetActive(false);
            }
            if (who != _toast && _toastInSlot)
            {
                if (_toastCo != null) { StopCoroutine(_toastCo); _toastCo = null; }
                _toastInSlot = false;
                _toast.gameObject.SetActive(false);
            }
            if (who != _coachNote && _coachTarget != null) HideCoach();
        }

        static bool SlotShows(RectTransform rt, ref float depth)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            depth = Mathf.Max(depth, rt.sizeDelta.y);
            return true;
        }

        // every frame: the title card, the paws badge and the studio's chip make room and come back
        void UpdateSlot()
        {
            if (_hud == null || !_hud.gameObject.activeInHierarchy || _titleCard == null) return;
            float depth = 0f;
            bool busy = SlotShows(_tipCard, ref depth);
            busy |= SlotShows(_wishCard, ref depth);
            if (_toastInSlot) busy |= SlotShows(_toast, ref depth);
            if (_coachTarget != null) busy |= SlotShows(_coachNote, ref depth);
            bool tall = busy && depth > SlotRowH + 1f;
            if (busy == _slotBusy && tall == _slotTall) return;
            bool titleBack = _slotBusy && !busy;
            _slotBusy = busy; _slotTall = tall;
            ShowGroup(ref _titleGroup, _titleCard, !busy);
            ShowGroup(ref _pawsGroup, _pawsChip, !tall);
            if (_sceneChip != null) ShowGroup(ref _sceneGroup, RT(_sceneChip), !tall);
            if (titleBack) StartCoroutine(Pop(_titleCard, 0.35f, 0.6f));
        }

        // a new level: nobody talks, everything is in its place
        void ResetSlot()
        {
            ClaimSlot(null);
            _tipAgain = null;
            _slotBusy = _slotTall = false;
            ShowGroup(ref _titleGroup, _titleCard, true);
            ShowGroup(ref _pawsGroup, _pawsChip, true);
            if (_sceneChip != null) ShowGroup(ref _sceneGroup, RT(_sceneChip), true);
            _titleCard.localScale = Vector3.one;
        }

        static void ShowGroup(ref CanvasGroup g, RectTransform rt, bool on)
        {
            if (rt == null) return;
            if (g == null) { g = rt.GetComponent<CanvasGroup>(); if (g == null) g = rt.gameObject.AddComponent<CanvasGroup>(); }
            g.alpha = on ? 1f : 0f;
            g.blocksRaycasts = g.interactable = on;
        }

        // ------------------------------------------------------------------ short notes (toasts)
        // in a level they talk from the slot; on the menus and over a panel they stay at the bottom of the screen
        void PlaceToast(string text, bool bottom)
        {
            bool slot = !bottom && _hud.gameObject.activeInHierarchy;
            if (slot)
            {
                bool tip = _tipCard.gameObject.activeSelf;
                string words = tip ? _tipText.text : null;
                ClaimSlot(_toast);
                if (tip) _tipAgain = words;
                FitSlot(_toast, _toastText, text, 88f, 24f);
            }
            else UiKit.Place(_toast, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(920, 116));
            _toastInSlot = slot;
        }

        void AfterToast()
        {
            bool was = _toastInSlot;
            _toastInSlot = false;
            string again = _tipAgain;
            _tipAgain = null;
            if (was && again != null && _hud.gameObject.activeInHierarchy && !_wishCard.gameObject.activeSelf) ShowTip(again);
        }

        // ------------------------------------------------------------------ where a coach note fits
        float _coachPickAt;
        int _coachPick = -1;

        // the box of a cat (or the mat) in the coach layer
        Rect CoachBox(Camera cam, Bounds b)
        {
            Vector2 min = new Vector2(1e6f, 1e6f), max = -min;
            for (int i = 0; i < 8; i++)
            {
                var p = CoachLocal(cam.WorldToScreenPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        // spots for the note: above or below its cat, centred or pushed to either side
        static Rect CoachSpot(int k, Vector2 center, Vector2 top, Vector2 bottom, Vector2 size, Rect area, float reach, out bool above)
        {
            above = k < 3;
            int side = k % 3;       // 0 centred, 1 to the left, 2 to the right
            float x = center.x + (side == 0 ? 0f : side == 1 ? -1f : 1f) * (size.x * 0.5f - 60f);
            x = Mathf.Clamp(x, area.xMin + size.x * 0.5f + 20f, area.xMax - size.x * 0.5f - 20f);
            float y = above ? top.y + reach + size.y * 0.5f : bottom.y - reach - size.y * 0.5f;
            return new Rect(x - size.x * 0.5f, y - size.y * 0.5f, size.x, size.y);
        }

        // the spot that covers the least: never the HUD or the screen's edge, other cats if it can be helped, then the mat
        int PickCoachSpot(Camera cam, Vector2 center, Vector2 top, Vector2 bottom, Vector2 size, Rect area, float reach)
        {
            if (_coachPick >= 0 && Time.unscaledTime < _coachPickAt) return _coachPick;
            _coachPickAt = Time.unscaledTime + 0.4f;
            var gc = GameController.I;
            var cats = gc.Cats;
            var boxes = new Rect[cats.Count];
            for (int i = 0; i < cats.Count; i++)
            {
                if (cats[i] == null || cats[i] == _coachCat) continue;
                boxes[i] = CoachBox(cam, CatBounds(cats[i], null));
            }
            Rect mat = CoachBox(cam, gc.MatBounds);
            var hudRow = new Rect(area.xMin, area.yMax - HudDepth, area.width, HudDepth + 400f);
            int best = 0; float bestCost = float.MaxValue;
            for (int k = 0; k < 6; k++)
            {
                Rect r = CoachSpot(k, center, top, bottom, size, area, reach, out _);
                float cost = Overlap(r, hudRow) * 20f + Overlap(r, mat);
                float below = area.yMin + 8f - r.yMin;
                if (below > 0f) cost += below * size.x * 20f;
                foreach (var b in boxes) cost += Overlap(r, b) * 3f;
                if (k % 3 != 0) cost += 1500f;                              // centred when it makes no difference
                if (k == _coachPick) cost = cost * 0.8f - 2000f;            // and no hopping about
                if (cost < bestCost) { bestCost = cost; best = k; }
            }
            return _coachPick = best;
        }

        static Bounds CatBounds(CatView cat, Renderer[] rends)
        {
            Bounds b = new Bounds(cat.Position, Vector3.one * 0.2f);
            bool any = false;
            foreach (var r in rends ?? cat.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
