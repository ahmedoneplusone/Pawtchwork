using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// Only ever copied into Assets on the GitHub machine (Assets/CiOnly/Editor).
public static class CiBuild
{
    // a Linux copy of the game with PlayCheck.cs in it, for screenshots and tests
    public static void Linux()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);     // so code changes can be compiled against this copy
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore });
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Linux/Nyatto.x86_64",
            target = BuildTarget.StandaloneLinux64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        });
        End(r.summary);
    }

    // the Xcode project, exactly as PawSetup makes it on the PC
    public static void Ios()
    {
        string msg = Pawtchwork.EditorTools.PawSetup.BuildIos();
        Debug.Log("[CI] version " + PlayerSettings.bundleVersion + " (" + PlayerSettings.iOS.buildNumber + ") " + msg);
        EditorApplication.Exit(msg.Contains("Succeeded") ? 0 : 1);
    }

    static void End(BuildSummary s)
    {
        Debug.Log("[CI] " + s.platform + " " + s.result + " errors " + s.totalErrors);
        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }
}
