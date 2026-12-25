using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // Your own cat: on the first visit to the title a card asks you to make one - pick its look (one of the cast's
    // fifteen coats, with whatever that cat wears) and give it a name (type one, or roll the dice). It then naps on
    // the title quilt in the first cat's place (GameController.LoadLevel), waves its name when tapped, is counted
    // apart when petted (SaveData.OwnPets), has a birthday on the day it was made (Days.OwnBirthday) and leads the
    // Cat Album on a card of its own; tapping that card changes it again.
    public sealed partial class GameUI
    {
        RectTransform _own;
        TMP_InputField _ownInput;
        RawImage _ownFace;
        int _ownCoat;
        readonly System.Collections.Generic.List<Image> _ownRings = new System.Collections.Generic.List<Image>();

        static readonly string[] OwnNames =
        {
            "Momo", "Luna", "Kiki", "Sushi", "Nori", "Taro", "Yuzu", "Kuma", "Hana", "Sora", "Coco", "Lulu", "Maple", "Honey",
            "Ginger", "Olive", "Pumpkin", "Cookie", "Pebbles", "Churro", "Dumpling", "Gizmo", "Ziggy", "Pixel", "Clover",
            "Willow", "Poppy", "Bubbles", "Snowball", "Smokey", "Shadow", "Oreo", "Felix", "Simba", "Nala", "Leo", "Milo",
            "Oscar", "Socks", "Whiskers",
        };

        // the title, first visit: ask once (Later is an answer too; the album can always do it)
        IEnumerator AskOwnCat()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            if (_title.gameObject.activeSelf && !SaveData.HasOwnCat && !SaveData.OwnAsked && !AnyPanelOpen()) ShowOwnCat(true);
        }

        bool AnyPanelOpen() =>
            (_settings != null && _settings.gameObject.activeSelf) || (_album != null && _album.gameObject.activeSelf) ||
            (_memories != null && _memories.gameObject.activeSelf) || (_walls != null && _walls.gameObject.activeSelf) ||
            (_daily != null && _daily.gameObject.activeSelf) || (_unlock != null && _unlock.gameObject.activeSelf) ||
            (_show != null && _show.gameObject.activeSelf) || (_studio != null && _studio.gameObject.activeSelf) ||
            (_decor != null && _decor.gameObject.activeSelf);

        public void ShowOwnCat(bool show)
        {
            if (_own == null) BuildOwnCat();
            if (show) _own.SetAsLastSibling();      // over the album when opened from it
            AnimateModal(_own, show);
            if (!show) return;
            _ownCoat = SaveData.HasOwnCat ? SaveData.OwnCoat : Random.Range(0, Cast.All.Length);
            _ownInput.text = SaveData.HasOwnCat ? SaveData.OwnName : OwnNames[Random.Range(0, OwnNames.Length)];
            PickOwnCoat(_ownCoat, false);
        }

        void BuildOwnCat()
        {
            var card = Modal("OwnCat", "Your Cat", Palette.Hex("#FF8FB1"), 1290, out _own);
            // its face, big
            var ring = UiKit.Image(card, "Ring", UiKit.Line, UiKit.Circle);
            ring.type = Image.Type.Simple;
            UiKit.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(290, 290));
            var rbg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, 8, 8, 8, 8);
            Stitches.Add(ring.transform, Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f), 999f, 14f, 0.8f);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.layer = 5;
            fgo.transform.SetParent(ring.transform, false);
            _ownFace = fgo.AddComponent<RawImage>();
            UiKit.Stretch(_ownFace.rectTransform, 10, 10, 10, 10);
            _ownFace.raycastTarget = false;

            // the name: type one, or roll the dice
            var field = UiKit.Rect("Name", card);
            UiKit.Place(field, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-56, -478), new Vector2(560, 108));
            field.gameObject.SetActive(false);
            var edge = field.gameObject.AddComponent<Image>();
            edge.sprite = UiKit.Pill; edge.type = Image.Type.Sliced; edge.color = UiKit.Line;
            var face = UiKit.Image(field, "Face", Color.white, UiKit.Pill);
            UiKit.Stretch(face.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            var area = UiKit.Rect("TextArea", field);
            UiKit.Stretch(area, 36, 10, 36, 10);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = UiKit.Label(area, "Placeholder", "Name your cat", 44, Palette.WithAlpha(UiKit.Line, 0.4f), true);
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            ph.enableAutoSizing = true; ph.fontSizeMin = 26; ph.fontSizeMax = 44;
            UiKit.Stretch(ph.rectTransform);
            var tx = UiKit.Label(area, "Text", "", 50, UiKit.Line, true);
            tx.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Stretch(tx.rectTransform);
            LocText.Keep(tx);           // a name is never translated
            _ownInput = field.gameObject.AddComponent<TMP_InputField>();
            _ownInput.textViewport = area;
            _ownInput.textComponent = tx;
            _ownInput.placeholder = ph;
            _ownInput.targetGraphic = edge;
            _ownInput.characterLimit = 12;
            _ownInput.lineType = TMP_InputField.LineType.SingleLine;
            _ownInput.customCaretColor = true;
            _ownInput.caretColor = UiKit.Line;
            _ownInput.caretWidth = 4;
            _ownInput.selectionColor = Palette.WithAlpha(Palette.Hex("#FF8FB1"), 0.4f);
            // only letters the game's lettering can draw (the name also goes on the cat's 3D name tag)
            _ownInput.onValidateInput = (text, index, ch) => (char.IsLetterOrDigit(ch) && ch < 0x100) || ch == ' ' || ch == '-' || ch == '\'' ? ch : '\0';
            field.gameObject.SetActive(true);
            var dice = UiKit.RoundButton(card, "Dice", "star", Palette.Hex("#FFC93C"), 108);
            UiKit.Place(RT(dice), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(286, -478), new Vector2(108, 108));
            dice.onClick.AddListener(() =>
            {
                string now = _ownInput.text, pick = now;
                for (int i = 0; i < 6 && pick == now; i++) pick = OwnNames[Random.Range(0, OwnNames.Length)];
                _ownInput.text = pick;
                StartCoroutine(Pop(field, 0.35f, 0.85f));
            });

            // its look: the fifteen coats
            var lookLabel = UiKit.Title(card, "LookLabel", "Pick a look", 46);
            UiKit.Place(lookLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -588), new Vector2(700, 64));
            var grid = UiKit.Rect("Looks", card);
            UiKit.Place(grid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -632), new Vector2(720, 430));
            _ownRings.Clear();
            for (int c = 0; c < Cast.All.Length; c++)
            {
                int coat = c;
                var cell = UiKit.Rect("Coat" + c, grid);
                int col = c % 5, row = c / 5;
                UiKit.Place(cell, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 2) * 142f, -row * 142f), new Vector2(128, 128));
                var r = UiKit.Image(cell, "Ring", UiKit.Line, UiKit.Circle, true);
                r.type = Image.Type.Simple;
                UiKit.Stretch(r.rectTransform);
                var bg = UiKit.Image(r.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
                bg.type = Image.Type.Simple;
                UiKit.Stretch(bg.rectTransform, 5, 5, 5, 5);
                var f2 = new GameObject("Face", typeof(RectTransform));
                f2.layer = 5;
                f2.transform.SetParent(r.transform, false);
                var fi = f2.AddComponent<RawImage>();
                UiKit.Stretch(fi.rectTransform, 5, 5, 5, 5);
                fi.texture = TexGen.CatFace(c);
                fi.raycastTarget = false;
                var b = cell.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = r;
                b.onClick.AddListener(() => PickOwnCoat(coat, true));
                _ownRings.Add(r);
            }

            var later = UiKit.Button(card, "Later", "Later", Palette.UiButton, new Vector2(320, 112), 46);
            UiKit.Place(RT(later), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180, 46), new Vector2(320, 112));
            later.onClick.AddListener(() => { SaveData.OwnAsked = true; ShowOwnCat(false); });
            later.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
            var done = UiKit.Button(card, "Done", "Done", Green, new Vector2(320, 112), 52, "check");
            UiKit.Place(RT(done), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180, 46), new Vector2(320, 112));
            done.onClick.AddListener(SaveOwnCat);
            done.GetComponent<PressFx>().Kind = PressFx.Voice.Go;
        }

        // ------------------------------------------------------------------ its card in the Cat Album
        RawImage _ownCardFace;
        Image _ownCardRing;
        TextMeshProUGUI _ownCardName, _ownCardLine, _ownCardPets, _ownCardBday;
        GameObject _ownCardStats, _ownCardHat, _ownCardPaw;
        RectTransform _ownCardRoot;

        // the first card of the album: your own cat in a gold frame, or an empty frame that asks you to make one
        void BuildOwnCard()
        {
            var cell = UiKit.Rect("You", _albumGrid);
            _ownCardRoot = cell;
            var bg = UiKit.Card(cell, "Card", Palette.Hex("#FFF4D6"), out var cardFace, true, true);
            UiKit.Stretch(bg);
            _ownCardRing = UiKit.Image(cell, "Ring", Gold, UiKit.Circle);
            _ownCardRing.raycastTarget = false;
            _ownCardRing.type = Image.Type.Simple;
            UiKit.Place(_ownCardRing.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -112), new Vector2(176, 176));
            var rbg = UiKit.Image(_ownCardRing.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.raycastTarget = false;
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            Stitches.Add(_ownCardRing.transform, Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f), 999f, 10f, 0.6f);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.layer = 5;
            fgo.transform.SetParent(_ownCardRing.transform, false);
            _ownCardFace = fgo.AddComponent<RawImage>();
            UiKit.Stretch(_ownCardFace.rectTransform, 6, 6, 6, 6);
            _ownCardFace.raycastTarget = false;
            var paw = UiKit.Image(_ownCardRing.transform, "Paw", Palette.WithAlpha(Palette.Hex("#FF8FB1"), 0.75f), UiKit.Icon("paw"));
            UiKit.Place(paw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
            _ownCardPaw = paw.gameObject;
            var hat = UiKit.Image(_ownCardRing.transform, "PartyHat", Color.white, UiKit.Icon("partyhat"));
            UiKit.Place(hat.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12, -6), new Vector2(84, 84));
            hat.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
            _ownCardHat = hat.gameObject;
            _ownCardName = UiKit.Title(cell, "Name", "", 46);
            UiKit.Place(_ownCardName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -214), new Vector2(340, 56));
            LocText.Keep(_ownCardName);
            _ownCardLine = UiKit.Label(cell, "Line", "", 26, UiKit.Line, false);
            _ownCardLine.font = UiKit.BodyBold;
            _ownCardLine.enableAutoSizing = true; _ownCardLine.fontSizeMin = 17; _ownCardLine.fontSizeMax = 26;
            UiKit.Place(_ownCardLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -272), new Vector2(338, 80));
            var stats = UiKit.Rect("Stats", cell);
            UiKit.Place(stats, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(340, 50));
            _ownCardPets = AlbumChip(stats, "hand", Palette.Hex("#F0907A"), -60f, 64f, 36f);
            _ownCardBday = AlbumChip(stats, "cake", Color.white, 64f, 110f, 28f);
            _ownCardBday.enableAutoSizing = true; _ownCardBday.fontSizeMin = 14; _ownCardBday.fontSizeMax = 28;
            _ownCardStats = stats.gameObject;
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = cardFace;
            btn.onClick.AddListener(() => { GameAudio.I?.Click(); ShowOwnCat(true); });
        }

        void RefreshOwnCard()
        {
            if (_ownCardRoot == null) return;
            bool has = SaveData.HasOwnCat;
            bool bd = has && Days.OwnBirthday();
            _ownCardFace.gameObject.SetActive(has);
            _ownCardPaw.SetActive(!has);
            _ownCardHat.SetActive(bd);
            if (has) _ownCardFace.texture = TexGen.CatFace(SaveData.OwnCoat);
            _ownCardName.text = has ? SaveData.OwnName : "?";
            _ownCardLine.text = !has ? "Make your own cat" : (bd ? "Happy birthday!" : "your very own cat");
            _ownCardStats.SetActive(has);
            _ownCardPets.text = SaveData.Pets(SaveData.OwnPets).ToString();
            _ownCardBday.text = bd ? "Today!" : Days.OwnBirthdayText();
        }

        void PickOwnCoat(int coat, bool tapped)
        {
            _ownCoat = coat;
            _ownFace.texture = TexGen.CatFace(coat);
            for (int i = 0; i < _ownRings.Count; i++)
            {
                bool on = i == coat;
                _ownRings[i].color = on ? Palette.Hex("#FF7AA2") : UiKit.Line;
                _ownRings[i].rectTransform.localScale = Vector3.one * (on ? 1.08f : 1f);
            }
            if (!tapped) return;
            GameAudio.I?.Trill(1f + ((coat * 37 + 11) % 9 - 4) * 0.028f);
            Haptics.Light();
            StartCoroutine(Pop(_ownFace.rectTransform.parent as RectTransform, 0.4f, 0.8f));
        }

        void SaveOwnCat()
        {
            string name = (_ownInput.text ?? "").Trim();
            if (name.Length == 0) name = OwnNames[Random.Range(0, OwnNames.Length)];
            bool first = !SaveData.HasOwnCat;
            SaveData.OwnCoat = _ownCoat;
            SaveData.OwnName = name;
            if (first || SaveData.OwnBorn.Length != 8) SaveData.OwnBorn = Days.Today.ToString("yyyyMMdd");
            SaveData.OwnAsked = true;
            ShowOwnCat(false);
            if (_album != null && _album.gameObject.activeSelf) RefreshAlbum();
            // the title quilt takes your cat in at once
            GameController.I.ShowOwnCatOnTitle();
            Toast(Loc.F("Meet {0}!", name));
        }
    }
}
