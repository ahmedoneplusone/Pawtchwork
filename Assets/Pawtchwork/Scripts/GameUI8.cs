using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Two shortcuts:
    //  - Continue on the title: straight into the first level not finished yet (shown once there is some progress).
    //  - The cat strip in a level: a small face for every cat under the HUD row, a green tick on each one happy where it
    //    lies, the faces of cats still waiting on the floor faded. A tap on a face points the cat out and shows what it
    //    still wants (GameController2.PeekCat).
    public sealed partial class GameUI
    {
        Button _continueBtn;
        TextMeshProUGUI _continueLabel;
        RectTransform _strip;

        sealed class StripFace { public RectTransform root; public Image badge; public CanvasGroup group; }
        readonly List<StripFace> _stripFaces = new List<StripFace>();

        // ------------------------------------------------------------------ Continue
        void BuildContinue()
        {
            _continueBtn = UiKit.Button(_title, "Continue", "Continue", Green, new Vector2(600, 108), 46, "play");
            UiKit.Place(RT(_continueBtn), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 446), new Vector2(600, 108));
            _continueLabel = _continueBtn.GetComponentInChildren<TextMeshProUGUI>();
            _continueBtn.GetComponent<PressFx>().Sound = false;
            _continueBtn.onClick.AddListener(() =>
            {
                int i = SaveData.FirstUnfinished();
                if (i < 0 || i >= LevelData.All.Length) { GameController.I.GoToLevelSelect(); return; }
                GameAudio.I?.StartGame();
                Haptics.Light();
                GameController.I.StartLevel(i);
            });
        }

        void RefreshContinue()
        {
            if (_continueBtn == null) return;
            int i = SaveData.FirstUnfinished();
            // a brand-new player starts with Play (the map); once every level is done there is nothing to continue
            bool show = i > 0 && i < LevelData.All.Length;
            _continueBtn.gameObject.SetActive(show);
            if (show) _continueLabel.text = Loc.T("Continue") + "  " + LevelData.All[i].id;
        }

        // ------------------------------------------------------------------ the cat strip
        void BuildWishStrip()
        {
            _strip = UiKit.Rect("CatStrip", _hud);
            UiKit.Place(_strip, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -186f), new Vector2(640f, 70f));
        }

        // a face for every cat of the level just loaded (ShowHud)
        void SetupWishStrip()
        {
            if (_strip == null) return;
            foreach (var f in _stripFaces) if (f.root != null) Destroy(f.root.gameObject);
            _stripFaces.Clear();
            var gc = GameController.I;
            if (gc == null) return;
            var cats = gc.Cats;
            int n = cats.Count;
            if (n == 0) return;
            // beside the Helping Paws badge when there is one, otherwise most of the row
            bool paws = (_pawsChip != null && _pawsChip.gameObject.activeSelf) || gc.IsStudio;     // the studio's "Change scene" sits there
            float avail = paws ? 330f : 620f;
            float size = Mathf.Min(66f, (avail - (n - 1) * 6f) / n);
            // packed against the screen edge the strip sits on (the right one, or the left for left hands)
            bool left = SaveData.LeftHanded;
            float ax = left ? 0f : 1f;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var root = UiKit.Rect("Cat" + i, _strip);
                float x = left ? i * (size + 6f) : -(n - 1 - i) * (size + 6f);
                UiKit.Place(root, new Vector2(ax, 1f), new Vector2(ax, 1f), new Vector2(x, 0f), new Vector2(size, size));
                var ring = UiKit.Image(root, "Ring", UiKit.Line, UiKit.Circle);
                ring.type = Image.Type.Simple;
                float kit = cats[i].Def.kitten ? size * 0.15f : 0f;      // a kitten's face is a little smaller
                UiKit.Stretch(ring.rectTransform, kit, kit, kit, kit);
                var bg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
                bg.type = Image.Type.Simple; bg.raycastTarget = false;
                UiKit.Stretch(bg.rectTransform, 3, 3, 3, 3);
                var fgo = new GameObject("Face", typeof(RectTransform));
                fgo.transform.SetParent(ring.transform, false);
                var face = fgo.AddComponent<RawImage>();
                face.texture = TexGen.CatFace(cats[i].Def.coat);
                face.raycastTarget = false;
                UiKit.Stretch(face.rectTransform, 2, 2, 2, 2);
                var badge = UiKit.Image(root, "Badge", Green, UiKit.Circle);
                badge.type = Image.Type.Simple; badge.raycastTarget = false;
                UiKit.Place(badge.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-5f, 7f), new Vector2(size * 0.44f, size * 0.44f));
                var tick = UiKit.Image(badge.transform, "Icon", Color.white, UiKit.Icon("check"));
                tick.raycastTarget = false;
                UiKit.Stretch(tick.rectTransform, 3, 3, 3, 3);
                var group = root.gameObject.AddComponent<CanvasGroup>();
                var btn = root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = ring;
                btn.onClick.AddListener(() => GameController.I.PeekCat(idx));
                _stripFaces.Add(new StripFace { root = root, badge = badge, group = group });
            }
            RefreshWishStrip();
        }

        // after every move (GameController.Evaluate): who is happy now
        public void RefreshWishStrip()
        {
            var gc = GameController.I;
            if (gc == null || _strip == null) return;
            var cats = gc.Cats;
            for (int i = 0; i < _stripFaces.Count && i < cats.Count; i++)
            {
                var f = _stripFaces[i];
                bool happy = cats[i].Placed && cats[i].AllMet;
                if (happy && !f.badge.gameObject.activeSelf) StartCoroutine(Pop(f.badge.rectTransform, 0.35f, 0.4f));
                f.badge.gameObject.SetActive(happy);
                f.group.alpha = cats[i].Placed ? 1f : 0.55f;
            }
        }
    }
}
