using UnityEngine;
using UnityEngine.UIElements;
// save what the experiment drew
var go = GameObject.Find("AtgTest");
var rt = go.GetComponent<UIDocument>().panelSettings.targetTexture;
var prev = RenderTexture.active;
RenderTexture.active = rt;
var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
tex.Apply();
RenderTexture.active = prev;
System.IO.File.WriteAllBytes(@"D:\Unity\Pawtchwork\Screenshots\atg.png", tex.EncodeToPNG());
"saved " + rt.width + "x" + rt.height
