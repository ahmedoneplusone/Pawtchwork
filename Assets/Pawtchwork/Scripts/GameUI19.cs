using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The map ("Your Journey"): one picture card per chapter, showing its place with the cats asleep in it, and ten
    // small marks for how far you are. A tap opens the card in place: its ten levels at full size, sewn together by a
    // stitched line. After a win the line runs on to the level that just opened.
    public sealed partial class GameUI
    {
        const float PicH = 330f, PipH = 104f, CardGap = 30f, CardW = 936f;

        sealed class MapCard
        {
            public int chapter; public RectTransform root, body, pips, veil; public RawImage pic; public TextMeshProUGUI progress;
            public Button go; public TextMeshProUGUI goText; public Image[] pip; public TextMeshProUGUI[] pipNum; public GameObject lockIcon;
            public float open, want; public bool built; public readonly List<int> levels = new List<int>(); public readonly List<RectTransform> stitches = new List<RectTransform>();
            public int stitchedTo = -1;
        }
        readonly List<MapCard> _mapCards = new List<MapCard>();
        int _mapSeenOpen = -1;             // the newest level that was open the last time the map was seen (for the stitch)
        float _mapFollow;

        void BuildMap()
        {
            _map = UiKit.Rect("Map", _safe);
            UiKit.Stretch(_map);
            var bg = UiKit.Image(_map, "Paper", Palette.Hex("#FFF3E4"), null, true);
            UiKit.Stretch(bg.rectTransform, -400, -400, -400, -400);
            UiKit.DotsOverlay(bg.transform, Palette.WithAlpha(Palette.Hex("#F0B98A"), 0.16f), 0f);

            var view = UiKit.Rect("Scroll", _map);
            UiKit.Stretch(view, 0, 190, 0, 0);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            _mapScroll = view.gameObject.AddComponent<ScrollRect>();
            _mapScroll.horizontal = false; _mapScroll.vertical = true;
            _mapScroll.movementType = ScrollRect.MovementType.Elastic;
            _mapScroll.scrollSensitivity = 30f;
            _mapContent = UiKit.Rect("Content", view);
            _mapContent.anchorMin = new Vector2(0f, 1f); _mapContent.anchorMax = new Vector2(1f, 1f);
            _mapContent.pivot = new Vector2(0.5f, 1f);
            _mapScroll.content = _mapContent;
            for (int ch = 1; ch <= LevelData.ChapterNames.Length; ch++) BuildMapCard(ch);

            var header = UiKit.Rect("Header", _map);
            header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f);
            header.offsetMin = new Vector2(0f, -190f); header.offsetMax = Vector2.zero;
            var hbg = UiKit.Image(header, "Bg", Palette.Hex("#FFF3E4"), null, true);
            UiKit.Stretch(hbg.rectTransform, -400, -400, -400, 0);
            var back = UiKit.RoundButton(header, "Back", "back", Palette.UiButton, 120);
            UiKit.Place(RT(back), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 6), new Vector2(120, 120));
            back.onClick.AddListener(() => GameController.I.GoToTitle());
            back.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
            var ribbon = UiKit.Ribbon(header, "Ribbon", "Your Journey", Pink, 500, 112, 56);
            UiKit.Place(ribbon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, 6), new Vector2(500, 112));
            var chip = UiKit.Chip(header, "Paws", "star", Color.white, "0", out _mapStars, 80);
            chip.Find("Icon").GetComponent<Image>().sprite = PawSprite(true);
            UiKit.Place(chip, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 6), new Vector2(204, 80));
        }

        void BuildMapCard(int ch)
        {
            var c = new MapCard { chapter = ch };
            for (int i = 0; i < LevelData.All.Length; i++) if (LevelData.All[i].chapter == ch) c.levels.Add(i);
            c.root = UiKit.Card(_mapContent, "Chapter" + ch, Palette.UiPaper, out _, true);
            UiKit.Place(c.root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(CardW, PicH + PipH));

            // the picture, its top corners rounded like the card (the mask runs on below it, so its bottom edge is straight)
            var clip = UiKit.Rect("Clip", c.root);
            clip.anchorMin = new Vector2(0f, 1f); clip.anchorMax = new Vector2(1f, 1f);
            clip.offsetMin = new Vector2(UiKit.Outline, -PicH); clip.offsetMax = new Vector2(-UiKit.Outline, -UiKit.Outline);
            clip.gameObject.AddComponent<RectMask2D>();
            var shape = UiKit.Image(clip, "Shape", Color.white, UiKit.Round, false, 40f / 32f);
            UiKit.Stretch(shape.rectTransform, 0, 0, 0, -80);
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pg = UiKit.Rect("Pic", shape.transform);
            pg.anchorMin = new Vector2(0f, 1f); pg.anchorMax = new Vector2(1f, 1f); pg.pivot = new Vector2(0.5f, 1f);
            float pw = CardW - 2f * UiKit.Outline;
            pg.sizeDelta = new Vector2(0f, pw * 0.5f); pg.anchoredPosition = new Vector2(0f, (pw * 0.5f - PicH) * 0.5f);
            c.pic = pg.gameObject.AddComponent<RawImage>();
            c.pic.raycastTarget = false;
            var tex = Art.Tex("Map/ch_" + ch);
            if (tex != null) c.pic.texture = tex;
            else { c.pic.texture = TexGen.PatchFabric(Setting.PlaceOfChapter(ch), 480, 240, 0f); c.pic.color = Color.white; }
            var veil = UiKit.Image(shape.transform, "Veil", Palette.WithAlpha(Palette.Hex("#EFE3D6"), 0.72f));
            c.veil = UiKit.Stretch(veil.rectTransform);
            var lk = UiKit.Image(clip, "Lock", Palette.WithAlpha(UiKit.Line, 0.55f), UiKit.Icon("lock"));
            UiKit.Place(lk.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(110, 110));
            c.lockIcon = lk.gameObject;

            // its name, on a paper label in the chapter's colour
            var tag = UiKit.Card(c.root, "Tag", ChapterTint(ch), out _, false);
            string words = ch + "  ·  " + Loc.T(LevelData.ChapterNames[ch - 1]);
            var name = UiKit.Title(tag, "Name", words, 46);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true; name.fontSizeMin = 24; name.fontSizeMax = 46;
            UiKit.Place(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28, -26), new Vector2(500, 84));
            UiKit.Stretch(name.rectTransform, 20, 8, 20, 12);
            c.progress = UiKit.Sticker(c.root, "Progress", "0/10", 44, TextAlignmentOptions.Right);
            UiKit.Place(c.progress.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34, -34), new Vector2(200, 60));

            // ten marks: which levels are done (gold: three paws)
            c.pips = UiKit.Rect("Pips", c.root);
            UiKit.Place(c.pips, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -PicH), new Vector2(CardW, PipH));
            int n = c.levels.Count;
            c.pip = new Image[n]; c.pipNum = new TextMeshProUGUI[n];
            for (int k = 0; k < n; k++)
            {
                var line = UiKit.Image(c.pips, "Pip" + k, UiKit.Line, UiKit.RoundSmall, false, 1.5f);
                UiKit.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((k - (n - 1) * 0.5f) * 88f, 4f), new Vector2(66, 66));
                c.pip[k] = UiKit.Image(line.transform, "Face", Color.white, UiKit.RoundSmall, false, 1.9f);
                UiKit.Stretch(c.pip[k].rectTransform, 5, 5, 5, 5);
                c.pipNum[k] = UiKit.Label(line.transform, "Num", (k + 1).ToString(), 34, UiKit.Line);
                UiKit.Stretch(c.pipNum[k].rectTransform);
            }

            // the whole card opens and closes with a tap
            var tap = c.root.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.targetGraphic = c.root.GetComponentInChildren<Image>();
            tap.onClick.AddListener(() => { GameAudio.I?.Click(); Haptics.Light(); OpenMapCard(c, c.want < 0.5f); });

            c.go = UiKit.Button(c.root, "Go", "Play", Green, new Vector2(270, 100), 46, "play");
            UiKit.Place(RT(c.go), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-30, -PicH + 18f), new Vector2(270, 100));
            c.go.onClick.AddListener(() => { GameAudio.I?.StartGame(); GameController.I.StartLevel(GameController.ContinueIndex()); });
            c.go.GetComponent<PressFx>().Sound = false;
            c.goText = c.go.GetComponentInChildren<TextMeshProUGUI>();
            _mapCards.Add(c);
        }

        static float BodyHeight(MapCard c) => Mathf.Ceil(c.levels.Count / 5f) * 238f + 60f;

        // the ten levels, made the first time a card opens
        void BuildMapBody(MapCard c)
        {
            if (c.built) return;
            c.built = true;
            c.body = UiKit.Rect("Body", c.root);
            UiKit.Place(c.body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -PicH), new Vector2(CardW, BodyHeight(c)));
            c.body.gameObject.AddComponent<CanvasGroup>();
            Vector2 prev = Vector2.zero;
            for (int k = 0; k < c.levels.Count; k++)
            {
                int row = k / 5, col = k % 5;
                if (row % 2 == 1) col = 4 - col;            // the second row runs back the other way
                var pos = new Vector2((col - 2) * 178f, -44f - row * 238f - PatchSize * 0.5f);
                c.stitches.Add(k > 0 ? Stitch(c.body, prev, pos) : null);
                prev = pos;
                AddPatch(c.levels[k], pos, k, c.body);
            }
            foreach (var p in _patches) if (p.cell.parent == c.body) p.cell.SetAsLastSibling();
        }

        // a row of little stitches from one patch to the next
        static RectTransform Stitch(Transform parent, Vector2 a, Vector2 b)
        {
            var root = UiKit.Rect("Stitches", parent);
            UiKit.Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Vector2 d = b - a;
            float len = d.magnitude;
            int n = Mathf.Max(4, Mathf.RoundToInt(len / 24f));
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 1; i < n; i++)
            {
                var s = UiKit.Image(root, "Stitch", Palette.Hex("#C9A27E"), UiKit.Pill);
                UiKit.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), a + d * (i / (float)n), new Vector2(16f, 8f));
                s.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
            }
            return root;
        }

        void OpenMapCard(MapCard c, bool open)
        {
            foreach (var o in _mapCards) o.want = 0f;
            if (open) { BuildMapBody(c); RefreshMapPatches(); c.want = 1f; _mapFollow = 0.6f; PopPatches(c); }
            _mapOpen = open ? c : null;
        }
        MapCard _mapOpen;

        void PopPatches(MapCard c)
        {
            int k = 0;
            foreach (var p in _patches) if (p.cell.parent == c.body) p.button.GetComponent<PressFx>()?.Pop(0.4f, 0.1f + 0.03f * k++);
        }

        void AddPatch(int index, Vector2 pos, int step, Transform parent)
        {
            var def = LevelData.All[index];
            var cell = UiKit.Rect("Patch" + index, parent);
            UiKit.Place(cell, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), pos, new Vector2(PatchSize, PatchSize + 40f));
            var b = UiKit.Button(cell, "Button", null, Palette.UiButton, new Vector2(PatchSize, PatchSize), 64);
            UiKit.Place(RT(b), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(PatchSize, PatchSize));
            b.GetComponent<PressFx>().Note = step;
            // every patch is cut from the fabric of its place (towel stripes for the beach, gingham for the picnic...)
            var faceImg = b.transform.Find("Top/Face");
            var fab = TexGen.PatchFabric(Setting.ForIndex(index).place, 164, 152, 34f);
            var fabric = UiKit.Image(b.transform.Find("Top"), "Fabric", Palette.WithAlpha(Color.white, 0.3f), Sprite.Create(fab, new Rect(0, 0, fab.width, fab.height), new Vector2(0.5f, 0.5f), 100f));
            UiKit.Stretch(fabric.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline + 12f);
            fabric.transform.SetSiblingIndex(faceImg.GetSiblingIndex() + 1);
            var content = b.transform.Find("Top/Content");
            var num = UiKit.Title(content, "Num", def.id.Split('-')[1], 76);
            UiKit.Stretch(num.rectTransform, 0, 0, 0, 8);
            var lockIcon = UiKit.Image(content, "Lock", Palette.WithAlpha(UiKit.Line, 0.5f), UiKit.Icon("lock"));
            UiKit.Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            // a finished level shows one of its cats
            var faceGo = UiKit.Rect("Cat", content);
            UiKit.Place(faceGo, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-26, -26), new Vector2(84, 84));
            var face = faceGo.gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            var set = Setting.ForIndex(index);
            var moon = UiKit.Image(content, "Moon", Palette.WithAlpha(Color.white, 0.9f), UiKit.Icon(set.time == DayTime.Night ? "moon" : (set.time == DayTime.Sunset ? "cloudsun" : "sun")));
            UiKit.Place(moon.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(28, -28), new Vector2(42, 42));
            // how tricky it is
            int hard = LevelData.Tricky(def);
            var tag = UiKit.Image(content, "Tricky", hard == 0 ? Palette.Hex("#3FA968") : hard == 1 ? Palette.Hex("#E08A1E") : Palette.Hex("#C9486B"), UiKit.Pill);
            UiKit.Place(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(124, 36));
            var tagText = UiKit.Label(tag.transform, "Text", hard == 0 ? "Easy" : hard == 1 ? "Normal" : "Tricky", 24, Color.white);
            tagText.enableAutoSizing = true; tagText.fontSizeMin = 13; tagText.fontSizeMax = 24; tagText.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Stretch(tagText.rectTransform, 8, 2, 8, 3);
            var stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                float size = s == 1 ? 50f : 44f;
                stars[s] = UiKit.Star(cell, "Paw" + s, false, size);
                stars[s].sprite = PawSprite(false);
                UiKit.Place(stars[s].rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 44f, s == 1 ? -4f : 0f), new Vector2(size, size));
            }
            int idx = index;
            b.onClick.AddListener(() =>
            {
                if (SaveData.IsUnlocked(idx)) GameController.I.StartLevel(idx);
                else { GameAudio.I?.Bonk(); Toast(Loc.T("Finish the level before this one first!")); }
            });
            _patches.Add(new Patch { index = index, button = b, num = num, lockIcon = lockIcon, moon = moon, stars = stars, face = face, cell = cell, tag = tag.gameObject });
        }

        void RefreshMapPatches()
        {
            int next = GameController.ContinueIndex();
            _mapPulse = -1;
            foreach (var p in _patches)
            {
                var def = LevelData.All[p.index];
                bool done = SaveData.IsDone(def.id), open = SaveData.IsUnlocked(p.index);
                Color c = PlaceColor(Setting.ForIndex(p.index).place);
                SetButtonColor(p.button, open ? (done ? c : Color.Lerp(c, Color.white, 0.38f)) : Palette.UiLocked);
                p.num.gameObject.SetActive(open);
                p.lockIcon.gameObject.SetActive(!open);
                p.moon.gameObject.SetActive(open);
                p.tag.SetActive(open);
                p.face.gameObject.SetActive(done);
                if (done && p.face.texture == null) p.face.texture = TexGen.CatFace(def.cats[0].coat);
                int st = SaveData.Stars(def.id);
                for (int s = 0; s < 3; s++)
                {
                    p.stars[s].sprite = PawSprite(s < st);
                    p.stars[s].gameObject.SetActive(open);
                }
                p.button.transform.localRotation = Quaternion.identity;
                p.button.transform.localScale = Vector3.one;
                if (open && !done && p.index == next) _mapPulse = p.index;
            }
            foreach (var c in _mapCards)
                for (int k = 1; k < c.stitches.Count; k++)
                    foreach (Transform s in c.stitches[k])
                        s.GetComponent<Image>().color = SaveData.IsUnlocked(c.levels[k]) ? Palette.Hex("#F08FAE") : Palette.Hex("#D9C6B2");
        }

        void ShowMap()
        {
            if (_map == null) BuildMap();
            int next = GameController.ContinueIndex();
            bool all = SaveData.DoneCount() >= LevelData.All.Length;
            MapCard mine = null;
            foreach (var c in _mapCards)
            {
                int done = 0;
                bool any = false;
                for (int k = 0; k < c.levels.Count; k++)
                {
                    var l = LevelData.All[c.levels[k]];
                    bool d = SaveData.IsDone(l.id), o = SaveData.IsUnlocked(c.levels[k]);
                    if (d) done++;
                    any |= o;
                    bool now = !all && c.levels[k] == next;
                    c.pip[k].color = now ? Palette.Hex("#FF8FB1") : d ? (SaveData.Stars(l.id) >= 3 ? Palette.Hex("#FFC93C") : Mint) : o ? Color.white : Palette.Hex("#E4D8CA");
                    c.pipNum[k].alpha = o ? 1f : 0.35f;
                }
                c.progress.text = done + "/" + c.levels.Count;
                c.veil.gameObject.SetActive(!any);
                c.lockIcon.SetActive(!any);
                bool here = c.levels.Contains(next) && !all;
                c.go.gameObject.SetActive(here);
                if (here) { mine = c; c.goText.text = LevelData.All[next].id; }
                c.want = c.open = 0f;
            }
            if (mine == null) mine = _mapCards[0];
            _mapStars.text = SaveData.TotalStars().ToString();
            _map.gameObject.SetActive(true);
            BuildMapBody(mine);
            RefreshMapPatches();
            _mapOpen = mine;
            mine.want = mine.open = 1f;
            LayoutMap();
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_mapScroll.transform).rect.height;
            float top = -mine.root.anchoredPosition.y;
            _mapContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(top - 60f, 0f, Mathf.Max(0f, _mapHeight - viewH)));
            PopPatches(mine);
            // the stitched line runs on to a level that opened since the map was last seen
            if (_mapSeenOpen >= 0 && next > _mapSeenOpen && mine.levels.Contains(next))
            {
                int k = mine.levels.IndexOf(next);
                if (k > 0) StartCoroutine(RunStitch(mine.stitches[k], next));
            }
            _mapSeenOpen = next;
        }

        System.Collections.IEnumerator RunStitch(RectTransform line, int index)
        {
            foreach (Transform s in line) s.localScale = Vector3.zero;
            Patch to = null;
            foreach (var p in _patches) if (p.index == index) to = p;
            if (to != null) to.button.transform.localScale = Vector3.zero;
            int pulse = _mapPulse; _mapPulse = -1;
            yield return new WaitForSecondsRealtime(0.7f);
            foreach (Transform s in line)
            {
                if (s == null) yield break;
                var t = (RectTransform)s;
                StartCoroutine(Pop(t, 0.22f, 0.2f));
                GameAudio.I?.Click();
                yield return new WaitForSecondsRealtime(0.07f);
            }
            if (to != null) { to.button.transform.localScale = Vector3.one; to.button.GetComponent<PressFx>()?.Pop(0.45f, 0f); GameAudio.I?.Pop(); Haptics.Light(); }
            yield return new WaitForSecondsRealtime(0.5f);
            _mapPulse = pulse;
        }

        // cards from top to bottom, the open one taller
        void LayoutMap()
        {
            float y = -20f;
            foreach (var c in _mapCards)
            {
                float e = c.open * c.open * (3f - 2f * c.open);
                float h = PicH + Mathf.Lerp(PipH, BodyHeight(c), e) + UiKit.Outline;
                c.root.anchoredPosition = new Vector2(0f, y);
                c.root.sizeDelta = new Vector2(CardW, h);
                bool body = c.open > 0.02f;
                if (c.built)
                {
                    if (c.body.gameObject.activeSelf != body) c.body.gameObject.SetActive(body);
                    c.body.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(c.open * 2f - 0.8f);
                }
                if (c.pips.gameObject.activeSelf != c.open < 0.4f) c.pips.gameObject.SetActive(c.open < 0.4f);
                y -= h + CardGap;
            }
            _mapHeight = -y + 60f;
            _mapContent.sizeDelta = new Vector2(0f, _mapHeight);
        }

        void UpdateMap(float dt)
        {
            if (_map == null || !_map.gameObject.activeSelf) return;
            bool moving = false;
            foreach (var c in _mapCards)
                if (!Mathf.Approximately(c.open, c.want)) { c.open = Mathf.MoveTowards(c.open, c.want, dt * 3.6f); moving = true; }
            if (moving) LayoutMap();
            // bring the card that opens into view
            if (_mapFollow > 0f && _mapOpen != null)
            {
                _mapFollow -= dt;
                float viewH = ((RectTransform)_mapScroll.transform).rect.height;
                float goal = Mathf.Clamp(-_mapOpen.root.anchoredPosition.y - 60f, 0f, Mathf.Max(0f, _mapHeight - viewH));
                _mapScroll.velocity = Vector2.zero;
                _mapContent.anchoredPosition = new Vector2(0f, Mathf.Lerp(_mapContent.anchoredPosition.y, goal, 1f - Mathf.Exp(-12f * dt)));
            }
            // the next level to play wobbles
            if (_mapPulse >= 0)
                foreach (var p in _patches)
                    if (p.index == _mapPulse)
                    {
                        float t = Time.unscaledTime;
                        p.button.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5f) * 3.5f);
                        p.button.transform.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(t * 5f + 1f));
                    }
        }
    }
}
