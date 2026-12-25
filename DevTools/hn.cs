using Pawtchwork;
// place the first N cats with the bulb (argh.txt = N), leaving the rest in the tray
var gc = GameController.I;
int n = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\argh.txt").Trim());
for (int i = 0; i < n && gc.Current == GameController.State.Playing; i++) gc.Hint();
"state " + gc.Current
