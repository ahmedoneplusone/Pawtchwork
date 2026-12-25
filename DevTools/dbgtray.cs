using UnityEngine;
var gc = Pawtchwork.GameController.I;
var sb = new System.Text.StringBuilder();
sb.Append("level=" + gc.LevelIndex + " trayScale=" + gc.TrayScale + " screen=" + Screen.width + "x" + Screen.height);
foreach (var cv in gc.Cats)
{
    cv.Footprint(out var mn, out var mx);
    sb.Append("\n" + cv.Def.name + " shape=" + cv.Def.shape + " rot=" + cv.Rot + " pos=" + cv.transform.position.ToString("F2") + " scale=" + cv.transform.localScale.x.ToString("F2") + " fp=" + mn + ".." + mx + " placed=" + cv.Placed + " toy=" + cv.Def.toy + " cell=" + cv.Def.toyCell);
}
sb.ToString()
