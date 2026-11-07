using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Pawtchwork
{
    // The game shell, built in code with uGUI + TextMeshPro: title, level select, HUD, pause, settings, win.
    public sealed class GameUI : MonoBehaviour
    {
        public static GameUI I;

        Canvas _canvas;
        RectTransform _safe;
        CanvasGroup _fade, _flash;
        RectTransform _title, _select, _hud, _win, _pause, _settings;
        TextMeshProUGUI _hudId, _hudTitle, _pawsText, _tipText, _cardText, _toastText, _winTitle, _winSub, _titlePrompt, _progressText;
        RectTransform _pawsChip, _tipCard, _wishCard, _toast, _logo, _winCard;
        UnityEngine.UI.Image _wishIcon;
        UnityEngine.UI.Button _nextBtn;
        TextMeshProUGUI _nextLabel;
        readonly List<LevelButton> _levelButtons = new List<LevelButton>();
        readonly List<Toggle> _toggles = new List<Toggle>();
        Coroutine _tipCo, _cardCo, _toastCo;
        Rect _lastSafe;
        float _resetArmed;
        TextMeshProUGUI _resetLabel;

        sealed class LevelButton { public int index; public UnityEngine.UI.Image face; public TextMeshProUGUI num; public UnityEngine.UI.Image icon; }
        sealed class Toggle { public Func<bool> get; public Action<bool> set; public UnityEngine.UI.Image track; public RectTransform knob; }

        static readonly List<RaycastResult> _hits = new List<RaycastResult>();

        void Awake()
        {
            I = this;
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                var mod = es.AddComponent<InputSystemUIInputModule>();
                mod.AssignDefaultActions();
            }
            var go = new GameObject("UI", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            _safe = UiKit.Rect("SafeArea", go.transform);
            UiKit.Stretch(_safe);
            BuildTitle();
            BuildSelect();
            BuildHud();
            BuildWin();
            BuildPause();
            BuildSettings();
            var flash = UiKit.Image(go.transform, "Flash", Color.Lerp(Palette.Accent, Palette.Sun, 0.6f), null, false);
            UiKit.Stretch(flash.rectTransform);
            _flash = flash.gameObject.AddComponent<CanvasGroup>();
            _flash.alpha = 0f; _flash.blocksRaycasts = false; _flash.interactable = false;
            var fade = UiKit.Image(go.transform, "Fade", Palette.Ink, null, true);
            UiKit.Stretch(fade.rectTransform);
            _fade = fade.gameObject.AddComponent<CanvasGroup>();
            _fade.alpha = 1f;
            _fade.blocksRaycasts = true;
            HideAll();
            ApplySafeArea();
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafe) ApplySafeArea();
            if (_title.gameObject.activeSelf)
            {
                float t = Time.unscaledTime;
                _titlePrompt.alpha = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 1.6f));
                _logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.6f);
                _logo.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.1f) * 0.015f);
            }
            if (_resetArmed > 0f)
            {
                _resetArmed -= Time.unscaledDeltaTime;
                if (_resetArmed <= 0f && _resetLabel != null) _resetLabel.text = "Reset progress";
            }
        }

        void ApplySafeArea()
        {
            _lastSafe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _safe.anchorMin = new Vector2(_lastSafe.xMin / Screen.width, _lastSafe.yMin / Screen.height);
            _safe.anchorMax = new Vector2(_lastSafe.xMax / Screen.width, _lastSafe.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }

        public bool PointerOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _hits.Clear();
            EventSystem.current.RaycastAll(ped, _hits);
            return _hits.Count > 0;
        }

        // ------------------------------------------------------------------ build: title
        void BuildTitle()
        {
            _title = UiKit.Rect("Title", _safe);
            UiKit.Stretch(_title);
            var tap = UiKit.Image(_title, "TapCatcher", new Color(0, 0, 0, 0), null, true);
            UiKit.Stretch(tap.rectTransform);
            var tapBtn = tap.gameObject.AddComponent<UnityEngine.UI.Button>();
            tapBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            tapBtn.onClick.AddListener(() => { GameAudio.I?.Click(); Haptics.Light(); GameController.I.GoToLevelSelect(); });

            var badge = UiKit.Card(_title, "Badge", Palette.WithAlpha(Palette.UiPaper, 0.93f), out _, false);
            UiKit.Place(badge, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(940, 300));
            _logo = UiKit.Rect("Logo", badge);
            UiKit.Place(_logo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 34), new Vector2(900, 180));
            var shadow = UiKit.Label(_logo, "LogoShadow", "Pawtchwork", 132, Palette.WithAlpha(Palette.Ink, 0.35f));
            shadow.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Stretch(shadow.rectTransform, 6, 10, -6, -10);
            var logo = UiKit.Label(_logo, "LogoText", "Pawtchwork", 132, Palette.Accent);
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Stretch(logo.rectTransform);
            var paw = UiKit.Image(_logo, "Paw", Palette.Heart, UiKit.Icon("paw"));
            UiKit.Place(paw.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-16, -6), new Vector2(78, 78));
            paw.rectTransform.localRotation = Quaternion.Euler(0, 0, -18);
            var sub = UiKit.Label(badge, "Subtitle", "a cozy cat-napping quilt puzzle", 46, Palette.Ink, false);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -88), new Vector2(900, 64));

            _titlePrompt = UiKit.Label(_title, "Prompt", "TAP TO PLAY", 50, Palette.Paper);
            _titlePrompt.characterSpacing = 14;
            UiKit.Place(_titlePrompt.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 90));
            var promptBg = UiKit.Image(_title, "PromptBg", Palette.WithAlpha(Palette.Ink, 0.55f), UiKit.Pill);
            UiKit.Place(promptBg.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 110));
            promptBg.transform.SetSiblingIndex(_titlePrompt.transform.GetSiblingIndex());
            _progressText = UiKit.Label(_title, "Progress", "", 38, Palette.Paper, false);
            UiKit.Place(_progressText.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(900, 60));

            var gear = UiKit.Button(_title, "Settings", null, Palette.UiSage, new Vector2(130, 130), 40, "gear");
            UiKit.Place((RectTransform)gear.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(130, 130));
            gear.onClick.AddListener(() => ShowSettings(true));
        }

        // ------------------------------------------------------------------ build: level select
        void BuildSelect()
        {
            _select = UiKit.Rect("LevelSelect", _safe);
            UiKit.Stretch(_select);
            var bg = UiKit.Image(_select, "Paper", Palette.WithAlpha(Palette.UiPaper, 0.97f), null, true);
            UiKit.Stretch(bg.rectTransform, -400, -400, -400, -400);
            var header = UiKit.Label(_select, "Header", "Pick a quilt", 92, Palette.Ink);
            UiKit.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(800, 120));
            var back = UiKit.Button(_select, "Back", null, Palette.UiButton, new Vector2(120, 120), 40, "back");
            UiKit.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -50), new Vector2(120, 120));
            back.onClick.AddListener(() => GameController.I.GoToTitle());

            var list = UiKit.Rect("Chapters", _select);
            UiKit.Stretch(list, 40, 200, 40, 60);
            var vlg = list.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 28; vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = true; vlg.childControlWidth = true; vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            for (int ch = 1; ch <= 3; ch++)
            {
                var section = UiKit.Rect("Chapter" + ch, list);
                var le = section.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.preferredHeight = 420; le.minHeight = 380;
                var card = UiKit.Card(section, "Card", ChapterTint(ch), out _, false);
                UiKit.Stretch(card);
                var title = UiKit.Label(section, "Title", ch + " · " + LevelData.ChapterNames[ch - 1], 54, Palette.Ink, true, TextAlignmentOptions.Left);
                UiKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, -18), new Vector2(900, 80));
                var grid = UiKit.Rect("Grid", section);
                UiKit.Stretch(grid, 30, 100, 30, 24);
                var gl = grid.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
                gl.cellSize = new Vector2(150, 132);
                gl.spacing = new Vector2(30, 22);
                gl.childAlignment = TextAnchor.MiddleCenter;
                gl.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
                gl.constraintCount = 5;
                for (int i = 0; i < LevelData.All.Length; i++)
                {
                    if (LevelData.All[i].chapter != ch) continue;
                    int index = i;
                    var b = UiKit.Button(grid, "Level" + i, null, Palette.UiButton, new Vector2(150, 132), 56);
                    var face = b.transform.Find("Face").GetComponent<UnityEngine.UI.Image>();
                    var num = UiKit.Label(face.transform, "Num", LevelData.All[i].id.Split('-')[1], 60, Palette.Paper);
                    UiKit.Stretch(num.rectTransform, 0, 0, 0, 14);
                    var icon = UiKit.Image(face.transform, "Badge", Palette.Paper, UiKit.Icon("paw"));
                    UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(40, 40));
                    b.onClick.AddListener(() => { if (SaveData.IsUnlocked(index)) GameController.I.StartLevel(index); else { GameAudio.I?.Deny(); Toast("Finish the quilt before this one first!"); } });
                    _levelButtons.Add(new LevelButton { index = i, face = face, num = num, icon = icon });
                }
            }
        }

        static Color ChapterTint(int ch)
        {
            switch (ch)
            {
                case 2: return Palette.Hex("#E3ECF5");
                case 3: return Palette.Hex("#F3E1EC");
                default: return Palette.Hex("#FFF0D9");
            }
        }

        void RefreshSelect()
        {
            foreach (var lb in _levelButtons)
            {
                bool done = SaveData.IsDone(LevelData.All[lb.index].id);
                bool open = SaveData.IsUnlocked(lb.index);
                lb.face.color = done ? Palette.UiSage : (open ? Palette.UiButton : Palette.UiLocked);
                lb.num.gameObject.SetActive(open);
                lb.icon.sprite = UiKit.Icon(open ? "paw" : "lock");
                lb.icon.gameObject.SetActive(done || !open);
                var r = lb.icon.rectTransform;
                if (!open) UiKit.Place(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                else UiKit.Place(r, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(38, 38));
                lb.icon.color = open ? Palette.Paper : Palette.WithAlpha(Palette.Ink, 0.45f);
            }
        }

        // ------------------------------------------------------------------ build: HUD
        void BuildHud()
        {
            _hud = UiKit.Rect("Hud", _safe);
            UiKit.Stretch(_hud);
            var menu = UiKit.Button(_hud, "Menu", null, Palette.UiButton, new Vector2(120, 120), 40, "back");
            UiKit.Place((RectTransform)menu.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(120, 120));
            menu.onClick.AddListener(() => GameController.I.Pause());
            var restart = UiKit.Button(_hud, "Restart", null, Palette.UiSage, new Vector2(120, 120), 40, "restart");
            UiKit.Place((RectTransform)restart.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(120, 120));
            restart.onClick.AddListener(() => GameController.I.RestartLevel());
            var hint = UiKit.Button(_hud, "Hint", null, Palette.UiMustard, new Vector2(120, 120), 40, "hint", Palette.Ink);
            UiKit.Place((RectTransform)hint.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -30), new Vector2(120, 120));
            hint.onClick.AddListener(() => GameController.I.Hint());

            var titleCard = UiKit.Card(_hud, "TitleCard", Palette.WithAlpha(Palette.UiPaper, 0.95f), out _, false);
            UiKit.Place(titleCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60, -30), new Vector2(520, 130));
            _hudId = UiKit.Label(titleCard, "Id", "1-1", 34, Palette.InkSoft);
            UiKit.Place(_hudId.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(500, 44));
            _hudTitle = UiKit.Label(titleCard, "Title", "First Nap", 52, Palette.Ink);
            UiKit.Place(_hudTitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(500, 70));
            _hudTitle.enableAutoSizing = true; _hudTitle.fontSizeMin = 30; _hudTitle.fontSizeMax = 52;

            _pawsChip = UiKit.Card(_hud, "Paws", Palette.WithAlpha(Palette.UiPaper, 0.95f), out _, false);
            UiKit.Place(_pawsChip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60, -182), new Vector2(460, 84));
            var pawIcon = UiKit.Image(_pawsChip, "Icon", Palette.Accent, UiKit.Icon("paw"));
            UiKit.Place(pawIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22, 0), new Vector2(56, 56));
            _pawsText = UiKit.Label(_pawsChip, "Text", "Helping Paws: 1", 38, Palette.Ink, true, TextAlignmentOptions.Left);
            _pawsText.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(_pawsText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92, 0), new Vector2(350, 70));

            _tipCard = UiKit.Card(_hud, "Tip", Palette.WithAlpha(Palette.UiPaper, 0.96f), out var tipFace, true);
            UiKit.Place(_tipCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -290), new Vector2(940, 150));
            _tipText = UiKit.Label(_tipCard, "Text", "", 42, Palette.Ink, false);
            UiKit.Stretch(_tipText.rectTransform, 40, 16, 40, 16);
            var tipBtn = tipFace.gameObject.AddComponent<UnityEngine.UI.Button>();
            tipBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            tipBtn.onClick.AddListener(HideTip);

            _wishCard = UiKit.Card(_hud, "WishCard", Palette.WithAlpha(Palette.UiPaper, 0.97f), out var wishFace, true);
            UiKit.Place(_wishCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -290), new Vector2(940, 150));
            _wishIcon = UiKit.Image(_wishCard, "Icon", Color.white, null);
            UiKit.Place(_wishIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 0), new Vector2(100, 100));
            _cardText = UiKit.Label(_wishCard, "Text", "", 40, Palette.Ink, false, TextAlignmentOptions.Left);
            UiKit.Stretch(_cardText.rectTransform, 150, 14, 30, 14);
            var cardBtn = wishFace.gameObject.AddComponent<UnityEngine.UI.Button>();
            cardBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            cardBtn.onClick.AddListener(() => _wishCard.gameObject.SetActive(false));

            _toast = UiKit.Card(_hud, "Toast", Palette.WithAlpha(Palette.Ink, 0.88f), out _, false);
            UiKit.Place(_toast, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(900, 110));
            _toastText = UiKit.Label(_toast, "Text", "", 38, Palette.Paper, false);
            UiKit.Stretch(_toastText.rectTransform, 30, 10, 30, 10);
            _toast.SetParent(_safe, false);
        }

        // ------------------------------------------------------------------ build: win
        void BuildWin()
        {
            _win = UiKit.Rect("Win", _safe);
            UiKit.Stretch(_win);
            UiKit.Scrim(_win, 0.35f).rectTransform.offsetMin = new Vector2(-400, -400);
            _winCard = UiKit.Card(_win, "Card", Palette.UiPaper, out _, true);
            UiKit.Place(_winCard, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 780));
            var heart = UiKit.Image(_winCard, "Heart", Palette.Heart, UiKit.Icon("heart"));
            UiKit.Place(heart.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(150, 150));
            _winTitle = UiKit.Label(_winCard, "Title", "Purrfect!", 120, Palette.Accent);
            UiKit.Place(_winTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(820, 150));
            _winSub = UiKit.Label(_winCard, "Sub", "", 44, Palette.Ink, false);
            UiKit.Place(_winSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -250), new Vector2(760, 150));
            _nextBtn = UiKit.Button(_winCard, "Next", "Next quilt", Palette.UiButton, new Vector2(600, 130), 56);
            UiKit.Place((RectTransform)_nextBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 190), new Vector2(600, 130));
            _nextBtn.onClick.AddListener(() => GameController.I.NextLevel());
            _nextLabel = _nextBtn.GetComponentInChildren<TextMeshProUGUI>();
            var levels = UiKit.Button(_winCard, "Levels", "All quilts", Palette.UiSage, new Vector2(420, 110), 46);
            UiKit.Place((RectTransform)levels.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(420, 110));
            levels.onClick.AddListener(() => GameController.I.GoToLevelSelect());
        }

        // ------------------------------------------------------------------ build: pause & settings
        void BuildPause()
        {
            _pause = UiKit.Rect("Pause", _safe);
            UiKit.Stretch(_pause);
            UiKit.Scrim(_pause, 0.6f).rectTransform.offsetMin = new Vector2(-400, -400);
            var card = UiKit.Card(_pause, "Card", Palette.UiPaper, out _, true);
            UiKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 1080));
            var t = UiKit.Label(card, "Title", "Paused", 96, Palette.Ink);
            UiKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(700, 120));
            var resume = UiKit.Button(card, "Resume", "Keep napping", Palette.UiButton, new Vector2(620, 130), 54);
            UiKit.Place((RectTransform)resume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(620, 130));
            resume.onClick.AddListener(() => GameController.I.Resume());
            var restart = UiKit.Button(card, "Restart", "Start over", Palette.UiSage, new Vector2(620, 120), 50);
            UiKit.Place((RectTransform)restart.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -350), new Vector2(620, 120));
            restart.onClick.AddListener(() => { GameController.I.Resume(); GameController.I.RestartLevel(); });
            var levels = UiKit.Button(card, "Levels", "All quilts", Palette.UiSage, new Vector2(620, 120), 50);
            UiKit.Place((RectTransform)levels.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -500), new Vector2(620, 120));
            levels.onClick.AddListener(() => GameController.I.GoToLevelSelect());
            AddToggles(card, -660);
        }

        void BuildSettings()
        {
            _settings = UiKit.Rect("Settings", _safe);
            UiKit.Stretch(_settings);
            UiKit.Scrim(_settings, 0.6f).rectTransform.offsetMin = new Vector2(-400, -400);
            var card = UiKit.Card(_settings, "Card", Palette.UiPaper, out _, true);
            UiKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 900));
            var t = UiKit.Label(card, "Title", "Settings", 90, Palette.Ink);
            UiKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(700, 120));
            AddToggles(card, -190);
            var reset = UiKit.Button(card, "Reset", "Reset progress", Palette.UiLocked, new Vector2(560, 110), 44, null, Palette.Ink);
            UiKit.Place((RectTransform)reset.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 190), new Vector2(560, 110));
            _resetLabel = reset.GetComponentInChildren<TextMeshProUGUI>();
            reset.onClick.AddListener(() =>
            {
                if (_resetArmed > 0f) { SaveData.ResetProgress(); _resetArmed = 0f; _resetLabel.text = "Progress cleared"; RefreshTitle(); }
                else { _resetArmed = 3f; _resetLabel.text = "Tap again to confirm"; }
            });
            var close = UiKit.Button(card, "Close", "Done", Palette.UiButton, new Vector2(440, 120), 52);
            UiKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(440, 120));
            close.onClick.AddListener(() => ShowSettings(false));
        }

        void AddToggles(RectTransform card, float top)
        {
            AddToggle(card, top, "Music", "music", () => SaveData.Music, v => SaveData.Music = v);
            AddToggle(card, top - 130, "Sounds", "sound", () => SaveData.Sfx, v => SaveData.Sfx = v);
            AddToggle(card, top - 260, "Haptics", "vibrate", () => SaveData.Haptics, v => SaveData.Haptics = v);
        }

        void AddToggle(RectTransform card, float y, string label, string icon, Func<bool> get, Action<bool> set)
        {
            var row = UiKit.Rect(label + "Row", card);
            UiKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(640, 110));
            var hit = UiKit.Image(row, "Hit", new Color(0, 0, 0, 0), null, true);
            UiKit.Stretch(hit.rectTransform);
            var ic = UiKit.Image(row, "Icon", Palette.Ink, UiKit.Icon(icon));
            UiKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10, 0), new Vector2(70, 70));
            var l = UiKit.Label(row, "Label", label, 52, Palette.Ink, true, TextAlignmentOptions.Left);
            UiKit.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110, 0), new Vector2(330, 90));
            var track = UiKit.Image(row, "Track", Palette.UiSage, UiKit.Pill);
            UiKit.Place(track.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10, 0), new Vector2(170, 90));
            var knob = UiKit.Image(track.rectTransform, "Knob", Palette.Paper, UiKit.Circle);
            UiKit.Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(45, 0), new Vector2(72, 72));
            var tg = new Toggle { get = get, set = set, track = track, knob = knob.rectTransform };
            _toggles.Add(tg);
            var btn = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = hit;
            btn.transition = UnityEngine.UI.Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                tg.set(!tg.get());
                GameAudio.I?.Click();
                Haptics.Light();
                RefreshToggles();
            });
        }

        void RefreshToggles()
        {
            foreach (var t in _toggles)
            {
                bool on = t.get();
                t.track.color = on ? Palette.UiSage : Palette.UiLocked;
                t.knob.anchoredPosition = new Vector2(on ? 125 : 45, 0);
            }
        }

        // ------------------------------------------------------------------ screens
        public void HideAll()
        {
            _title.gameObject.SetActive(false);
            _select.gameObject.SetActive(false);
            _hud.gameObject.SetActive(false);
            _win.gameObject.SetActive(false);
            _pause.gameObject.SetActive(false);
            _settings.gameObject.SetActive(false);
            _toast.gameObject.SetActive(false);
        }

        public void ShowTitle()
        {
            HideAll();
            _title.gameObject.SetActive(true);
            RefreshTitle();
        }

        void RefreshTitle()
        {
            int done = SaveData.DoneCount();
            _progressText.text = done == 0 ? "30 quilts · 14 sleepy cats" : $"{done} of {LevelData.All.Length} quilts tucked in";
        }

        public void ShowLevelSelect()
        {
            HideAll();
            RefreshSelect();
            _select.gameObject.SetActive(true);
            StartCoroutine(Pop(_select, 0.25f, 0.96f));
        }

        public void ShowHud(LevelDef def, int paws)
        {
            HideAll();
            _hud.gameObject.SetActive(true);
            _hudId.text = "Quilt " + def.id;
            _hudTitle.text = def.title;
            _tipCard.gameObject.SetActive(false);
            _wishCard.gameObject.SetActive(false);
            SetPaws(paws, def.paws);
            if (!string.IsNullOrEmpty(def.tip)) ShowTip(def.tip);
        }

        public void SetPaws(int left, int total)
        {
            _pawsChip.gameObject.SetActive(total > 0);
            _pawsText.text = "Helping Paws: " + left;
        }

        public void PulsePaws()
        {
            if (_pawsChip.gameObject.activeSelf) StartCoroutine(Pop(_pawsChip, 0.3f, 1.25f));
        }

        public void ShowTip(string text)
        {
            if (_tipCo != null) StopCoroutine(_tipCo);
            _wishCard.gameObject.SetActive(false);
            _tipText.text = text;
            _tipCard.gameObject.SetActive(true);
            _tipCo = StartCoroutine(TipRoutine());
        }

        IEnumerator TipRoutine()
        {
            yield return Pop(_tipCard, 0.35f, 0.6f);
            yield return new WaitForSecondsRealtime(7f);
            HideTip();
        }

        public void HideTip()
        {
            if (_tipCo != null) StopCoroutine(_tipCo);
            _tipCo = null;
            _tipCard.gameObject.SetActive(false);
        }

        public void ShowWishCard(string text, TexGen.Icon icon, bool met)
        {
            HideTip();
            if (_cardCo != null) StopCoroutine(_cardCo);
            _cardText.text = text + (met ? "\n<color=#4E9A6A>Happy!</color>" : "");
            var tex = TexGen.Icons;
            var r = TexGen.IconRect(icon);
            _wishIcon.sprite = Sprite.Create(tex, new UnityEngine.Rect(r.x * tex.width, r.y * tex.height, (r.z - r.x) * tex.width, (r.w - r.y) * tex.height), new Vector2(0.5f, 0.5f), 100f);
            _wishCard.gameObject.SetActive(true);
            _cardCo = StartCoroutine(CardRoutine());
        }

        IEnumerator CardRoutine()
        {
            yield return Pop(_wishCard, 0.3f, 0.7f);
            yield return new WaitForSecondsRealtime(3.5f);
            _wishCard.gameObject.SetActive(false);
        }

        public void Toast(string text)
        {
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastText.text = text;
            _toast.gameObject.SetActive(true);
            _toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            yield return Pop(_toast, 0.25f, 0.8f);
            yield return new WaitForSecondsRealtime(2.4f);
            _toast.gameObject.SetActive(false);
        }

        public void ShowWin(LevelDef def, bool hasNext, int catCount)
        {
            _hud.gameObject.SetActive(false);
            _win.gameObject.SetActive(true);
            string[] lines = { "Everyone found the perfect spot.", "All {0} cats are purring.", "Nap time achieved!", "Snug as can be." };
            string line = string.Format(lines[Mathf.Abs(def.id.GetHashCode()) % lines.Length], catCount);
            _winSub.text = hasNext ? line : "You tucked in every cat on every quilt.\nThank you for playing!";
            _winTitle.text = hasNext ? "Purrfect!" : "All done!";
            _nextBtn.gameObject.SetActive(hasNext);
            StartCoroutine(Pop(_winCard, 0.45f, 0f));
        }

        public void ShowPause(bool show)
        {
            _pause.gameObject.SetActive(show);
            if (show) { RefreshToggles(); StartCoroutine(Pop((RectTransform)_pause.Find("Card"), 0.3f, 0.8f)); }
        }

        public void ShowSettings(bool show)
        {
            _settings.gameObject.SetActive(show);
            if (show) { RefreshToggles(); StartCoroutine(Pop((RectTransform)_settings.Find("Card"), 0.3f, 0.8f)); }
        }

        IEnumerator Pop(RectTransform rt, float duration, float from)
        {
            if (rt == null) yield break;
            yield return Ease.Tween(duration, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, t), Ease.OutBack);
        }

        // milestone flash: accent overlay 0.6 -> 0 over 100 ms
        public void Flash()
        {
            StartCoroutine(Ease.Tween(0.12f, t => _flash.alpha = Mathf.Lerp(0.6f, 0f, t), Ease.OutCubic));
        }

        public void Transition(Action mid)
        {
            StartCoroutine(TransitionRoutine(mid));
        }

        IEnumerator TransitionRoutine(Action mid)
        {
            _fade.blocksRaycasts = true;
            float a0 = _fade.alpha;
            yield return Ease.Tween(0.3f * (1f - a0), t => _fade.alpha = Mathf.Lerp(a0, 1f, t), Ease.OutCubic);
            mid?.Invoke();
            yield return null;
            yield return null;
            yield return Ease.Tween(0.35f, t => _fade.alpha = 1f - t, Ease.OutCubic);
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;
        }

        public static string WishText(CatView cat, Wish w, IList<CatView> all)
        {
            string n = cat.Def.name;
            string o = (w.other >= 0 && w.other < all.Count) ? all[w.other].Def.name : "a friend";
            switch (w.type)
            {
                case WishType.Sun: return $"<b>{n}</b> wants to nap in a warm sunbeam.";
                case WishType.Shade: return $"<b>{n}</b> wants to stay out of the sun.";
                case WishType.Pillow: return $"<b>{n}</b> wants to rest its head on a pillow.";
                case WishType.Friend: return $"<b>{n}</b> wants to cuddle up next to <b>{o}</b>.";
                case WishType.Avoid: return $"<b>{n}</b> is grumpy. Keep <b>{o}</b> away!";
                case WishType.Yarn: return $"<b>{n}</b> wants to lie right next to the yarn ball.";
                default: return $"<b>{n}</b> wants to be snug, away from the quilt's edge.";
            }
        }
    }
}
