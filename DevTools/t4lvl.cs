using UnityEngine;
using Pawtchwork;
// open the first level by day with a T-shaped cat (and a toy cat if there is one)
LevelData.DebugLevel = null;
int pick = -1, best = -1;
for (int i = 0; i < LevelData.All.Length; i++)
{
    var s = Setting.ForIndex(i);
    if (s.time == DayTime.Night || s.time == DayTime.Sunset) continue;
    int t4 = 0, toys = 0;
    foreach (var c in LevelData.All[i].cats) { if (c.shape == "T4") t4++; if (c.HasToy && !c.hasToy2) toys++; }
    if (t4 == 0) continue;
    int score = t4 * 3 + toys;
    if (score > best) { best = score; pick = i; }
}
GameController.I.StartLevel(pick);
"opened " + pick + " " + LevelData.All[pick].id + " " + LevelData.All[pick].title + " score " + best
