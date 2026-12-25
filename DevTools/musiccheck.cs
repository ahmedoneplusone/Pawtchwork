// check the music clips: length and import settings
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "menu", "morning", "morning_2", "afternoon", "afternoon_2", "night", "night_2", "clear" })
{
    string path = "Assets/Pawtchwork/Resources/Audio/Music/" + n + ".ogg";
    var ai = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.AudioImporter;
    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(path);
    string norm = "?";
    if (ai != null) { var so = new UnityEditor.SerializedObject(ai); var p = so.FindProperty("m_Normalize"); norm = p != null ? p.boolValue.ToString() : "n/a"; }
    sb.Append(n + " " + (clip != null ? clip.length.ToString("0.0") + "s" : "missing") + " normalize=" + norm + " load=" + (ai != null ? ai.defaultSampleSettings.loadType.ToString() : "?") + "\n");
}
sb.ToString()
