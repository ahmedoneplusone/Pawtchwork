// the game's music: streamed Vorbis, and no per-clip normalising (the tracks were matched in loudness already)
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "menu", "morning", "morning_2", "afternoon", "afternoon_2", "night", "night_2", "clear" })
{
    string path = "Assets/Pawtchwork/Resources/Audio/Music/" + n + ".ogg";
    var ai = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.AudioImporter;
    if (ai == null) { sb.Append(n + " missing\n"); continue; }
    var s = ai.defaultSampleSettings;
    s.loadType = UnityEngine.AudioClipLoadType.Streaming;
    s.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
    s.quality = 0.7f;
    s.preloadAudioData = false;
    ai.defaultSampleSettings = s;
    ai.loadInBackground = true;
    var so = new UnityEditor.SerializedObject(ai);
    var p = so.FindProperty("m_Normalize");
    if (p != null) { p.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
    ai.SaveAndReimport();
    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(path);
    sb.Append(n + " " + (clip != null ? clip.length.ToString("0.0") + "s" : "?") + "\n");
}
sb.ToString()
