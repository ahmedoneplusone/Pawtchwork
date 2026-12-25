using UnityEditor;
using UnityEngine;
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Shaders/PawFur.shader", ImportAssetOptions.ForceUpdate);
var sh = Shader.Find("Pawtchwork/Fur");
var msgs = ShaderUtil.GetShaderMessages(sh);
string s = "fur shader errors=" + ShaderUtil.ShaderHasError(sh) + " messages=" + msgs.Length + " shells=" + Pawtchwork.Look.FurShells;
foreach (var m in msgs) s += "\n" + m.severity + " line " + m.line + " " + m.platform + ": " + m.message;
s
