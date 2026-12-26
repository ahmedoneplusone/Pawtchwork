namespace Pawtchwork
{
    public enum Place { Den, Bedroom, Beach, Picnic, Tatami, Cabin, Campfire, Cafe, Balcony }
    // Sunset was added last so the numbers of the first three never change
    public enum DayTime { Morning, Afternoon, Night, Sunset }

    // Where and when a level is laid out. Each chapter has one place; only the time of day changes from level to level
    // (morning, afternoon, sunset, night). The house-rules chapter (12) goes where each rule lives.
    public struct Setting
    {
        public Place place;
        public DayTime time;

        public Setting(Place p, DayTime t) { place = p; time = t; }

        public bool Night => time == DayTime.Night;
        public bool Outdoor => place == Place.Beach || place == Place.Picnic || place == Place.Campfire || place == Place.Balcony;
        public bool Fire => place == Place.Cabin || place == Place.Campfire;

        // one place per chapter; there are nine places, so some come back in a later chapter
        static readonly Place[] ChapterPlaces =
        {
            Place.Bedroom, Place.Den, Place.Picnic, Place.Tatami, Place.Cabin, Place.Cafe, Place.Campfire,
            Place.Beach, Place.Den, Place.Balcony, Place.Bedroom, Place.Cafe, Place.Picnic,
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
                var sp = sdef.place >= 0 ? (Place)sdef.place : (Place)((s * 2 + 3) % 9);
                return new Setting(sp, sp == Place.Beach ? DayTime.Night : DayTime.Sunset);
            }
            if (index >= GameController.DailyBase)
            {
                // the Daily Quilt visits a different place every day and a different time of day
                int d = index - GameController.DailyBase;
                var dp = (Place)((d * 4 + 1) % 9);
                var dt = DailyCycle[d % DailyCycle.Length];
                if (dp == Place.Beach && dt != DayTime.Night) dt = DayTime.Morning;
                return new Setting(dp, dt);
            }
            if (index < 0 || index >= LevelData.All.Length) return new Setting(Place.Bedroom, DayTime.Morning);
            int ch = LevelData.All[index].chapter;
            int first = index;
            while (first > 0 && LevelData.All[first - 1].chapter == ch) first--;
            int k = index - first;
            // one place for the whole chapter: only the time of day changes from level to level
            var place = PlaceOfChapter(ch);
            // a house-rules level (chapter 12) is where its rule lives: boxes in the living room, the tide at the beach...
            if (LevelData.All[index].place >= 0) place = (Place)LevelData.All[index].place;
            var time = Cycle[k % Cycle.Length];
            if (place == Place.Beach && time != DayTime.Night) time = DayTime.Morning;
            return new Setting(place, time);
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
                case Place.Cafe: return "Cat Café";
                case Place.Balcony: return "Snowy Balcony";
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
