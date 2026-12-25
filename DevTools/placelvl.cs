using UnityEngine;
using Pawtchwork;
// open the first level of a place (by day, or at night): the place and "day"/"night" come from _pawtools\arg2.txt
var want = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg2.txt").Trim().Split(' ');
var place = (Place)System.Enum.Parse(typeof(Place), want[0]);
bool night = want.Length > 1 && want[1] == "night";
LevelData.DebugLevel = null;
int pick = -1;
for (int i = 0; i < LevelData.All.Length && pick < 0; i++)
{
    var s = Setting.ForIndex(i);
    if (s.place == place && (night ? s.time == DayTime.Night : (s.time == DayTime.Morning || s.time == DayTime.Afternoon))) pick = i;
}
GameController.I.StartLevel(pick);
"opened " + pick + " " + LevelData.All[pick].id + " " + LevelData.All[pick].title + " at " + place + (night ? ", night" : ", day")
