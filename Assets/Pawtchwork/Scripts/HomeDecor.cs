using System.Collections.Generic;

namespace Pawtchwork
{
    // The cat home's furniture (GameController7.cs, RoomHome.cs, GameUI16.cs): pieces from every place's Blender set
    // (Resources/Env/<place>/<picture>), each unlocked by the stars earned in the levels. A piece is set out in the
    // living room as soon as it is unlocked; the Decorate card puts it away or out again.
    public static class HomeDecor
    {
        public sealed class Item
        {
            public readonly string id, name, pic;
            public readonly int stars;
            public Item(string id, string name, string pic, int stars) { this.id = id; this.name = name; this.pic = pic; this.stars = stars; }
        }

        public static readonly Item[] All =
        {
            new Item("catbed", "Cat Bed", "den/catbed", 0),
            new Item("armchair", "Armchair", "den/armchair", 5),
            new Item("monstera", "Monstera", "den/monstera", 12),
            new Item("books", "Book Pile", "den/books4", 20),
            new Item("pouf", "Pouf", "den/pouf", 30),
            new Item("andon", "Paper Lamp", "tatami/andon", 45),
            new Item("bonsai", "Bonsai", "tatami/bonsai", 60),
            new Item("teddy", "Teddy Bear", "bedroom/teddy", 80),
            new Item("fireplace", "Fireplace", "cabin/fireplace", 100),
            new Item("basket", "Picnic Basket", "picnic/basket", 130),
            new Item("deckchair", "Deck Chair", "beach/deckchair", 170),
            new Item("tent", "Little Tent", "camp/tent", 220),
        };

        // the stars that count (an editor check can try the room with more: never set in the game)
        public static int StarsOverride = -1;
        public static int Stars => StarsOverride >= 0 ? StarsOverride : SaveData.TotalStars();

        public static bool Unlocked(Item it) => Stars >= it.stars;

        public static int UnlockedCount()
        {
            int n = 0, s = Stars;
            foreach (var it in All) if (s >= it.stars) n++;
            return n;
        }

        // pieces unlocked since the Decorate card was last opened (a dot on the title's house)
        public static int NewCount() => UnlockedCount() - SaveData.HomeSeen;

        // what stands in the room now
        public static HashSet<string> Placed()
        {
            var set = new HashSet<string>();
            int s = Stars;
            foreach (var it in All) if (s >= it.stars && SaveData.HomeOut(it.id)) set.Add(it.id);
            return set;
        }
    }
}
