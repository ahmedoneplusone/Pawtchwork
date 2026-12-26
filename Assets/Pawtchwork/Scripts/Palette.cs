using UnityEngine;

namespace Pawtchwork
{
    // ART BIBLE — the single source of every colour in the game.
    // Style:   Sunlit top-down diorama. Chunky plush cats lying belly-up on a rug, crisp painted faces and coat
    //          markings, saturated warm colours, honey floorboards cut by bright window light, props cropped by
    //          the frame. Every surface uses the Pawtchwork/SoftLit or Pawtchwork/Cat shader.
    // Palette: floor #E8913F honey · rug #F49AAE candy pink · leaf #3FAE4A · terracotta #E0603A
    //          ink #2E2433 (outlines, never pure black) · accent #FFC83D sunflower · sun #FFE7A3.
    // Mood:    Afternoon sun pours through window panes from the upper left; warm amber bounce in the shade.
    //          Chapter two moves to a sunny beach towel, chapter three to the same den under moonlight.
    public static class Palette
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Room
        public static readonly Color Floor = Hex("#E8913F");
        public static readonly Color FloorDark = Hex("#D27A2F");
        public static readonly Color FloorLight = Hex("#F5A858");
        public static readonly Color FloorSeam = Hex("#A9581F");
        public static readonly Color Sand = Hex("#E8D7B5");      // pale real beach sand
        public static readonly Color SandLight = Hex("#F6EDD8");
        public static readonly Color SandDark = Hex("#CBB38B");
        public static readonly Color Sea = Hex("#2E9BDB");
        public static readonly Color SeaLight = Hex("#5CC4EF");
        public static readonly Color Foam = Hex("#F4FBFF");
        public static readonly Color Wall = Hex("#F3D2A6");
        public static readonly Color WallStripe = Hex("#EBC28E");
        public static readonly Color Trim = Hex("#FFF4E2");
        public static readonly Color Wood = Hex("#B8693A");
        public static readonly Color WoodDark = Hex("#8A4A26");
        public static readonly Color WoodLight = Hex("#D88A4F");
        public static readonly Color Linen = Hex("#FBF1DE");
        public static readonly Color LinenShade = Hex("#EADBC2");
        public static readonly Color Props = Hex("#3FB5A3");
        public static readonly Color PropsDark = Hex("#2C8C7E");
        public static readonly Color Leaf = Hex("#3FAE4A");
        public static readonly Color LeafDark = Hex("#25853A");
        public static readonly Color LeafLight = Hex("#74D05E");
        public static readonly Color Pot = Hex("#E0603A");
        public static readonly Color PotDark = Hex("#B4472A");
        public static readonly Color Shadow = Hex("#5B3A4A");
        public static readonly Color Accent = Hex("#FFC83D");
        public static readonly Color Coral = Hex("#FF6F59");
        public static readonly Color Heart = Hex("#FF5D8F");
        public static readonly Color Ink = Hex("#2E2433");
        public static readonly Color InkSoft = Hex("#6E5A72");
        public static readonly Color Sun = Hex("#FFE7A3");
        public static readonly Color Lamp = Hex("#FFD08A");
        public static readonly Color Moon = Hex("#9DB6FF");

        // Rugs and mats
        public static readonly Color Rug1 = Hex("#F49AAE");      // candy pink
        public static readonly Color Rug2 = Hex("#FCD3DC");      // chevron light
        public static readonly Color Rug3 = Hex("#E2738B");      // border
        public static readonly Color RugRim = Hex("#D35E78");
        public static readonly Color Towel = Hex("#F7E2C2");
        public static readonly Color TowelStripe = Hex("#E2784C");
        public static readonly Color TowelDark = Hex("#C65A33");
        public static readonly Color Mat = Hex("#6FC7D9");       // fold-out mats (grid extensions)
        public static readonly Color MatStripe = Hex("#F7F2E8");
        public static readonly Color MatBack = Hex("#E6D8C2");

        // Board grid
        public static readonly Color CellLine = Hex("#FFFFFF");
        public static readonly Color CellPreview = Hex("#6CB8FF");
        public static readonly Color CellPlaced = Hex("#93E27C");
        public static readonly Color CellBad = Hex("#FF6464");

