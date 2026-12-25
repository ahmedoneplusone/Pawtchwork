using System;

namespace Pawtchwork
{
    // What a store has to do for the game. A billing adapter (Unity In-App Purchases, once the Google Play and
    // App Store accounts and the product exist) implements this and sets Shop.Backend when it has started.
    public interface IStore
    {
        bool Ready { get; }
        string Price { get; }                                         // the store's own price text, e.g. "$3.99"
        void Buy(string productId, Action<bool, string> done);        // done(success, message for the player or null)
        void Restore(Action<bool, string> done);
    }

    // Free to start: the first chapter and the Daily Quilt are free; one purchase opens everything else, for good.
    // No ads, nothing that runs out.
    public static class Shop
    {
        public const int FreeChapters = 1;
        public const string ProductId = "full_game";        // one-time (non-consumable) product, same id in both stores

        // No store is wired in yet: the unlock button then opens the game for free, so testers can play everything.
        // Set to false in the build that ships with real purchases.
        public static bool TestMode = true;

        public static IStore Backend;
        public static event Action Changed;

        public static bool Owned => SaveData.FullGame;
        public static string Price => Backend != null && Backend.Ready ? Backend.Price : "";

        public static bool IsFree(int index)
        {
            if (index >= GameController.DailyBase) return true;
            if (index < 0 || index >= LevelData.All.Length) return true;
            return LevelData.All[index].chapter <= FreeChapters;
        }

        public static bool CanPlay(int index) => Owned || IsFree(index);

        public static int PaidLevels
        {
            get { int n = 0; for (int i = 0; i < LevelData.All.Length; i++) if (!IsFree(i)) n++; return n; }
        }

        public static int PaidChapters => LevelData.ChapterNames.Length - FreeChapters;

        static void Grant()
        {
            SaveData.FullGame = true;
            Changed?.Invoke();
        }

        public static void Buy(Action<bool, string> done)
        {
            if (Owned) { done?.Invoke(true, null); return; }
            if (Backend != null && Backend.Ready)
            {
                Backend.Buy(ProductId, (ok, msg) => { if (ok) Grant(); done?.Invoke(ok, msg); });
                return;
            }
            if (TestMode) { Grant(); done?.Invoke(true, Loc.T("Test build: no store is connected, so this is free.")); return; }
            done?.Invoke(false, Loc.T("The store is not available right now."));
        }

        public static void Restore(Action<bool, string> done)
        {
            if (Owned) { done?.Invoke(true, null); return; }
            if (Backend != null && Backend.Ready)
            {
                Backend.Restore((ok, msg) => { if (ok) Grant(); done?.Invoke(ok, msg ?? (ok ? null : Loc.T("Nothing to restore."))); });
                return;
            }
            done?.Invoke(false, TestMode ? Loc.T("Nothing to restore.") : Loc.T("The store is not available right now."));
        }
    }
}
