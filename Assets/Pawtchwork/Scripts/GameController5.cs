using System;
using UnityEngine;

namespace Pawtchwork
{
    // The weekly Cat Show: one big puzzle a week from the show pool (LevelDataShow.cs), held in the evening in a place
    // with its house rule, or as a cat pile. A new show opens every Monday; winning one pins a rosette in the collection
    // (gold for three paws, blue for two, pink for one). Shows count as extra levels like the Daily Level (IsDaily):
    // no "next level", no keepsakes.
    public sealed partial class GameController
    {
        public const int ShowBase = 2000;       // level numbers from here on are Cat Show puzzles
        public bool IsShow => LevelIndex >= ShowBase && LevelIndex < StudioBase;
        static readonly DateTime ShowEpoch = new DateTime(2026, 1, 5);      // a Monday: show weeks start on Mondays

        public static int ShowWeek(DateTime day) => (int)Math.Floor((day.Date - ShowEpoch).TotalDays / 7.0);

        public static int ShowNumber(int week)
        {
            int len = Mathf.Max(1, LevelData.Show.Length);
            return ((week % len) + len) % len;
        }

        public static int DaysToNextShow(DateTime day)
        {
            int d = (int)(day.Date - ShowEpoch).TotalDays;
            return 7 - (((d % 7) + 7) % 7);
        }

        public void StartShow() => StartLevel(ShowBase + ShowNumber(ShowWeek(DateTime.Now)));
    }
}
