using UnityEditor;
using UnityEngine;
using System.Diagnostics;
using System.IO;

// Menu de testes: build Linux + roda o player com -autotest (na VM,
// sem iPhone), e build iOS para o IPA.
public static class TestRunner
{
    private static string Root
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
    }

    [MenuItem("UZ Testes/Build iOS")]
    public static void BuildIOSMenu()
    {
        BuildScript.BuildIOS();
    }

    [MenuItem("UZ Testes/Build Linux")]
    public static void BuildLinuxMenu()
    {
        BuildScript.BuildLinux();
    }

    [MenuItem("UZ Testes/Build Linux + Rodar AutoTest")]
    public static void BuildLinuxAndAutoTest()
    {
        BuildScript.BuildLinux();
        RunAutoTest();
    }

    [MenuItem("UZ Testes/Rodar AutoTest (player já buildado)")]
    public static void RunAutoTest()
    {
        string exe = Path.Combine(Root, "build/linux/UltimaZona.x86_64");
        if (!File.Exists(exe))
        {
            UnityEngine.Debug.LogError("[TestRunner] player não encontrado: " + exe +
                " — rode o Build Linux primeiro.");
            return;
        }
        string shotDir = Path.Combine(Root, "Tests/screenshots");
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "-autotest -shotdir \"" + shotDir + "\" " +
                "-screen-width 1280 -screen-height 720 -screen-fullscreen 0 " +
                "-logFile \"" + Path.Combine(Root, "build/linux/player-autotest.log") + "\"",
            WorkingDirectory = Root,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.EnvironmentVariables["DISPLAY"] = ":99";
        Process.Start(psi);
        UnityEngine.Debug.Log("[TestRunner] AutoTest disparado. Screenshots em " + shotDir);
    }
}
