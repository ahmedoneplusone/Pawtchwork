using UnityEngine;
using Pawtchwork;
// open the chapter level with the most toy cats (by day), to look at how the cats hold their plush
LevelData.DebugLevel = null;
int pick = -1, best = -1;
for (int i = 0; i < LevelData.All.Length; i++)
{
    var s = Setting.ForIndex(i);
    if (s.time == DayTime.Night || s.time == DayTime.Sunset) continue;
    int n = 0, t4 = 0;
    foreach (var c in LevelData.All[i].cats) { if (c.HasToy) n++; if (c.shape == "T4") t4++; }
    int score = n * 2 + t4;
    if (score > best) { best = score; pick = i; }
}
GameController.I.StartLevel(pick);
"opened " + pick + " " + LevelData.All[pick].id + " " + LevelData.All[pick].title + " score " + best
