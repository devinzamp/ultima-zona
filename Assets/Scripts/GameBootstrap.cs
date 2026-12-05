using UnityEngine;
using System.Collections.Generic;

// Monta a partida inteira por código: ilha, avião, loot, zona, fighters e UI.
public class GameBootstrap : MonoBehaviour
{
    private GameManager _game;
    private SafeZone _zone;
    private LootSpawner _loot;
    private UIManager _ui;
    private PlayerController _playerCtrl;
    private Fighter _player;

    private GameObject _plane;
    private float _planeT;
    private float _playerAutoJump = 5f;
    private List<float> _botJumpTimes = new List<float>();
    private List<Vector3> _lootPoints = new List<Vector3>();
    private System.Random _rng = new System.Random(777);

    private static readonly string[] BotNames =
    {
        "Caju", "Trovão", "Luna", "Beto", "Nina", "Rato", "Zeca", "Mila",
        "Tico", "Duda", "Pipoca", "Rubi", "Léo", "Bia", "Téo", "Lara",
        "Kiko", "Mel", "Rui", "Sol", "Ivo", "Naiá", "Guto"
    };

    private static readonly Color[] ShirtColors =
    {
        new Color(0.9f, 0.3f, 0.25f), new Color(0.25f, 0.5f, 0.9f),
        new Color(0.3f, 0.8f, 0.35f), new Color(0.9f, 0.65f, 0.2f),
        new Color(0.7f, 0.35f, 0.85f), new Color(0.2f, 0.75f, 0.75f)
    };

    private void Start()
    {
        BuildCamera();
        BuildLights();
        BuildIsland();
        BuildSystems();
        BuildFighters();
        _ui.BindPlayer(_player, _playerCtrl);
    }

