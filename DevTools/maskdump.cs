using UnityEngine;
using Pawtchwork;
// save the current room's light mask as Screenshots/mask.png
var rv = Object.FindFirstObjectByType<RoomView>();
var f = typeof(RoomView).GetField("_mask", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var tex = f == null ? null : f.GetValue(rv) as Texture2D;
string res = "none";
if (tex != null)
{
    var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
    Graphics.Blit(tex, rt);
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var t2 = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false, true);
    t2.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); t2.Apply();
    RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
    System.IO.File.WriteAllBytes(@"D:\Unity\Pawtchwork\Screenshots\mask.png", t2.EncodeToPNG());
    res = "saved " + tex.width + "x" + tex.height;
}
res
