using UnityEngine;
using Pawtchwork;
// footprint (x, z) and height of the living-room props as the game scales them
var items = new (string, Mesh, float)[] {
  ("Armchair", DecorFactory.Armchair(), 1.15f),
  ("SideTable", DecorFactory.SideTable(), 1.1f),
  ("Succulent0", DecorFactory.Succulent(0), 1.25f),
  ("KnitBasket", DecorFactory.KnitBasket(), 1.15f),
  ("Monstera", DecorFactory.Monstera(), 1.35f),
  ("CatBed", DecorFactory.CatBed(), 1.1f),
  ("Pouf", DecorFactory.Pouf(), 1.1f),
  ("Yarn", PropFactory.Yarn(Palette.Fabric[3], Palette.Hex("#E2557E")), 0.9f),
  ("Mouse", DecorFactory.ToyMouse(), 1.2f),
  ("Slipper", PropFactory.Clutter(1), 1.1f),
  ("Books4", PropFactory.Books(4), 1.15f),
  ("Plant2", DecorFactory.Succulent(1), 1.2f),
  ("FloorLamp", DecorFactory.FloorLamp(true), 1f),
};
var sb = new System.Text.StringBuilder();
foreach (var it in items) { var b = it.Item2.bounds; sb.AppendLine(it.Item1 + " min=" + (b.min * it.Item3).ToString("F2") + " max=" + (b.max * it.Item3).ToString("F2")); }
sb.ToString()