    private void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.backgroundColor = new Color(0.53f, 0.81f, 0.98f);
        cam.farClipPlane = 800f;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 30f, -40f);
        camGo.transform.LookAt(Vector3.zero);
    }

    private void BuildLights()
    {
        var sun = new GameObject("Sun");
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
    }

    private void BuildIsland()
    {
        // Mar, praia e terreno.
        var sea = MeshFactory.Box("Sea", new Vector3(0f, -1.5f, 0f),
            new Vector3(900f, 1f, 900f), new Color(0.15f, 0.45f, 0.75f));
        sea.layer = LayerMask.NameToLayer("Ground");
        var sand = MeshFactory.Box("Sand", new Vector3(0f, -0.6f, 0f),
            new Vector3(430f, 1f, 430f), new Color(0.85f, 0.78f, 0.55f));
        sand.layer = LayerMask.NameToLayer("Ground");
        var ground = MeshFactory.Box("Ground", new Vector3(0f, -0.5f, 0f),
            new Vector3(400f, 1f, 400f), new Color(0.35f, 0.65f, 0.3f));
        ground.layer = LayerMask.NameToLayer("Ground");

        // Colinas baixas nas bordas (visual).
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + 0.4f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 175f, 0f, Mathf.Sin(a) * 175f);
            var hill = MeshFactory.Sphere("Hill", p, 1f, new Color(0.3f, 0.58f, 0.28f));
            hill.transform.localScale = new Vector3(45f, 9f, 45f);
        }

        // POIs: casas.
        Vector3[] houses =
        {
            new Vector3(-120f, 0f, -100f), new Vector3(-110f, 0f, -85f),
            new Vector3(100f, 0f, 110f), new Vector3(115f, 0f, 95f),
            new Vector3(-30f, 0f, 120f), new Vector3(30f, 0f, -120f),
            new Vector3(120f, 0f, -60f), new Vector3(-140f, 0f, 60f),
            new Vector3(0f, 0f, 0f), new Vector3(60f, 0f, 40f)
        };
        Color[] walls = { new Color(0.9f, 0.85f, 0.75f), new Color(0.75f, 0.8f, 0.9f),
            new Color(0.9f, 0.75f, 0.65f) };
        Color[] roofs = { new Color(0.75f, 0.3f, 0.2f), new Color(0.25f, 0.35f, 0.6f),
            new Color(0.3f, 0.55f, 0.3f) };
        for (int i = 0; i < houses.Length; i++)
        {
            var h = MeshFactory.BuildHouse(houses[i], i * 37f,
                walls[i % walls.Length], roofs[i % roofs.Length]);
            h.layer = LayerMask.NameToLayer("Obstacle");
            foreach (Transform c in h.GetComponentsInChildren<Transform>())
                c.gameObject.layer = LayerMask.NameToLayer("Obstacle");
        }

        // Árvores, pedras e caixas.
        for (int i = 0; i < 45; i++)
        {
            Vector3 p = RandomPoint(190f);
            MeshFactory.BuildTree(p, _rng);
        }
        for (int i = 0; i < 25; i++)
        {
            Vector3 p = RandomPoint(190f);
            MeshFactory.BuildRock(p, _rng);
        }
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = RandomPoint(180f);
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
            if (i < 30 && houses.Length > 0)
            {
                Vector3 h = houses[_rng.Next(houses.Length)];
                p = h + new Vector3((float)(_rng.NextDouble() * 16 - 8), 0f,
                    (float)(_rng.NextDouble() * 16 - 8));
            }
            else
            {
                p = RandomPoint(185f);
            }
            p.y = 0f;
            lootPoints.Add(p);
        }
        _lootPoints.AddRange(lootPoints);

        // Avião (cruza a ilha durante a queda).
        _plane = new GameObject("Plane");
        MeshFactory.Box("Fuselage", Vector3.zero, new Vector3(3f, 3f, 18f),
            new Color(0.85f, 0.85f, 0.88f), _plane.transform);
        MeshFactory.Box("WingL", new Vector3(-9f, 0f, 0f), new Vector3(16f, 0.4f, 4f),
            new Color(0.9f, 0.45f, 0.1f), _plane.transform);
        MeshFactory.Box("WingR", new Vector3(9f, 0f, 0f), new Vector3(16f, 0.4f, 4f),
            new Color(0.9f, 0.45f, 0.1f), _plane.transform);
        MeshFactory.Box("Tail", new Vector3(0f, 1.5f, -8f), new Vector3(6f, 2.5f, 0.5f),
            new Color(0.9f, 0.45f, 0.1f), _plane.transform);
        _plane.transform.position = new Vector3(-250f, 120f, -100f);
        _plane.SetActive(false);
    }

    private Vector3 RandomPoint(float range)
    {
        return new Vector3((float)(_rng.NextDouble() * 2 - 1) * range, 0f,
            (float)(_rng.NextDouble() * 2 - 1) * range);
    }

    private void BuildSystems()
    {
        var sysGo = new GameObject("Systems");
        gameObject.AddComponent<AudioManager>();
        _game = sysGo.AddComponent<GameManager>();
        _zone = sysGo.AddComponent<SafeZone>();
        _loot = sysGo.AddComponent<LootSpawner>();
        _ui = sysGo.AddComponent<UIManager>();
        _zone.Setup(_game);
        _game.Setup(_zone, _loot, _ui);
        _ui.Setup(_game);
        _game.LootPoints.AddRange(_lootPoints);
        _loot.Setup(_game, _game.LootPoints, 4242);
    }

    private void BuildFighters()
    {
        Vector3 planeStart = new Vector3(-250f, 120f, -100f);
        for (int i = 0; i < 24; i++)
        {
            bool isHuman = i == 0;
            string name = isHuman ? "Você" : BotNames[i - 1];
            var go = new GameObject("Fighter_" + name);
            go.transform.position = planeStart + new Vector3(i * 0.5f, 0f, 0f);
            var fighter = go.AddComponent<Fighter>();
            Color shirt = isHuman
                ? new Color(1f, 0.65f, 0f)
                : ShirtColors[i % ShirtColors.Length];
            fighter.Setup(_game, name, isHuman, shirt,
                new Color(0.2f, 0.25f, 0.35f));
            _game.RegisterFighter(fighter);
            if (isHuman)
            {
                _player = fighter;
                _playerCtrl = go.AddComponent<PlayerController>();
            }
            else
            {
                var ai = go.AddComponent<BotAI>();
                ai.Setup(_game, _zone, 1000 + i * 77);
                _botJumpTimes.Add(1f + (float)_rng.NextDouble() * 5f);
            }
        }
    }

    private void Update()
    {
        if (_game == null) return;
        if (_game.State == GameManager.MatchState.Dropping)
        {
            // Avião cruza a ilha.
            _plane.SetActive(true);
            _planeT += Time.deltaTime;
            Vector3 from = new Vector3(-250f, 120f, -100f);
            Vector3 to = new Vector3(250f, 120f, 100f);
            float t = Mathf.Clamp01(_planeT / 12f);
            _plane.transform.position = Vector3.Lerp(from, to, t);
            _plane.transform.rotation = Quaternion.LookRotation(to - from);

            // Fighters no avião acompanham; salto automático ao fim.
            _playerAutoJump -= Time.deltaTime;
            for (int i = 0; i < _game.Fighters.Count; i++)
            {
                Fighter f = _game.Fighters[i];
                if (f.State != Fighter.DropState.InPlane) continue;
                f.transform.position = _plane.transform.position +
                    new Vector3((i - 12) * 0.8f, -2f, 0f);
                bool autoJump = false;
                if (f.IsHuman) autoJump = _playerAutoJump <= 0f;
                else autoJump = _planeT >= _botJumpTimes[i - 1];
                if (autoJump || _planeT >= 12f) f.JumpFromPlane();
            }

            // Jogador caindo: input de paraquedas.
            if (_player != null && _player.State == Fighter.DropState.Falling
                && _playerCtrl != null)
            {
                _playerCtrl.FallInput();
            }
        }
    }
}
