using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Pawtchwork
{
    // Progress and settings, stored on the device. Progress (finished levels, stars, Daily Quilt stamps, help notes
    // seen) can also travel as one small text blob for cloud saves (CloudSave.cs): ExportProgress / MergeProgress.
    public static class SaveData
    {
        public const string Prefix = "paw.";

        // progress changed on this device (a level or daily finished, a help note seen, progress reset)
        public static event System.Action Changed;
        static void Touch() { Changed?.Invoke(); }

        public static bool IsDone(string id) => PlayerPrefs.GetInt(Prefix + "done." + id, 0) == 1;

        public static void MarkDone(string id) => MarkDone(id, 3);

        public static void MarkDone(string id, int stars)
        {
            PlayerPrefs.SetInt(Prefix + "done." + id, 1);
            string k = Prefix + "stars." + id;
            if (!PlayerPrefs.HasKey(k) || PlayerPrefs.GetInt(k) < stars) PlayerPrefs.SetInt(k, Mathf.Clamp(stars, 1, 3));
            PlayerPrefs.Save();
            Touch();
        }

        // the board of the level left halfway (GameController8.cs writes and reads it); one level at a time
        public static string Board { get => PlayerPrefs.GetString(Prefix + "board", ""); set { if (Board == value) return; PlayerPrefs.SetString(Prefix + "board", value); PlayerPrefs.Save(); } }
        public static string BoardLevel { get { string b = Board; int i = b.IndexOf('|'); return i > 0 ? b.Substring(0, i) : null; } }
        public static string BoardFor(string id) => BoardLevel == id ? Board : null;

        // levels skipped for now: the next one is open, "Play" on the title goes on after them
        public static bool Skipped(string id) => GetBool("skip." + id, false) && !IsDone(id);
        public static void SetSkipped(string id) { SetBool("skip." + id, true); Touch(); }

        // best star rating for a quilt (3 = solved without hints); quilts finished before stars existed count as 3
        public static int Stars(string id)
        {
            if (!IsDone(id)) return 0;
            return PlayerPrefs.GetInt(Prefix + "stars." + id, 3);
        }

        // ---- Daily Quilt: one stamp per calendar day
        static string DayKey(System.DateTime d) => Prefix + "day." + d.ToString("yyyyMMdd");
        public static int DailyStars(System.DateTime d) => PlayerPrefs.GetInt(DayKey(d), 0);

        // the weekly Cat Show: paws won in each week's show (GameController.ShowWeek), 0 = not won
        public static int ShowStars(int week) => PlayerPrefs.GetInt(Prefix + "show." + week, 0);
        public static void MarkShow(int week, int stars)
        {
            if (ShowStars(week) >= stars) return;
            PlayerPrefs.SetInt(Prefix + "show." + week, Mathf.Clamp(stars, 1, 3));
            Touch();
        }

        // the Nap Studio (GameController6.cs): the place, the time of day and the cats picked last time (-1 = your own cat)
        public static int StudioPlace { get => PlayerPrefs.GetInt(Prefix + "studio.place", 0); set => PlayerPrefs.SetInt(Prefix + "studio.place", value); }
        public static int StudioTime { get => PlayerPrefs.GetInt(Prefix + "studio.time", (int)DayTime.Afternoon); set => PlayerPrefs.SetInt(Prefix + "studio.time", value); }
        public static List<int> StudioCats()
        {
            var list = new List<int>();
            foreach (var s in PlayerPrefs.GetString(Prefix + "studio.cats", "").Split(','))
                if (int.TryParse(s, out int p)) list.Add(p);
            return list;
        }
        public static void SetStudioCats(IList<int> picks) => PlayerPrefs.SetString(Prefix + "studio.cats", string.Join(",", picks));

        // the cat home (GameController7.cs): furniture put away (set out is the default once it is unlocked), and how many
        // pieces were unlocked when the Decorate card was last opened (the title's house shows a dot for newer ones)
        public static bool HomeOut(string id) => GetBool("home.out." + id, true);
        public static void SetHomeOut(string id, bool v) => SetBool("home.out." + id, v);
        public static int HomeSeen { get => PlayerPrefs.GetInt(Prefix + "home.seen", 1); set => PlayerPrefs.SetInt(Prefix + "home.seen", value); }
        public static void MarkDaily(System.DateTime d, int stars)
        {
            if (DailyStars(d) < stars) PlayerPrefs.SetInt(DayKey(d), Mathf.Clamp(stars, 1, 3));
            NoteDay(d.ToString("yyyyMMdd"));
            PlayerPrefs.Save();
            Touch();
        }

        // the days that have a stamp, so they can be listed for a cloud save (PlayerPrefs can't list its keys)
        static List<string> DayList()
        {
            if (!PlayerPrefs.HasKey(Prefix + "daysidx"))
            {
                // first run of a build with cloud saves: find the stamps made before the list existed
                var found = new List<string>();
                var d = new System.DateTime(2026, 10, 1);
                var end = System.DateTime.Now.Date.AddDays(1);
                for (; d <= end; d = d.AddDays(1)) if (PlayerPrefs.HasKey(DayKey(d))) found.Add(d.ToString("yyyyMMdd"));
                PlayerPrefs.SetString(Prefix + "days", string.Join(",", found));
                PlayerPrefs.SetInt(Prefix + "daysidx", 1);
            }
            var list = new List<string>();
            foreach (var s in PlayerPrefs.GetString(Prefix + "days", "").Split(','))
                if (s.Length == 8) list.Add(s);
            return list;
        }

        static void NoteDay(string ymd)
        {
            var list = DayList();
            if (list.Contains(ymd)) return;
            list.Add(ymd);
            PlayerPrefs.SetString(Prefix + "days", string.Join(",", list));
        }

        public static string Language { get => PlayerPrefs.GetString(Prefix + "lang", ""); set { PlayerPrefs.SetString(Prefix + "lang", value); PlayerPrefs.Save(); } }

        public static int TotalStars()
        {
            int n = 0;
            foreach (var l in LevelData.All) n += Stars(l.id);
            return n;
        }

        public static bool IsUnlocked(int index)
        {
#if UNITY_EDITOR
            // testing in the Unity editor: every level of every chapter is open (phone builds are unchanged)
            if (index >= 0 && index < LevelData.All.Length) return true;
#endif
            if (index <= 0) return true;
            if (index >= LevelData.All.Length) return false;
            if (IsDone(LevelData.All[index - 1].id) || Skipped(LevelData.All[index - 1].id) || IsDone(LevelData.All[index].id)) return true;
            // the Toy Box is a side chapter: its first quilt opens as soon as the first chapter is finished
            if (LevelData.All[index].chapter == 4 && LevelData.All[index - 1].chapter != 4) return ChapterDone(1);
            return false;
        }

        public static bool ChapterDone(int chapter)
        {
            foreach (var l in LevelData.All) if (l.chapter == chapter && !IsDone(l.id)) return false;
            return true;
        }

        public static int FirstUnfinished()
        {
            for (int i = 0; i < LevelData.All.Length; i++)
                if (!IsDone(LevelData.All[i].id) && !Skipped(LevelData.All[i].id)) return i;
            for (int i = 0; i < LevelData.All.Length; i++)
                if (!IsDone(LevelData.All[i].id)) return i;
            return LevelData.All.Length - 1;
        }

        public static int DoneCount()
        {
            int n = 0;
            foreach (var l in LevelData.All) if (IsDone(l.id)) n++;
            return n;
        }

        static bool GetBool(string key, bool def) => PlayerPrefs.GetInt(Prefix + key, def ? 1 : 0) == 1;
        static void SetBool(string key, bool v) { PlayerPrefs.SetInt(Prefix + key, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool Music { get => GetBool("music", true); set => SetBool("music", value); }
        public static bool Sfx { get => GetBool("sfx", true); set => SetBool("sfx", value); }
        // volume sliders (0..1); until moved they follow the old on/off switches
        // (set many times a second while a slider is dragged: written to disk when the slider is let go)
        public static float MusicVol { get => PlayerPrefs.GetFloat(Prefix + "musicVol", Music ? 1f : 0f); set { PlayerPrefs.SetFloat(Prefix + "musicVol", Mathf.Clamp01(value)); if (Music != value > 0.001f) Music = value > 0.001f; } }
        public static float SfxVol { get => PlayerPrefs.GetFloat(Prefix + "sfxVol", Sfx ? 1f : 0f); set { PlayerPrefs.SetFloat(Prefix + "sfxVol", Mathf.Clamp01(value)); if (Sfx != value > 0.001f) Sfx = value > 0.001f; } }
        // comfort: bigger letters everywhere, and the level's buttons on the other side for left hands
        public static bool BigText { get => GetBool("bigText", false); set => SetBool("bigText", value); }
        // half the pictures a second: the phone stays cooler and lasts longer
        public static bool Saver { get => GetBool("saver", false); set { SetBool("saver", value); ApplyFrameRate(); } }
        public static void ApplyFrameRate() => UnityEngine.Application.targetFrameRate = Saver ? 30 : 60;
        public static bool Reminder { get => GetBool("reminder", false); set => SetBool("reminder", value); }
        public static bool LeftHanded { get => GetBool("leftHanded", false); set => SetBool("leftHanded", value); }
        public static bool Haptics { get => GetBool("haptics", true); set => SetBool("haptics", value); }
        // one-time help notes (e.g. "bulb": the note that points at the hint button)
        public static bool TipSeen(string id) => GetBool("tip." + id, false);
        public static void MarkTip(string id) { if (TipSeen(id)) return; SetBool("tip." + id, true); Touch(); }
        static readonly string[] KnownTips = { "bulb", "pet" };
        // how many times each cat (by coat) has been petted, for the Cat Album; not cleared by Reset progress
        public static int Pets(int coat) => PlayerPrefs.GetInt(Prefix + "pets." + coat, 0);
        public static void AddPet(int coat) { PlayerPrefs.SetInt(Prefix + "pets." + coat, Pets(coat) + 1); Touch(); }
        const int PetCoats = 32;
        // your own cat (GameUI13.cs): the look it wears (one of the cast's coats), its name and the day it was made (its
        // birthday); its pets are counted on their own number, apart from the cat whose coat it wears
        public const int OwnPets = 30;
        public static bool HasOwnCat => OwnCoat >= 0 && !string.IsNullOrEmpty(OwnName);
        public static int OwnCoat { get => PlayerPrefs.GetInt(Prefix + "own.coat", -1); set { PlayerPrefs.SetInt(Prefix + "own.coat", value); PlayerPrefs.Save(); } }
        public static string OwnName { get => PlayerPrefs.GetString(Prefix + "own.name", ""); set { PlayerPrefs.SetString(Prefix + "own.name", value ?? ""); PlayerPrefs.Save(); } }
        public static string OwnBorn { get => PlayerPrefs.GetString(Prefix + "own.born", ""); set { PlayerPrefs.SetString(Prefix + "own.born", value ?? ""); PlayerPrefs.Save(); } }
        public static bool OwnAsked { get => GetBool("own.asked", false); set => SetBool("own.asked", value); }
        // keepsakes (Memories.cs): a gift the Memory Box has shown; a letter told about on a win (1) or read (2)
        public static bool GiftSeen(int g) => GetBool("giftSeen." + g, false);
        public static void MarkGiftSeen(int g) { if (!GiftSeen(g)) SetBool("giftSeen." + g, true); }
        // the player has opened the Memory Box since this letter came (the red dots outside the box go by this, so they
        // are gone after one look; the letter keeps its own dot until it is read)
        public static bool LetterNoticed(int coat) => GetBool("letterNoticed." + coat, false) || Letter(coat) >= 2;
        public static void MarkLetterNoticed(int coat) { if (!LetterNoticed(coat)) SetBool("letterNoticed." + coat, true); }
        public static int Letter(int coat) => PlayerPrefs.GetInt(Prefix + "letter." + coat, 0);
        public static void SetLetter(int coat, int state)
        {
            if (Letter(coat) >= state) return;
            PlayerPrefs.SetInt(Prefix + "letter." + coat, state);
            PlayerPrefs.Save();
        }
        // "calm cats": fewer big moves and sparkles, for players who want less motion
        // the one-time purchase; it is not part of "progress" and survives Reset progress
#if UNITY_EDITOR
        public static bool FullGame { get => true; set => SetBool("full", value); }      // the editor owns the whole game
#else
        public static bool FullGame { get => GetBool("full", false); set => SetBool("full", value); }
#endif
        // the "Calm cats" switch is gone: cats always move normally (an old saved "on" is ignored)
        public static bool Calm { get => false; set { } }

        public static void ResetProgress()
        {
            ClearLevels();
            // remembered, so other devices drop their copy of the old progress instead of merging it back in
            PlayerPrefs.SetString(Prefix + "reset", System.DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
            Touch();
        }

        static void ClearLevels()
        {
            foreach (var l in LevelData.All) { PlayerPrefs.DeleteKey(Prefix + "done." + l.id); PlayerPrefs.DeleteKey(Prefix + "stars." + l.id); PlayerPrefs.DeleteKey(Prefix + "skip." + l.id); }
            PlayerPrefs.DeleteKey(Prefix + "board");
        }

        static long ResetStamp => long.TryParse(PlayerPrefs.GetString(Prefix + "reset", "0"), out long r) ? r : 0;

        // ------------------------------------------------------------------ cloud save blob
        // "nyatto1|r=<reset time>|L=<level>:<stars>,...|D=<yyyyMMdd>:<stars>,...|T=<help note>,...|P=<coat>:<pets>,...
        // |S=<show week>:<paws>,..." (readers skip parts they do not know, so older versions simply ignore P and S)
        const string BlobHead = "nyatto1";

        public static string ExportProgress()
        {
            var sb = new StringBuilder(BlobHead);
            sb.Append("|r=").Append(ResetStamp);
            sb.Append("|L=");
            bool first = true;
            foreach (var l in LevelData.All)
            {
                if (!IsDone(l.id)) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(l.id).Append(':').Append(Stars(l.id));
            }
            sb.Append("|D=");
            first = true;
            foreach (var d in DayList())
            {
                int s = PlayerPrefs.GetInt(Prefix + "day." + d, 0);
                if (s <= 0) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(d).Append(':').Append(s);
            }
            sb.Append("|T=");
            first = true;
            foreach (var t in KnownTips)
            {
                if (!TipSeen(t)) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(t);
            }
            sb.Append("|P=");
            first = true;
            for (int c = 0; c < PetCoats; c++)
            {
                int p = Pets(c);
                if (p <= 0) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(c).Append(':').Append(p);
            }
            sb.Append("|S=");
            first = true;
            for (int w = 0, last = GameController.ShowWeek(System.DateTime.Now); w <= last; w++)
            {
                int s = ShowStars(w);
                if (s <= 0) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(w).Append(':').Append(s);
            }
            return sb.ToString();
        }

        // Folds progress from the cloud into this device's: levels and stamps keep the better of the two, so playing on
        // two devices never loses anything. A reset made elsewhere after this device's last reset wins over what is
        // here. Returns true when anything on this device changed.
        public static bool MergeProgress(string blob)
        {
            if (string.IsNullOrEmpty(blob) || !blob.StartsWith(BlobHead + "|")) return false;
            long reset = 0;
            var levels = new Dictionary<string, int>();
            var days = new Dictionary<string, int>();
            var tips = new List<string>();
            var pets = new Dictionary<int, int>();
            var shows = new Dictionary<int, int>();
            foreach (var part in blob.Split('|'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                string key = part.Substring(0, eq), val = part.Substring(eq + 1);
                if (key == "r") long.TryParse(val, out reset);
                else if (key == "L" || key == "D")
                    foreach (var item in val.Split(','))
                    {
                        int c = item.LastIndexOf(':');
                        if (c <= 0 || !int.TryParse(item.Substring(c + 1), out int st)) continue;
                        (key == "L" ? levels : days)[item.Substring(0, c)] = Mathf.Clamp(st, 1, 3);
                    }
                else if (key == "T")
                    foreach (var t in val.Split(',')) if (t.Length > 0) tips.Add(t);
                else if (key == "P" || key == "S")
                    foreach (var item in val.Split(','))
                    {
                        int c = item.IndexOf(':');
                        if (c <= 0 || !int.TryParse(item.Substring(0, c), out int a) || !int.TryParse(item.Substring(c + 1), out int n)) continue;
                        if (key == "P" && a >= 0 && a < PetCoats && n > 0) pets[a] = n;
                        else if (key == "S" && a >= 0 && n > 0) shows[a] = Mathf.Clamp(n, 1, 3);
                    }
            }

            bool changed = false;
            long mine = ResetStamp;
            if (reset > mine)
            {
                ClearLevels();
                PlayerPrefs.SetString(Prefix + "reset", reset.ToString());
                changed = true;
            }
            // a cloud copy from before this device's own reset: its levels belong to the progress that was cleared
            bool stale = reset < mine;
            foreach (var l in LevelData.All)
            {
                if (stale || !levels.TryGetValue(l.id, out int st) || st <= Stars(l.id)) continue;
                PlayerPrefs.SetInt(Prefix + "done." + l.id, 1);
                PlayerPrefs.SetInt(Prefix + "stars." + l.id, st);
                changed = true;
            }
            foreach (var kv in days)
            {
                if (kv.Key.Length != 8 || PlayerPrefs.GetInt(Prefix + "day." + kv.Key, 0) >= kv.Value) continue;
                PlayerPrefs.SetInt(Prefix + "day." + kv.Key, kv.Value);
                NoteDay(kv.Key);
                changed = true;
            }
            foreach (var t in tips)
            {
                if (System.Array.IndexOf(KnownTips, t) < 0 || TipSeen(t)) continue;
                PlayerPrefs.SetInt(Prefix + "tip." + t, 1);
                changed = true;
            }
            // pets: the bigger count wins (never added together, or two devices would double them on every sync)
            foreach (var kv in pets)
            {
                if (kv.Value <= Pets(kv.Key)) continue;
                PlayerPrefs.SetInt(Prefix + "pets." + kv.Key, kv.Value);
                changed = true;
            }
            // Cat Show rosettes: the better rosette of each week
            foreach (var kv in shows)
            {
                if (kv.Value <= ShowStars(kv.Key)) continue;
                PlayerPrefs.SetInt(Prefix + "show." + kv.Key, kv.Value);
                changed = true;
            }
            if (changed) PlayerPrefs.Save();
            return changed;
        }
    }
}
