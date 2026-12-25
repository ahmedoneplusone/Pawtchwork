using System.IO;
using System.Reflection;
using UnityEngine;
var ga = Pawtchwork.GameAudio.I;
var t = typeof(Pawtchwork.GameAudio);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
void Dump(AudioClip c, string path)
{
    var d = new float[c.samples * c.channels];
    c.GetData(d, 0);
    using (var fs = new FileStream(path, FileMode.Create))
    using (var w = new BinaryWriter(fs))
    {
        int bytes = d.Length * 2;
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)c.channels); w.Write(c.frequency);
        w.Write(c.frequency * c.channels * 2); w.Write((short)(c.channels * 2)); w.Write((short)16);
        w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var v in d) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
    }
}
var music = (AudioSource)t.GetField("_music", bf).GetValue(ga);
Dump(music.clip, @"D:\Unity\_pawtools\snd\music_dump.wav");
var amb = (AudioClip[])t.GetField("_amb", bf).GetValue(ga);
string r = "music ok";
for (int i = 0; i < amb.Length; i++) if (amb[i] != null) { Dump(amb[i], @"D:\Unity\_pawtools\snd\amb" + i + "_dump.wav"); r += " amb" + i; }
r
