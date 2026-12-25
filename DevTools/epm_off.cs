using UnityEditor;
// The game keeps generated textures/materials in static caches; reload the domain on every Play so a second
// Play session never touches objects destroyed by the first.
EditorSettings.enterPlayModeOptionsEnabled = false;
AssetDatabase.SaveAssets();
"enterPlayModeOptionsEnabled=" + EditorSettings.enterPlayModeOptionsEnabled
