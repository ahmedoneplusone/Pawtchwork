using Pawtchwork;
using UnityEngine;
// test: level 2-8 (Pudding's shiny button), not finished before; g1y.cs takes it back
PlayerPrefs.SetInt("paw.test.done28", SaveData.IsDone("2-8") ? 1 : 0);
GameController.I.StartLevel(17);
"2-8 done before: " + SaveData.IsDone("2-8")
