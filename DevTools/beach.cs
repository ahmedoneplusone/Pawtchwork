using UnityEngine;
using Pawtchwork;
// open the first beach level by day (each level now has its own place)
LevelData.DebugLevel = null;
int pick = -1;
for (int i = 0; i < LevelData.All.Length && pick < 0; i++)
{
    var s = Setting.ForIndex(i);
    if (s.place == Place.Beach && s.time != DayTime.Night && s.time != DayTime.Sunset) pick = i;
}
GameController.I.StartLevel(pick);
var st = Setting.ForIndex(pick);
"opened " + LevelData.All[pick].id + " " + LevelData.All[pick].title + " at " + st.place + ", " + st.time
