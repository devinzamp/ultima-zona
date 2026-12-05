using UnityEngine;
using UnityEngine.EventSystems;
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
        // FIX TOQUE NO IPHONE: sem EventSystem o Unity não despacha nenhum
        // evento de ponteiro/toque — botões, joystick e sliders ficam mortos
        // (a cena não tem EventSystem e nada o criava).
        EnsureEventSystem();
        BuildCamera();
        BuildLights();
        BuildIsland();
        BuildSystems();
        BuildFighters();
        _ui.BindPlayer(_player, _playerCtrl);
        // Modo de teste: AutoTest se desliga sozinho sem -autotest.
        gameObject.AddComponent<AutoTest>();
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            // StandaloneInputModule processa toque no iOS como ponteiro
            // (é o que alimenta GraphicRaycaster + Button + HoldButton).
            es.AddComponent<StandaloneInputModule>();
            Debug.Log("[Bootstrap] EventSystem criado (não existia na cena).");
        }
    }

    private void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        // CORREÇÃO TELA ROSA: clear sólido (nunca Skybox — não há skybox
        // material no projeto) e fundo azul-céu, nunca magenta.
        cam.clearFlags = CameraClearFlags.SolidColor;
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
        // Ambiente Trilight (sem skybox): céu/equador/chão fixos.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.7f, 0.9f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.45f, 0.4f);
        RenderSettings.ambientGroundColor = new Color(0.25f, 0.3f, 0.2f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.skybox = null;
    }

private void BuildIsland()
    {
        // Ilha completa com modelos 3D reais (MapBuilder): terreno, estradas,
        // casas, galpões com interior, torre, árvores, pedras, caixas.
        _lootPoints.AddRange(MapBuilder.Build(_rng));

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
        // Seleção do lobby (persistida): gênero e cor da camisa do jogador.
        bool female = PlayerPrefs.GetInt("UZ_Female", 0) == 1;
        Color shirtColor = ShirtFromPrefs();
        for (int i = 0; i < 24; i++)
        {
            bool isHuman = i == 0;
            string name = isHuman ? "Você" : BotNames[i - 1];
            var go = new GameObject("Fighter_" + name);
            var fighter = go.AddComponent<Fighter>();
            Color shirt = isHuman
                ? shirtColor
                : ShirtColors[i % ShirtColors.Length];
            bool botFemale = _rng.Next(2) == 0;
            fighter.Setup(_game, name, isHuman, shirt,
                new Color(0.2f, 0.25f, 0.35f), isHuman ? female : botFemale);
            _game.RegisterFighter(fighter);
            if (isHuman)
            {
                _player = fighter;
                _playerCtrl = go.AddComponent<PlayerController>();
                // Prévia do lobby: jogador parado num pedestal, de frente
                // para a câmera do lobby (reposicionado no início da partida).
                go.transform.position = new Vector3(5f, 0f, 8f);
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                var ai = go.AddComponent<BotAI>();
                ai.Setup(_game, _zone, 1000 + i * 77);
                _botJumpTimes.Add(1f + (float)_rng.NextDouble() * 5f);
                // Bots escondidos durante o lobby.
                go.SetActive(false);
            }
        }
        // Câmera do lobby: enquadra o personagem em prévia.
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(5f, 2.0f, 2.5f);
            cam.transform.LookAt(new Vector3(3.2f, 1.2f, 8f));
        }
    }

    private static Color ShirtFromPrefs()
    {
        int idx = PlayerPrefs.GetInt("UZ_Shirt", 0);
        if (idx < 0 || idx >= ShirtColors.Length) idx = 0;
        return ShirtColors[idx];
    }

    private bool _planeSetup;
    private void Update()
    {
        if (_game == null) return;
        if (_game.State == GameManager.MatchState.Dropping && !_planeSetup)
        {
            _planeSetup = true;
            // Início da partida: todos entram no avião e os bots aparecem.
            Vector3 planeStart = new Vector3(-250f, 120f, -100f);
            int i = 0;
            foreach (var f in _game.Fighters)
            {
                f.gameObject.SetActive(true);
                f.transform.position = planeStart + new Vector3(i * 0.5f, 0f, 0f);
                f.transform.rotation = Quaternion.identity;
                i++;
            }
        }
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

            // Jogador ainda no avião: câmera persegue o avião (antes a
            // câmera ficava parada na posição do lobby e o jogador nem
            // aparecia na tela de queda).
            if (_player != null && _player.State == Fighter.DropState.InPlane
                && _playerCtrl != null)
            {
                _playerCtrl.UpdatePlaneCamera(_plane.transform.position,
                    _plane.transform.rotation * Vector3.forward);
            }
        }
    }
}