        // Props
        public static readonly Color Yarn = Hex("#38B9C9");
        public static readonly Color YarnDark = Hex("#2690A3");
        public static readonly Color Teapot = Hex("#6FA8F2");
        public static readonly Color TeapotDark = Hex("#4A86D8");
        public static readonly Color Brass = Hex("#F2C14E");
        public static readonly Color[] Books = { Hex("#E8503F"), Hex("#3D7FD9"), Hex("#F2B630"), Hex("#4DB86A"), Hex("#9C5FD6") };
        public static readonly Color Paper = Hex("#FFF8EC");
        public static readonly Color Cushion = Hex("#6DD3C3");
        public static readonly Color CushionDark = Hex("#45B3A2");
        public static readonly Color Armchair = Hex("#D9433F");
        public static readonly Color ArmchairDark = Hex("#AE2F31");

        // Legacy fabric swatches (clutter, confetti)
        public static readonly Color[] Fabric =
        {
            Hex("#FF8C5A"), // tangerine
            Hex("#5CC08A"), // mint
            Hex("#FFD24D"), // butter
            Hex("#FF7A9C"), // bubblegum
            Hex("#4F9BEA"), // denim
            Hex("#FFF2DE"), // cream
            Hex("#B48CF2"), // lilac
            Hex("#FFB25C"), // peach
        };
        public static readonly Color Thread = Hex("#FFF8EC");
        public static readonly Color Binding = Hex("#D35E78");
        public static readonly Color QuiltBack = Hex("#F4E6CF");

        // Cats
        public static readonly Color Eye = Hex("#2E2433");
        public static readonly Color EyeShine = Hex("#FFFFFF");
        public static readonly Color Nose = Hex("#F2788A");
        public static readonly Color InnerEar = Hex("#F7A0A8");
        public static readonly Color Blush = Hex("#FF8FA3");
        public static readonly Color Mouth = Hex("#3A2430");
        public static readonly Color Pads = Hex("#FF8FA6");

        // UI — chunky stickers: ink outlines, saturated fills
        public static readonly Color UiPaper = Hex("#FFF7EA");
        public static readonly Color UiPaperDark = Hex("#F6E3C6");
        public static readonly Color UiButton = Hex("#FF8A3D");
        public static readonly Color UiButtonDark = Hex("#D9672A");
        public static readonly Color UiSage = Hex("#3CC6B4");
        public static readonly Color UiSageDark = Hex("#25A08F");
        public static readonly Color UiMustard = Hex("#FFC83D");
        public static readonly Color UiLocked = Hex("#C9B8A6");
        public static readonly Color UiPink = Hex("#FF7AA2");
        public static readonly Color Good = Hex("#5BCB72");
        public static readonly Color Bad = Hex("#FF6464");
        public static readonly Color Valid = Hex("#6CB8FF");
        public static readonly Color Invalid = Hex("#FF6464");

        public enum FloorKind { Planks, Sand, Grass, Tatami, LightPlanks, DarkPlanks, Forest, Honey, Tiles, Deck }

        public struct Mood
        {
            public Color key; public float intensity; public Vector2 angles; // x = elevation, y = azimuth
            public Color sky, equator, ground; public Color shadowTint; public float temperature;
            public Color beam; public float beamStrength; public Color floorTint;
            public FloorKind floor;
            public float floorShade, boardShade, exposure;
            public bool night;
            public Color bg;
        }

        public static Mood ChapterMood(int chapter) => MoodFor(new Setting(chapter == 2 ? Place.Beach : Place.Den, (DayTime)Mathf.Clamp(chapter - 1, 0, 2)));

