using UnityEngine;
var gc = Pawtchwork.GameController.I;
var sb = new System.Text.StringBuilder();
sb.AppendLine("state=" + gc.Current + " level=" + gc.LevelIndex);
var cam = Camera.main;
for (int i = 0; i < gc.Cats.Count; i++)
{
    var c = gc.Cats[i];
    Vector3 s = cam.WorldToScreenPoint(c.Position);
    sb.AppendLine(i + " " + c.name + " coat=" + c.Def.coat + " name=" + c.Def.name + " placed=" + c.Placed + " screen=" + ((int)s.x) + "," + ((int)s.y) + " wishes=" + (c.Def.wishes == null ? 0 : c.Def.wishes.Length));
}
sb.ToString()
