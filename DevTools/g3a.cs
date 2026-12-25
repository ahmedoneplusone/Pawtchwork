using Pawtchwork;
// put every cat but the last where it belongs (hints), then point at the kitten (the strip's tap)
var gc = GameController.I;
int k = -1;
for (int i = 0; i < gc.Cats.Count; i++) if (gc.Cats[i].Def.kitten) k = i;
for (int i = 0; i < 4 && gc.Current == GameController.State.Playing; i++) gc.Hint();
gc.PeekCat(k);
"kitten " + k + " " + gc.Cats[k].Def.name + " mum " + gc.Cats[gc.Cats[k].Def.wishes[0].other].Def.name
