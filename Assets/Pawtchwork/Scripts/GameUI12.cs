using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The Memory Box (from the Cat Album) and the keepsakes of a win (Memories.cs):
    //  - Gifts: twenty slots. A found gift shows itself, its name and a little face of the cat that gave it; one not
    //    found yet is a shadow with the level it waits in. A tap says who gave it and where.
    //  - Letters: an envelope from every cat. Three hearts of friendship open it (a red dot until read, and those
    //    come first); a tap opens
    //    the letter on lined paper, signed with the cat's face.
    //  - On a win: the gift flies from the cat that left it to a sticker above the result card ("A gift from Mochi!"),
    //    and a new letter gets its own sticker; tapping one opens the box or the letter. A dot on the album button and
    //    on the Memory Box button says something new is waiting.
    public sealed partial class GameUI
    {
        RectTransform _memories, _memContent, _letter, _keep;
        ScrollRect _memScroll;
        TextMeshProUGUI _memInfo, _giftCount, _letterCount, _letterBody, _letterTitle;
        RawImage _letterFace;
        GameObject _albumDot, _memDot;

        sealed class GiftSlot { public int g; public Image icon; public RawImage giver; public GameObject giverGo, dot; public TextMeshProUGUI name; public RectTransform root; }
        sealed class LetterSlot { public int coat; public Image env; public RawImage face; public GameObject dot, hearts; public TextMeshProUGUI name; public RectTransform root; }
        readonly List<GiftSlot> _giftSlots = new List<GiftSlot>();
        readonly List<LetterSlot> _letterSlots = new List<LetterSlot>();

        // ------------------------------------------------------------------ the box
        public void ShowMemories(bool show)
        {
            if (_memories == null) BuildMemories();
            if (show) _memories.SetAsLastSibling();
            AnimateModal(_memories, show);
            if (!show) { RefreshNewDots(); return; }
            RefreshMemories();
            OrderMemories();
            if (_memScroll != null) _memScroll.verticalNormalizedPosition = 1f;
        }

        // letters waiting to be read come first, above the gifts, so nobody has to go looking for them
        void OrderMemories()
        {
            var naps = Memories.Naps(out _);
            int unread = 0, open = 0;
            foreach (var s in _letterSlots)
            {
                if (!Memories.LetterOpen(s.coat, naps)) continue;
                if (SaveData.Letter(s.coat) < 2) s.root.SetSiblingIndex(unread++);
            }
            open = unread;
            foreach (var s in _letterSlots)
                if (Memories.LetterOpen(s.coat, naps) && SaveData.Letter(s.coat) >= 2) s.root.SetSiblingIndex(open++);
            var row = _letterCount.transform.parent;
            var grid = _letterSlots[0].root.parent;
            if (unread > 0) { row.SetSiblingIndex(0); grid.SetSiblingIndex(1); }
            else { row.SetAsLastSibling(); grid.SetAsLastSibling(); }
        }

        void BuildMemories()
        {
            var card = Modal("Memories", "Memory Box", Palette.Hex("#E9A15E"), 1580, out _memories);
            var view = UiKit.Rect("Scroll", card);
            UiKit.Stretch(view, 28, 104, 28, 236);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            _memScroll = view.gameObject.AddComponent<ScrollRect>();
            _memScroll.horizontal = false; _memScroll.vertical = true;
            _memScroll.movementType = ScrollRect.MovementType.Elastic;
            _memScroll.scrollSensitivity = 30f;
            _memContent = UiKit.Rect("Content", view);
            _memContent.anchorMin = new Vector2(0f, 1f); _memContent.anchorMax = new Vector2(1f, 1f);
            _memContent.pivot = new Vector2(0.5f, 1f);
            _memContent.offsetMin = Vector2.zero; _memContent.offsetMax = Vector2.zero;
            _memScroll.content = _memContent;
            var vl = _memContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 16; vl.padding = new RectOffset(0, 0, 10, 26);
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            var fit = _memContent.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _giftCount = SectionHeader(_memContent, "Gifts", "box");
            var gifts = MemGrid("GiftGrid", new Vector2(180, 226), 4);
            for (int g = 0; g < Memories.Gifts.Length; g++) BuildGiftSlot(gifts, g);
            _letterCount = SectionHeader(_memContent, "Letters", "envelope");
            var letters = MemGrid("LetterGrid", new Vector2(246, 236), 3);
            for (int c = 0; c < Memories.Letters.Length && c < Cast.All.Length; c++) BuildLetterSlot(letters, c);

            // what a tap on a gift says
            _memInfo = UiKit.Label(card, "Info", "", 34, UiKit.Line, false);
            _memInfo.font = UiKit.BodyBold;
            _memInfo.enableAutoSizing = true; _memInfo.fontSizeMin = 22; _memInfo.fontSizeMax = 34;
            UiKit.Place(_memInfo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 162), new Vector2(760, 64));

            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(360, 104));
            close.onClick.AddListener(() => { ShowMemories(false); if (_title.gameObject.activeSelf) ShowAlbum(true); });
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        TextMeshProUGUI SectionHeader(RectTransform parent, string title, string icon)
        {
            var row = UiKit.Rect(title + "Header", parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;
            var ic = UiKit.Image(row, "Icon", icon == "box" ? Palette.Hex("#E9A15E") : Color.white, UiKit.Icon(icon));
            ic.preserveAspect = true;
            UiKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8, 0), new Vector2(64, 64));
            var t = UiKit.Title(row, "Title", title, 50, null, TextAlignmentOptions.Left);
            UiKit.Stretch(t.rectTransform, 86, 0, 200, 0);
            var count = UiKit.Label(row, "Count", "", 40, UiKit.Line, true, TextAlignmentOptions.Right);
            UiKit.Stretch(count.rectTransform, 500, 0, 12, 0);
            return count;
        }

        RectTransform MemGrid(string name, Vector2 cell, int cols)
        {
            var grid = UiKit.Rect(name, _memContent);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = cell;
            gl.spacing = new Vector2(14, 14);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = cols;
            return grid;
        }

        void BuildGiftSlot(RectTransform grid, int g)
        {
            var cell = UiKit.Rect("Gift" + g, grid);
            var bg = UiKit.Card(cell, "Card", Palette.UiPaper, out var face, true, false);
            UiKit.Stretch(bg);
            var disc = UiKit.Image(cell, "Disc", Palette.Hex("#FFE9D2"), UiKit.Circle);
            disc.type = Image.Type.Simple;
            UiKit.Place(disc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -78), new Vector2(128, 128));
            var icon = UiKit.Image(cell, "Icon", Color.white, UiKit.Icon("gift" + g));
            icon.preserveAspect = true;
            UiKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -78), new Vector2(124, 124));
            // who gave it: a little face in the corner
            var ring = UiKit.Image(cell, "Giver", UiKit.Line, UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30, -30), new Vector2(56, 56));
            var rbg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, 3, 3, 3, 3);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.layer = 5;
            fgo.transform.SetParent(ring.transform, false);
            var giver = fgo.AddComponent<RawImage>();
            UiKit.Stretch(giver.rectTransform, 3, 3, 3, 3);
            giver.texture = TexGen.CatFace(Memories.Gifts[g].giver);
            giver.raycastTarget = false;
            var name = UiKit.Label(cell, "Name", "", 26, UiKit.Line, true);
            name.enableAutoSizing = true; name.fontSizeMin = 15; name.fontSizeMax = 26;
            UiKit.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(160, 60));
            var dot = NewDot(cell, new Vector2(24, -24));
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = face;
            btn.onClick.AddListener(() => TapGift(g));
            _giftSlots.Add(new GiftSlot { g = g, icon = icon, giver = giver, giverGo = ring.gameObject, dot = dot, name = name, root = cell });
        }

        void BuildLetterSlot(RectTransform grid, int coat)
        {
            var cell = UiKit.Rect("Letter" + coat, grid);
            var bg = UiKit.Card(cell, "Card", ChapterFace(1 + coat % 4), out var face, true, false);
            UiKit.Stretch(bg);
            var env = UiKit.Image(cell, "Envelope", Color.white, UiKit.Icon("envelope"));
            env.preserveAspect = true;
            UiKit.Place(env.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -88), new Vector2(190, 160));
            // the cat's face as a stamp in the corner of the envelope
            var ring = UiKit.Image(env.transform, "Stamp", UiKit.Line, UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-28, -34), new Vector2(66, 66));
            var rbg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, 3, 3, 3, 3);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.layer = 5;
            fgo.transform.SetParent(ring.transform, false);
            var catFace = fgo.AddComponent<RawImage>();
            UiKit.Stretch(catFace.rectTransform, 3, 3, 3, 3);
            catFace.texture = TexGen.CatFace(coat);
            catFace.raycastTarget = false;
            // still sealed: three hearts of friendship open it
            var hearts = UiKit.Rect("Hearts", cell);
            UiKit.Place(hearts, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(150, 50));
            var hb = UiKit.Image(hearts, "Band", Palette.WithAlpha(Color.white, 0.92f), UiKit.Pill);
            UiKit.Stretch(hb.rectTransform);
            for (int h = 0; h < Memories.LetterHearts; h++)
            {
                var hi = UiKit.Image(hearts, "Heart" + h, Palette.Heart, UiKit.Icon("heart"));
                UiKit.Place(hi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((h - 1) * 40f, 0f), new Vector2(34, 34));
            }
            var name = UiKit.Title(cell, "Name", Cast.All[coat].name, 36);
            UiKit.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(226, 52));
            var dot = NewDot(cell, new Vector2(26, -26));
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = face;
            btn.onClick.AddListener(() => TapLetter(coat));
            _letterSlots.Add(new LetterSlot { coat = coat, env = env, face = catFace, dot = dot, hearts = hearts.gameObject, name = name, root = cell });
        }

        // a little red "new" dot
        static GameObject NewDot(Transform parent, Vector2 at, float size = 30f)
        {
            var d = UiKit.Image(parent, "New", Color.white, UiKit.Circle);
            d.type = Image.Type.Simple;
            UiKit.Place(d.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            var inner = UiKit.Image(d.transform, "Red", Palette.Hex("#F0505E"), UiKit.Circle);
            inner.type = Image.Type.Simple;
            UiKit.Stretch(inner.rectTransform, 4, 4, 4, 4);
            d.gameObject.SetActive(false);
            return d.gameObject;
        }

        void RefreshMemories()
        {
            _memInfo.text = Loc.T("Finish levels to find gifts. Pet your cats and they will write you letters.");
            int found = 0;
            foreach (var s in _giftSlots)
            {
                bool f = Memories.Found(s.g);
                if (f) found++;
                s.icon.color = f ? Color.white : new Color(0.35f, 0.23f, 0.2f, 0.22f);
                s.giverGo.SetActive(f);
                s.name.text = f ? Loc.T(Memories.Gifts[s.g].name) : Memories.GiftLevelId(s.g);
                s.dot.SetActive(f && !SaveData.GiftSeen(s.g));
            }
            _giftCount.text = found + " / " + Memories.Gifts.Length;
            var naps = Memories.Naps(out var met);
            int open = 0;
            foreach (var s in _letterSlots)
            {
                bool o = Memories.LetterOpen(s.coat, naps);
                if (o) open++;
                s.env.color = o ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                s.face.color = o || met[s.coat] ? Color.white : new Color(0.24f, 0.19f, 0.32f, 0.9f);
                s.hearts.SetActive(!o);
                s.name.text = o || met[s.coat] ? Cast.All[s.coat].name : "?";
                s.dot.SetActive(o && SaveData.Letter(s.coat) < 2);
            }
            _letterCount.text = open + " / " + _letterSlots.Count;
            // everything found has now been shown (the dots stay until the box is closed)
            for (int g = 0; g < Memories.Gifts.Length; g++) if (Memories.Found(g)) SaveData.MarkGiftSeen(g);
            for (int c = 0; c < Memories.Letters.Length; c++) if (Memories.LetterOpen(c, naps)) SaveData.MarkLetterNoticed(c);
        }

        void TapGift(int g)
        {
            var slot = _giftSlots.Find(s => s.g == g);
            if (!Memories.Found(g))
            {
                GameAudio.I?.Bonk();
                _memInfo.text = Loc.F("Waiting for you in level {0}", Memories.GiftLevelId(g));
                return;
            }
            var gift = Memories.Gifts[g];
            GameAudio.I?.Trill(1f + ((gift.giver * 37 + 11) % 9 - 4) * 0.028f);
            Haptics.Light();
            if (slot != null) { slot.dot.SetActive(false); StartCoroutine(Pop(slot.icon.rectTransform, 0.45f, 0.6f)); }
            _memInfo.text = Loc.F("{0}, from {1} (level {2})", Loc.T(gift.name), Cast.All[gift.giver].name, Memories.GiftLevelId(g));
        }

        void TapLetter(int coat)
        {
            var naps = Memories.Naps(out _);
            if (!Memories.LetterOpen(coat, naps))
            {
                GameAudio.I?.Bonk();
                _memInfo.text = Loc.F("Three hearts with {0} open this letter", Cast.All[coat].name);
                return;
            }
            ShowLetter(coat);
        }

        // ------------------------------------------------------------------ a letter
        public void ShowLetter(int coat)
        {
            if (_letter == null) BuildLetter();
            _letter.SetAsLastSibling();
            SaveData.SetLetter(coat, 2);
            _letterTitle.text = Cast.All[coat].name;
            _letterBody.text = Loc.T(Memories.Greeting) + "\n\n" + Loc.T(Memories.Letters[coat]) + "\n\n" + "— " + Cast.All[coat].name;
            _letterFace.texture = TexGen.CatFace(coat);
            AnimateModal(_letter, true);
            GameAudio.I?.Unfold();
            var slot = _letterSlots.Find(s => s.coat == coat);
            if (slot != null) slot.dot.SetActive(false);
            RefreshNewDots();
        }

        void BuildLetter()
        {
            var card = Modal("Letter", "Letter", Palette.Hex("#F27BA0"), 1180, out _letter);
            _letterTitle = card.Find("Ribbon/Text").GetComponent<TextMeshProUGUI>();
            // lined paper
            var paper = UiKit.Image(card, "Paper", Palette.Hex("#FFFDF7"), UiKit.Round, false, 40f / 30f);
            UiKit.Stretch(paper.rectTransform, 48, 110, 48, 200);
            for (int i = 0; i < 11; i++)
            {
                var ln = UiKit.Image(paper.transform, "Line" + i, Palette.WithAlpha(Palette.Hex("#9CC0EA"), 0.5f));
                ln.rectTransform.anchorMin = new Vector2(0f, 1f); ln.rectTransform.anchorMax = new Vector2(1f, 1f);
                ln.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                ln.rectTransform.offsetMin = new Vector2(30, 0); ln.rectTransform.offsetMax = new Vector2(-30, 0);
                ln.rectTransform.sizeDelta = new Vector2(-60, 3);
                ln.rectTransform.anchoredPosition = new Vector2(0, -112 - i * 68);
            }
            var margin = UiKit.Image(paper.transform, "Margin", Palette.WithAlpha(Palette.Hex("#F27BA0"), 0.45f));
            margin.rectTransform.anchorMin = new Vector2(0f, 0f); margin.rectTransform.anchorMax = new Vector2(0f, 1f);
            margin.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            margin.rectTransform.sizeDelta = new Vector2(3, -40);
            margin.rectTransform.anchoredPosition = new Vector2(84, 0);
            _letterBody = UiKit.Label(paper.transform, "Text", "", 44, UiKit.Line, false, TextAlignmentOptions.TopLeft);
            _letterBody.font = UiKit.BodyBold;
            _letterBody.lineSpacing = 18f;
            _letterBody.enableAutoSizing = true; _letterBody.fontSizeMin = 26; _letterBody.fontSizeMax = 44;
            UiKit.Stretch(_letterBody.rectTransform, 110, 56, 50, 170);
            // signed with a face, and a paw print for a stamp
            var ring = UiKit.Image(paper.transform, "Sign", UiKit.Line, UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-110, 100), new Vector2(150, 150));
            var rbg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.layer = 5;
            fgo.transform.SetParent(ring.transform, false);
            _letterFace = fgo.AddComponent<RawImage>();
            UiKit.Stretch(_letterFace.rectTransform, 8, 8, 8, 8);
            _letterFace.raycastTarget = false;
            var paw = UiKit.Image(paper.transform, "Paw", Palette.WithAlpha(Palette.Hex("#F27BA0"), 0.55f), UiKit.Icon("paw"));
            UiKit.Place(paw.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-236, 74), new Vector2(84, 84));
            paw.rectTransform.localRotation = Quaternion.Euler(0, 0, 16f);

            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(360, 104));
            close.onClick.AddListener(() => { AnimateModal(_letter, false); if (_memories != null && _memories.gameObject.activeSelf) RefreshMemories(); });
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        // ------------------------------------------------------------------ "something new" dots
        void RefreshNewDots()
        {
            bool any = Memories.AnyNew();
            if (_albumDot != null) _albumDot.SetActive(any);
            if (_memDot != null) _memDot.SetActive(any);
        }

        // ------------------------------------------------------------------ keepsakes of a win
        // gift: Memories.Gifts index or -1; letter: the cat whose new letter to announce or -1; from: the giver on the screen
        public void ShowKeepsakes(int gift, int letter, Vector2 fromScreen)
        {
            if (_keep != null) { Destroy(_keep.gameObject); _keep = null; }
            if (gift < 0 && letter < 0) return;
            _keep = UiKit.Rect("Keepsakes", _win);
            UiKit.Stretch(_keep);
            StartCoroutine(KeepsakeRoutine(gift, letter, fromScreen));
        }

        IEnumerator KeepsakeRoutine(int gift, int letter, Vector2 fromScreen)
        {
            var root = _keep;
            yield return new WaitForSecondsRealtime(1.5f);
            if (root == null) yield break;
            float y = 884f;     // above the result card and its ribbon
            if (gift >= 0)
            {
                var g = Memories.Gifts[gift];
                var sticker = Sticker(root, "Gift", y, "gift" + gift, Loc.F("A gift from {0}!", Cast.All[g.giver].name), Loc.T(g.name) + " · " + Loc.T("Added to your Memory Box"), () => { ShowMemories(true); });
                var icon = sticker.Find("Icon") as RectTransform;
                Vector2 end = root.InverseTransformPoint(icon.position);
                // the gift hops out of the cat and flies into its sticker
                icon.gameObject.SetActive(false);
                sticker.localScale = Vector3.zero;
                StartCoroutine(Ease.Tween(0.4f, t => { if (sticker != null) sticker.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, t); }, Ease.OutBack));
                var fly = UiKit.Image(root, "Flying", Color.white, UiKit.Icon("gift" + gift));
                fly.preserveAspect = true;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, fromScreen, null, out var start);
                fly.rectTransform.anchorMin = fly.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                fly.rectTransform.sizeDelta = new Vector2(150, 150);
                GameAudio.I?.Pop();
                yield return Ease.Tween(0.75f, t =>
                {
                    if (fly == null) return;
                    Vector2 p = Vector2.Lerp(start, end, t) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 260f);
                    fly.rectTransform.anchoredPosition = p;
                    fly.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Mathf.Min(1f, t * 2.5f));
                    fly.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 9f) * 14f * (1f - t));
                }, t => t);
                if (fly != null) Destroy(fly.gameObject);
                if (icon != null)
                {
                    icon.gameObject.SetActive(true);
                    StartCoroutine(Pop(icon, 0.4f, 0.5f));
                    UiFx.Burst(this, root, end, 10, 70f, Palette.Heart, Palette.Hex("#FFC93C"), Color.white);
                }
                GameAudio.I?.Trill(1.08f);
                Haptics.Medium();
                y += 176f;
                yield return new WaitForSecondsRealtime(0.5f);
            }
            if (letter >= 0 && root != null)
            {
                int c = letter;
                var sticker = Sticker(root, "Letter", y, "envelope", Loc.F("A letter from {0}!", Cast.All[c].name), Loc.T("Tap to read"), () => ShowLetter(c));
                StartCoroutine(Pop(sticker, 0.5f, 0.2f));
                GameAudio.I?.Unfold();
            }
            RefreshNewDots();
        }

        // a paper sticker above the result card: an icon in a round frame, a title and a line under it
        RectTransform Sticker(RectTransform parent, string name, float y, string icon, string title, string line, System.Action tap)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, y), new Vector2(800, 158));
            root.localRotation = Quaternion.Euler(0, 0, name == "Gift" ? -1.5f : 1.2f);
            var card = UiKit.Card(root, "Card", Palette.UiPaper, out var face, true, false);
            UiKit.Stretch(card);
            var disc = UiKit.Image(root, "Disc", Palette.Hex("#FFE9D2"), UiKit.Circle);
            disc.type = Image.Type.Simple;
            UiKit.Place(disc.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(86, 0), new Vector2(128, 128));
            var ic = UiKit.Image(root, "Icon", Color.white, UiKit.Icon(icon));
            ic.preserveAspect = true;
            UiKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(86, 0), new Vector2(122, 122));
            var t = UiKit.Label(root, "Title", title, 44, UiKit.Line, true, TextAlignmentOptions.Left);
            t.enableAutoSizing = true; t.fontSizeMin = 26; t.fontSizeMax = 44;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(168, -18), new Vector2(600, 62));
            var l = UiKit.Label(root, "Line", line, 30, Palette.InkSoft, false, TextAlignmentOptions.Left);
            l.font = UiKit.BodyBold;
            l.enableAutoSizing = true; l.fontSizeMin = 18; l.fontSizeMax = 30;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(l.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(168, 22), new Vector2(600, 54));
            var b = root.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = face;
            b.onClick.AddListener(() => { GameAudio.I?.Click(); tap(); });
            return root;
        }
    }
}
