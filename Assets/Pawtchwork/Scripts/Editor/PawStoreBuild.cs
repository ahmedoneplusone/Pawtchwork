using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // Google Play takes an app bundle (.aab), signed with your own upload key. Set the keystore first in
    // Project Settings > Player > Publishing Settings (the password is yours to type; it is never stored here).
    public static class PawStoreBuild
    {
        [MenuItem("Pawtchwork/Build Google Play bundle (.aab)")]
        public static void BuildAab()
        {
            if (!PlayerSettings.Android.useCustomKeystore)
            {
                EditorUtility.DisplayDialog("Nyatto", "Set your upload keystore first:\nProject Settings > Player > Android > Publishing Settings.\n\nWithout it the bundle is signed with a debug key and Google Play will refuse it.", "OK");
                return;
            }
            bool was = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var report = BuildPipeline.BuildPlayer(scenes, "Builds/Android/Nyatto.aab", BuildTarget.Android, BuildOptions.None);
                Debug.Log("AAB build: " + report.summary.result + " " + report.summary.totalSize + " bytes");
            }
            finally { EditorUserBuildSettings.buildAppBundle = was; }
        }
    }
}
