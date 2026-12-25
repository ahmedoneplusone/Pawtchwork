Pawtchwork.EditorTools.PawLocSetup.Make();
var fonts = UnityEngine.Font.GetOSInstalledFontNames();
var sb = new System.Text.StringBuilder();
foreach (var l in Pawtchwork.Loc.Langs) sb.Append(l.code + ":" + Pawtchwork.LocFonts.CanShow(l) + " ");
"fonts=" + fonts.Length + " " + sb + " asset=" + (UnityEngine.Resources.Load<UnityEngine.UIElements.PanelSettings>("Loc/LocPanel") != null)
