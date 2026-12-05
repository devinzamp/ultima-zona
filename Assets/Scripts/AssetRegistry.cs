using UnityEngine;

// Registro central dos modelos 3D CC0 usados no jogo.
// Os FBX de cada fonte têm unidade própria (cm/m) e o Unity pode importar
// com escala 0.01 ou 1.0 — por isso NADA aqui confia na escala de importação:
// todo modelo é normalizado em runtime pelos seus bounds reais (ver
// NormalizeToHeight / NormalizeToLength). Caminhos em Resources/UZ/.
// Fontes e licenças: ver DESIGN.md e ../ultima-zona-thirdparty-library/SOURCES_AND_MEASUREMENTS.txt
// (tudo CC0 1.0: Quaternius, KayKit, Kenney).
public static class AssetRegistry
{
    // Personagem (Quaternius, ~1,82 m).
    public const string CharMale = "UZ/Chars/Superhero_Male_FullBody";
    public const string CharFemale = "UZ/Chars/Superhero_Female_FullBody";
    // Animações (Quaternius UAL, compatível com o rig dos base characters).
    public const string AnimLibrary = "UZ/Chars/UAL1_Standard";

    // Armas (Quaternius 50 Low Poly Guns).
    public const string GunPistol = "UZ/Guns/Pistol_1";
    public const string GunRifle = "UZ/Guns/AssaultRifle_1";
    public const string GunSMG = "UZ/Guns/SubmachineGun_1";
    public const string GunShotgun = "UZ/Guns/Shotgun_1";
    public const string GunSniper = "UZ/Guns/SniperRifle_1";

    // Construções (Kenney city-kit-suburban, casas fechadas).
    public static readonly string[] Houses =
    {
        "UZ/City/building-type-a", "UZ/City/building-type-b",
        "UZ/City/building-type-c", "UZ/City/building-type-d",
        "UZ/City/building-type-e", "UZ/City/building-type-f",
        "UZ/City/building-type-g", "UZ/City/building-type-h"
    };

    // Natureza (Kenney nature-kit).
    public const string TreeCone = "UZ/Nature/tree_cone";
    public const string TreeBlocks = "UZ/Nature/tree_blocks";
    public const string RockHalf = "UZ/Nature/cliff_blockHalf_rock";
    public const string RockQuarter = "UZ/Nature/cliff_blockQuarter_rock";

    // Sons (Kenney, OGG CC0).
    public const string SndClick = "UZ/Audio/click_001";
    public const string SndStepConcrete = "UZ/Audio/footstep_concrete_000";
    public const string SndStepCarpet = "UZ/Audio/footstep_carpet_000";

    // Carrega um modelo de Resources. Retorna null se não existir
    // (o chamador usa fallback procedural — o jogo nunca trava por asset).
    public static GameObject LoadModel(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("[AssetRegistry] modelo não encontrado: " + path);
            return null;
        }
        return prefab;
    }

    public static GameObject InstantiateModel(string path, Transform parent)
    {
        GameObject prefab = LoadModel(path);
        if (prefab == null) return null;
        GameObject go = Object.Instantiate(prefab, parent);
        go.name = prefab.name;
        return go;
    }

    // Busca recursiva por nome (ex.: osso "hand_r" do rig).
    public static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            Transform f = FindDeep(c, name);
            if (f != null) return f;
        }
        return null;
    }

    // Altura atual do modelo (bounds de todos os renderers, em espaço local
    // da raiz — ignora a escala atual do pai, usa os meshes crus).
    public static float MeasureHeight(GameObject go)
    {
        float h = 0f;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds b = r.bounds;
            h = Mathf.Max(h, b.size.y);
        }
        // bounds é world-space: divide pela escala atual da raiz.
        float s = Mathf.Max(0.0001f, go.transform.lossyScale.y);
        return h / s;
    }

    // Maior dimensão do modelo (para armas: o comprimento).
    public static float MeasureLongest(GameObject go)
    {
        float m = 0f;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds b = r.bounds;
            m = Mathf.Max(m, b.size.x, b.size.y, b.size.z);
        }
        float s = Mathf.Max(0.0001f, go.transform.lossyScale.x);
        return m / s;
    }

    // Escala a raiz para que a altura do modelo seja targetHeight (metros).
    public static void NormalizeToHeight(GameObject go, float targetHeight)
    {
        float h = MeasureHeight(go);
        if (h <= 0.001f) return;
        float s = targetHeight / h;
        go.transform.localScale = Vector3.one * s;
    }

    // Escala a raiz para que a maior dimensão seja targetLength (metros).
    public static void NormalizeToLength(GameObject go, float targetLength)
    {
        float l = MeasureLongest(go);
        if (l <= 0.001f) return;
        float s = targetLength / l;
        go.transform.localScale = Vector3.one * s;
    }

    // Gira o modelo (rotação LOCAL) para que seu eixo mais longo fique
    // ao longo de +Z (usado em armas: cano para frente). O modelo deve
    // estar sem rotação quando esta função é chamada.
    public static void AlignLongestToForward(GameObject go)
    {
        Vector3 size = Vector3.zero;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds b = r.bounds;
            size.x = Mathf.Max(size.x, b.size.x);
            size.y = Mathf.Max(size.y, b.size.y);
            size.z = Mathf.Max(size.z, b.size.z);
        }
        // Eixo dominante (bounds são world-space; a raiz está sem rotação
        // quando chamada, então os eixos locais coincidem com os do mundo).
        if (size.x >= size.y && size.x >= size.z)
        {
            // Longo em X -> gira -90° em Y para alinhar com +Z.
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        }
        else if (size.y >= size.x && size.y >= size.z)
        {
            // Longo em Y -> deita: gira -90° em X.
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }
        // Longo em Z já está certo.
    }
}
