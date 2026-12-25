using UnityEditor;
PlayerSettings.productName = "Nyatto";
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Art/Logo.png", ImportAssetOptions.ForceUpdate);
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Art/LogoBlink.png", ImportAssetOptions.ForceUpdate);
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Art/LogoBlinkBox.txt", ImportAssetOptions.ForceUpdate);
AssetDatabase.SaveAssets();
var t = AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/Pawtchwork/Resources/Art/Logo.png");
var b = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/Pawtchwork/Resources/Art/LogoBlinkBox.txt");
var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/Pawtchwork/Resources/Art/Logo.png");
"name " + PlayerSettings.productName + " | logo " + (t != null ? t.width + "x" + t.height + " " + t.format : "null") + " max " + ti.maxTextureSize + " npot " + ti.npotScale + " | box " + (b != null ? b.text.Trim() : "null")
