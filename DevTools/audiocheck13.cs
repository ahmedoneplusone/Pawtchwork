using UnityEditor;
using UnityEngine;
var sb = new System.Text.StringBuilder();
string[] paths = {
  "Assets/Pawtchwork/Resources/Audio/Music/menu.ogg", "Assets/Pawtchwork/Resources/Audio/Music/morning.ogg",
  "Assets/Pawtchwork/Resources/Audio/Music/afternoon.ogg", "Assets/Pawtchwork/Resources/Audio/Music/night.ogg",
  "Assets/Pawtchwork/Resources/Audio/Music/clear.ogg", "Assets/Pawtchwork/Resources/Audio/Jingle/clear_01.ogg",
  "Assets/Pawtchwork/Resources/Audio/Sfx/star_01.wav", "Assets/Pawtchwork/Resources/Audio/Sfx/start_01.wav",
  "Assets/Pawtchwork/Resources/Audio/Sfx/hint_01.wav", "Assets/Pawtchwork/Resources/Audio/Sfx/sparkle_01.wav" };
foreach (var path in paths)
{
    var imp = (AudioImporter)AssetImporter.GetAtPath(path);
    var s = imp.defaultSampleSettings;
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    sb.AppendLine(System.IO.Path.GetFileName(path) + " load=" + s.loadType + " fmt=" + s.compressionFormat + " q=" + s.quality.ToString("0.00") + " len=" + clip.length.ToString("0.00") + " ch=" + clip.channels + " hz=" + clip.frequency + " mono=" + imp.forceToMono);
}
return sb.ToString();
