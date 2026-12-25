using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The Nap Studio (GameController6.cs): a palette button on the title under the Album, a card to pick the place, the
    // time of day and the cats you have met, and in the studio itself a camera in the bulb's place and a "Change scene"
    // sticker under the title.
    public sealed partial class GameUI
    {
        sealed class StudioCell
        {
            public int pick; public bool known;
            public RectTransform root; public Image ring, tick; public RawImage face;
        }

        RectTransform _studio, _studioGrid;
        TextMeshProUGUI _studioPlace, _studioTime, _studioCount, _pauseLevels;
        readonly List<int> _studioPicks = new List<int>();
        readonly List<StudioCell> _studioCells = new List<StudioCell>();
        int _studioPlaceI, _studioTimeI;
        Button _hintBtn, _photoBtn, _sceneChip;

        static readonly DayTime[] StudioTimes = { DayTime.Morning, DayTime.Afternoon, DayTime.Sunset, DayTime.Night };
        static readonly Color Mint = Palette.Hex("#4FC3A9");

        // ------------------------------------------------------------------ title button and the card
        void BuildStudioButton()
        {
            var b = UiKit.RoundButton(_title, "Studio", "palette", Mint, 112);
            UiKit.Place(RT(b), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -186), new Vector2(112, 112));
            b.onClick.AddListener(() => ShowStudio(true));
        }

        public void ShowStudio(bool show)
        {
            if (_studio == null) BuildStudio();
            if (show)
            {
                _studio.SetAsLastSibling();        // over the studio's own HUD when opened from it
                LoadStudioPick();
                RefreshStudio();
            }
            AnimateModal(_studio, show);
        }

        void BuildStudio()
        {
            var card = Modal("Studio", "Nap Studio", Mint, 1400, out _studio);
            _studioPlace = StudioSelector(card, "Place", -78, d =>
            {
                _studioPlaceI = (_studioPlaceI + d + 7) % 7;
                RefreshStudio();
            });
            _studioTime = StudioSelector(card, "Time", -252, StepStudioTime);
            _studioCount = UiKit.Label(card, "Count", "", 40, UiKit.Line, true);
            UiKit.Place(_studioCount.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -430), new Vector2(700, 56));
            _studioGrid = UiKit.Rect("Cats", card);
            UiKit.Place(_studioGrid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -500), new Vector2(640, 720));
            var back = UiKit.Button(card, "Back", "Back", Palette.UiButton, new Vector2(300, 124), 50, "back");
            UiKit.Place(RT(back), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210, 44), new Vector2(300, 124));
            back.onClick.AddListener(() => ShowStudio(false));
            var go = UiKit.Button(card, "Go", "Nap time!", Green, new Vector2(380, 124), 50, "play");
            UiKit.Place(RT(go), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170, 44), new Vector2(380, 124));
            go.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
            go.onClick.AddListener(StudioGo);
            UiKit.Feature(go);
        }

        // a label over a white pill with an arrow at each end; returns the pill's text
        TextMeshProUGUI StudioSelector(RectTransform card, string label, float y, System.Action<int> step)
        {
            var l = UiKit.Label(card, label + "Label", label, 34, Palette.InkSoft, false);
            UiKit.Place(l.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(600, 44));
            var edge = UiKit.Image(card, label + "Pill", UiKit.Line, UiKit.Pill);
            UiKit.Place(edge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y - 50), new Vector2(600, 104));
            var face = UiKit.Image(edge.transform, "Face", Color.white, UiKit.Pill);
            UiKit.Stretch(face.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var v = UiKit.Label(edge.transform, "Value", "", 44, UiKit.Line, true);
            UiKit.Stretch(v.rectTransform, 112, 0, 112, 0);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            v.enableAutoSizing = true; v.fontSizeMin = 26; v.fontSizeMax = 44;
            for (int s = -1; s <= 1; s += 2)
            {
                int dir = s;
                var b = UiKit.RoundButton(edge.transform, s < 0 ? "Prev" : "Next", "back", Mint, 88);
                UiKit.Place(RT(b), new Vector2(s < 0 ? 0f : 1f, 0.5f), new Vector2(s < 0 ? 0f : 1f, 0.5f), new Vector2(s < 0 ? 10f : -10f, 2f), new Vector2(88, 88));
                if (s > 0) FlipIcon(b.transform);
                b.onClick.AddListener(() => { GameAudio.I?.Click(); step(dir); });
            }
            return v;
        }

        // the "back" arrow turned round for "next"
        static void FlipIcon(Transform t)
        {
            foreach (Transform c in t)
            {
                if (c.name == "Icon" || c.name == "IconShadow") c.localScale = new Vector3(-1f, 1f, 1f);
                FlipIcon(c);
            }
        }

        void StepStudioTime(int d)
        {
            var place = (Place)_studioPlaceI;
            var now = GameController.FixTime(place, StudioTimes[_studioTimeI]);
            // the beach has only its morning and its night
            var allowed = place == Place.Beach ? new[] { DayTime.Morning, DayTime.Night } : StudioTimes;
            int i = System.Array.IndexOf(allowed, now);
            var next = allowed[((i < 0 ? 0 : i) + d + allowed.Length) % allowed.Length];
            _studioTimeI = System.Array.IndexOf(StudioTimes, next);
            RefreshStudio();
        }

        // the cats: your own first, then everyone in the cast; the ones not met yet are shadows
        void BuildStudioCells()
        {
            foreach (var c in _studioCells) if (c.root != null) Destroy(c.root.gameObject);
            _studioCells.Clear();
            Memories.Naps(out var met);
            var picks = new List<int>();
            if (SaveData.HasOwnCat) picks.Add(GameController.StudioOwn);
            for (int c = 0; c < Cast.All.Length; c++) picks.Add(c);
            for (int i = 0; i < picks.Count; i++)
            {
                int pick = picks[i];
                int coat = pick < 0 ? SaveData.OwnCoat : pick;
                bool known = pick < 0 || met[coat] || SaveData.Pets(coat) > 0;
                var cell = UiKit.Rect("Cat" + i, _studioGrid);
                int col = i % 4, row = i / 4;
                UiKit.Place(cell, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 1.5f) * 156f, -row * 178f), new Vector2(132, 132));
                var ring = UiKit.Image(cell, "Ring", UiKit.Line, UiKit.Circle, true);
                ring.type = Image.Type.Simple;
                UiKit.Stretch(ring.rectTransform);
                var bg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
                bg.type = Image.Type.Simple;
                UiKit.Stretch(bg.rectTransform, 6, 6, 6, 6);
                var fgo = new GameObject("Face", typeof(RectTransform));
                fgo.layer = 5;
                fgo.transform.SetParent(ring.transform, false);
                var face = fgo.AddComponent<RawImage>();
                UiKit.Stretch(face.rectTransform, 6, 6, 6, 6);
                face.texture = TexGen.CatFace(coat);
                face.raycastTarget = false;
                var name = UiKit.Label(cell, "Name", known ? (pick < 0 ? SaveData.OwnName : Cast.All[coat].name) : "?", 28, UiKit.Line, true);
                UiKit.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(160, 38));
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 28;
                var tick = UiKit.Image(cell, "Tick", Green, UiKit.Circle);
                tick.type = Image.Type.Simple;
                UiKit.Place(tick.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(50, 50));
                var check = UiKit.Image(tick.transform, "Check", Color.white, UiKit.Icon("check"));
                UiKit.Stretch(check.rectTransform, 10, 10, 10, 10);
                var b = cell.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = ring;
                var sc = new StudioCell { pick = pick, known = known, root = cell, ring = ring, tick = tick, face = face };
                if (!known) face.color = new Color(0.22f, 0.18f, 0.28f, 0.45f);
                b.onClick.AddListener(() => ToggleStudioCat(sc));
                _studioCells.Add(sc);
            }
        }

        bool KnownPick(int pick)
        {
            foreach (var c in _studioCells) if (c.pick == pick) return c.known;
            return false;
        }

        void LoadStudioPick()
        {
            _studioPlaceI = Mathf.Clamp(SaveData.StudioPlace, 0, 6);
            _studioTimeI = Mathf.Max(0, System.Array.IndexOf(StudioTimes, (DayTime)SaveData.StudioTime));
            BuildStudioCells();         // who has been met changes between visits
            _studioPicks.Clear();
            foreach (int p in SaveData.StudioCats())
                if (KnownPick(p) && !_studioPicks.Contains(p) && _studioPicks.Count < GameController.StudioMaxCats) _studioPicks.Add(p);
            // the first visit: your own cat and the first cats you met, six at most
            if (_studioPicks.Count == 0)
                foreach (var c in _studioCells)
                    if (c.known && _studioPicks.Count < 6) _studioPicks.Add(c.pick);
        }

        void ToggleStudioCat(StudioCell c)
        {
            if (!c.known) { StartCoroutine(StudioShake(c.root)); TopToast(Loc.T("Not met yet")); return; }
            if (_studioPicks.Contains(c.pick)) _studioPicks.Remove(c.pick);
            else if (_studioPicks.Count >= GameController.StudioMaxCats) { StartCoroutine(StudioShake(c.root)); TopToast(Loc.T("No room for more cats!")); return; }
            else _studioPicks.Add(c.pick);
            GameAudio.I?.Pop();
            Haptics.Light();
            StartCoroutine(Pop(c.root, 0.25f, 0.88f));
            RefreshStudio();
        }

        void RefreshStudio()
        {
            var place = (Place)_studioPlaceI;
            _studioPlace.text = Loc.T(Setting.PlaceName(place));
            _studioTime.text = Loc.T(Setting.TimeName(GameController.FixTime(place, StudioTimes[_studioTimeI])));
            _studioCount.text = Loc.F("Cats: {0}", _studioPicks.Count + "/" + GameController.StudioMaxCats);
            foreach (var c in _studioCells)
            {
                bool on = _studioPicks.Contains(c.pick);
                c.ring.color = on ? Mint : UiKit.Line;
                c.tick.gameObject.SetActive(on);
                if (c.known) c.face.color = on ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            }
        }

        void StudioGo()
        {
            if (_studioPicks.Count == 0) { TopToast(Loc.T("Pick at least one cat!")); return; }
            _studioPicks.Sort();        // your own cat first, then the cast in order
            SaveData.StudioPlace = _studioPlaceI;
            SaveData.StudioTime = (int)StudioTimes[_studioTimeI];
            SaveData.SetStudioCats(_studioPicks);
            ShowStudio(false);
            GameController.I.StartStudio();
        }

        void TopToast(string text)
        {
            if (_toast != null) _toast.SetAsLastSibling();
            Toast(text, true);
        }

        IEnumerator StudioShake(RectTransform rt)
        {
            var p = rt.anchoredPosition;
            for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = p + new Vector2(Mathf.Sin(t * 60f) * 10f * (1f - t / 0.32f), 0f);
                yield return null;
            }
            rt.anchoredPosition = p;
            GameAudio.I?.Click();
        }

        // ------------------------------------------------------------------ in the studio
        void BuildStudioHud()
        {
            _photoBtn = UiKit.Button(_hud, "Photo", null, Mint, new Vector2(124, 124), 40, "camera", Color.white, true);
            UiKit.Place(RT(_photoBtn), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-166, -28), new Vector2(124, 124));
            _photoBtn.onClick.AddListener(() => GameController.I.StudioPhoto());
            _photoBtn.gameObject.SetActive(false);
            _sceneChip = UiKit.Button(_hud, "Scene", "Change scene", Mint, new Vector2(370, 90), 34, "palette");
            UiKit.Place(RT(_sceneChip), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-100, -178), new Vector2(370, 90));
            RT(_sceneChip).localRotation = Quaternion.Euler(0f, 0f, -3f);
            _sceneChip.onClick.AddListener(() => ShowStudio(true));
            _sceneChip.gameObject.SetActive(false);
        }

        // ShowHud: the studio wears a camera instead of the bulb, a "Change scene" sticker, and its place and time
        void StudioHud()
        {
            var gc = GameController.I;
            bool studio = gc != null && gc.IsStudio;
            if (_hintBtn != null) _hintBtn.gameObject.SetActive(!studio);
            if (_photoBtn != null) _photoBtn.gameObject.SetActive(studio);
            if (_sceneChip != null) _sceneChip.gameObject.SetActive(studio);
            if (!studio) return;
            _hudId.text = Loc.T(Setting.PlaceName(gc.Scene.place)) + "  ·  " + Loc.T(Setting.TimeName(gc.Scene.time));
            _hudTitle.text = Loc.T("Nap Studio");
            StartCoroutine(UiFx.DropIn(RT(_photoBtn), 0.1f, 230f));
            StartCoroutine(UiFx.DropIn(RT(_sceneChip), 0.3f, 300f));
        }

        // the pause menu's third button leaves the studio for the title instead of going to all the levels
        void RefreshPauseFor()
        {
            if (_pauseLevels == null || GameController.I == null) return;
            _pauseLevels.text = GameController.I.IsStudio ? "Leave the studio" : "All levels";
        }

    }
}
