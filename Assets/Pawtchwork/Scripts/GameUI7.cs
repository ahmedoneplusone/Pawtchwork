using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The Cat Album (the cat button on the title): every cat in the cast on its own card - its face, how good friends
    // you are (up to five hearts: naps on your finished levels and pets add up; five hearts turn its frame gold), its
    // name, what it is like, how many naps it has had (moon), how many times you have petted it (hand) and its birthday
    // (cake; "Today!" and a party hat on the day). Cats not met yet (in no level reached so far, never petted on the
    // title) are shadows. The Wallpapers button opens GameUI10.cs.
    public sealed partial class GameUI
    {
        RectTransform _album, _albumGrid;
        ScrollRect _albumScroll;

        sealed class AlbumCard
        {
            public int coat;
            public RawImage face;
            public TextMeshProUGUI name, line, naps, pets, bday;
            public GameObject stats, hat;
            public RectTransform ring, hearts;
            public Image ringImg;
            public Image[] heart;
            public bool known;
        }

        readonly List<AlbumCard> _albumCards = new List<AlbumCard>();

        // friendship: points = pets + two for every nap on a finished level; a heart at each of these
        static readonly int[] FriendSteps = { 3, 10, 22, 40, 64 };
        public static int FriendHearts(int points)
        {
            int h = 0;
            foreach (int s in FriendSteps) if (points >= s) h++;
            return h;
        }
        static readonly Color Gold = Palette.Hex("#F0B232");
        static readonly Color HeartOff = Palette.Hex("#EBD7D3");

        void BuildAlbumButton()
        {
            var b = UiKit.RoundButton(_title, "Album", "cats", Palette.Hex("#FF8FB1"), 112);
            UiKit.Place(RT(b), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -40), new Vector2(112, 112));
            b.onClick.AddListener(() => ShowAlbum(true));
            _albumDot = NewDot(b.transform, new Vector2(98, -14), 34f);        // GameUI12.cs: something new in the Memory Box
        }

        public void ShowAlbum(bool show)
        {
            if (_album == null) BuildAlbum();
            AnimateModal(_album, show);
            if (!show) return;
            RefreshAlbum();
            RefreshNewDots();
            if (_albumScroll != null) _albumScroll.verticalNormalizedPosition = 1f;
        }

        void BuildAlbum()
        {
            var card = Modal("Album", "Your Cats", Palette.Hex("#FF8FB1"), 1580, out _album);
            var view = UiKit.Rect("Scroll", card);
            UiKit.Stretch(view, 28, 104, 28, 176);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.003f);
            view.gameObject.AddComponent<RectMask2D>();
            _albumScroll = view.gameObject.AddComponent<ScrollRect>();
            _albumScroll.horizontal = false; _albumScroll.vertical = true;
            _albumScroll.movementType = ScrollRect.MovementType.Elastic;
            _albumScroll.scrollSensitivity = 30f;
            _albumGrid = UiKit.Rect("Content", view);
            _albumGrid.anchorMin = new Vector2(0f, 1f); _albumGrid.anchorMax = new Vector2(1f, 1f);
            _albumGrid.pivot = new Vector2(0.5f, 1f);
            _albumGrid.offsetMin = Vector2.zero; _albumGrid.offsetMax = Vector2.zero;
            _albumScroll.content = _albumGrid;
            var gl = _albumGrid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(372, 446);
            gl.spacing = new Vector2(16, 18);
            gl.padding = new RectOffset(0, 0, 14, 28);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            var fit = _albumGrid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            BuildOwnCard();         // GameUI13.cs: your own cat leads the album
            for (int coat = 0; coat < Cast.All.Length; coat++) BuildAlbumCard(coat);

            var walls = UiKit.Button(card, "Wallpapers", "Wallpapers", Palette.Hex("#7FA8F0"), new Vector2(256, 104), 36, "image");
            UiKit.Place(RT(walls), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-262, 46), new Vector2(256, 104));
            walls.onClick.AddListener(() => { AnimateModal(_album, false, false); ShowWallpapers(true); });
            var box = UiKit.Button(card, "MemoryBox", "Memory Box", Palette.Hex("#E9A15E"), new Vector2(256, 104), 36, "box");
            UiKit.Place(RT(box), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(4, 46), new Vector2(256, 104));
            box.onClick.AddListener(() => { AnimateModal(_album, false, false); ShowMemories(true); });
            _memDot = NewDot(box.transform, new Vector2(240, -10), 34f);
            var close = UiKit.Button(card, "Close", "Back", Palette.UiButton, new Vector2(230, 104), 44);
            UiKit.Place(RT(close), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(262, 46), new Vector2(230, 104));
            close.onClick.AddListener(() => ShowAlbum(false));
            close.GetComponent<PressFx>().Kind = PressFx.Voice.Back;
        }

        void BuildAlbumCard(int coat)
        {
            var who = Cast.All[coat];
            var cell = UiKit.Rect("Cat" + coat, _albumGrid);
            var bg = UiKit.Card(cell, "Card", ChapterFace(1 + coat % 4), out var cardFace, true, true);
            UiKit.Stretch(bg);
            // the face in a round, stitched frame
            var ring = UiKit.Image(cell, "Ring", UiKit.Line, UiKit.Circle);
            ring.raycastTarget = false;
            ring.type = Image.Type.Simple;          // a true circle at this size (sliced, it turns into a rounded square)
            UiKit.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -112), new Vector2(176, 176));
            var rbg = UiKit.Image(ring.transform, "Bg", Palette.Hex("#FFE3C7"), UiKit.Circle);
            rbg.raycastTarget = false;
            rbg.type = Image.Type.Simple;
            UiKit.Stretch(rbg.rectTransform, UiKit.Outline, UiKit.Outline, UiKit.Outline, UiKit.Outline);
            Stitches.Add(ring.transform, Palette.WithAlpha(Palette.Hex("#D7AE85"), 0.95f), 999f, 10f, 0.6f);
            var fgo = new GameObject("Face", typeof(RectTransform));
            fgo.transform.SetParent(ring.transform, false);
            var face = fgo.AddComponent<RawImage>();
            UiKit.Stretch(face.rectTransform, 6, 6, 6, 6);
            face.texture = TexGen.CatFace(coat);
            face.raycastTarget = false;
            // a party hat stuck on the frame on its birthday
            var hat = UiKit.Image(ring.transform, "PartyHat", Color.white, UiKit.Icon("partyhat"));
            UiKit.Place(hat.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12, -6), new Vector2(84, 84));
            hat.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);

            // friendship: five hearts on a little band across the bottom of the frame
            var band = UiKit.Image(cell, "Hearts", UiKit.Line, UiKit.Pill);
            band.raycastTarget = false;
            UiKit.Place(band.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -204), new Vector2(236, 52));
            var bandFace = UiKit.Image(band.transform, "Face", Palette.Hex("#FFF6EC"), UiKit.Pill);
            UiKit.Stretch(bandFace.rectTransform, 5, 5, 5, 5);
            var hearts = new Image[5];
            for (int h = 0; h < 5; h++)
            {
                hearts[h] = UiKit.Image(band.transform, "Heart" + h, HeartOff, UiKit.Icon("heart"));
                UiKit.Place(hearts[h].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((h - 2) * 42f, 1f), new Vector2(36, 36));
            }

            var name = UiKit.Title(cell, "Name", who.name, 46);
            UiKit.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -236), new Vector2(340, 56));
            var line = UiKit.Label(cell, "Line", who.line, 26, UiKit.Line, false);
            line.font = UiKit.BodyBold;
            line.enableAutoSizing = true; line.fontSizeMin = 17; line.fontSizeMax = 26;
            UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -292), new Vector2(338, 70));

            // moon: naps on finished levels; hand: pets; cake: birthday
            var stats = UiKit.Rect("Stats", cell);
            UiKit.Place(stats, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(340, 50));
            var naps = AlbumChip(stats, "moon", Palette.Hex("#8C7BD8"), -118f, 64f, 36f);
            var pets = AlbumChip(stats, "hand", Palette.Hex("#F0907A"), -8f, 64f, 36f);
            var bday = AlbumChip(stats, "cake", Color.white, 98f, 84f, 28f);
            bday.enableAutoSizing = true; bday.fontSizeMin = 14; bday.fontSizeMax = 28;

            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = cardFace;
            int c = coat;
            btn.onClick.AddListener(() => TapAlbumCard(c));
            _albumCards.Add(new AlbumCard
            {
                coat = coat, face = face, name = name, line = line, naps = naps, pets = pets, bday = bday, stats = stats.gameObject,
                hat = hat.gameObject, ring = ring.rectTransform, ringImg = ring, hearts = band.rectTransform, heart = hearts,
            });
        }

        // a small icon and a number (or a date) beside it
        TextMeshProUGUI AlbumChip(RectTransform parent, string icon, Color color, float x, float width, float size)
        {
            var img = UiKit.Image(parent, icon, color, UiKit.Icon(icon));
            img.raycastTarget = false;
            img.preserveAspect = true;
            UiKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 26f, 0f), new Vector2(42, 42));
            var t = UiKit.Label(parent, icon + "Count", "0", size, UiKit.Line, true, TextAlignmentOptions.Left);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x - 2f, 0f), new Vector2(width, 50));
            return t;
        }

        void RefreshAlbum()
        {
            RefreshOwnCard();
            var naps = Memories.Naps(out var met);       // every cat in a level up to the first one not finished yet has been met
            foreach (var card in _albumCards)
            {
                int coat = card.coat;
                int pets = SaveData.Pets(coat);
                bool birthday = Days.IsBirthday(coat);
                card.known = met[coat] || pets > 0;
                card.face.color = card.known ? Color.white : new Color(0.24f, 0.19f, 0.32f, 0.9f);
                card.name.text = card.known ? Cast.All[coat].name : "?";
                card.line.text = !card.known ? "Not met yet" : (birthday ? "Happy birthday!" : Cast.All[coat].line);
                card.stats.SetActive(card.known);
                card.hearts.gameObject.SetActive(card.known);
                card.hat.SetActive(card.known && birthday);
                card.naps.text = naps[coat].ToString();
                card.pets.text = pets.ToString();
                card.bday.text = birthday ? "Today!" : Days.BirthdayText(coat);
                int hearts = FriendHearts(pets + 2 * naps[coat]);
                for (int h = 0; h < card.heart.Length; h++) card.heart[h].color = h < hearts ? Palette.Heart : HeartOff;
                card.ringImg.color = hearts >= card.heart.Length ? Gold : UiKit.Line;
            }
        }

        // a tap on a card: the cat answers (a shadow just bonks), its hearts bounce; on its birthday, confetti
        void TapAlbumCard(int coat)
        {
            var card = _albumCards.Find(a => a.coat == coat);
            if (card == null) return;
            if (!card.known) { GameAudio.I?.Bonk(); return; }
            GameAudio.I?.Trill(1f + ((coat * 37 + 11) % 9 - 4) * 0.028f);
            Haptics.Light();
            StartCoroutine(Pop(card.ring, 0.45f, 0.8f));
            StartCoroutine(Pop(card.hearts, 0.4f, 0.7f, 0.08f));
            if (Days.IsBirthday(coat))
                UiFx.Burst(this, (RectTransform)card.ring.parent, new Vector2(0f, 110f), 12, 70f, Palette.Heart, Gold, Palette.Hex("#8DB8F2"));
        }
    }
}
