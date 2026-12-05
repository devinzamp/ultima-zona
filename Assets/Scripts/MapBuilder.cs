using UnityEngine;
using System.Collections.Generic;

// Constrói a ilha com modelos 3D reais (Kenney CC0) + estruturas
// procedurais onde o modelo não tem interior (galpões) ou é simples
// (estradas, torre, caixas). Tudo em escala real: casas ~3,5 m de
// altura, portas ~2,1 m, paredes ~3 m, árvores ~3 m.
public static class MapBuilder
{
    // POIs nomeados da Ilha da Brasa (originais).
    public static readonly Vector3[] Pois =
    {
        new Vector3(-120f, 0f, -100f), // Vila do Porto
        new Vector3(100f, 0f, 110f),   // Fazenda
        new Vector3(-30f, 0f, 120f),   // Ruínas
        new Vector3(30f, 0f, -120f),   // Morro Alto
        new Vector3(-140f, 0f, 60f),   // Bosque
        new Vector3(60f, 0f, 40f),     // Posto
        new Vector3(0f, 0f, 0f)        // Praça Central
    };

    // Altura do chão em (x, z): raycast para baixo na camada Ground.
    // O terreno é plano (topo y=0), mas o raycast deixa o pouso e a
    // câmera corretos se o mapa ganhar relevo. Retorna 0 sem chão.
    public static float GroundHeight(float x, float z)
    {
        RaycastHit hit;
        int mask = LayerMask.GetMask("Ground");
        if (Physics.Raycast(new Vector3(x, 100f, z), Vector3.down,
            out hit, 200f, mask))
        {
            return hit.point.y;
        }
        return 0f;
    }

