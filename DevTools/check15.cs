using UnityEngine;
var sb = new System.Text.StringBuilder();
sb.Append("levels=" + Pawtchwork.LevelData.All.Length);
sb.Append(" cast=" + Pawtchwork.Cast.All.Length);
sb.Append(" chapters=" + Pawtchwork.LevelData.ChapterNames.Length);
int toys = 0;
foreach (var l in Pawtchwork.LevelData.All) foreach (var c in l.cats) if (c.HasToy) toys++;
sb.Append(" toys=" + toys);
foreach (var n in new[] { "Pawtchwork/Cat", "Pawtchwork/Fur", "Pawtchwork/Outline", "Pawtchwork/Ink", "Pawtchwork/SoftLit" })
{
    var s = Shader.Find(n);
    sb.Append("\n" + n + ": " + (s == null ? "MISSING" : (UnityEditor.ShaderUtil.ShaderHasError(s) ? "ERROR" : "ok")));
    if (s != null)
        foreach (var m in UnityEditor.ShaderUtil.GetShaderMessages(s))
            sb.Append("\n   " + m.severity + " " + m.file + ":" + m.line + " " + m.message);
}
sb.ToString()
