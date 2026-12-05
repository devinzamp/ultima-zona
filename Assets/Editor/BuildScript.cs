using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Build iOS IL2CPP sem assinatura (o .ipa final é gerado no workflow e
// reassinado pelo Gabriel com ESign/Feather).
public static class BuildScript
{
    public static void BuildIOS()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var bootstrap = new GameObject("Bootstrap");
        bootstrap.AddComponent<GameBootstrap>();
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");

        PlayerSettings.productName = "Última Zona";
        PlayerSettings.companyName = "GabrielLab";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.gabriellab.ultimazona");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.targetOSVersionString = "13.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Main.unity" },
            locationPathName = "build/ios",
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("Build iOS falhou: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
