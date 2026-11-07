using UnityEngine;

namespace Pawtchwork
{
    // Progress and settings, stored on the device.
    public static class SaveData
    {
        const string Prefix = "paw.";

        public static bool IsDone(string id) => PlayerPrefs.GetInt(Prefix + "done." + id, 0) == 1;

        public static void MarkDone(string id)
        {
            PlayerPrefs.SetInt(Prefix + "done." + id, 1);
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(int index)
        {
            if (index <= 0) return true;
            if (index >= LevelData.All.Length) return false;
            return IsDone(LevelData.All[index - 1].id) || IsDone(LevelData.All[index].id);
        }

        public static int FirstUnfinished()
        {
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
        public static bool Haptics { get => GetBool("haptics", true); set => SetBool("haptics", value); }

        public static void ResetProgress()
        {
            foreach (var l in LevelData.All) PlayerPrefs.DeleteKey(Prefix + "done." + l.id);
            PlayerPrefs.Save();
        }
    }
}
