using UnityEngine;

namespace Pawtchwork
{
    // ART BIBLE — the single source of every colour in the game.
    // Style:   Soft-lit storybook diorama: chubby mochi cats and puffy quilt patches, gentle wrapped light,
    //          warm rim glow, everything rounded. One shader family (Pawtchwork/SoftLit) for the whole frame.
    // Palette: floor #B98A5E honey pine · walls #F3E3C8 buttermilk · wood #A86F48 walnut · linen #FBF1DE
    //          props #7FA38A sage · shadow #7C6F96 lavender slate (never black) · accent #FF8A5B persimmon.
    // Mood:    Morning sun slants through a cottage window from the upper left; warm key, lavender shadow
    //          bounce, dust motes drifting in the beams. Chapters shift it to rainy afternoon and lamp-lit evening.
    public static class Palette
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Room
        public static readonly Color Floor = Hex("#B98A5E");
        public static readonly Color FloorDark = Hex("#8F6545");
        public static readonly Color FloorLight = Hex("#CFA274");
        public static readonly Color Wall = Hex("#F3E3C8");
        public static readonly Color WallStripe = Hex("#EBD3B0");
        public static readonly Color Trim = Hex("#FFF4E2");
        public static readonly Color Wood = Hex("#A86F48");
        public static readonly Color WoodDark = Hex("#7E5034");
        public static readonly Color WoodLight = Hex("#C08A5E");
        public static readonly Color Linen = Hex("#FBF1DE");
        public static readonly Color LinenShade = Hex("#EADBC2");
        public static readonly Color Props = Hex("#7FA38A");
        public static readonly Color PropsDark = Hex("#5E8169");
        public static readonly Color Leaf = Hex("#86B07A");
        public static readonly Color LeafDark = Hex("#5F8A59");
        public static readonly Color Pot = Hex("#D9825B");
        public static readonly Color Shadow = Hex("#7C6F96");
        public static readonly Color Accent = Hex("#FF8A5B");
        public static readonly Color Heart = Hex("#FF7A93");
        public static readonly Color Ink = Hex("#4A3B52");
        public static readonly Color InkSoft = Hex("#7A6A80");
        public static readonly Color Sun = Hex("#FFE3A3");
        public static readonly Color Lamp = Hex("#FFD08A");
        public static readonly Color Rug1 = Hex("#E7B7A3");
        public static readonly Color Rug2 = Hex("#F4DCC4");
        public static readonly Color Rug3 = Hex("#B9C9AE");
        public static readonly Color Yarn = Hex("#6FB7B5");
        public static readonly Color YarnDark = Hex("#4F9694");
        public static readonly Color Teapot = Hex("#A9C6E0");
        public static readonly Color TeapotDark = Hex("#7FA3C4");
        public static readonly Color Brass = Hex("#E2B866");
        public static readonly Color[] Books = { Hex("#C96F5A"), Hex("#6F8FB0"), Hex("#E4B95B"), Hex("#8DAE87"), Hex("#B78AB8") };
        public static readonly Color Paper = Hex("#FFF8EC");

        // Quilt fabrics
        public static readonly Color[] Fabric =
        {
            Hex("#E9A07C"), // apricot
            Hex("#9DBF9E"), // sage
            Hex("#F6D58E"), // butter
            Hex("#E3A3A9"), // rose
            Hex("#8FA9C9"), // denim
            Hex("#F7EAD3"), // cream
            Hex("#C9B6E4"), // lilac
            Hex("#F2B880"), // peach
        };
        public static readonly Color Thread = Hex("#FFF8EC");
        public static readonly Color Binding = Hex("#C9705A");
        public static readonly Color QuiltBack = Hex("#F4E6CF");

        // Cats
        public static readonly Color Eye = Hex("#2F2734");
        public static readonly Color EyeShine = Hex("#FFFFFF");
        public static readonly Color Nose = Hex("#F28C9C");
        public static readonly Color InnerEar = Hex("#F7B3BE");
        public static readonly Color Blush = Hex("#FF98AA");
        public static readonly Color Mouth = Hex("#5A4250");

        // UI
        public static readonly Color UiPaper = Hex("#FFF6E9");
        public static readonly Color UiPaperDark = Hex("#F3E3CB");
        public static readonly Color UiButton = Hex("#E07A5F");
        public static readonly Color UiButtonDark = Hex("#B85C45");
        public static readonly Color UiSage = Hex("#81B29A");
        public static readonly Color UiSageDark = Hex("#5F907A");
        public static readonly Color UiMustard = Hex("#F2CC8F");
        public static readonly Color UiLocked = Hex("#CDBFAE");
        public static readonly Color Good = Hex("#6CC08B");
        public static readonly Color Bad = Hex("#EE8577");
        public static readonly Color Valid = Hex("#FFF6D8");
        public static readonly Color Invalid = Hex("#FF8C7A");

        public struct Mood
        {
            public Color key; public float intensity; public Vector2 angles; // x = elevation, y = azimuth
            public Color sky, equator, ground; public Color shadowTint; public float temperature;
            public Color beam; public float beamStrength; public Color floorTint;
        }

