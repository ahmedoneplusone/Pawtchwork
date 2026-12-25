using UnityEditor;
using UnityEditor.Build;
var ic = Pawtchwork.EditorTools.PawRelease.MakeIcons();
AssetDatabase.SaveAssets();
var ios = PlayerSettings.GetIcons(NamedBuildTarget.iOS, IconKind.Any);
var ad = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
string s = ic + " | ios " + ios.Length + " " + (ios.Length > 0 && ios[0] != null ? ios[0].name + " " + ios[0].width + "x" + ios[0].height : "none");
if (ad.Length > 0) { var tx = ad[0].GetTextures(); s += " | adaptive slots " + ad.Length + ", layers: " + string.Join(", ", System.Array.ConvertAll(tx, t => t == null ? "null" : t.name + " " + t.width)); }
s