        // time of day sets the sun; the place sets the floor, the bounce light and how much of the set is in shade
        static Mood Base(DayTime t)
        {
            switch (t)
            {
                case DayTime.Afternoon: // golden hour: honey light from the upper left, long warm shadows
                    return new Mood
                    {
                        key = Hex("#FFE4B8"), intensity = 1.36f, angles = new Vector2(42f, 132f),
                        sky = Hex("#FFD9B0"), equator = Hex("#EDA884"), ground = Hex("#9A532B"),
                        shadowTint = Hex("#B77684"), temperature = 9f,
                        beam = Hex("#FFD58A"), beamStrength = 0.65f, floorTint = Color.white,
                        floorShade = 0.46f, boardShade = 0.86f, exposure = 0.08f, night = false
                    };
                case DayTime.Sunset: // the sun sits low: rose and orange light from the side, long plum shadows
                    return new Mood
                    {
                        key = Hex("#FFB48A"), intensity = 1.34f, angles = new Vector2(31f, 118f),
                        sky = Hex("#FFB9A6"), equator = Hex("#F08E7C"), ground = Hex("#7E4250"),
                        shadowTint = Hex("#93598C"), temperature = 14f,
                        beam = Hex("#FFA56A"), beamStrength = 0.7f, floorTint = Color.white,
                        floorShade = 0.4f, boardShade = 0.82f, exposure = 0.06f, night = false
                    };
                case DayTime.Night: // moonlight through the window, lamps glowing
                    return new Mood
                    {
                        key = Hex("#AFC4FF"), intensity = 1.25f, angles = new Vector2(52f, 140f),
                        sky = Hex("#5E6AB0"), equator = Hex("#6C6292"), ground = Hex("#2C2A48"),
                        shadowTint = Hex("#4A5180"), temperature = -10f,
                        beam = Hex("#B9CBFF"), beamStrength = 0.45f, floorTint = Color.white,
                        floorShade = 0.24f, boardShade = 0.62f, exposure = 0.05f, night = true
                    };
                default: // fresh morning: crisp white-gold sun from the upper right, soft lilac shade
                    return new Mood
                    {
                        key = Hex("#FFF4D8"), intensity = 1.3f, angles = new Vector2(50f, 222f),
                        sky = Hex("#D6E8FF"), equator = Hex("#F6D4B4"), ground = Hex("#A8724A"),
                        shadowTint = Hex("#A88BB4"), temperature = 2f,
                        beam = Hex("#FFF6D6"), beamStrength = 0.55f, floorTint = Color.white,
                        floorShade = 0.5f, boardShade = 0.88f, exposure = 0.12f, night = false
                    };
            }
        }

