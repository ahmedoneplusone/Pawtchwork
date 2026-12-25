using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Wallpapers (from the Cat Album): one for every chapter, its last level with all the cats asleep. A finished
    // chapter opens its wallpaper; the others show a padlock and what opens them. A tap opens it full screen
    // (GameController3.cs) with three buttons along the bottom: back, the time of day, and Save.
    public sealed partial class GameUI
    {
        RectTransform _walls, _wallGrid, _wallBar;
        ScrollRect _wallScroll;
        Image _wallTimeIcon, _wallTimeShadow;
        public static bool AllWalls;        // tests: every wallpaper open

        sealed class WallTile { public int k; public GameObject locked; public TextMeshProUGUI lockText; public RectTransform root; }
        readonly List<WallTile> _wallTiles = new List<WallTile>();

        static bool WallOpen(int k) => AllWalls || SaveData.IsDone(LevelData.All[GameController.WallLevel(k)].id);

        public void ShowWallpapers(bool show, bool sound = true)
        {
            if (_walls == null) BuildWallpapers();
            if (show) _walls.SetAsLastSibling();
            AnimateModal(_walls, show, sound);
            if (!show) return;
            RefreshWallpapers();
            if (_wallScroll != null) _wallScroll.verticalNormalizedPosition = 1f;
        }

        void BuildWallpapers()
        {
            var card = Modal("Wallpapers", "Wallpapers", Palette.Hex("#7FA8F0"), 1580, out _walls);
            var view = UiKit.Rect("Scroll", card);
            UiKit.Stretch(view, 28, 104, 28, 176);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            _wallScroll = view.gameObject.AddComponent<ScrollRect>();
            _wallScroll.horizontal = false; _wallScroll.vertical = true;
            _wallScroll.movementType = ScrollRect.MovementType.Elastic;
            _wallScroll.scrollSensitivity = 30f;
            _wallGrid = UiKit.Rect("Content", view);
            _wallGrid.anchorMin = new Vector2(0f, 1f); _wallGrid.anchorMax = new Vector2(1f, 1f);
            _wallGrid.pivot = new Vector2(0.5f, 1f);
            _wallGrid.offsetMin = Vector2.zero; _wallGrid.offsetMax = Vector2.zero;
            _wallScroll.content = _wallGrid;
            var gl = _wallGrid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(360, 628);
            gl.spacing = new Vector2(22, 22);
            gl.padding = new RectOffset(0, 0, 14, 28);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            var fit = _wallGrid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            for (int k = 0; k < GameController.WallCount; k++) BuildWallTile(k);

            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(360, 104), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(360, 104));
            close.onClick.AddListener(CloseWallpapers);
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        // back to the album the page was opened from
        void CloseWallpapers()
        {
            AnimateModal(_walls, false, false);
            ShowAlbum(true);
        }

        void BuildWallTile(int k)
        {
            int index = GameController.WallLevel(k);
            var cell = UiKit.Rect("Wall" + k, _wallGrid);
            var bg = UiKit.Card(cell, "Card", ChapterFace(1 + k % 4), out var cardFace, true, true);
            UiKit.Stretch(bg);
            // the picture in a rounded frame
            var frame = UiKit.Image(cell, "Frame", UiKit.Line, UiKit.Round);
            UiKit.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(316, 526));
            var mask = UiKit.Image(frame.transform, "Mask", Color.white, UiKit.Round, false, 40f / 35f);
            UiKit.Stretch(mask.rectTransform, 5, 5, 5, 5);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pgo = new GameObject("Picture", typeof(RectTransform));
            pgo.layer = 5;
            pgo.transform.SetParent(mask.transform, false);
            var pic = pgo.AddComponent<RawImage>();
            UiKit.Stretch(pic.rectTransform);
            pic.texture = Resources.Load<Texture2D>("Walls/wall_" + k);
            pic.raycastTarget = false;
            // still locked: dark glass, a padlock and what opens it
            var lk = UiKit.Image(mask.transform, "Locked", new Color(0.2f, 0.14f, 0.26f, 0.74f));
            UiKit.Stretch(lk.rectTransform);
            var li = UiKit.Image(lk.transform, "Padlock", Color.white, UiKit.Icon("lock"));
            UiKit.Place(li.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 46), new Vector2(104, 104));
            var lt = UiKit.Sticker(lk.transform, "Text", "", 34);
            lt.enableAutoSizing = true; lt.fontSizeMin = 20; lt.fontSizeMax = 34;
            UiKit.Place(lt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(270, 96));
            // the chapter's number on a round badge
            var badge = UiKit.Image(cell, "Badge", UiKit.Line, UiKit.Circle);
            badge.type = Image.Type.Simple;
            UiKit.Place(badge.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(40, -36), new Vector2(76, 76));
            var bface = UiKit.Image(badge.transform, "Face", ChapterColor(1 + k % 4), UiKit.Circle);
            bface.type = Image.Type.Simple;
            UiKit.Stretch(bface.rectTransform, 5, 5, 5, 5);
            var num = UiKit.Title(badge.transform, "Num", (k + 1).ToString(), 40);
            UiKit.Stretch(num.rectTransform, 0, 0, 0, 4);
            // where it is
            var place = UiKit.Title(cell, "Place", Setting.PlaceName(Setting.ForIndex(index).place), 36);
            place.enableAutoSizing = true; place.fontSizeMin = 22; place.fontSizeMax = 36;
            UiKit.Place(place.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(320, 54));

            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = cardFace;
            btn.onClick.AddListener(() => TapWall(k));
            _wallTiles.Add(new WallTile { k = k, locked = lk.gameObject, lockText = lt, root = cell });
        }

        void RefreshWallpapers()
        {
            foreach (var t in _wallTiles)
            {
                bool open = WallOpen(t.k);
                t.locked.SetActive(!open);
                t.lockText.text = Loc.F("Finish chapter {0}", t.k + 1);
            }
        }

        void TapWall(int k)
        {
            var tile = _wallTiles.Find(t => t.k == k);
            if (!WallOpen(k))
            {
                GameAudio.I?.Bonk();
                if (tile != null) StartCoroutine(UiFx.Swing(tile.root, 0f, 5f, 0.6f));
                return;
            }
            Haptics.Light();
            GameController.I.ViewWallpaper(k);
        }

        // ------------------------------------------------------------------ full screen
        public void ShowWallBar(bool show)
        {
            if (_wallBar == null) BuildWallBar();
            if (!show) { _wallBar.gameObject.SetActive(false); return; }
            HideAll();
            _wallBar.gameObject.SetActive(true);
            string icon = TimeIcon(GameController.I.Scene.time);
            _wallTimeIcon.sprite = UiKit.Icon(icon);
            _wallTimeShadow.sprite = UiKit.Icon(icon);
            foreach (RectTransform b in _wallBar) StartCoroutine(UiFx.DropIn(b, 0.1f, -160f, 0.45f));
        }

        static string TimeIcon(DayTime t) => t == DayTime.Night ? "moon" : t == DayTime.Sunset ? "sunset" : t == DayTime.Afternoon ? "cloudsun" : "sun";

        void BuildWallBar()
        {
            _wallBar = UiKit.Rect("WallBar", _safe);
            UiKit.Stretch(_wallBar);
            var back = UiKit.RoundButton(_wallBar, "Back", "back", Palette.UiButton, 124);
            UiKit.Place(RT(back), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-330, 124), new Vector2(124, 124));
            back.onClick.AddListener(() => GameController.I.LeaveWallpaper());
            back.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
            var time = UiKit.RoundButton(_wallBar, "Time", "sun", Palette.Hex("#8C7BD8"), 124);
            UiKit.Place(RT(time), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-168, 124), new Vector2(124, 124));
            time.onClick.AddListener(() => GameController.I.NextWallTime());
            _wallTimeIcon = time.transform.Find("Top/Content/Icon").GetComponent<Image>();
            _wallTimeShadow = time.transform.Find("Top/Content/IconShadow").GetComponent<Image>();
            var save = UiKit.Button(_wallBar, "Save", "Save", Green, new Vector2(400, 124), 52, "share");
            UiKit.Place(RT(save), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(150, 124), new Vector2(400, 124));
            save.onClick.AddListener(() => GameController.I.SaveWallpaper());
            save.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
            UiKit.Feature(save);
        }

        // after Save: a little burst from the button
        public void WallSaved()
        {
            if (_wallBar == null) return;
            var save = _wallBar.Find("Save") as RectTransform;
            if (save == null) return;
            UiFx.Burst(this, _wallBar, save.anchoredPosition + new Vector2(0f, -_wallBar.rect.height * 0.5f), 10, 60f, Green, Palette.Sun, Palette.Heart);
        }
    }
}
