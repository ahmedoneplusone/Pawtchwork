using UnityEngine;
using Pawtchwork;
// use the hint button n times (arg.txt; 0 = until every cat is in place) and report the state of each cat
var gc = GameController.I;
int n = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim());
if (n <= 0) n = gc.Cats.Count + 4;
for (int i = 0; i < n && gc.Current == GameController.State.Playing; i++) gc.Hint();
var sb = new System.Text.StringBuilder();
sb.Append("level=" + gc.Level.id + " state=" + gc.Current + " paws=" + gc.Board.pawsLeft);
foreach (var cv in gc.Cats)
    sb.Append("\n" + cv.Def.name + " placed=" + cv.Placed + " met=" + cv.AllMet + (cv.HasToy ? " toy@" + cv.BoardToyCell : ""));
sb.ToString()
