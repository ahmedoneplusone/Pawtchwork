using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // A page for each cat, opened from the album: its face, friendship hearts, what it likes and who it naps with most
    // (all read from the levels), and a button to pet it.
    public sealed partial class GameUI
    {
        RectTransform _catPage, _catFriends;
        RawImage _catFace;
        TextMeshProUGUI _catName, _catLine, _catNext, _catLoves, _catAvoids, _catPetText, _catStats;
        Image _catLovesIcon, _catAvoidsIcon;
        readonly Image[] _catHearts = new Image[5];
        int _catShown;
        float _catPetAt;

        void BuildCatPage()
        {
            _catPage = UiKit.Rect("CatPage", _safe);
            UiKit.Stretch(_catPage);
            UiKit.Scrim(_catPage, 0.55f).rectTransform.offsetMin = new Vector2(-400, -400);
            var card = UiKit.Card(_catPage, "Card", Palette.UiPaper, out _, true, true);
            UiKit.Place(card, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 1500));
            var ring = UiKit.Image(card, "Ring", Palette.Hex("#FFE3C7"), UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -236), new Vector2(390, 390));
            var fg = UiKit.Rect("Face", ring.transform);
            UiKit.Stretch(fg, -10, -10, -10, -10);
            _catFace = fg.gameObject.AddComponent<RawImage>();
            _catFace.raycastTarget = false;
            _catName = UiKit.Title(card, "Name", "", 84);
            UiKit.Place(_catName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -438), new Vector2(760, 96));
            _catLine = UiKit.Label(card, "Line", "", 36, UiKit.Line, false);
            _catLine.enableAutoSizing = true; _catLine.fontSizeMin = 22; _catLine.fontSizeMax = 36;
            UiKit.Place(_catLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -536), new Vector2(760, 52));
            for (int h = 0; h < 5; h++)
            {
                _catHearts[h] = UiKit.Image(card, "Heart" + h, HeartOff, UiKit.Icon("heart"));
                UiKit.Place(_catHearts[h].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2((h - 2) * 82f, -646f), new Vector2(72, 72));
            }
            _catNext = UiKit.Label(card, "Next", "", 32, Palette.InkSoft, false);
            _catNext.enableAutoSizing = true; _catNext.fontSizeMin = 20; _catNext.fontSizeMax = 32;
            UiKit.Place(_catNext.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -694), new Vector2(760, 46));
            _catLoves = CatRow(card, -768f, Palette.Hex("#FFC93C"), out _catLovesIcon);
            _catAvoids = CatRow(card, -872f, Palette.Hex("#A98BEA"), out _catAvoidsIcon);
            var nl = UiKit.Label(card, "With", "Naps most with", 36, UiKit.Line);
            UiKit.Place(nl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -984), new Vector2(760, 50));
            _catFriends = UiKit.Rect("Friends", card);
            UiKit.Place(_catFriends, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -1036), new Vector2(760, 180));
            _catStats = UiKit.Label(card, "Stats", "", 32, Palette.InkSoft, false);
            _catStats.enableAutoSizing = true; _catStats.fontSizeMin = 18; _catStats.fontSizeMax = 32;
            UiKit.Place(_catStats.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 186), new Vector2(780, 50));

            var pet = UiKit.Button(card, "Pet", "Pet {0}", Green, new Vector2(500, 128), 54, "hand");
            UiKit.Place(RT(pet), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-140, 44), new Vector2(500, 128));
            _catPetText = pet.GetComponentInChildren<TextMeshProUGUI>();
            pet.onClick.AddListener(PetOnPage);
            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(250, 128), 46);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(256, 44), new Vector2(250, 128));
            close.onClick.AddListener(() => ShowCatPage(-1));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        TextMeshProUGUI CatRow(RectTransform card, float y, Color color, out Image icon)
        {
            var badge = UiKit.Image(card, "Badge", UiKit.Line, UiKit.Circle);
            badge.type = Image.Type.Simple;
            UiKit.Place(badge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(76, y), new Vector2(88, 88));
            var face = UiKit.Image(badge.transform, "Face", color, UiKit.Circle);
            face.type = Image.Type.Simple;
            UiKit.Stretch(face.rectTransform, 6, 6, 6, 6);
            icon = UiKit.Image(badge.transform, "Icon", Color.white, null);
            icon.preserveAspect = true;
            UiKit.Stretch(icon.rectTransform, 16, 16, 16, 16);
            var t = UiKit.Label(card, "Text", "", 38, UiKit.Line, true, TextAlignmentOptions.Left);
            t.enableAutoSizing = true; t.fontSizeMin = 22; t.fontSizeMax = 38;
            UiKit.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(188, y), new Vector2(600, 88));
            return t;
        }

        // coat < 0 closes the page
        public void ShowCatPage(int coat)
        {
            if (_catPage == null) BuildCatPage();
            if (coat < 0) { AnimateModal(_catPage, false); RefreshAlbum(); return; }
            _catShown = coat;
            _catPage.SetAsLastSibling();
            RefreshCatPage();
            AnimateModal(_catPage, true);
            GameAudio.I?.Trill(1f + ((coat * 37 + 11) % 9 - 4) * 0.028f);
        }

        void RefreshCatPage()
        {
            int coat = _catShown, n = Cast.All.Length;
            var who = Cast.All[coat];
            _catFace.texture = TexGen.CatFace(coat);
            _catName.text = who.name;
            _catLine.text = Days.IsBirthday(coat) ? Loc.T("Happy birthday!") : Loc.T(who.line);
            var naps = Memories.Naps(out _);
            int points = SaveData.Pets(coat) + 2 * naps[coat], hearts = FriendHearts(points);
            for (int h = 0; h < 5; h++) _catHearts[h].color = h < hearts ? Palette.Heart : HeartOff;
            _catNext.text = hearts >= 5 ? Loc.T("Best friends!") : Loc.F("{0} more pets until the next heart", FriendSteps[hearts] - points);
            _catStats.text = Loc.F("{0} naps", naps[coat]) + "   ·   " + Loc.F("{0} pets", SaveData.Pets(coat)) + "   ·   " + Days.BirthdayText(coat);
            _catPetText.text = Loc.F("Pet {0}", who.name);

            // what it wishes for most, whom it avoids and whom it naps beside, over all the levels
            var likes = new int[16]; var shy = new int[n]; var beside = new int[n];
            foreach (var l in LevelData.All)
                foreach (var c in l.cats)
                {
                    if (c.kitten || ((c.coat % n) + n) % n != coat) continue;
                    foreach (var o in l.cats) { int oc = ((o.coat % n) + n) % n; if (oc != coat && !o.kitten) beside[oc]++; }
                    if (c.wishes == null) continue;
                    foreach (var w in c.wishes)
                    {
                        if (w.type == WishType.Friend) { if (w.other >= 0 && w.other < l.cats.Length) beside[((l.cats[w.other].coat % n) + n) % n] += 3; }
                        else if (w.type == WishType.Avoid) { if (w.other >= 0 && w.other < l.cats.Length) shy[((l.cats[w.other].coat % n) + n) % n]++; }
                        else likes[(int)w.type]++;
                    }
                }
            int best = 0; for (int k = 1; k < likes.Length; k++) if (likes[k] > likes[best]) best = k;
            var loves = (WishType)best;
            _catLoves.text = Loc.F("Loves {0}", Loc.T(LikeWords(loves)));
            _catLovesIcon.sprite = CatView.IconFor(loves) is var ic ? WishSpriteFor(loves) : null;
            shy[coat] = 0;
            int no = 0; for (int k = 1; k < n; k++) if (shy[k] > shy[no]) no = k;
            bool any = shy[no] > 0;
            _catAvoids.text = any ? Loc.F("Keeps away from {0}", Cast.All[no].name) : Loc.T("Gets along with everyone");
            _catAvoidsIcon.sprite = UiKit.Icon(any ? "paw" : "heart");

            for (int k = _catFriends.childCount - 1; k >= 0; k--) Destroy(_catFriends.GetChild(k).gameObject);
            beside[coat] = -1;
            for (int slot = 0; slot < 4; slot++)
            {
                int top = 0; for (int k = 1; k < n; k++) if (beside[k] > beside[top]) top = k;
                if (beside[top] <= 0) break;
                beside[top] = -1;
                var r = UiKit.Rect("Friend" + slot, _catFriends);
                UiKit.Place(r, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((slot - 1.5f) * 176f, 0f), new Vector2(136, 136));
                var pic = r.gameObject.AddComponent<RawImage>();
                pic.texture = TexGen.CatFace(top); pic.raycastTarget = false;
                var nm = UiKit.Label(_catFriends, "Name" + slot, Cast.All[top].name, 28, UiKit.Line);
                UiKit.Place(nm.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((slot - 1.5f) * 176f, -136f), new Vector2(172, 40));
            }
        }

        static string LikeWords(WishType w)
        {
            switch (w)
            {
                case WishType.Sun: return "sunny squares";
                case WishType.Shade: return "cool shade";
                case WishType.Pillow: return "a soft pillow";
                case WishType.Yarn: return "a ball of yarn";
                case WishType.Box: return "cardboard boxes";
                case WishType.Warm: return "the warm fire";
                case WishType.Cool: return "a cool breeze";
                default: return "a snug corner";
            }
        }

        static Sprite WishSpriteFor(WishType w)
        {
            switch (w)
            {
                case WishType.Sun: return UiKit.Icon("sun");
                case WishType.Shade: return UiKit.Icon("cloudsun");
                case WishType.Box: return UiKit.Icon("box");
                default: return UiKit.Icon("heart");
            }
        }

        void PetOnPage()
        {
            if (Time.unscaledTime - _catPetAt < 0.5f) return;
            _catPetAt = Time.unscaledTime;
            SaveData.AddPet(_catShown);
            GameAudio.I?.Trill(1f + ((_catShown * 37 + 11) % 9 - 4) * 0.028f);
            Haptics.Light();
            StartCoroutine(Pop(_catFace.rectTransform, 0.4f, 0.86f));
            UiFx.Burst(this, (RectTransform)_catFace.transform.parent.parent, new Vector2(0f, -236f), 10, 210f, Palette.Heart, Palette.Hex("#FF9FC0"), Color.white);
            RefreshCatPage();
        }
    }
}
