using System.Reflection;
using UnityEngine;
var ga = Pawtchwork.GameAudio.I;
if (ga == null) return "no GameAudio";
var t = typeof(Pawtchwork.GameAudio);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
foreach (var f in t.GetFields(bf))
{
    if (f.FieldType.Name == "Bank")
    {
        var bank = f.GetValue(ga);
        var clips = (AudioClip[])bank.GetType().GetField("_clips", bf).GetValue(bank);
        sb.Append(f.Name + "=" + clips.Length + " ");
    }
}
var music = (AudioSource)t.GetField("_music", bf).GetValue(ga);
var amb = (AudioSource)t.GetField("_ambience", bf).GetValue(ga);
sb.Append("| music=" + (music.clip != null ? music.clip.name + " " + music.clip.length.ToString("0.0") + "s ch" + music.clip.channels + " playing=" + music.isPlaying + " vol=" + music.volume.ToString("0.00") : "none"));
sb.Append(" | amb=" + (amb.clip != null ? amb.clip.name + " playing=" + amb.isPlaying : "none"));
sb.ToString()
