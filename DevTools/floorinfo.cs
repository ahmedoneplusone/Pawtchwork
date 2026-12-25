using UnityEngine;
using Pawtchwork;
// which renderers make up the room floor, and their shaders
var rv = Object.FindFirstObjectByType<RoomView>();
var sb = new System.Text.StringBuilder();
foreach (var r in rv.GetComponentsInChildren<Renderer>(true))
{
    var n = r.gameObject.name;
    if (!(n.Contains("Floor") || n.Contains("Ground") || n.Contains("Grass") || n.Contains("Lawn") || n.Contains("Sand"))) continue;
    var m = r.sharedMaterial;
    sb.Append(n).Append(" [").Append(m == null ? "null" : m.name + " / " + m.shader.name).Append("] b=").Append(r.bounds.size.ToString("F1")).Append(" | ");
}
var ld = Shader.GetGlobalVector("_PawLightDir");
sb.Append(" lightDir ").Append(ld.ToString("F2"));
sb.ToString()