        public static Mood ChapterMood(int chapter)
        {
            switch (chapter)
            {
                case 2: // rainy afternoon
                    return new Mood
                    {
                        key = Hex("#DCE6F2"), intensity = 0.95f, angles = new Vector2(48f, 150f),
                        sky = Hex("#9FB3D6"), equator = Hex("#C9C3CF"), ground = Hex("#6A5E66"),
                        shadowTint = Hex("#5F6E96"), temperature = -6f,
                        beam = Hex("#CFE0F5"), beamStrength = 0.35f, floorTint = Hex("#E8ECF3")
                    };
                case 3: // lamp-lit evening
                    return new Mood
                    {
                        key = Hex("#FFC58C"), intensity = 1.0f, angles = new Vector2(36f, 205f),
                        sky = Hex("#6D5E93"), equator = Hex("#B88E8A"), ground = Hex("#4E3B44"),
                        shadowTint = Hex("#5B4A7E"), temperature = 14f,
                        beam = Hex("#FFC27A"), beamStrength = 0.55f, floorTint = Hex("#F4D9C2")
                    };
                default: // morning light
                    return new Mood
                    {
                        key = Hex("#FFE8C8"), intensity = 1.2f, angles = new Vector2(40f, 145f),
                        sky = Hex("#B9C4EA"), equator = Hex("#EAD7BE"), ground = Hex("#6E5546"),
                        shadowTint = Hex("#7C6F96"), temperature = 8f,
                        beam = Hex("#FFE3A3"), beamStrength = 0.6f, floorTint = Color.white
                    };
            }
        }

        public enum Pattern { Solid, Tabby, Patches, Tuxedo, Points, Spots, Calico, Socks, Mask }

        public struct Coat
        {
            public string label; public Color baseC, belly, mark, mark2; public Pattern pattern;
            public Color nose; public float stripes;
        }

        public static readonly Coat[] Coats =
        {
            new Coat { label = "Cream & Peach", baseC = Hex("#FFF1DD"), belly = Hex("#FFFFFF"), mark = Hex("#F5B486"), mark2 = Hex("#F5B486"), pattern = Pattern.Patches, nose = Hex("#F49AA8"), stripes = 0f },
            new Coat { label = "Ginger Tabby", baseC = Hex("#F2A65A"), belly = Hex("#FFE9CF"), mark = Hex("#D7773A"), mark2 = Hex("#D7773A"), pattern = Pattern.Tabby, nose = Hex("#EE8E8E"), stripes = 2.6f },
            new Coat { label = "Smoke Tabby", baseC = Hex("#A3A2B3"), belly = Hex("#EDEAF2"), mark = Hex("#6F6B80"), mark2 = Hex("#6F6B80"), pattern = Pattern.Tabby, nose = Hex("#E79AA6"), stripes = 2.9f },
            new Coat { label = "Midnight Socks", baseC = Hex("#423D50"), belly = Hex("#F0EAF2"), mark = Hex("#423D50"), mark2 = Hex("#423D50"), pattern = Pattern.Socks, nose = Hex("#D98894"), stripes = 0f },
            new Coat { label = "Tuxedo", baseC = Hex("#36313F"), belly = Hex("#FFFFFF"), mark = Hex("#36313F"), mark2 = Hex("#36313F"), pattern = Pattern.Tuxedo, nose = Hex("#E38D9B"), stripes = 0f },
            new Coat { label = "Calico", baseC = Hex("#FFF6EA"), belly = Hex("#FFFFFF"), mark = Hex("#EE9A55"), mark2 = Hex("#4E4656"), pattern = Pattern.Calico, nose = Hex("#F29AA6"), stripes = 0f },
            new Coat { label = "Blue", baseC = Hex("#8FA0BC"), belly = Hex("#DCE3EF"), mark = Hex("#7889A8"), mark2 = Hex("#7889A8"), pattern = Pattern.Solid, nose = Hex("#D99AAA"), stripes = 0f },
            new Coat { label = "Lilac Point", baseC = Hex("#F5ECE1"), belly = Hex("#FFFAF4"), mark = Hex("#A796AD"), mark2 = Hex("#A796AD"), pattern = Pattern.Points, nose = Hex("#C8939F"), stripes = 0f },
            new Coat { label = "Brown Tabby", baseC = Hex("#B88F69"), belly = Hex("#F1E2CE"), mark = Hex("#7C5A40"), mark2 = Hex("#7C5A40"), pattern = Pattern.Tabby, nose = Hex("#D9838B"), stripes = 2.4f },
            new Coat { label = "Snow", baseC = Hex("#FFFDF8"), belly = Hex("#FFFFFF"), mark = Hex("#C9C5D6"), mark2 = Hex("#C9C5D6"), pattern = Pattern.Mask, nose = Hex("#F5A3B2"), stripes = 0f },
            new Coat { label = "Tortie", baseC = Hex("#4E4249"), belly = Hex("#6A5960"), mark = Hex("#D98B4A"), mark2 = Hex("#F2B67A"), pattern = Pattern.Patches, nose = Hex("#C98A84"), stripes = 0f },
            new Coat { label = "Cinnamon Spots", baseC = Hex("#DCA772"), belly = Hex("#F8E8D2"), mark = Hex("#9C6239"), mark2 = Hex("#9C6239"), pattern = Pattern.Spots, nose = Hex("#E0868C"), stripes = 0f },
            new Coat { label = "Apricot", baseC = Hex("#F8C7A0"), belly = Hex("#FFF1E2"), mark = Hex("#EBAE84"), mark2 = Hex("#EBAE84"), pattern = Pattern.Solid, nose = Hex("#F0919E"), stripes = 0f },
            new Coat { label = "Silver Tabby", baseC = Hex("#D7DAE1"), belly = Hex("#F8F9FB"), mark = Hex("#8D94A5"), mark2 = Hex("#8D94A5"), pattern = Pattern.Tabby, nose = Hex("#E5A0AC"), stripes = 3.1f },
        };

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
