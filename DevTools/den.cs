using UnityEngine;
using Pawtchwork;
// open the first living-room level in the morning
LevelData.DebugLevel = null;
int pick = -1;
for (int i = 0; i < LevelData.All.Length && pick < 0; i++)
{
    var s = Setting.ForIndex(i);
    if (s.place == Place.Den && s.time == DayTime.Morning) pick = i;
}
GameController.I.StartLevel(pick);
var st = Setting.ForIndex(pick);
"opened " + pick + " " + LevelData.All[pick].id + " " + LevelData.All[pick].title + " at " + st.place + ", " + st.time
