using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pawtchwork.EditorTools
{
    // The languages that TextMeshPro cannot write are drawn through UI Toolkit. A PanelSettings asset under
    // Resources makes sure a build carries what UI Toolkit needs to draw at run time.
    public static class PawLocSetup
    {
        const string Dir = "Assets/Pawtchwork/Resources/Loc";
        const string Path = Dir + "/LocPanel.asset";

        [MenuItem("Pawtchwork/Make language panel asset")]
        public static void Make()
        {
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(Path) != null) return;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Pawtchwork/Resources", "Loc");
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ConstantPixelSize;
            ps.clearColor = true;
            ps.colorClearValue = new Color(0f, 0f, 0f, 0f);
            AssetDatabase.CreateAsset(ps, Path);
            AssetDatabase.SaveAssets();
            Debug.Log("made " + Path);
        }
    }
}
