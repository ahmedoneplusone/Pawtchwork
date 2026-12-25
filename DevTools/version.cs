using UnityEditor;
PlayerSettings.productName = "Nyatto";
PlayerSettings.bundleVersion = "2.1.0";
PlayerSettings.Android.bundleVersionCode = 18;
PlayerSettings.iOS.buildNumber = "18";
Pawtchwork.EditorTools.PawLocSetup.Make();
Pawtchwork.SaveData.FullGame = false;
var ic = Pawtchwork.EditorTools.PawRelease.MakeIcons();
AssetDatabase.SaveAssets();
"name " + PlayerSettings.productName + " version " + PlayerSettings.bundleVersion + " code " + PlayerSettings.Android.bundleVersionCode + " ios " + PlayerSettings.iOS.buildNumber + " owned=" + Pawtchwork.Shop.Owned + " | " + ic
