using UnityEngine;
using UnityEditor;
// reimport the win jingle after it was replaced on disk, and report its length
const string p = "Assets/Pawtchwork/Resources/Audio/Jingle/clear_01.ogg";
AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
c == null ? "missing" : ("clear_01 " + c.length.ToString("F2") + " s, " + c.channels + " ch, " + c.frequency + " Hz")
