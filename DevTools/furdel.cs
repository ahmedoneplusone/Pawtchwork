using UnityEditor;
bool ok = AssetDatabase.DeleteAsset("Assets/Pawtchwork/Resources/Shaders/PawFur.shader");
AssetDatabase.Refresh();
"deleted=" + ok + " still there=" + (AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>("Assets/Pawtchwork/Resources/Shaders/PawFur.shader") != null)
