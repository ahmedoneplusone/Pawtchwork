using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Pawtchwork.EditorTools
{
    // Gives the iOS app the iCloud key-value storage entitlement that CloudSave needs. It is written into the exported
    // Xcode project as Unity-iPhone/Nyatto.entitlements and set as CODE_SIGN_ENTITLEMENTS. It takes effect only when
    // the app is signed by an Apple developer team whose App ID (com.alhaq.meowsaic) has iCloud switched on; the
    // unsigned GitHub build and sideloaded copies simply don't sync.
    // (No #if UNITY_IOS: the iOS build is started while the editor's scripts are still compiled for Android.)
    public static class PawICloudBuild
    {
        const string EntPath = "Unity-iPhone/Nyatto.entitlements";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            string main = proj.GetUnityMainTargetGuid();

            string full = Path.Combine(path, EntPath);
            var ent = new PlistDocument();
            if (File.Exists(full)) ent.ReadFromFile(full);
            ent.root.SetString("com.apple.developer.ubiquity-kvstore-identifier", "$(TeamIdentifierPrefix)$(CFBundleIdentifier)");
            ent.WriteToFile(full);

            if (!proj.ContainsFileByProjectPath(EntPath)) proj.AddFile(EntPath, EntPath);
            proj.SetBuildProperty(main, "CODE_SIGN_ENTITLEMENTS", EntPath);
            // the daily reminder (Plugins/iOS/PawNotify.mm)
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "UserNotifications.framework", false);
            proj.WriteToFile(projPath);
            UnityEngine.Debug.Log("[PawICloudBuild] iCloud key-value entitlement added: " + EntPath);
        }
    }
}
