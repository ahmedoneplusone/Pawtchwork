using UnityEngine;
using System.Reflection;
var ga = Pawtchwork.GameAudio.I;
if (ga == null) return "no audio";
string s = "";
foreach (var n in new[] { "_musicA", "_musicB", "_ambience", "_jingle" })
{
    var f = typeof(Pawtchwork.GameAudio).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance);
    var src = f.GetValue(ga) as AudioSource;
    s += n + ": " + (src.clip != null ? src.clip.name + " (" + src.clip.loadType + ", " + src.clip.length.ToString("F0") + "s)" : "none") + " playing=" + src.isPlaying + " vol=" + src.volume.ToString("F2") + "\n";
}
var snore = Resources.LoadAll<AudioClip>("Audio/Cat");
var sfx = Resources.LoadAll<AudioClip>("Audio/Sfx");
s += "cat clips " + snore.Length + ", sfx clips " + sfx.Length + "; sfx[0] " + sfx[0].name + " " + sfx[0].loadType + " ch=" + sfx[0].channels;
return s;
