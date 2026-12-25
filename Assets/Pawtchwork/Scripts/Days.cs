using System;
using System.Globalization;
using UnityEngine;

namespace Pawtchwork
{
    // The days the game celebrates: every cat's birthday (a party hat in the levels, a note on the title, "Today!" in the
    // Cat Album) and the time of year on the title screen: lanterns in Ramadan, stars at Eid, snow in winter, petals in
    // spring. Today can be pinned for tests (Days.Override).
    public static class Days
    {
        public enum Season { None, Ramadan, Eid, Winter, Spring }

        public static DateTime? Override;
        public static DateTime Today => (Override ?? DateTime.Now).Date;

        // every cat has its own birthday, spread over the year
        public static void Birthday(int coat, out int month, out int day)
        {
            int c = Mathf.Abs(coat);
            month = (c * 5 + 2) % 12 + 1;
            day = (c * 11 + 7) % 28 + 1;
        }

        public static bool IsBirthday(int coat)
        {
            Birthday(coat, out int m, out int d);
            var t = Today;
            return t.Month == m && t.Day == d;
        }

        // the first cat of the cast whose birthday is today, or -1
        public static int BirthdayCat()
        {
            for (int c = 0; c < Cast.All.Length; c++) if (IsBirthday(c)) return c;
            return -1;
        }

        // your own cat (GameUI13.cs) was born on the day it was made
        static bool OwnBorn(out int month, out int day)
        {
            month = day = 0;
            string b = SaveData.OwnBorn;
            return SaveData.HasOwnCat && b.Length == 8 && int.TryParse(b.Substring(4, 2), out month) && int.TryParse(b.Substring(6, 2), out day)
                && month >= 1 && month <= 12 && day >= 1 && day <= 31;
        }

        // its birthday comes round (not on the very day it was made)
        public static bool OwnBirthday()
        {
            if (!OwnBorn(out int m, out int d)) return false;
            var t = Today;
            return t.Month == m && t.Day == d && SaveData.OwnBorn != t.ToString("yyyyMMdd");
        }

        public static string OwnBirthdayText() => OwnBorn(out int m, out int d) ? DayText(m, Mathf.Min(d, 28 + (m == 2 ? 1 : 3))) : "";

        // "Mar 8", "8 mars", "3月8日"... in the chosen language, always in the Gregorian calendar
        public static string BirthdayText(int coat)
        {
            Birthday(coat, out int m, out int d);
            return DayText(m, d);
        }

        static string DayText(int m, int d)
        {
            var date = new DateTime(2000, m, d);
            try
            {
                var f = (DateTimeFormatInfo)CultureInfo.CreateSpecificCulture(Loc.Current.code).DateTimeFormat.Clone();
                if (!(f.Calendar is GregorianCalendar))
                {
                    try { f.Calendar = new GregorianCalendar(); } catch { return date.ToString("MMM d", CultureInfo.InvariantCulture); }
                }
                string p = f.MonthDayPattern;
                if (string.IsNullOrEmpty(p)) p = "MMM d";
                else if (p.Contains("MMMM")) p = p.Replace("MMMM", "MMM");
                return date.ToString(p, f);
            }
            catch { return date.ToString("MMM d", CultureInfo.InvariantCulture); }
        }

        public static Season Now
        {
            get
            {
                var t = Today;
                if (Hijri(t, out int hm, out int hd))
                {
                    if ((hm == 10 && hd <= 3) || (hm == 12 && hd >= 10 && hd <= 13)) return Season.Eid;
                    if (hm == 9) return Season.Ramadan;
                }
                if (t.Month == 12 || t.Month <= 2) return Season.Winter;
                if ((t.Month == 3 && t.Day >= 20) || t.Month == 4 || t.Month == 5) return Season.Spring;
                return Season.None;
            }
        }

        // the Islamic (Umm al-Qura) month and day of a date
        static bool Hijri(DateTime d, out int month, out int day)
        {
            try
            {
                var c = new UmAlQuraCalendar();
                month = c.GetMonth(d);
                day = c.GetDayOfMonth(d);
                return true;
            }
            catch { month = day = 0; return false; }
        }
    }
}
