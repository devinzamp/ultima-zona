using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Build iOS IL2CPP sem assinatura (o .ipa final é gerado no workflow e
// reassinado pelo Gabriel com ESign/Feather). Build Linux é o teste real
// na VM (rodar com -autotest).
public static class BuildScript
{
    // CORREÇÃO DA TELA ROSA (v1): o shader Standard era removido do build
    // porque nenhum material asset o referenciava (Shader.Find em runtime
    // não conta para o stripping). Incluir aqui, no editor — onde o
    // Shader.Find funciona — garante que ele vá para o player.
    // Usa reflection para não depender da API exata por versão do Unity.
    private static void EnsureShadersIncluded()
    {
        string[] names = { "Standard", "Mobile/Diffuse", "Unlit/Color",
            "Legacy Shaders/Diffuse", "Legacy Shaders/VertexLit" };
        System.Type t = System.Type.GetType(
            "UnityEngine.Rendering.GraphicsSettings, UnityEngine.CoreModule")
            ?? System.Type.GetType(
            "UnityEditor.EditorGraphicsSettings, UnityEditor");
        if (t == null)
        {
            Debug.LogWarning("[Build] GraphicsSettings não encontrado por reflection.");
            return;
        }
        var prop = t.GetProperty("alwaysIncludedShaders",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (prop == null)
        {
            Debug.LogWarning("[Build] alwaysIncludedShaders não existe em " + t.FullName +
                " — o shader é garantido pelo material asset Assets/Materials/StandardRef.mat.");
            return;
        }
        var list = new List<Shader>((Shader[])prop.GetValue(null, null));
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null && !list.Contains(s))
            {
                list.Add(s);
                Debug.Log("[Build] shader incluído no build: " + n);
            }
        }
        prop.SetValue(null, list.ToArray(), null);
    }

    private static void CommonSettings()
    {
        PlayerSettings.productName = "Última Zona";
        PlayerSettings.companyName = "GabrielLab";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.targetOSVersionString = "13.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
    }

    private static GameObject MakeScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var bootstrap = new GameObject("Bootstrap");
        bootstrap.AddComponent<GameBootstrap>();
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        return bootstrap;
    }

    public static void BuildIOS()
    {
        EnsureShadersIncluded();
        MakeScene();
        CommonSettings();
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.gabriellab.ultimazona");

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

    public static void BuildLinux()
    {
        EnsureShadersIncluded();
        MakeScene();
        CommonSettings();
        // O build Linux é só o teste na VM: usa Mono (embutido no editor).
        // O IL2CPP para Linux não está instalado neste editor e o iOS
        // (que é o artefato final) continua com IL2CPP.
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.gabriellab.ultimazona");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Main.unity" },
            locationPathName = "build/linux/UltimaZona.x86_64",
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("Build Linux falhou: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