        public static Mood MoodFor(Setting s)
        {
            var m = Base(s.time);
            switch (s.place)
            {
                case Place.Beach:
                    m.floor = FloorKind.Sand; m.bg = Sand;
                    if (m.night)
                    {
                        // the beach at night: soft silver moonlight, blue-grey sand, the sea dark beyond it (an open
                        // place has no window to keep the moon out, so the light itself is dimmer than indoors)
                        m.key = Hex("#A9BCF5"); m.intensity = 0.95f;
                        m.sky = Hex("#4A5C98"); m.equator = Hex("#5C5E80"); m.ground = Hex("#2A2A40");
                        m.floorTint = Hex("#BCBEDA");
                        m.floorShade = 0.44f; m.boardShade = 0.74f; m.beamStrength = 0.35f; m.exposure = 0.03f;
                        break;
                    }
                    m.sky = Color.Lerp(m.sky, Hex("#9CD6F5"), 0.6f); m.equator = Color.Lerp(m.equator, Hex("#F6C88C"), 0.5f);
                    m.shadowTint = Hex("#C98652"); m.intensity += 0.04f;
                    m.floorShade = 0.8f; m.boardShade = 0.88f; m.beamStrength = 0.5f;
                    break;
                case Place.Picnic:
                    m.floor = FloorKind.Grass; m.bg = Hex("#6DBE4B");
                    if (m.night)
                    {
                        // the garden at night: soft moonlight, blue-green grass, cool shade
                        m.key = Hex("#A9BCF5"); m.intensity = 0.95f;
                        m.sky = Hex("#4A5C98"); m.equator = Hex("#56607E"); m.ground = Color.Lerp(m.ground, Hex("#1E3220"), 0.5f);
                        m.floorTint = Hex("#C4CDEC");
                        m.floorShade = 0.5f; m.boardShade = 0.78f; m.beamStrength = 0.35f; m.exposure = 0.03f;
                        break;
                    }
                    m.sky = Color.Lerp(m.sky, Hex("#BFE3FF"), 0.5f); m.ground = Color.Lerp(m.ground, Hex("#4E7A2E"), 0.5f);
                    m.floorShade = 0.78f; m.boardShade = 0.88f; m.beamStrength = 0.45f;
                    break;
                case Place.Campfire:
                    // a starry clearing lit by the fire and lanterns: warm firelight, cool navy shade (never violet)
                    m.floor = FloorKind.Forest; m.bg = Hex("#1A2A22");
                    if (!m.night)
                    {
                        // the same clearing by day: sunlight through the pines, the fire only a small warm glow
                        m.bg = Hex("#35583A"); m.ground = Color.Lerp(m.ground, Hex("#3E6A34"), 0.5f);
                        m.sky = Color.Lerp(m.sky, Hex("#BFE3FF"), 0.35f);
                        m.floorShade = 0.6f; m.boardShade = 0.86f; m.beamStrength = 0.42f;
                        break;
                    }
                    m.key = Hex("#FFB878"); m.intensity = 1.22f; m.angles = new Vector2(38f, 205f);
                    m.sky = Hex("#41548C"); m.equator = Hex("#5A586E"); m.ground = Hex("#1C2230");
                    m.shadowTint = Hex("#33405E"); m.temperature = 2f;
                    m.beam = Hex("#FFC27A"); m.beamStrength = 0.4f;
                    m.floorShade = 0.32f; m.boardShade = 0.74f; m.exposure = 0.14f;
                    break;
                case Place.Cabin:
                    m.floor = FloorKind.DarkPlanks; m.bg = Hex("#5E321E");
                    if (!m.night)
                    {
                        // the cabin by day: window light on the dark boards, the hearth still glowing
                        m.key = Color.Lerp(m.key, Hex("#FFC58E"), 0.35f);
                        m.floorShade = 0.36f; m.boardShade = 0.82f; m.beamStrength = 0.5f;
                        break;
                    }
                    m.key = Hex("#FFC58E"); m.intensity = 1.22f; m.angles = new Vector2(40f, 180f);
                    m.sky = Hex("#6A4C8E"); m.equator = Hex("#8C4E48"); m.ground = Hex("#2E1C26");
                    m.shadowTint = Hex("#5B3352"); m.temperature = 6f;
                    m.beam = Hex("#FFD09A"); m.beamStrength = 0.4f;
                    m.floorShade = 0.3f; m.boardShade = 0.68f; m.exposure = 0.1f;
                    break;
                case Place.Tatami:
                    m.floor = FloorKind.Tatami; m.bg = Hex("#C8B676");
                    m.floorShade += 0.05f;
                    break;
                case Place.Cafe:
                    // warm tiles, soft light through the shop window
                    m.floor = FloorKind.Tiles; m.bg = Hex("#D9B99C");
                    if (!m.night) { m.floorShade = 0.6f; m.boardShade = 0.88f; }
                    break;
                case Place.Balcony:
                    m.floor = FloorKind.Deck; m.bg = Hex("#A9B4C8");
                    if (m.night)
                    {
                        m.key = Hex("#B9C8FF"); m.intensity = 1.0f;
                        m.sky = Hex("#566AA8"); m.equator = Hex("#6C6C92"); m.ground = Hex("#2A3050");
                        m.floorTint = Hex("#A9B4DC"); m.floorShade = 0.42f; m.boardShade = 0.7f; m.beamStrength = 0.35f; m.exposure = 0.05f;
                        break;
                    }
                    m.sky = Color.Lerp(m.sky, Hex("#CFE6FF"), 0.55f); m.ground = Color.Lerp(m.ground, Hex("#8C9AB8"), 0.5f);
                    m.shadowTint = Hex("#7F8FC4"); m.floorShade = 0.8f; m.boardShade = 0.9f; m.beamStrength = 0.45f;
                    break;
                case Place.Bedroom:
                    // pale oak boards (the Blender look), lit through one big window
                    m.floor = FloorKind.Honey; m.bg = Hex("#CDB08C");
                    break;
                default:
                    m.floor = FloorKind.Honey; m.bg = Hex("#CDB08C");
                    break;
            }
            if (m.night && !s.Fire) m.bg = Color.Lerp(m.bg, Hex("#2E2550"), 0.55f);
            // living room and bedroom by day: deeper shade so the window-shaped sunbeams really glow
            if ((s.place == Place.Den || s.place == Place.Bedroom) && !m.night) { m.floorShade = 0.42f; m.intensity += 0.08f; }
            // floors sit a step back from the things on them, so the quilt, the cats and the props are what pops
            if (!m.night)
            {
                if (s.place == Place.Den || s.place == Place.Bedroom) m.floorTint = Color.white;
                else if (s.Outdoor) m.floorTint = Hex("#F1EAE0");
            }
            return m;
        }

        public enum Pattern { Solid, Tabby, Patches, Tuxedo, Points, Spots, Calico, Socks, Mask }

        public struct Coat
        {
            public string label; public Color baseC, belly, mark, mark2; public Pattern pattern;
            public Color nose; public float stripes;
            public Color eye; public bool sclera; public bool fangs; public bool darkFur;
        }

