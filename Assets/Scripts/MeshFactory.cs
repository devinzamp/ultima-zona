using UnityEngine;

// Constrói tudo que é visual com primitivas Unity + materiais compartilhados
// (1 material por cor = pouquíssimos draw calls e memória mínima).
public static class MeshFactory
{
    private static System.Collections.Generic.Dictionary<Color, Material> _mats =
        new System.Collections.Generic.Dictionary<Color, Material>();

    // CAUSA RAIZ DA TELA ROSA (v1, iOS): Shader.Find("Standard") retornava
    // null no player — o shader Standard não é referenciado por nenhum
    // material asset do projeto, então o Unity o remove do build (shader
    // stripping). new Material(null) renderiza com o shader de erro = MAGENTA
    // em tudo, e o bootstrap abortava antes de montar a UI (sem lobby).
    // Correção em 3 camadas:
    //  1) BuildScript.BuildIOS() inclui o shader Standard (e fallbacks) em
    //     GraphicsSettings.alwaysIncludedShaders antes de compilar.
    //  2) Aqui, cadeia de fallback — nunca criar material sem shader.
    //  3) Câmera com SolidColor + ambiente Trilight (sem skybox).
    public static Shader StandardShader()
    {
        string[] names = { "Standard", "Mobile/Diffuse", "Unlit/Color",
            "Legacy Shaders/Diffuse", "Legacy Shaders/VertexLit" };
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null) return s;
        }
        Debug.LogError("[MeshFactory] NENHUM shader encontrado! " +
            "Verifique GraphicsSettings.alwaysIncludedShaders.");
        return null;
    }

    public static Material Mat(Color c)
    {
        Material m;
        if (!_mats.TryGetValue(c, out m))
        {
            m = new Material(StandardShader());
            m.color = c;
            if (m.shader != null && m.shader.name == "Standard")
                m.SetFloat("_Glossiness", 0.15f);
            _mats[c] = m;
        }
        return m;
    }

    public static Material TransparentMat(Color c, float alpha)
    {
        Material m;
        if (!_mats.TryGetValue(new Color(c.r, c.g, c.b, alpha), out m))
        {
            m = new Material(StandardShader());
            Color col = c; col.a = alpha;
            m.color = col;
            if (m.shader != null && m.shader.name == "Standard")
            {
                m.SetFloat("_Mode", 3f); // Transparent
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.renderQueue = 3000;
            _mats[new Color(c.r, c.g, c.b, alpha)] = m;
        }
        return m;
    }

    public static GameObject Box(string name, Vector3 pos, Vector3 size, Color c,
        Transform parent = null, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = size;
        go.transform.parent = parent;
        go.GetComponent<Renderer>().material = Mat(c);
        if (!collider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    public static GameObject Sphere(string name, Vector3 pos, float scale, Color c,
        Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        go.transform.parent = parent;
        go.GetComponent<Renderer>().material = Mat(c);
        Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    public static GameObject Cylinder(string name, Vector3 pos, Vector3 size, Color c,
        Transform parent = null, bool openEnded = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = size;
        go.transform.parent = parent;
        go.GetComponent<Renderer>().material = Mat(c);
        Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    public static GameObject Capsule(string name, Vector3 pos, Vector3 size, Color c,
        Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = size;
        go.transform.parent = parent;
        go.GetComponent<Renderer>().material = Mat(c);
        Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    // Personagem low-poly: corpo cápsula + cabeça + arma. Retorna o transform
    // da arma (para posicionar o cano) e o da cabeça (para a câmera mirar).
    public static GameObject BuildCharacter(string name, Color shirt, Color pants,
        out Transform gunTip, out Transform head)
    {
        var root = new GameObject(name);
        // Corpo (cápsula de ~1,1 m) centrado em y = 0,95.
        Capsule("Body", new Vector3(0f, 0.95f, 0f),
            new Vector3(0.55f, 1.0f, 0.55f), shirt, root.transform);
        // Pernas.
        Box("LegL", new Vector3(-0.14f, 0.3f, 0f), new Vector3(0.2f, 0.6f, 0.2f),
            pants, root.transform);
        Box("LegR", new Vector3(0.14f, 0.3f, 0f), new Vector3(0.2f, 0.6f, 0.2f),
            pants, root.transform);
        // Cabeça.
        var headGo = Sphere("Head", new Vector3(0f, 1.62f, 0f), 0.42f,
            new Color(0.96f, 0.8f, 0.65f), root.transform);
        head = headGo.transform;
        // Capacete.
        Sphere("Helmet", new Vector3(0f, 1.72f, 0f), 0.44f,
            new Color(0.25f, 0.3f, 0.2f), root.transform).transform.localScale =
            new Vector3(0.46f, 0.3f, 0.46f);
        // Braços.
        Box("ArmL", new Vector3(-0.38f, 1.15f, 0.15f), new Vector3(0.16f, 0.55f, 0.16f),
            shirt, root.transform);
        Box("ArmR", new Vector3(0.38f, 1.15f, 0.15f), new Vector3(0.16f, 0.55f, 0.16f),
            shirt, root.transform);
        // Arma (caixa escura à frente, na altura do peito).
        var gun = Box("Gun", new Vector3(0.3f, 1.25f, 0.35f),
            new Vector3(0.09f, 0.09f, 0.7f), new Color(0.12f, 0.12f, 0.14f),
            root.transform);
        gunTip = new GameObject("GunTip").transform;
        gunTip.parent = gun.transform;
        gunTip.localPosition = new Vector3(0f, 0f, 0.45f);
        return root;
    }

    // Árvore low-poly: tronco + 2 copas. Retorna a raiz.
    public static GameObject BuildTree(Vector3 pos, System.Random rng)
    {
        var root = new GameObject("Tree");
        root.transform.position = pos;
        float h = 2.2f + (float)rng.NextDouble() * 1.2f;
        Cylinder("Trunk", new Vector3(0f, h * 0.4f, 0f),
            new Vector3(0.35f, h * 0.8f, 0.35f), new Color(0.45f, 0.3f, 0.18f),
            root.transform);
        Sphere("Crown1", new Vector3(0f, h * 0.9f, 0f), 1.6f + (float)rng.NextDouble(),
            new Color(0.16f, 0.45f, 0.2f), root.transform);
        Sphere("Crown2", new Vector3(0.5f, h * 0.75f, 0.3f), 1.0f,
            new Color(0.2f, 0.52f, 0.24f), root.transform);
        // Colisor simples no tronco.
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1f, 0f);
        col.radius = 0.4f;
        col.height = 2.5f;
        return root;
    }

    // Pedra: esfera achatada cinza com colisor.
    public static GameObject BuildRock(Vector3 pos, System.Random rng)
    {
        var root = new GameObject("Rock");
        root.transform.position = pos;
        float s = 0.8f + (float)rng.NextDouble() * 1.4f;
        var rock = Sphere("RockMesh", new Vector3(0f, s * 0.3f, 0f), s,
            new Color(0.5f, 0.5f, 0.52f), root.transform);
        rock.transform.localScale = new Vector3(s, s * 0.7f, s);
        var col = root.AddComponent<SphereCollider>();
        col.center = new Vector3(0f, s * 0.3f, 0f);
        col.radius = s * 0.8f;
        return root;
    }

    // Casa simples: base + telhado piramidal (cubo rotacionado 45°) + porta.
    // Paredes com colisor; telhado sem.
    public static GameObject BuildHouse(Vector3 pos, float rotY, Color wall,
        Color roof)
    {
        var root = new GameObject("House");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        Box("Walls", new Vector3(0f, 1.5f, 0f),
            new Vector3(6f, 3f, 5f), wall, root.transform, true);
        var roofGo = Box("Roof", new Vector3(0f, 3.6f, 0f),
            new Vector3(6.8f, 0.5f, 5.8f), roof, root.transform);
        roofGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        Box("Door", new Vector3(0f, 1.1f, 2.55f), new Vector3(1.2f, 2.2f, 0.15f),
            new Color(0.3f, 0.2f, 0.12f), root.transform);
        Box("Window", new Vector3(-1.8f, 1.8f, 2.55f), new Vector3(1.0f, 1.0f, 0.15f),
            new Color(0.6f, 0.85f, 1f), root.transform);
        return root;
    }
}
