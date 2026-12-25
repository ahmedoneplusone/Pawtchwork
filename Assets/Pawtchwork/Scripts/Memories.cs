using UnityEngine;

namespace Pawtchwork
{
    // Keepsakes for the Memory Box (GameUI12.cs).
    //  - Gifts: twenty little things the cats leave you, one in the 4th and one in the 8th level of every chapter, each
    //    fitting its place (a seashell on the beach, a pinecone at the campfire) and each from a cat sleeping there. The
    //    first time such a level is finished the cat hands it over; finished levels keep theirs, so nothing is stored
    //    but whether the box has shown it yet.
    //  - Letters: a thank-you note from every cat, written once you are good friends (three hearts in the Cat Album:
    //    pets + two for every nap on a finished level). A win tells you about one new letter at a time.
    public static class Memories
    {
        public sealed class Gift
        {
            public readonly string name;
            public readonly int level, giver;
            public Gift(string name, int level, int giver) { this.name = name; this.level = level; this.giver = giver; }
        }

        public static readonly Gift[] Gifts =
        {
            new Gift("Daisy", 3, 9), new Gift("Odd sock", 7, 13), new Gift("Seashell", 13, 0), new Gift("Shiny button", 17, 14),
            new Gift("Hair ribbon", 23, 6), new Gift("Four-leaf clover", 27, 7), new Gift("Pinecone", 33, 8), new Gift("Pillow feather", 37, 12),
            new Gift("Paper crane", 43, 3), new Gift("Sea glass", 47, 4), new Gift("Star sticker", 53, 2), new Gift("Mitten", 57, 1),
            new Gift("Acorn", 63, 9), new Gift("Toasted marshmallow", 67, 11), new Gift("Dandelion", 73, 5), new Gift("Tiny teacup", 77, 0),
            new Gift("Wool pompom", 83, 10), new Gift("Strawberry", 87, 11), new Gift("Smooth pebble", 93, 13), new Gift("Marble", 97, 7),
        };

        // the gift a level gives, or -1
        public static int GiftAt(int levelIndex)
        {
            for (int g = 0; g < Gifts.Length; g++) if (Gifts[g].level == levelIndex) return g;
            return -1;
        }

        public static bool Found(int g) => g >= 0 && g < Gifts.Length && Gifts[g].level < LevelData.All.Length && SaveData.IsDone(LevelData.All[Gifts[g].level].id);

        public static int FoundCount()
        {
            int n = 0;
            for (int g = 0; g < Gifts.Length; g++) if (Found(g)) n++;
            return n;
        }

        public static string GiftLevelId(int g) => Gifts[g].level < LevelData.All.Length ? LevelData.All[Gifts[g].level].id : "";

        // ------------------------------------------------------------------ letters
        public const int LetterHearts = 3;
        public const string Greeting = "Dear friend,";

        // one from every cat of the cast, in its own voice
        public static readonly string[] Letters =
        {
            "I tried to write you a letter, but I forgot what letters are. Thank you for the comfy spots!",
            "Thank you for all the sunny spots. The dark is much less scary when you are around.",
            "You have excellent taste in nap spots. Almost as excellent as my whiskers.",
            "The last nap was acceptable. Do not tell anyone I said so.",
            "Thank you for the quiet naps. No toast anywhere. Perfect.",
            "Thank you for always being on time. My two o'clock nap was splendid.",
            "I have so much to tell you. Mostly: thank you. Also: more blankets.",
            "Thank you for the roomy spots. There is a lot of me to fit.",
            "Thanks for the groovy naps! I danced in my dreams all night long.",
            "I kneaded your blanket to say thank you. It is very soft now.",
            "Thank you for putting up with me. I only knocked over three things today!",
            "Thank you for the naps. Is it dinner time? It feels like dinner time.",
            "Thank you for the cozy spots. The ghost in the corner says hi.",
            "Thank you for finding room for all of me. I am still arriving.",
            "Thank you for keeping me warm. My scarf says thank you too.",
        };

        // naps: in how many finished levels each cat slept; met: in a level reached so far
        public static int[] Naps(out bool[] met)
        {
            int n = Cast.All.Length;
            var naps = new int[n];
            met = new bool[n];
            int reach = SaveData.FirstUnfinished();
            if (reach < 0 || reach >= LevelData.All.Length) reach = LevelData.All.Length - 1;
            for (int i = 0; i < LevelData.All.Length; i++)
            {
                var l = LevelData.All[i];
                bool done = SaveData.IsDone(l.id);
                foreach (var cd in l.cats)
                {
                    if (cd.kitten) continue;   // a kitten wears its mum's coat, but its naps are its own
                    int coat = ((cd.coat % n) + n) % n;
                    if (done) naps[coat]++;
                    if (done || i <= reach) met[coat] = true;
                }
            }
            return naps;
        }

        public static int Hearts(int coat, int[] naps) => GameUI.FriendHearts(SaveData.Pets(coat) + 2 * naps[coat]);
        public static bool LetterOpen(int coat, int[] naps) => coat >= 0 && coat < Letters.Length && Hearts(coat, naps) >= LetterHearts;

        // a win: the first cat of this level whose letter is ready and has not been told about yet (-1 if none)
        public static int NewLetterIn(LevelDef level)
        {
            if (level == null) return -1;
            var naps = Naps(out _);
            int n = Cast.All.Length;
            foreach (var cd in level.cats)
            {
                int coat = ((cd.coat % n) + n) % n;
                if (LetterOpen(coat, naps) && SaveData.Letter(coat) == 0) { SaveData.SetLetter(coat, 1); return coat; }
            }
            return -1;
        }

        // anything in the box not looked at yet: a gift not shown, a letter not read
        public static bool AnyNew()
        {
            for (int g = 0; g < Gifts.Length; g++) if (Found(g) && !SaveData.GiftSeen(g)) return true;
            var naps = Naps(out _);
            for (int c = 0; c < Letters.Length; c++) if (LetterOpen(c, naps) && SaveData.Letter(c) < 2) return true;
            return false;
        }
    }
}
