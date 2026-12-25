using UnityEditor;
using UnityEditor.SceneManagement;
var f = typeof(Pawtchwork.EditorTools.PawSetup).GetField("ScenePath", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
string path = f != null ? (string)f.GetValue(null) : "Assets/Pawtchwork/Scenes/Main.unity";
string before = EditorSceneManager.GetActiveScene().path;
var s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
"was '" + before + "' now '" + s.path + "' valid=" + s.IsValid()
