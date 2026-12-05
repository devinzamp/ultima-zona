using UnityEditor;
using UnityEngine;
using System.Reflection;

// Diagnóstico temporário: onde vive alwaysIncludedShaders e o que já está incluído.
public static class DiagShaders
{
    public static void Run()
    {
        Shader s = Shader.Find("Standard");
        Debug.Log("[Diag] Shader.Find(Standard) = " + (s != null ? s.name : "NULL"));
        Shader m = Shader.Find("Mobile/Diffuse");
        Debug.Log("[Diag] Shader.Find(Mobile/Diffuse) = " + (m != null ? m.name : "NULL"));

        // Procura a propriedade alwaysIncludedShaders em classes conhecidas.
        string[] typeNames =
        {
            "UnityEngine.Rendering.GraphicsSettings, UnityEngine.CoreModule",
            "UnityEditor.EditorGraphicsSettings, UnityEditor",
            "UnityEditor.Rendering.GraphicsSettings, UnityEditor"
        };
        foreach (string tn in typeNames)
        {
            System.Type t = System.Type.GetType(tn);
            if (t == null) { Debug.Log("[Diag] tipo não existe: " + tn); continue; }
            PropertyInfo p = t.GetProperty("alwaysIncludedShaders",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
            Debug.Log("[Diag] " + tn + " -> alwaysIncludedShaders: " +
                (p != null ? p.PropertyType.ToString() : "NÃO TEM"));
            if (p != null)
            {
                object v = p.GetValue(null, null);
                var arr = v as Shader[];
                if (arr != null)
                    foreach (Shader sh in arr)
                        Debug.Log("[Diag] incluído: " + (sh != null ? sh.name : "null"));
            }
        }
        // Cria um material asset que referencia o shader Standard — a
        // existência dele no projeto força o Unity a incluir o shader
        // no build (método mais robusto que alwaysIncludedShaders).
        Shader std = Shader.Find("Standard");
        if (std != null)
        {
            string dir = "Assets/Materials";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets", "Materials");
            string path = dir + "/StandardRef.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
            {
                var mat = new Material(std);
                mat.color = Color.white;
                AssetDatabase.CreateAsset(mat, path);
                AssetDatabase.SaveAssets();
                Debug.Log("[Diag] material asset criado: " + path +
                    " (shader " + std.name + ")");
            }
            else
            {
                Debug.Log("[Diag] material asset já existe: " + path);
            }
        }
        else
        {
            Debug.LogError("[Diag] Shader.Find(Standard) = NULL até no editor!");
        }
        EditorApplication.Exit(0);
    }
}
