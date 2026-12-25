using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The cat home: the living room at the hour it is now, the cats you have met dropping by (a few each day, your own
    // cat always home), napping on the big rug among the furniture you have set out (HomeDecor.cs). They can be
    // petted like on the title, which grows their friendship, and the keepsakes and rosettes are a tap away
    // (GameUI16.cs). Built like a wallpaper view (GameController3.cs): a solved quilt, State.Title, no goals.
    public sealed partial class GameController
    {
        public const int HomeBase = 4000;       // the level number of the home rug (LevelData.Home)
        public const int HomeVisitorsMax = 7;
        bool _homeView;
        public bool HomeView => _homeView;

        // morning till eleven, afternoon till five, sunset till eight, night after that
        public static DayTime ClockTime(DateTime now)
        {
            int h = now.Hour;
            return h >= 6 && h < 11 ? DayTime.Morning : h >= 11 && h < 17 ? DayTime.Afternoon : h >= 17 && h < 20 ? DayTime.Sunset : DayTime.Night;
        }

        static int DaySeed(DateTime d) => d.Year * 1000 + d.DayOfYear;

        public void GoHome()
        {
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                OpenHome();
                GameUI.I.ShowHome(true);
            });
        }

        void OpenHome()
        {
            var now = DateTime.Now;
            int seed = DaySeed(now);
            LevelData.Home = LevelData.MakeHome(HomeVisitors(seed), SaveData.HasOwnCat, SaveData.OwnCoat, SaveData.OwnName, seed);
            RoomView.HomeDecor = HomeDecor.Placed();
            _sceneOverride = new Setting(Pawtchwork.Place.Den, ClockTime(now));
            LoadLevel(HomeBase, true);
            RoomView.HomeDecor = null;
            Current = State.Title;
            _homeView = true;
            _quilt.ShowFrames(false);
            for (int i = 0; i < _cats.Count; i++) if ((i + seed) % 3 == 0) _cats[i].NapNow();      // a few of them doze off
            FrameCamera(true, true);
        }

        // new furniture set out or put away: the room again, the cats as they were
        public void RefreshHome()
        {
            if (!_homeView) return;
            GameUI.I.Transition(() => { OpenHome(); GameUI.I.ShowHome(true); });
        }

        public void LeaveHome()
        {
            if (!_homeView) return;
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                LoadLevel(TitleDemoLevel, true);
                Current = State.Title;
                GameUI.I.ShowTitle();
            });
        }

        // today's visitors: your own cat, and the cats you have met in an order shuffled by the date
        static List<int> HomeVisitors(int seed)
        {
            Memories.Naps(out var met);
            var known = new List<int>();
            for (int c = 0; c < Cast.All.Length; c++) if (met[c] || SaveData.Pets(c) > 0) known.Add(c);
            var rng = new System.Random(seed);
            for (int i = known.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = known[i]; known[i] = known[j]; known[j] = t; }
            var picks = new List<int>();
            if (SaveData.HasOwnCat) picks.Add(StudioOwn);
            for (int i = 0; i < known.Count && picks.Count < HomeVisitorsMax; i++) picks.Add(known[i]);
            return picks;
        }
    }
}
