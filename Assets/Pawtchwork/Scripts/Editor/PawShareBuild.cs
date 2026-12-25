using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Pawtchwork.EditorTools
{
    // The share sheet (Share.cs, PawShare.mm) offers "Save Image"; iOS needs a line in Info.plist saying why the game
    // may add to the photo library, or saving stops the app. (Like PawICloudBuild, no #if UNITY_IOS: the iOS build runs
    // while the editor scripts are still compiled for Android.)
    public static class PawShareBuild
    {
        [PostProcessBuild(101)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            if (!File.Exists(plistPath)) return;
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Lets you save pictures of your napping cats to your photos.");
            plist.WriteToFile(plistPath);
        }
    }
}
