using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The game shell, built in code with uGUI + TextMeshPro in a chunky sticker style: bouncy logo, big 3D buttons,
    // ribbons, star ratings, polka-dot panels and a paw-print transition.
    public sealed partial class GameUI : MonoBehaviour
    {
        public static GameUI I;

        static readonly Color Green = Palette.Hex("#58CC6E");
        static readonly Color Grape = Palette.Hex("#9B7BFF");
        static readonly Color Sky = Palette.Hex("#5AA9FF");
        static readonly Color Pink = Palette.Hex("#FF7AA2");

        Canvas _canvas;
        RectTransform _safe;
        CanvasGroup _fade, _flash;
        RectTransform _fadePaw;
        RectTransform _title, _hud, _win, _pause, _settings;
        TextMeshProUGUI _logoText, _hudId, _hudTitle, _pawsText, _tipText, _cardText, _toastText, _winSub, _titleStars;
        RectTransform _logo, _playBtn, _pawsChip, _tipCard, _wishCard, _toast, _winCard, _winRibbon, _scrollContent;
        GameObject _logoBlink;
        float _logoBlinkTimer = 2.5f, _logoBlinkT = -1f;
        TextMeshProUGUI _winRibbonText;
        Image _wishIcon, _tipAvatar;
        Button _nextBtn;
        readonly Image[] _winStars = new Image[3];
        readonly List<ChapterHeader> _chapters = new List<ChapterHeader>();
        readonly List<ToggleRow> _toggles = new List<ToggleRow>();
        Coroutine _tipCo, _cardCo, _toastCo, _winCo;
        Rect _lastSafe;
        float _resetArmed;
        TextMeshProUGUI _resetLabel;

        sealed class LevelButton { public int index; public Button button; public Image face, lip; public TextMeshProUGUI num; public Image lockIcon; public Image[] stars; }
        sealed class ChapterHeader { public int chapter; public TextMeshProUGUI progress; }
        sealed class ToggleRow { public Func<bool> get; public Action<bool> set; public Image track; public RectTransform knob; public bool shown, on; }
        readonly List<RectTransform> _hudDrop = new List<RectTransform>();
        readonly Dictionary<RectTransform, Coroutine> _modalCo = new Dictionary<RectTransform, Coroutine>();
        bool _tipTyping;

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
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _scaler = scaler;
            go.AddComponent<GraphicRaycaster>();

            _safe = UiKit.Rect("SafeArea", go.transform);
            UiKit.Stretch(_safe);
            BuildTitle();
            BuildHud();
            BuildWin();
            BuildPause();
            BuildSettings();
            var flash = UiKit.Image(go.transform, "Flash", Color.Lerp(Palette.Accent, Palette.Sun, 0.6f), null, false);
            UiKit.Stretch(flash.rectTransform);
            _flash = flash.gameObject.AddComponent<CanvasGroup>();
            _flash.alpha = 0f; _flash.blocksRaycasts = false; _flash.interactable = false;

            // the curtain between screens closes and opens around a paw print (GameUI22.cs)
            var fade = UiKit.Rect("Fade", go.transform);
            UiKit.Stretch(fade);
            BuildPawCurtain(fade);
            _fade = fade.gameObject.AddComponent<CanvasGroup>();
            _fade.alpha = 1f;
            _fade.blocksRaycasts = true;
            HideAll();
            ApplySafeArea();
            ApplyHanded();                              // GameUI9.cs
            if (SaveData.BigText) ApplyTextScale(true);
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.width != _lastW || Screen.height != _lastH) { _lastW = Screen.width; _lastH = Screen.height; ApplySafeArea(); }
            if (SaveData.BigText && Time.unscaledTime > _textScanAt) { _textScanAt = Time.unscaledTime + 1f; ApplyTextScale(false); }
            float t = Time.unscaledTime;
            if (_title.gameObject.activeSelf)
            {
                _logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.5f);
                if (_logoText != null) AnimateLogo(t);
                if (_logoBlink != null) BlinkLogo();
                SeasonTick();
            }
            if (_resetArmed > 0f)
            {
                _resetArmed -= Time.unscaledDeltaTime;
                if (_resetArmed <= 0f && _resetLabel != null) _resetLabel.text = "Reset progress";
            }
        }

        // the cat in the logo is awake: it blinks now and then, its eyes follow a finger on the title (or wander by
        // themselves), and it squeezes them shut with joy when it is tapped. Each pose is a patch laid over its face.
        void BlinkLogo()
        {
            float dt = Time.unscaledDeltaTime;
            string pose = "";
            _logoHappy -= dt;
            _logoBlinkTimer -= dt;
            if (_logoBlinkTimer < 0f) { _logoBlinkT = 0.14f; _logoBlinkTimer = UnityEngine.Random.Range(2.4f, 5.5f); }
            _logoBlinkT -= dt;
            var ptr = UnityEngine.InputSystem.Pointer.current;
            if (ptr != null && ptr.press.isPressed && !AnyPanelOpen())
            {
                Vector2 at = RectTransformUtility.WorldToScreenPoint(_canvas.worldCamera, _logoFace.rectTransform.position);
                Vector2 d = ptr.position.ReadValue() - at;
                float size = Mathf.Max(20f, Screen.width * 0.06f);
                if (d.magnitude < size) { if (_logoHappy < -0.6f) { _logoHappy = 1.1f; GameAudio.I?.Trill(1.08f, 5); Haptics.Light(); } }
                else _logoLook = Mathf.Abs(d.x) > Mathf.Abs(d.y) * 0.9f ? (d.x < 0f ? "left" : "right") : d.y < 0f ? "down" : "up";
                _logoLookT = 1.2f;
            }
            else
            {
                _logoLookT -= dt;
                if (_logoLookT < 0f)
                {
                    // on its own: mostly straight ahead, now and then a glance aside or down at the sleeping cats
                    _logoLookT = UnityEngine.Random.Range(1.4f, 3.2f);
                    float r = UnityEngine.Random.value;
                    _logoLook = r < 0.55f ? "" : r < 0.7f ? "left" : r < 0.78f ? "right" : "down";
                }
            }
            pose = _logoHappy > 0f ? "happy" : _logoBlinkT > 0f ? "sleep" : _logoLook;
            if (pose == _logoPose) return;
            _logoPose = pose;
            var tex = pose.Length > 0 ? Art.Tex("Art/Logo_" + pose) : null;
            if (tex != null) _logoFace.texture = tex;
            _logoBlink.SetActive(tex != null);
        }
        RawImage _logoFace;
        string _logoPose = "", _logoLook = "";
        float _logoHappy = -1f, _logoLookT = 2f;

        void AnimateLogo(float time)
        {
            var txt = _logoText;
            txt.ForceMeshUpdate();
            var ti = txt.textInfo;
            for (int i = 0; i < ti.characterCount; i++)
            {
                var ci = ti.characterInfo[i];
                if (!ci.isVisible) continue;
                var verts = ti.meshInfo[ci.materialReferenceIndex].vertices;
                int vi = ci.vertexIndex;
                float ph = time * 2.6f + i * 0.55f;
                Vector3 c = (verts[vi] + verts[vi + 2]) * 0.5f;
                var q = Quaternion.Euler(0, 0, Mathf.Sin(ph + 1.3f) * 4f);
                Vector3 up = Vector3.up * (Mathf.Sin(ph) * 10f);
                for (int k = 0; k < 4; k++) verts[vi + k] = c + q * (verts[vi + k] - c) + up;
            }
            txt.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        // on a wide screen (tablet, foldable, landscape window) the UI keeps its full height and gains width, so
        // nothing tall (cards, the map) is cut off; phones split the difference as before
        CanvasScaler _scaler;
        int _lastW, _lastH;
        void ApplySafeArea()
        {
            _lastSafe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            if (_scaler != null) _scaler.matchWidthOrHeight = (float)Screen.width / Screen.height > 0.7f ? 1f : 0.5f;
            _safe.anchorMin = new Vector2(_lastSafe.xMin / Screen.width, _lastSafe.yMin / Screen.height);
            _safe.anchorMax = new Vector2(_lastSafe.xMax / Screen.width, _lastSafe.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }

        // How far down the screen the in-level HUD row reaches, as a height of the whole screen (1 = the very top).
        // The chips hang off the top of the safe area, so a notch or a status bar pushes them further down the screen;
        // the camera (GameController.FrameCamera) has to know that, or the quilt's top row ends up hidden behind the
        // Helping Paws badge and the cat faces.
        public const float HudDepth = 272f;     // canvas units down to the lowest chip: CatStrip -186+70, Paws -180+78, Scene -178+90

        public float HudBottomViewport()
        {
            float h = Mathf.Max(1f, Screen.height);
            float scale = _canvas != null ? _canvas.scaleFactor : 1f;
            return Mathf.Clamp01((Screen.safeArea.yMax - (HudDepth + ExtraHud()) * scale) / h);
        }

        // the phone's own bar at the bottom: the waiting cats stay above it
        public float SafeBottomViewport() => Mathf.Clamp01(Screen.safeArea.yMin / Mathf.Max(1f, Screen.height));

        public bool PointerOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _hits.Clear();
            EventSystem.current.RaycastAll(ped, _hits);
            return _hits.Count > 0;
        }

        static RectTransform RT(Component c) => (RectTransform)c.transform;

        static void SetButtonColor(Button b, Color c)
        {
            var face = b.transform.Find("Top/Face")?.GetComponent<Image>();
            var lip = b.transform.Find("Lip")?.GetComponent<Image>();
            if (face != null) face.color = c;
            if (lip != null) lip.color = UiKit.Shade(c, -0.28f);
        }

        static Color ChapterColor(int ch) => ch == 2 ? Palette.Hex("#FFA43D") : (ch == 3 ? Grape : (ch == 4 ? Palette.Hex("#2FC4B2") : Palette.Hex("#FF8FA3")));
        static Color ChapterFace(int ch) => ch == 2 ? Palette.Hex("#FFF4DA") : (ch == 3 ? Palette.Hex("#EEEBFF") : (ch == 4 ? Palette.Hex("#E3F8F3") : Palette.Hex("#FFF0E6")));
        static string ChapterIcon(int ch) => ch == 2 ? "cloudsun" : (ch == 3 ? "moon" : (ch == 4 ? "teddy" : "sun"));

        // ------------------------------------------------------------------ build: title
        void BuildTitle()
        {
            _title = UiKit.Rect("Title", _safe);
            UiKit.Stretch(_title);

            _logo = UiKit.Rect("Logo", _title);
            var logoTex = Art.Tex("Art/Logo");
            if (logoTex != null)
            {
                // the drawn wordmark (Tools/Logo/nyatto_logo.py): "Nyatto" in mosaic letters, with the app icon's tuxedo kitten
                // peeking over the "o" (head behind the letters, paws on the o's rim). It sits a little left of centre so the cat
                // clears the settings button; its bottom edge stays where the old, wider wordmark's was (368 below the top), so it
                // grows upward and keeps clear of the subtitle ribbon.
                const float w = 760f;
                float lh0 = w * logoTex.height / logoTex.width;
                UiKit.Place(_logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -470 + lh0 * 0.5f), new Vector2(w, lh0));
                var img = _logo.gameObject.AddComponent<RawImage>();
                img.texture = logoTex;
                img.raycastTarget = false;
                _logo.gameObject.AddComponent<UiWave>();

                // closed-eye patch over the cat's head; its box inside the logo comes from logo.py
                var blinkTex = Art.Tex("Art/Logo_sleep");
                var boxText = Resources.Load<TextAsset>("Art/LogoBlinkBox");
                string[] f = boxText != null ? boxText.text.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries) : null;
                if (blinkTex != null && f != null && f.Length >= 6
                    && float.TryParse(f[0], out float x0) && float.TryParse(f[1], out float y0) && float.TryParse(f[2], out float x1)
                    && float.TryParse(f[3], out float y1) && float.TryParse(f[4], out float lw) && float.TryParse(f[5], out float lh) && lw > 0f && lh > 0f)
                {
                    var b = UiKit.Rect("Blink", _logo);
                    b.anchorMin = new Vector2(x0 / lw, 1f - y1 / lh);
                    b.anchorMax = new Vector2(x1 / lw, 1f - y0 / lh);
                    b.offsetMin = b.offsetMax = Vector2.zero;
                    var bi = b.gameObject.AddComponent<RawImage>();
                    bi.texture = blinkTex;
                    bi.raycastTarget = false;
                    var wave = b.gameObject.AddComponent<UiWave>();
                    wave.U0 = x0 / lw; wave.U1 = x1 / lw;
                    _logoFace = bi;
                    _logoBlink = b.gameObject;
                    _logoBlink.SetActive(false);
                }
            }
            else
            {
                // fallback: plain rainbow lettering
                UiKit.Place(_logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(980, 220));
                string[] cols = { "#FF8FA3", "#FFC83D", "#7FD6C2", "#8CB8FF", "#C7A6F7", "#FFB38A", "#FF8FA3", "#FFC83D", "#7FD6C2", "#8CB8FF" };
                string word = "Nyatto", rich = "";
                for (int i = 0; i < word.Length; i++) rich += $"<color={cols[i % cols.Length]}>{word[i]}</color>";
                _logoText = UiKit.Title(_logo, "LogoText", rich, 184);
                UiKit.Stretch(_logoText.rectTransform);
                var paw = UiKit.Image(_logo, "Paw", Pink, UiKit.Icon("paw"));
                UiKit.Place(paw.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30, -20), new Vector2(92, 92));
                paw.rectTransform.localRotation = Quaternion.Euler(0, 0, -18);
                var paw2 = UiKit.Image(_logo, "Paw2", Palette.Hex("#FFC83D"), UiKit.Icon("paw"));
                UiKit.Place(paw2.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(40, 20), new Vector2(64, 64));
                paw2.rectTransform.localRotation = Quaternion.Euler(0, 0, 22);
            }

            BuildDock();            // GameUI18.cs: Play and the row under it
            var gear = UiKit.RoundButton(_title, "Settings", "gear", Palette.UiSage, 128);
            UiKit.Place(RT(gear), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(128, 128));
            gear.onClick.AddListener(() => ShowSettings(true));
            BuildSeason();          // GameUI11.cs: lanterns, snow, petals, birthdays
        }

        // ------------------------------------------------------------------ build: HUD
        void BuildHud()
        {
            _hud = UiKit.Rect("Hud", _safe);
            UiKit.Stretch(_hud);
            var menu = UiKit.RoundButton(_hud, "Menu", "pause", Palette.UiButton, 124);
            UiKit.Place(RT(menu), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(124, 124));
            menu.onClick.AddListener(() => GameController.I.Pause());
            // top right: undo (starting over is in the pause menu)
            var undo = UiKit.RoundButton(_hud, "Undo", "undo", Palette.UiSage, 124);
            UiKit.Place(RT(undo), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(124, 124));
            undo.onClick.AddListener(() => GameController.I.Undo());
            _undoBtn = undo;
            var hint = UiKit.Button(_hud, "Hint", null, Palette.UiMustard, new Vector2(124, 124), 40, "bulb", Color.white, true);
            UiKit.Place(RT(hint), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-166, -28), new Vector2(124, 124));
            hint.onClick.AddListener(() => GameController.I.Hint());
            _hudDrop.Clear();
            _hudDrop.Add(RT(menu)); _hudDrop.Add(RT(hint)); _hudDrop.Add(RT(undo));
            _hintBtn = hint;
            BuildRedo();            // GameUI18.cs
            BuildStudioHud();       // GameUI15.cs: the Nap Studio's camera and "Change scene" sticker

            // the in-level signs wear the same lettering as the menus: white with an ink outline on coloured stickers
            var titleCard = UiKit.Card(_hud, "TitleCard", Pink, out _, false);
            _titleCard = titleCard;
            UiKit.Place(titleCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-70, -28), new Vector2(480, 132));
            _hudId = UiKit.Sticker(titleCard, "Id", "Level 1-1", 31);
            _hudId.color = Palette.Hex("#FFF1B8");
            _hudId.textWrappingMode = TextWrappingModes.NoWrap;
            _hudId.enableAutoSizing = true; _hudId.fontSizeMin = 20; _hudId.fontSizeMax = 31;
            UiKit.Place(_hudId.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(450, 42));
            _hudTitle = UiKit.Title(titleCard, "Title", "First Nap", 54);
            UiKit.Place(_hudTitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(450, 70));
            _hudTitle.enableAutoSizing = true; _hudTitle.fontSizeMin = 30; _hudTitle.fontSizeMax = 54;
            _hudTitle.textWrappingMode = TextWrappingModes.NoWrap;

            _hudDrop.Insert(1, titleCard);
            BuildPawsBadge();   // GameUI4.cs
            BuildWishStrip();   // GameUI8.cs: the cats' faces under the HUD row

            _bonusChip = UiKit.Chip(_hud, "Bonus", "star", Color.white, "", out _bonusText, 72, Palette.UiButton);
            UiKit.Place(_bonusChip, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(900, 72));
            _bonusText.enableAutoSizing = true; _bonusText.fontSizeMin = 20; _bonusText.fontSizeMax = 36;
            _bonusIcon = _bonusChip.Find("Icon").GetComponent<Image>();

            _tipCard = BuildTopTip("Tip", out _tipText, out _tipAvatar);     // GameUI5.cs; it talks from the speech slot (GameUI17.cs)
            var tipBtn = _tipCard.gameObject.AddComponent<Button>();
            tipBtn.transition = Selectable.Transition.None;
            tipBtn.targetGraphic = _tipCard.Find("Bubble/Outline").GetComponent<Image>();
            tipBtn.onClick.AddListener(TapTip);

            _wishCard = BuildTopTip("WishCard", out _cardText, out _wishIcon);
            var cardBtn = _wishCard.gameObject.AddComponent<Button>();
            cardBtn.transition = Selectable.Transition.None;
            cardBtn.targetGraphic = _wishCard.Find("Bubble/Outline").GetComponent<Image>();
            cardBtn.onClick.AddListener(() => _wishCard.gameObject.SetActive(false));
            BuildCoach();       // GameUI5.cs: first-level coach notes

            _toast = UiKit.Rect("Toast", _safe);
            UiKit.Place(_toast, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(920, 116));
            var tsh = UiKit.Image(_toast, "Shadow", Palette.WithAlpha(Palette.Shadow, 0.35f), UiKit.Shadow);
            UiKit.Stretch(tsh.rectTransform, -12, 4, -12, -22);
            var tbg = UiKit.Image(_toast, "Bg", Palette.WithAlpha(Palette.Hex("#3A2448"), 0.94f), UiKit.RoundSmall);
            UiKit.Stretch(tbg.rectTransform);
            Stitches.Add(_toast, Palette.WithAlpha(Color.white, 0.35f), 22f, 10f, 0.8f);
            _toastText = UiKit.Label(_toast, "Text", "", 38, Palette.Paper, false);
            UiKit.Stretch(_toastText.rectTransform, 44, 10, 44, 10);
            _toastText.enableAutoSizing = true; _toastText.fontSizeMin = 22; _toastText.fontSizeMax = 38;
        }

        // ------------------------------------------------------------------ build: pause & settings
        RectTransform Modal(string name, string title, Color ribbon, float height, out RectTransform root)
        {
            root = UiKit.Rect(name, _safe);
            UiKit.Stretch(root);
            UiKit.Scrim(root, 0.55f).rectTransform.offsetMin = new Vector2(-400, -400);
            var card = UiKit.Card(root, "Card", Palette.UiPaper, out _, true, true);
            UiKit.Place(card, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, height));
            var rib = UiKit.Ribbon(card, "Ribbon", title, ribbon, 560, 130, 76);
            UiKit.Place(rib, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(560, 130));
            return card;
        }

        RectTransform _settingsCard;
        float _settingsTall;
        void BuildSettings()
        {
            int rows = Notify.Supported ? 8 : 7;
            const float top = -112f, step = 116f;
            var card = Modal("Settings", "Settings", Sky, 112f + rows * step + 452f, out _settings);
            _settingsCard = card; _settingsTall = card.sizeDelta.y;
            BuildUnlockRow(card, 316);
            AddSlider(card, top, "Music", "music", () => SaveData.MusicVol, v => SaveData.MusicVol = v);
            AddSlider(card, top - step, "Sounds", "sound", () => SaveData.SfxVol, v => SaveData.SfxVol = v);
            AddToggle(card, top - 2 * step, "Haptics", "vibrate", () => SaveData.Haptics, v => SaveData.Haptics = v);
            AddToggle(card, top - 3 * step, "Larger text", "text", () => SaveData.BigText, v => { SaveData.BigText = v; ApplyTextScale(true); });
            AddToggle(card, top - 4 * step, "Left-handed", "hand", () => SaveData.LeftHanded, v => { SaveData.LeftHanded = v; ApplyHanded(); });
            AddToggle(card, top - 5 * step, "Battery saver", "moon", () => SaveData.Saver, v => SaveData.Saver = v);
            if (Notify.Supported) AddToggle(card, top - 6 * step, "Daily reminder", "heart", () => SaveData.Reminder, v => { SaveData.Reminder = v; Notify.Apply(); });
            BuildLanguageRow(card, top - (rows - 1) * step);
            var about = UiKit.Button(card, "About", "About", Palette.UiSage, new Vector2(300, 112), 46, "heart");
            UiKit.Place(RT(about), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-218, 188), new Vector2(300, 112));
            about.onClick.AddListener(() => ShowAbout(true));
            var reset = UiKit.Button(card, "Reset", "Reset progress", Palette.UiLocked, new Vector2(430, 112), 42, null, Color.white);
            UiKit.Place(RT(reset), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(160, 188), new Vector2(430, 112));
            var resetText = reset.GetComponentInChildren<TextMeshProUGUI>();
            if (resetText != null) { resetText.enableAutoSizing = true; resetText.fontSizeMin = 24; resetText.fontSizeMax = 42; }
            _resetLabel = reset.GetComponentInChildren<TextMeshProUGUI>();
            reset.onClick.AddListener(() =>
            {
                if (_resetArmed > 0f) { SaveData.ResetProgress(); _resetArmed = 0f; _resetLabel.text = "Progress cleared"; RefreshTitle(); }
                else { _resetArmed = 3f; _resetLabel.text = "Tap again to confirm"; }
            });
            var close = UiKit.Button(card, "Close", "Done", Green, new Vector2(440, 128), 60, "check");
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(440, 128));
            close.onClick.AddListener(() => ShowSettings(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        void AddToggles(RectTransform card, float top)
        {
            AddSlider(card, top, "Music", "music", () => SaveData.MusicVol, v => SaveData.MusicVol = v);      // GameUI9.cs
            AddSlider(card, top - 132, "Sounds", "sound", () => SaveData.SfxVol, v => SaveData.SfxVol = v);
            AddToggle(card, top - 264, "Haptics", "vibrate", () => SaveData.Haptics, v => SaveData.Haptics = v);
        }

        void AddToggle(RectTransform card, float y, string label, string icon, Func<bool> get, Action<bool> set)
        {
            var row = UiKit.Rect(label + "Row", card);
            UiKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(660, 112));
            var hit = UiKit.Image(row, "Hit", new Color(0, 0, 0, 0), null, true);
            UiKit.Stretch(hit.rectTransform);
            var badge = UiKit.Image(row, "Badge", UiKit.Line, UiKit.Circle);
            UiKit.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(96, 96));
            var badgeFace = UiKit.Image(badge.transform, "Face", Palette.Hex("#FFE3C7"), UiKit.Circle);
            UiKit.Stretch(badgeFace.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var ic = UiKit.Image(badge.transform, "Icon", UiKit.Line, UiKit.Icon(icon));
            UiKit.Stretch(ic.rectTransform, 22, 22, 22, 22);
            var l = UiKit.Label(row, "Label", label, 54, UiKit.Line, true, TextAlignmentOptions.Left);
            UiKit.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(122, 0), new Vector2(330, 90));
            var trackOl = UiKit.Image(row, "TrackOutline", UiKit.Line, UiKit.RoundSmall);
            UiKit.Place(trackOl.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0, 0), new Vector2(184, 96));
            var track = UiKit.Image(trackOl.transform, "Track", Palette.UiSage, UiKit.RoundSmall, false, 22f / 16f);
            UiKit.Stretch(track.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            Stitches.Add(trackOl.transform, Palette.WithAlpha(Color.white, 0.55f), 22f, UiKit.Outline + 6f, 0.7f);
            var knobOl = UiKit.Image(trackOl.transform, "Knob", UiKit.Line, UiKit.Circle);
            UiKit.Place(knobOl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(48, 0), new Vector2(80, 80));
            var knobFace = UiKit.Image(knobOl.transform, "Face", Color.white, UiKit.Circle);
            UiKit.Stretch(knobFace.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var knobPaw = UiKit.Image(knobOl.transform, "Paw", Palette.WithAlpha(UiKit.Line, 0.75f), UiKit.Icon("paw"));
            UiKit.Stretch(knobPaw.rectTransform, 19f, 18f, 19f, 20f);
            knobPaw.preserveAspect = true;
            var tg = new ToggleRow { get = get, set = set, track = track, knob = knobOl.rectTransform };
            _toggles.Add(tg);
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                bool v = !tg.get();
                tg.set(v);
                GameAudio.I?.Toggle(v);
                Haptics.Light();
                RefreshToggles();
            });
        }

        void RefreshToggles()
        {
            RefreshSliders();       // GameUI9.cs
            foreach (var t in _toggles)
            {
                bool on = t.get();
                t.track.color = on ? Palette.UiSage : Palette.UiLocked;
                bool slide = t.shown && t.on != on && t.knob.gameObject.activeInHierarchy;
                t.shown = true; t.on = on;
                if (!slide) { t.knob.anchoredPosition = new Vector2(on ? 136 : 48, 0); t.knob.localRotation = Quaternion.identity; continue; }
                // the paw button slides over with a bounce and a little roll
                var knob = t.knob;
                float from = knob.anchoredPosition.x, to = on ? 136f : 48f;
                StartCoroutine(Ease.Tween(0.32f, e =>
                {
                    knob.anchoredPosition = new Vector2(Mathf.LerpUnclamped(from, to, e), 0f);
                    knob.localRotation = Quaternion.Euler(0f, 0f, (on ? -1f : 1f) * 120f * e);
                }, Ease.OutBack));
            }
        }

        // ------------------------------------------------------------------ screens
        public void HideAll()
        {
            _title.gameObject.SetActive(false);
            _hud.gameObject.SetActive(false);
            _win.gameObject.SetActive(false);
            _pause.gameObject.SetActive(false);
            _settings.gameObject.SetActive(false);
            _toast.gameObject.SetActive(false);
            HideExtra();
        }

        public void ShowTitle()
        {
            HideAll();
            _title.gameObject.SetActive(true);
            RefreshTitle();
            StartCoroutine(Pop(_logo, 0.6f, 0.4f));
            StartCoroutine(Pop(_playBtn, 0.5f, 0.2f, 0.15f));
            if (!SaveData.HasOwnCat && !SaveData.OwnAsked) StartCoroutine(AskOwnCat());       // GameUI13.cs
        }

        void RefreshTitle()
        {
            RefreshDock();          // GameUI18.cs
            RefreshSeason();
            RefreshNewDots();       // GameUI12.cs
            RefreshShowDot();       // GameUI14.cs
            RefreshHomeDot();       // GameUI16.cs
        }

        public void ShowLevelSelect()
        {
            HideAll();
            ShowMap();
        }

        public void ShowHud(LevelDef def, int paws)
        {
            HideAll();
            _hud.gameObject.SetActive(true);
            var set = GameController.I != null ? GameController.I.Scene : new Setting(Place.Den, DayTime.Morning);
            _hudId.text = (def.id.StartsWith("D-") ? Loc.T("Daily Level") : def.id.StartsWith("S-") ? Loc.T("Cat Show") : Loc.F("Level {0}", def.id)) + "  ·  " + Loc.T(Setting.PlaceName(set.place));
            _hudTitle.text = def.id.StartsWith("D-") ? GameController.I.DailyDate.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) : Loc.T(def.title);
            HideCoach();
            ResetSlot();        // GameUI17.cs
            if (_tipLaterCo != null) { StopCoroutine(_tipLaterCo); _tipLaterCo = null; }
            SetPaws(paws, def.paws);
            for (int i = 0; i < _hudDrop.Count; i++) StartCoroutine(UiFx.DropIn(_hudDrop[i], 0.05f * i, 230f));
            if (_pawsChip.gameObject.activeSelf) StartCoroutine(PawsDrop());
            // the level's tip takes the title card's place in the HUD row once the title has been seen
            if (!string.IsNullOrEmpty(def.tip)) TipLater(Loc.T(def.tip), 1.3f);
            SetupWishStrip();
            StudioHud();            // GameUI15.cs
        }

        // the bonus goal under the quilt: state 0 = still open, 1 = holding right now, 2 = lost for this try
        RectTransform _bonusChip; TextMeshProUGUI _bonusText; Image _bonusIcon;
        public void SetBonus(string text, int state)
        {
            if (_bonusChip == null) return;
            // the bonus tip at the bottom is not shown any more (the third paw still counts it)
            _bonusChip.gameObject.SetActive(false);
            if (true) return;
            _bonusText.text = state == 2 ? "<s>" + text + "</s>" : text;
            _bonusText.alpha = state == 2 ? 0.45f : 1f;
            _bonusIcon.sprite = state == 1 ? UiKit.StarFull : UiKit.StarEmpty;
        }


        IEnumerator PawsDrop()
        {
            yield return UiFx.DropIn(_pawsChip, 0.22f, 300f, 0.45f);
            yield return UiFx.Swing(_pawsChip, PawBadgeTilt, 9f, 1f);
        }

        public void ShowTip(string text)
        {
            if (_tipCo != null) StopCoroutine(_tipCo);
            _tipAgain = null;
            ClaimSlot(_tipCard);
            _tipText.text = text;
            FitSlot(_tipCard, _tipText, text, SlotAvatar + SlotPadR, SlotPadY * 2f);
            var face = GameController.I != null && GameController.I.Cats.Count > 0 ? TexGen.FaceOf(GameController.I.Cats[0].Def) : TexGen.CatFace(0);
            _tipAvatar.sprite = Sprite.Create(face, new UnityEngine.Rect(0, 0, face.width, face.height), new Vector2(0.5f, 0.5f), 100f);
            _tipCard.gameObject.SetActive(true);
            _tipCo = StartCoroutine(TipRoutine());
        }

        IEnumerator TipRoutine()
        {
            var l = Loc.Current;
            bool type = l == null || (!l.rtl && !l.shaped);
            _tipText.maxVisibleCharacters = type ? 0 : 99999;
            StartCoroutine(Pop(_tipCard, 0.4f, 0.5f));
            if (type)
            {
                _tipText.ForceMeshUpdate();
                int total = _tipText.textInfo.characterCount;
                _tipTyping = true;
                float shown = 0f; int last = 0;
                yield return new WaitForSecondsRealtime(0.18f);
                while (_tipTyping && last < total)
                {
                    shown += Time.unscaledDeltaTime * 52f;
                    int now = Mathf.Min(total, Mathf.FloorToInt(shown));
                    for (int c = last; c < now; c++)
                    {
                        var ch = _tipText.textInfo.characterInfo[c].character;
                        if (!char.IsWhiteSpace(ch) && c % 4 == 0) GameAudio.I?.Blip();
                    }
                    last = now;
                    _tipText.maxVisibleCharacters = now;
                    yield return null;
                }
                _tipTyping = false;
                _tipText.maxVisibleCharacters = 99999;
            }
            yield return new WaitForSecondsRealtime(7f);
            HideTip();
        }

        // a tap on the bubble while the cat is still talking shows the whole line; the next tap closes it
        void TapTip()
        {
            if (_tipTyping) { _tipTyping = false; _tipText.maxVisibleCharacters = 99999; return; }
            HideTip();
        }

        public void HideTip()
        {
            if (_tipCo != null) StopCoroutine(_tipCo);
            _tipCo = null;
            _tipTyping = false;
            _tipText.maxVisibleCharacters = 99999;
            _tipCard.gameObject.SetActive(false);
        }

        public void ShowWishCard(string text, TexGen.Icon icon, bool met)
        {
            HideTip();
            _tipAgain = null;
            ClaimSlot(_wishCard);
            if (_cardCo != null) StopCoroutine(_cardCo);
            _cardText.text = text + (met ? "\n<color=#3E9A62>" + Loc.T("Happy!") + "</color>" : "");
            var tex = TexGen.Icons;
            var r = TexGen.IconRect(icon);
            _wishIcon.sprite = Sprite.Create(tex, new UnityEngine.Rect(r.x * tex.width, r.y * tex.height, (r.z - r.x) * tex.width, (r.w - r.y) * tex.height), new Vector2(0.5f, 0.5f), 100f);
            FitSlot(_wishCard, _cardText, _cardText.text, SlotAvatar + SlotPadR, SlotPadY * 2f);
            _wishCard.gameObject.SetActive(true);
            _cardCo = StartCoroutine(CardRoutine());
        }

        IEnumerator CardRoutine()
        {
            yield return Pop(_wishCard, 0.3f, 0.7f);
            yield return new WaitForSecondsRealtime(3.5f);
            _wishCard.gameObject.SetActive(false);
        }

        public void Toast(string text) => Toast(text, false);

        // bottom: always at the foot of the screen (notes over an open panel)
        void Toast(string text, bool bottom)
        {
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastText.text = text;
            PlaceToast(text, bottom);       // GameUI17.cs
            _toast.gameObject.SetActive(true);
            _toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            yield return Pop(_toast, 0.25f, 0.8f);
            yield return new WaitForSecondsRealtime(2.4f);
            _toast.gameObject.SetActive(false);
            _toastCo = null;
            AfterToast();
        }

        static Sprite _pawFull, _pawEmpty;
        static Sprite PawSprite(bool full)
        {
            ref Sprite sp = ref (full ? ref _pawFull : ref _pawEmpty);
            if (sp == null) { var t = TexGen.UiPaw(full); sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
            return sp;
        }

        public void ShowPause(bool show)
        {
            if (show) { RefreshToggles(); RefreshPauseFor(); RefreshPauseExtras(); }
            AnimateModal(_pause, show);
        }

        public void ShowSettings(bool show)
        {
            if (show) RefreshToggles();
            AnimateModal(_settings, show);
        }

        // a panel bounces in (its buttons following one by one) or tucks itself away
        void AnimateModal(RectTransform root, bool show, bool sound = true)
        {
            if (root == null) return;
            if (_modalCo.TryGetValue(root, out var co) && co != null) StopCoroutine(co);
            _modalCo.Remove(root);
            if (show)
            {
                root.gameObject.SetActive(true);
                if (sound) GameAudio.I?.Open();
                _modalCo[root] = StartCoroutine(UiFx.ModalIn(root));
            }
            else if (root.gameObject.activeInHierarchy)
            {
                if (sound) GameAudio.I?.Close();
                _modalCo[root] = StartCoroutine(UiFx.ModalOut(root));
            }
            else root.gameObject.SetActive(false);
        }

        IEnumerator Pop(RectTransform rt, float duration, float from, float delay = 0f)
        {
            if (rt == null) yield break;
            if (delay > 0f) { rt.localScale = Vector3.one * from; yield return new WaitForSecondsRealtime(delay); }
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

        static string ToyWord(CatDef d) => Loc.T(Cast.ToyName(d.toy).ToLower());

        // a wish as one plain sentence (for the bonus goal)
        public static string WishLinePlain(CatView cat, Wish w, IList<CatView> all) => WishLine(cat, w, all).Replace("<b>", "").Replace("</b>", "");

        // a wish only looks at the cat itself, so when a toy is involved the card says what the toy may do
        public static string WishText(CatView cat, Wish w, IList<CatView> all)
        {
            string text = WishLine(cat, w, all);
            bool mine = cat.Def.HasToy;
            bool theirs = w.other >= 0 && w.other < all.Count && all[w.other].Def.HasToy;
            string toy = mine ? ToyWord(cat.Def) : "";
            switch (w.type)
            {
                case WishType.Sun: if (mine) text += " " + Loc.F("The {0} can sit anywhere.", toy); break;
                case WishType.Shade: if (mine) text += " " + Loc.F("The {0} does not mind the light.", toy); break;
                case WishType.Snug: if (mine) text += " " + Loc.F("The {0} may sit on the edge.", toy); break;
                case WishType.Yarn: if (mine) text += " " + Loc.F("The {0} does not count.", toy); break;
                case WishType.Friend: if (mine || theirs) text += " " + Loc.T("Hugging a toy does not count."); break;
                case WishType.Avoid: if (mine || theirs) text += " " + Loc.T("A toy in between is fine."); break;
            }
            // toys with powers on this quilt change what counts
            bool light = false, carried = false;
            foreach (var c in all) { light |= c.Def.power == ToyPower.Light; carried |= c.Def.power == ToyPower.Yarn && c != cat; }
            if (light && w.type == WishType.Sun) text += " " + Loc.T("The glow of a night-light counts too.");
            if (light && w.type == WishType.Shade) text += " " + Loc.T("Stay out of the night-light's glow too.");
            if (carried && w.type == WishType.Yarn) text += " " + Loc.T("A yarn ball another cat carries counts too.");
            return text;
        }

        static string WishLine(CatView cat, Wish w, IList<CatView> all)
        {
            string n = cat.Def.name;
            string o = (w.other >= 0 && w.other < all.Count) ? all[w.other].Def.name : "a friend";
            switch (w.type)
            {
                case WishType.Sun:
                {
                    var sc = GameController.I != null ? GameController.I.Scene : default;
                    if (sc.Fire) return Loc.F("<b>{0}</b> wants to nap in the warm firelight.", n);
                    if (sc.Night) return Loc.F("<b>{0}</b> wants to nap in the warm lamplight.", n);
                    return Loc.F("<b>{0}</b> wants to nap in a warm sunbeam.", n);
                }
                case WishType.Shade:
                {
                    var sc = GameController.I != null ? GameController.I.Scene : default;
                    return sc.Night ? Loc.F("<b>{0}</b> wants to sleep in the dark, away from the light.", n) : Loc.F("<b>{0}</b> wants to stay out of the sun.", n);
                }
                case WishType.Pillow: return Loc.F("<b>{0}</b> wants to rest its head on a pillow.", n);
                case WishType.Friend:
                {
                    bool mum = cat.Def.kitten && w.other >= 0 && w.other < all.Count && all[w.other].Def.coat == cat.Def.coat && !all[w.other].Def.kitten;
                    // cat piles (chapter 13): a kitten naps on a grown cat's back
                    if (cat.Def.top)
                        return mum ? Loc.F("<b>{0}</b> is a kitten and wants to nap on its mum, <b>{1}</b>.", n, o) : Loc.F("<b>{0}</b> wants to nap on top of <b>{1}</b>.", n, o);
                    if (OtherTop(w, all)) return Loc.F("<b>{0}</b> wants <b>{1}</b> to nap on its back.", n, o);
                    // a kitten and its mum (chapter 11)
                    if (mum) return Loc.F("<b>{0}</b> is a kitten and wants to nap right next to its mum, <b>{1}</b>.", n, o);
                    return Loc.F("<b>{0}</b> wants to cuddle up next to <b>{1}</b>.", n, o);
                }
                case WishType.Avoid:
                    if (cat.Def.top) return Loc.F("<b>{0}</b> won't nap on <b>{1}</b>.", n, o);
                    if (OtherTop(w, all)) return Loc.F("<b>{0}</b> won't let <b>{1}</b> nap on its back.", n, o);
                    return Loc.F("<b>{0}</b> is grumpy. Keep <b>{1}</b> away!", n, o);
                case WishType.Yarn: return Loc.F("<b>{0}</b> wants to lie right next to the yarn ball.", n);
                case WishType.Box: return Loc.F("<b>{0}</b> wants to nap in a box. If it fits, it sits!", n);
                case WishType.Warm: return Loc.F("<b>{0}</b> loves the fire and wants a warm square by the hearth.", n);
                case WishType.Cool: return Loc.F("<b>{0}</b> finds the fire too hot and stays off the warm squares.", n);
                default: return Loc.F("<b>{0}</b> wants to be snug, away from the edge.", n);
            }
        }

        static bool OtherTop(Wish w, IList<CatView> all) => w.other >= 0 && w.other < all.Count && all[w.other].Def.top;

        // why a cat will not lie somewhere on a house-rules quilt (chapter 12)
        public static string RuleText(Board.Rule r)
        {
            switch (r)
            {
                case Board.Rule.Box: return Loc.T("A cat in a box must fit inside it.");
                case Board.Rule.Futon: return Loc.T("No cat lies across the gap between the futons.");
                case Board.Rule.Bottle: return Loc.T("One cat gets the whole hot-water bottle. Cats don't share!");
                case Board.Rule.Wet: return Loc.T("No cat wants a wet head!");
                case Board.Rule.Spark: return Loc.T("Keep tails away from the sparks!");
                case Board.Rule.Wind: return Loc.T("Only a big cat (five squares) can hold down a windy corner.");
                default: return "";
            }
        }
    }
}
