namespace Pawtchwork
{
    public enum Place { Den, Bedroom, Beach, Picnic, Tatami, Cabin, Campfire }
    // Sunset was added last so the numbers of the first three never change
    public enum DayTime { Morning, Afternoon, Night, Sunset }

    // Where and when a level is laid out: a patchwork bed, the living-room carpet, a picnic blanket in the garden,
    // a futon in a tatami room, a beach towel, a knit blanket by the cabin fire or a plaid blanket at the campsite.
    // Every level of a chapter goes somewhere else (all seven places in turn, never the same twice in a row); each
    // chapter starts in its own place, and the time of day changes from level to level (morning, afternoon,
    // sunset, night).
    public struct Setting
    {
        public Place place;
        public DayTime time;

        public Setting(Place p, DayTime t) { place = p; time = t; }

        public bool Night => time == DayTime.Night;
        public bool Outdoor => place == Place.Beach || place == Place.Picnic || place == Place.Campfire;
        public bool Fire => place == Place.Cabin || place == Place.Campfire;

        // one place per chapter; there are seven places, so the last three chapters go back to an earlier one
        static readonly Place[] ChapterPlaces =
        {
            Place.Bedroom, Place.Den, Place.Picnic, Place.Tatami, Place.Beach,
            Place.Cabin, Place.Campfire, Place.Bedroom, Place.Picnic, Place.Den,
        };

        // the ten quilts of a chapter: two days go by and no two neighbours share a time of day. The fourth and
        // fifth are always by day (chapter one teaches sunbeams and shade there) and every chapter ends at night.
        static readonly DayTime[] Cycle =
        {
            DayTime.Morning, DayTime.Sunset, DayTime.Night, DayTime.Morning, DayTime.Afternoon,
            DayTime.Sunset, DayTime.Night, DayTime.Morning, DayTime.Afternoon, DayTime.Night,
        };
        static readonly DayTime[] DailyCycle = { DayTime.Morning, DayTime.Afternoon, DayTime.Sunset, DayTime.Night };

        public static Place PlaceOfChapter(int chapter)
        {
            int n = ChapterPlaces.Length;
            return ChapterPlaces[((chapter - 1) % n + n) % n];
        }

        public static Setting ForIndex(int index)
        {
            // a test quilt from the editor that names its place (never set in the game)
            var dbg = LevelData.DebugLevel;
            if (dbg != null && dbg.place >= 0)
                return new Setting((Place)dbg.place, (Place)dbg.place == Place.Beach ? DayTime.Morning : DayTime.Afternoon);
            // the cat home: the living room at the hour it is now
            if (index >= GameController.HomeBase) return new Setting(Place.Den, GameController.ClockTime(System.DateTime.Now));
            // the Nap Studio: the place and time picked for it
            if (index >= GameController.StudioBase) return new Setting(GameController.StudioPlace, GameController.StudioTime);
            if (index >= GameController.ShowBase)
            {
                // the Cat Show is held in the evening, in the place of its house rule (a cat-pile show goes round them)
                int s = index - GameController.ShowBase;
                var sdef = LevelData.Get(index);
                var sp = sdef.place >= 0 ? (Place)sdef.place : (Place)((s * 2 + 3) % 7);
                return new Setting(sp, sp == Place.Beach ? DayTime.Night : DayTime.Sunset);
            }
            if (index >= GameController.DailyBase)
            {
                // the Daily Quilt visits a different place every day and a different time of day
                int d = index - GameController.DailyBase;
                var dp = (Place)((d * 3 + 1) % 7);
                var dt = DailyCycle[d % DailyCycle.Length];
                if (dp == Place.Beach && dt != DayTime.Night) dt = DayTime.Morning;
                return new Setting(dp, dt);
            }
            if (index < 0 || index >= LevelData.All.Length) return new Setting(Place.Bedroom, DayTime.Morning);
            int ch = LevelData.All[index].chapter;
            int first = index;
            while (first > 0 && LevelData.All[first - 1].chapter == ch) first--;
            int k = index - first;
            // step through the seven places three at a time: a different place every level, no repeat side by side.
            // A level whose title names a place goes there ("Campfire Tales" at the campfire, "Picnic Basket" at the
            // picnic). The beach is always seen in the fresh morning light (or at night).
            var place = PlaceFromTitle(LevelData.All[index].title, out bool named) ;
            if (!named) place = (Place)(((int)PlaceOfChapter(ch) + k * 3) % 7);
            // a house-rules level (chapter 12) is where its rule lives: boxes in the living room, the tide at the beach...
            if (LevelData.All[index].place >= 0) place = (Place)LevelData.All[index].place;
            var time = Cycle[k % Cycle.Length];
            if (place == Place.Beach && time != DayTime.Night) time = DayTime.Morning;
            return new Setting(place, time);
        }

        static readonly (string word, Place place)[] TitlePlaces =
        {
            ("Campfire", Place.Campfire), ("Marshmallow", Place.Campfire), ("Pine", Place.Campfire), ("Firefly", Place.Campfire), ("Embers", Place.Campfire),
            ("by the Fire", Place.Cabin), ("Cocoa", Place.Cabin), ("Fireside", Place.Cabin),
            ("Picnic", Place.Picnic), ("Tea Time", Place.Picnic), ("Tea for Two", Place.Picnic), ("Daisy", Place.Picnic), ("Dew", Place.Picnic), ("Birdsong", Place.Picnic),
            ("Futon", Place.Tatami), ("Paper Cranes", Place.Tatami),
            ("Pillow", Place.Bedroom), ("Sleepover", Place.Bedroom), ("Story Time", Place.Bedroom), ("Blanket Fort", Place.Bedroom),
            ("Window Seat", Place.Den), ("Carpet", Place.Den), ("Throw Rugs", Place.Den), ("Toy Chest", Place.Den),
            ("Beach", Place.Beach), ("Sand", Place.Beach), ("Seaside", Place.Beach),
        };
        static Place PlaceFromTitle(string title, out bool named)
        {
            named = false;
            if (string.IsNullOrEmpty(title)) return Place.Den;
            foreach (var (w, p) in TitlePlaces)
                if (title.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { named = true; return p; }
            return Place.Den;
        }

        public static string PlaceName(Place p)
        {
            switch (p)
            {
                case Place.Bedroom: return "Patchwork Bed";
                case Place.Beach: return "Beach Towel";
                case Place.Picnic: return "Garden Picnic";
                case Place.Tatami: return "Tatami Room";
                case Place.Cabin: return "Cabin Fireside";
                case Place.Campfire: return "Campfire";
                default: return "Living Room";
            }
        }

        public static string TimeName(DayTime t)
        {
            switch (t)
            {
                case DayTime.Afternoon: return "Afternoon";
                case DayTime.Night: return "Night";
                case DayTime.Sunset: return "Sunset";
                default: return "Morning";
            }
        }
    }
}
