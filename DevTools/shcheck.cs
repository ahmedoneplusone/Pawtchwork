// compile the cut-out cat shader and list its errors
UnityEditor.AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Shaders/PawCut.shader", UnityEditor.ImportAssetOptions.ForceUpdate);
var sh = UnityEngine.Resources.Load<UnityEngine.Shader>("Shaders/PawCut");
var sb = new System.Text.StringBuilder();
if (sh == null) sb.Append("shader not found");
else
{
    sb.Append("supported=" + sh.isSupported + " ");
    var msgs = UnityEditor.ShaderUtil.GetShaderMessages(sh);
    sb.Append("messages=" + msgs.Length + "\n");
    foreach (var m in msgs) sb.Append(m.severity + " line " + m.line + ": " + m.message + " (" + m.platform + ")\n");
}
sb.ToString()
