using UnityEditor;
using UnityEngine;
var sb = new System.Text.StringBuilder();
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Pawtchwork" }))
{
    var path = AssetDatabase.GUIDToAssetPath(guid);
    var sh = AssetDatabase.LoadAssetAtPath<Shader>(path);
    if (sh == null) { sb.AppendLine(path + " (null)"); continue; }
    var msgs = ShaderUtil.GetShaderMessages(sh);
    sb.AppendLine(path + " name=" + sh.name + " supported=" + sh.isSupported + " err=" + ShaderUtil.ShaderHasError(sh) + " msgs=" + msgs.Length);
    foreach (var m in msgs) sb.AppendLine("  " + m.severity + " " + m.message + " @" + m.file + ":" + m.line + " plat=" + m.platform);
}
sb.ToString()
