using UnityEditor;
bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
"switch to android: " + ok + " now " + EditorUserBuildSettings.activeBuildTarget
