using UnityEngine;
// start a level by index (arg.txt), after clearing any test quilt
var gc = Pawtchwork.GameController.I;
Pawtchwork.LevelData.DebugLevel = null;
int idx = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim());
gc.StartLevel(idx);
"started " + idx + " state=" + gc.Current