    public static List<Vector3> Build(System.Random rng)
    {
        // Mar, praia e terreno.
        // CAUSA RAIZ DO BUG DA CÂMERA NO SUBSOLO: estas caixas eram criadas
        // SEM colisor (MeshFactory.Box tem collider=false por padrão), então
        // o CharacterController atravessava o chão e caía para sempre — a
        // câmera o seguia para debaixo do mapa (tela verde plana). Com
        // colisor, o jogador pousa e anda sobre o terreno (topo y=0).
        var sea = MeshFactory.Box("Sea", new Vector3(0f, -1.5f, 0f),
            new Vector3(900f, 1f, 900f), new Color(0.15f, 0.45f, 0.75f),
            null, true);
        sea.layer = LayerMask.NameToLayer("Ground");
        var sand = MeshFactory.Box("Sand", new Vector3(0f, -0.6f, 0f),
            new Vector3(430f, 1f, 430f), new Color(0.85f, 0.78f, 0.55f),
            null, true);
        sand.layer = LayerMask.NameToLayer("Ground");
        var ground = MeshFactory.Box("Ground", new Vector3(0f, -0.5f, 0f),
            new Vector3(400f, 1f, 400f), new Color(0.35f, 0.65f, 0.3f),
            null, true);
        ground.layer = LayerMask.NameToLayer("Ground");

        // Colinas baixas nas bordas (visual).
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + 0.4f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 175f, 0f, Mathf.Sin(a) * 175f);
            var hill = MeshFactory.Sphere("Hill", p, 1f, new Color(0.3f, 0.58f, 0.28f));
            hill.transform.localScale = new Vector3(45f, 9f, 45f);
        }

        // Estradas ligando os POIs (faixas escuras no chão).
        BuildRoad(new Vector3(-120f, 0f, -100f), new Vector3(0f, 0f, 0f));
        BuildRoad(new Vector3(0f, 0f, 0f), new Vector3(100f, 0f, 110f));
        BuildRoad(new Vector3(0f, 0f, 0f), new Vector3(60f, 0f, 40f));
        BuildRoad(new Vector3(-30f, 0f, 120f), new Vector3(0f, 0f, 0f));
        BuildRoad(new Vector3(30f, 0f, -120f), new Vector3(0f, 0f, 0f));

        // Casas 3D (Kenney) nos POIs — 2 por POI, exceto a Praça (1).
        int houseIdx = 0;
        for (int i = 0; i < Pois.Length; i++)
        {
            int count = i == 6 ? 1 : 2;
            for (int j = 0; j < count; j++)
            {
                Vector3 p = Pois[i] + new Vector3(
                    (j == 0 ? -8f : 8f) + (float)(rng.NextDouble() * 4 - 2), 0f,
                    (j == 0 ? 4f : -6f) + (float)(rng.NextDouble() * 4 - 2));
                PlaceHouse(p, i * 47f + j * 90f, houseIdx++);
            }
        }

        // Galpões com interior (paredes com porta + telhado) — Vila e Fazenda.
        BuildWarehouse(new Vector3(-108f, 0f, -88f), 20f);
        BuildWarehouse(new Vector3(112f, 0f, 98f), 140f);

        // Torre de vigia no Morro Alto.
        BuildWatchtower(new Vector3(30f, 0f, -120f));

        // Árvores, pedras e caixas.
        for (int i = 0; i < 60; i++)
            PlaceTree(RandomPoint(rng, 190f), rng);
        for (int i = 0; i < 30; i++)
            PlaceRock(RandomPoint(rng, 190f), rng);
        for (int i = 0; i < 24; i++)
        {
            Vector3 p = RandomPoint(rng, 180f);
            var crate = MeshFactory.Box("Crate", p + Vector3.up * 0.5f,
                new Vector3(1.2f, 1.2f, 1.2f), new Color(0.65f, 0.5f, 0.3f),
                null, true);
            crate.layer = LayerMask.NameToLayer("Obstacle");
        }

        // Pontos de loot (~60, perto dos POIs e espalhados).
        var lootPoints = new List<Vector3>();
        for (int i = 0; i < 60; i++)
        {
            Vector3 p;
            if (i < 30)
            {
                Vector3 h = Pois[rng.Next(Pois.Length)];
                p = h + new Vector3((float)(rng.NextDouble() * 16 - 8), 0f,
                    (float)(rng.NextDouble() * 16 - 8));
            }
            else
            {
                p = RandomPoint(rng, 185f);
            }
            p.y = 0f;
            lootPoints.Add(p);
        }
        return lootPoints;
    }

    private static Vector3 RandomPoint(System.Random rng, float range)
    {
        return new Vector3((float)(rng.NextDouble() * 2 - 1) * range, 0f,
            (float)(rng.NextDouble() * 2 - 1) * range);
    }

    private static void BuildRoad(Vector3 from, Vector3 to)
    {
        Vector3 mid = (from + to) * 0.5f;
        float len = Vector3.Distance(from, to);
        var road = MeshFactory.Box("Road", new Vector3(mid.x, 0.02f, mid.z),
            new Vector3(4f, 0.06f, len), new Color(0.25f, 0.24f, 0.23f));
        road.transform.rotation = Quaternion.Euler(0f,
            Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg, 0f);
        road.layer = LayerMask.NameToLayer("Ground");
    }

    // Casa 3D (Kenney): normaliza a altura para 3,5 m e põe colisor.
    // Fallback: casa procedural (v1) se o FBX não existir.
    private static void PlaceHouse(Vector3 pos, float rotY, int idx)
    {
        string path = AssetRegistry.Houses[idx % AssetRegistry.Houses.Length];
        GameObject house = AssetRegistry.InstantiateModel(path, null);
        if (house == null)
        {
            var h = MeshFactory.BuildHouse(pos, rotY,
                new Color(0.9f, 0.85f, 0.75f), new Color(0.75f, 0.3f, 0.2f));
            h.layer = LayerMask.NameToLayer("Obstacle");
            foreach (Transform c in h.GetComponentsInChildren<Transform>())
                c.gameObject.layer = LayerMask.NameToLayer("Obstacle");
            return;
        }
        house.name = "House_" + idx;
        house.transform.position = pos;
        house.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        AssetRegistry.NormalizeToHeight(house, 3.5f);
        AddMeshBoxCollider(house);
        house.layer = LayerMask.NameToLayer("Obstacle");
        foreach (Transform c in house.GetComponentsInChildren<Transform>())
            c.gameObject.layer = LayerMask.NameToLayer("Obstacle");
    }

    // Colisor de caixa a partir do mesh (espaço local da raiz).
    private static void AddMeshBoxCollider(GameObject go)
    {
        MeshFilter mf = go.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;
        Bounds b = mf.sharedMesh.bounds;
        var col = go.AddComponent<BoxCollider>();
        float s = go.transform.localScale.x;
        col.size = b.size * s;
        col.center = b.center * s;
    }

    // Galpão com interior: 4 paredes (uma com porta de 1,4 m) + telhado.
    // O jogador entra pela porta; dentro há loot.
    private static void BuildWarehouse(Vector3 pos, float rotY)
    {
        var root = new GameObject("Warehouse");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        Color wall = new Color(0.75f, 0.72f, 0.68f);
        Color roof = new Color(0.4f, 0.45f, 0.5f);
        // Paredes: fundo, esquerda, direita e frente em 2 trechos (porta).
        Wall(root, new Vector3(0f, 1.5f, -3f), new Vector3(8f, 3f, 0.3f), wall);
        Wall(root, new Vector3(-4f, 1.5f, 0f), new Vector3(0.3f, 3f, 6f), wall);
        Wall(root, new Vector3(4f, 1.5f, 0f), new Vector3(0.3f, 3f, 6f), wall);
        Wall(root, new Vector3(-2.7f, 1.5f, 3f), new Vector3(2.6f, 3f, 0.3f), wall);
        Wall(root, new Vector3(2.7f, 1.5f, 3f), new Vector3(2.6f, 3f, 0.3f), wall);
        Wall(root, new Vector3(0f, 2.65f, 3f), new Vector3(2.8f, 0.7f, 0.3f), wall);
        // Telhado.
        Wall(root, new Vector3(0f, 3.2f, 0f), new Vector3(8.6f, 0.3f, 6.6f), roof);
        // Caixas dentro.
        MeshFactory.Box("CrateIn", new Vector3(-2f, 0.6f, -1.5f),
            new Vector3(1.2f, 1.2f, 1.2f), new Color(0.65f, 0.5f, 0.3f),
            root.transform, true);
    }

    private static void Wall(GameObject parent, Vector3 pos, Vector3 size, Color c)
    {
        var w = MeshFactory.Box("Wall", pos, size, c, parent.transform, true);
        w.layer = LayerMask.NameToLayer("Obstacle");
    }

    // Torre de vigia: 4 pernas + plataforma + telhado.
    private static void BuildWatchtower(Vector3 pos)
    {
        var root = new GameObject("Watchtower");
        root.transform.position = pos;
        Color wood = new Color(0.55f, 0.42f, 0.28f);
        foreach (Vector3 off in new[]
        {
            new Vector3(-1.2f, 0f, -1.2f), new Vector3(1.2f, 0f, -1.2f),
            new Vector3(-1.2f, 0f, 1.2f), new Vector3(1.2f, 0f, 1.2f)
        })
        {
            Wall(root, off + new Vector3(0f, 2f, 0f), new Vector3(0.3f, 4f, 0.3f), wood);
        }
        Wall(root, new Vector3(0f, 4.15f, 0f), new Vector3(3.2f, 0.3f, 3.2f), wood);
        Wall(root, new Vector3(0f, 6.2f, 0f), new Vector3(3.6f, 0.25f, 3.6f),
            new Color(0.75f, 0.3f, 0.2f));
        // Guarda-corpo da plataforma.
        Wall(root, new Vector3(0f, 4.9f, -1.5f), new Vector3(3.2f, 0.8f, 0.15f), wood);
        Wall(root, new Vector3(0f, 4.9f, 1.5f), new Vector3(3.2f, 0.8f, 0.15f), wood);
        Wall(root, new Vector3(-1.5f, 4.9f, 0f), new Vector3(0.15f, 0.8f, 3.2f), wood);
        Wall(root, new Vector3(1.5f, 4.9f, 0f), new Vector3(0.15f, 0.8f, 3.2f), wood);
    }

    // Árvore 3D (Kenney): normaliza para ~3 m, colisor no tronco.
    // Fallback: árvore procedural.
    private static void PlaceTree(Vector3 pos, System.Random rng)
    {
        string path = rng.Next(2) == 0 ? AssetRegistry.TreeCone : AssetRegistry.TreeBlocks;
        GameObject tree = AssetRegistry.InstantiateModel(path, null);
        if (tree == null)
        {
            MeshFactory.BuildTree(pos, rng);
            return;
        }
        tree.name = "Tree";
        tree.transform.position = pos;
        tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        AssetRegistry.NormalizeToHeight(tree, 2.8f + (float)rng.NextDouble() * 0.8f);
        var col = tree.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.2f, 0f);
        col.radius = 0.35f;
        col.height = 2.6f;
        tree.layer = LayerMask.NameToLayer("Obstacle");
    }

    // Pedra 3D (Kenney): normaliza para ~1,5 m, colisor esférico.
    private static void PlaceRock(Vector3 pos, System.Random rng)
    {
        string path = rng.Next(2) == 0 ? AssetRegistry.RockHalf : AssetRegistry.RockQuarter;
        GameObject rock = AssetRegistry.InstantiateModel(path, null);
        if (rock == null)
        {
            MeshFactory.BuildRock(pos, rng);
            return;
        }
        rock.name = "Rock";
        rock.transform.position = pos;
        rock.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        AssetRegistry.NormalizeToHeight(rock, 1.2f + (float)rng.NextDouble() * 0.8f);
        var col = rock.AddComponent<SphereCollider>();
        col.center = new Vector3(0f, 0.5f, 0f);
        col.radius = 0.8f;
        rock.layer = LayerMask.NameToLayer("Obstacle");
    }
}
