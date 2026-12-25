using UnityEngine;
var gc = Pawtchwork.GameController.I;
int idx = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim());
gc.StartLevel(idx);
"started " + idx + " state=" + gc.Current