        public static readonly Coat[] Coats =
        {
            new Coat { label = "Marmalade", baseC = Hex("#F5A23B"), belly = Hex("#FFE7C6"), mark = Hex("#DB7426"), mark2 = Hex("#DB7426"), pattern = Pattern.Tabby, nose = Hex("#F4848E"), stripes = 3.1f, eye = Hex("#3B8FE8"), sclera = true },
            new Coat { label = "Midnight", baseC = Hex("#27232C"), belly = Hex("#332E39"), mark = Hex("#27232C"), mark2 = Hex("#27232C"), pattern = Pattern.Solid, nose = Hex("#5A4E5F"), eye = Hex("#9BE86A"), darkFur = true },
            new Coat { label = "Calico", baseC = Hex("#FFFBF6"), belly = Hex("#FFFFFF"), mark = Hex("#EE8A35"), mark2 = Hex("#2F2A30"), pattern = Pattern.Calico, nose = Hex("#E86C6C"), eye = Hex("#F5B83D") },
            new Coat { label = "Smoky", baseC = Hex("#5E5960"), belly = Hex("#76717A"), mark = Hex("#4C474F"), mark2 = Hex("#4C474F"), pattern = Pattern.Solid, nose = Hex("#8C7B86"), eye = Hex("#FF8A26"), darkFur = true },
            new Coat { label = "Silver Tabby", baseC = Hex("#D8D3CB"), belly = Hex("#F4F1EC"), mark = Hex("#8A847D"), mark2 = Hex("#8A847D"), pattern = Pattern.Tabby, nose = Hex("#E7909C"), stripes = 3.6f, eye = Hex("#7BC96B") },
            new Coat { label = "Tuxedo", baseC = Hex("#2A2730"), belly = Hex("#FFFFFF"), mark = Hex("#2A2730"), mark2 = Hex("#2A2730"), pattern = Pattern.Tuxedo, nose = Hex("#E57E8C"), eye = Hex("#3CCFC4"), darkFur = true },
            new Coat { label = "Siamese", baseC = Hex("#F2E7D8"), belly = Hex("#FBF6EE"), mark = Hex("#5A4033"), mark2 = Hex("#5A4033"), pattern = Pattern.Points, nose = Hex("#6B4A3E"), eye = Hex("#4FB0F2"), sclera = true },
            new Coat { label = "Blue", baseC = Hex("#7F8DA6"), belly = Hex("#9EABC0"), mark = Hex("#6E7B93"), mark2 = Hex("#6E7B93"), pattern = Pattern.Solid, nose = Hex("#B98A9A"), eye = Hex("#7FD35B") },
            new Coat { label = "Brown Tabby", baseC = Hex("#A3714B"), belly = Hex("#EDD4B2"), mark = Hex("#5C3A25"), mark2 = Hex("#5C3A25"), pattern = Pattern.Tabby, nose = Hex("#D97A7E"), stripes = 3.0f, eye = Hex("#F2C434") },
            new Coat { label = "Snow", baseC = Hex("#FAF8F4"), belly = Hex("#FFFFFF"), mark = Hex("#97A1B3"), mark2 = Hex("#97A1B3"), pattern = Pattern.Mask, nose = Hex("#F2939F"), eye = Hex("#5AB4F0"), sclera = true },
            new Coat { label = "Tortie", baseC = Hex("#3B2F2D"), belly = Hex("#4A3B38"), mark = Hex("#D9823A"), mark2 = Hex("#F2B26A"), pattern = Pattern.Patches, nose = Hex("#C97F76"), eye = Hex("#F5B83D"), darkFur = true },
            new Coat { label = "Ginger & White", baseC = Hex("#FFFFFF"), belly = Hex("#FFFFFF"), mark = Hex("#F09B44"), mark2 = Hex("#F09B44"), pattern = Pattern.Patches, nose = Hex("#F08A94"), eye = Hex("#7CCB5C") },
            new Coat { label = "Cinnamon Spots", baseC = Hex("#E3AE72"), belly = Hex("#FAEBD6"), mark = Hex("#8A5330"), mark2 = Hex("#8A5330"), pattern = Pattern.Spots, nose = Hex("#D9787E"), eye = Hex("#7FD35B") },
            new Coat { label = "Socks", baseC = Hex("#8B8792"), belly = Hex("#FFFFFF"), mark = Hex("#6F6B76"), mark2 = Hex("#6F6B76"), pattern = Pattern.Socks, nose = Hex("#E58C98"), eye = Hex("#FFD23A") },
            new Coat { label = "Lilac Cream", baseC = Hex("#E3CED8"), belly = Hex("#FBF3F6"), mark = Hex("#CBAFBD"), mark2 = Hex("#CBAFBD"), pattern = Pattern.Solid, nose = Hex("#EC8DA4"), eye = Hex("#5DBE8E") },
        };

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
