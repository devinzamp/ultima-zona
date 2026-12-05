using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Toda a UI é construída por código: lobby, HUD, minimapa, joystick e botões.
public class UIManager : MonoBehaviour
{
    private GameManager _game;
    private PlayerController _playerCtrl;
    private Fighter _player;

    private Canvas _canvas;
    private GameObject _lobbyPanel;
    private Button[] _modeButtons;
    private Button[] _charButtons;
    private Button[] _shirtButtons;
    private Text _lobbyHintText;
    private Text _sensValueText;
    private Text _volValueText;
    private static readonly Color[] ShirtPalette =
    {
        new Color(0.9f, 0.3f, 0.25f), new Color(0.25f, 0.5f, 0.9f),
        new Color(0.3f, 0.8f, 0.35f), new Color(0.9f, 0.65f, 0.2f),
        new Color(0.7f, 0.35f, 0.85f), new Color(0.2f, 0.75f, 0.75f)
    };
    private GameObject _hudPanel;
    private GameObject _endPanel;
    private GameObject _dropPanel;

    private Text _hpText;
    private Image _hpBar;
    private Text _ammoText;
    private Text _aliveText;
    private Text _zoneText;
    private Text _killFeedText;
    private Text _endText;
    private Text _lobbyBestText;

    // Minimapa.
    private RectTransform _mapPanel;
    private Image _mapZone;
    private List<Image> _mapDots = new List<Image>();
    private Image _mapPlayerDot;
    private float _mapTimer;

    // Joystick.
    private Joystick _stick;
    private TouchLookArea _lookArea;

    public void Setup(GameManager game)
    {
        _game = game;
        BuildCanvas();
        BuildLobby();
        BuildHUD();
        BuildDrop();
        BuildEnd();
        ShowLobby();
    }

    public void BindPlayer(Fighter player, PlayerController ctrl)
    {
        _player = player;
        _playerCtrl = ctrl;
    }

    // ---------- Construção ----------

    private void BuildCanvas()
    {
        var go = new GameObject("Canvas");
        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        go.AddComponent<GraphicRaycaster>();
    }

    private Text MakeText(GameObject parent, string name, string content,
        int size, Color c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos,
        float width = 400f, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = size;
        t.color = c;
        t.alignment = align;
        // CORREÇÃO TEXTO CORTADO: o padrão do Text é Wrap + Truncate — um
        // título maior que o rect quebrava em 2 linhas e a 2ª era cortada
        // ("ÚLTIMA ZONA" virava só "ÚLTIMA"). Com Overflow o texto
        // renderiza inteiro além do rect.
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, size + 10f);
        return t;
    }

    private Button MakeButton(GameObject parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size,
        Color bg, int fontSize = 22)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = bg;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var btn = go.AddComponent<Button>();
        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var txt = txtGo.AddComponent<Text>();
        txt.text = label;
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontSize = fontSize;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        // Botões com rótulo longo (ESQUADRÃO, RECARREGAR) quebravam o
        // texto em 2 linhas; com Overflow o rótulo fica numa linha só.
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        return btn;
    }

    private GameObject Panel(string name, Color bg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_canvas.transform, false);
        var img = go.AddComponent<Image>();
        img.color = bg;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        return go;
    }

    private void BuildLobby()
    {
        // Painel semi-transparente: o personagem em prévia (3D) aparece
        // à direita da tela, atrás da UI.
        _lobbyPanel = Panel("Lobby", new Color(0.04f, 0.08f, 0.05f, 0.55f));
        MakeText(_lobbyPanel, "Title", "ÚLTIMA ZONA", 64,
            new Color(1f, 0.65f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-100f, 150f), 700f, TextAnchor.MiddleCenter);
        MakeText(_lobbyPanel, "Sub", "24 combatentes. 1 sobrevivente. Zona que não perdoa.",
            22, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-100f, 105f), 700f, TextAnchor.MiddleCenter);
        _lobbyBestText = MakeText(_lobbyPanel, "Best", "", 20,
            new Color(0.8f, 0.9f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-100f, 70f), 700f, TextAnchor.MiddleCenter);

        // Modo de jogo (só Solo por enquanto).
        MakeText(_lobbyPanel, "ModeLabel", "MODO", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, 20f));
        _modeButtons = new Button[3];
        string[] modes = { "SOLO", "DUO", "ESQUADRÃO" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            // ESQUADRÃO é mais largo e com fonte menor (antes saía "ESQUADR").
            float w = i == 2 ? 140f : 110f;
            int fs = i == 2 ? 18 : 22;
            var b = MakeButton(_lobbyPanel, "Mode" + i, modes[i],
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-240f + i * 120f, 20f), new Vector2(w, 44f),
                new Color(0.3f, 0.3f, 0.3f, 0.9f), fs);
            b.onClick.AddListener(() => OnModeSelected(idx));
            _modeButtons[i] = b;
        }

        // Personagem (masculino/feminino) + cor da camisa.
        MakeText(_lobbyPanel, "CharLabel", "PERSONAGEM", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -40f));
        _charButtons = new Button[2];
        string[] chars = { "MASCULINO", "FEMININO" };
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            var b = MakeButton(_lobbyPanel, "Char" + i, chars[i],
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-240f + i * 150f, -40f), new Vector2(140f, 44f),
                new Color(0.3f, 0.3f, 0.3f, 0.9f));
            b.onClick.AddListener(() => OnCharSelected(idx));
            _charButtons[i] = b;
        }
        MakeText(_lobbyPanel, "ShirtLabel", "CAMISA", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -95f));
        _shirtButtons = new Button[ShirtPalette.Length];
        for (int i = 0; i < ShirtPalette.Length; i++)
        {
            int idx = i;
            var b = MakeButton(_lobbyPanel, "Shirt" + i, "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-250f + i * 44f, -95f), new Vector2(36f, 36f),
                ShirtPalette[i]);
            b.onClick.AddListener(() => OnShirtSelected(idx));
            _shirtButtons[i] = b;
        }

        // Sensibilidade e volume.
        MakeText(_lobbyPanel, "SensLabel", "SENSIBILIDADE", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -150f));
        float sens = PlayerPrefs.GetFloat("UZ_Sens", 2.5f);
        var sensSlider = MakeSlider(_lobbyPanel, "SensSlider",
            new Vector2(-160f, -150f), 220f, 0.5f, 4f, sens);
        sensSlider.onValueChanged.AddListener(OnSensChanged);
        _sensValueText = MakeText(_lobbyPanel, "SensVal", sens.ToString("0.0"), 18,
            Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-30f, -150f));
        MakeText(_lobbyPanel, "VolLabel", "VOLUME", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -195f));
        float vol = PlayerPrefs.GetFloat("UZ_Vol", 0.8f);
        var volSlider = MakeSlider(_lobbyPanel, "VolSlider",
            new Vector2(-160f, -195f), 220f, 0f, 1f, vol);
        volSlider.onValueChanged.AddListener(OnVolChanged);
        _volValueText = MakeText(_lobbyPanel, "VolVal", Mathf.RoundToInt(vol * 100) + "%", 18,
            Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-30f, -195f));

        var btn = MakeButton(_lobbyPanel, "StartBtn", "INICIAR PARTIDA",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -270f), new Vector2(320f, 70f), new Color(0.9f, 0.45f, 0f));
        btn.onClick.AddListener(OnStartClicked);
        _lobbyHintText = MakeText(_lobbyPanel, "Hint",
            "WASD mover | Mouse mirar | Clique atirar | Botão direito mira | Espaço pular | C agachar | R recarregar | H curar",
            15, new Color(0.75f, 0.75f, 0.75f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-100f, -330f),
            1100f, TextAnchor.MiddleCenter);
        RefreshLobbySelections();
    }

    private void RefreshLobbySelections()
    {
        int female = PlayerPrefs.GetInt("UZ_Female", 0);
        int shirt = PlayerPrefs.GetInt("UZ_Shirt", 0);
        Color sel = new Color(0.9f, 0.45f, 0f, 0.95f);
        Color dim = new Color(0.3f, 0.3f, 0.3f, 0.9f);
        if (_modeButtons != null)
        {
            _modeButtons[0].GetComponent<Image>().color = sel;
            for (int i = 1; i < 3; i++) _modeButtons[i].GetComponent<Image>().color = dim;
        }
        if (_charButtons != null)
        {
            for (int i = 0; i < 2; i++)
                _charButtons[i].GetComponent<Image>().color = i == female ? sel : dim;
        }
        if (_shirtButtons != null)
        {
            for (int i = 0; i < _shirtButtons.Length; i++)
            {
                var t = _shirtButtons[i].GetComponentInChildren<Text>();
                if (t != null) t.text = i == shirt ? "✓" : "";
            }
        }
    }

    private void OnModeSelected(int idx)
    {
        if (idx != 0 && _lobbyHintText != null)
            _lobbyHintText.text = "DUO e ESQUADRÃO em breve — jogando no modo Solo.";
        RefreshLobbySelections();
        if (AudioManager.Instance != null) AudioManager.Instance.Click();
    }

    private void OnCharSelected(int idx)
    {
        PlayerPrefs.SetInt("UZ_Female", idx);
        PlayerPrefs.Save();
        RefreshLobbySelections();
        RebuildPlayerPreview();
        if (AudioManager.Instance != null) AudioManager.Instance.Click();
    }

    private void OnShirtSelected(int idx)
    {
        PlayerPrefs.SetInt("UZ_Shirt", idx);
        PlayerPrefs.Save();
        RefreshLobbySelections();
        RebuildPlayerPreview();
        if (AudioManager.Instance != null) AudioManager.Instance.Click();
    }

    private void RebuildPlayerPreview()
    {
        if (_game == null || _game.Player == null || _game.Player.Rig == null) return;
        bool female = PlayerPrefs.GetInt("UZ_Female", 0) == 1;
        int shirt = PlayerPrefs.GetInt("UZ_Shirt", 0);
        if (shirt < 0 || shirt >= ShirtPalette.Length) shirt = 0;
        _game.Player.Rig.Rebuild(female, ShirtPalette[shirt]);
    }

    private void OnSensChanged(float v)
    {
        PlayerPrefs.SetFloat("UZ_Sens", v);
        PlayerPrefs.Save();
        if (_sensValueText != null) _sensValueText.text = v.ToString("0.0");
        if (_game != null && _game.Player != null)
        {
            var pc = _game.Player.GetComponent<PlayerController>();
            if (pc != null) pc.MouseSensitivity = v;
        }
    }

    private void OnVolChanged(float v)
    {
        PlayerPrefs.SetFloat("UZ_Vol", v);
        PlayerPrefs.Save();
        if (_volValueText != null) _volValueText.text = Mathf.RoundToInt(v * 100) + "%";
        AudioListener.volume = v;
    }

    // Slider construído por código (fundo + fill + handle).
    private Slider MakeSlider(GameObject parent, string name, Vector2 pos,
        float width, float min, float max, float value)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent.transform, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, 24f);
        var slider = root.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;

        var bg = new GameObject("Background");
        bg.transform.SetParent(root.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.5f);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(root.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = new Vector2(10f, 0f);
        faRt.offsetMax = new Vector2(-10f, 0f);
        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.9f, 0.45f, 0f);
        var fRt = fill.GetComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0f, 0f);
        fRt.anchorMax = new Vector2(0f, 1f);
        fRt.anchoredPosition = Vector2.zero;
        fRt.sizeDelta = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(root.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f);
        haRt.offsetMax = new Vector2(-10f, 0f);
        var handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        var hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;
        var hRt = handle.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 0.5f);
        hRt.anchorMax = new Vector2(0f, 0.5f);
        hRt.sizeDelta = new Vector2(20f, 20f);

        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        return slider;
    }

    private void BuildHUD()
    {
        _hudPanel = Panel("HUD", new Color(0f, 0f, 0f, 0f));

        // Barra de vida (topo esquerdo).
        var hpBg = new GameObject("HPBg");
        hpBg.transform.SetParent(_hudPanel.transform, false);
        var hpBgImg = hpBg.AddComponent<Image>();
        hpBgImg.color = new Color(0f, 0f, 0f, 0.5f);
        var hpRt = hpBg.GetComponent<RectTransform>();
        hpRt.anchorMin = new Vector2(0f, 1f);
        hpRt.anchorMax = new Vector2(0f, 1f);
        hpRt.anchoredPosition = new Vector2(120f, -30f);
        hpRt.sizeDelta = new Vector2(220f, 26f);
        var hpFill = new GameObject("HPFill");
        hpFill.transform.SetParent(hpBg.transform, false);
        _hpBar = hpFill.AddComponent<Image>();
        _hpBar.color = new Color(0.2f, 0.85f, 0.3f);
        var hfRt = hpFill.GetComponent<RectTransform>();
        hfRt.anchorMin = Vector2.zero;
        hfRt.anchorMax = Vector2.one;
        hfRt.sizeDelta = Vector2.zero;
        _hpText = MakeText(_hudPanel, "HPText", "100", 20, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -60f));

        _aliveText = MakeText(_hudPanel, "Alive", "Vivos: 24", 22, Color.white,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -30f));
        _zoneText = MakeText(_hudPanel, "Zone", "Zona: 20s", 22,
            new Color(0.5f, 0.8f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-100f, -30f));
        _killFeedText = MakeText(_hudPanel, "KillFeed", "", 16,
            new Color(1f, 0.9f, 0.6f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(20f, -100f));
        // Munição: acima do bloco de botões da direita. Antes ficava em
        // (-160, 130) e o nome da arma ("Tempestade") era coberto pelo
        // botão PULAR — parecia um texto "Tempo..." solto na tela.
        _ammoText = MakeText(_hudPanel, "Ammo", "-- / --", 26, Color.white,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-180f, 400f),
            320f, TextAnchor.MiddleRight);

        BuildMinimap();
        BuildTouchControls();
    }

    private void BuildMinimap()
    {
        var go = new GameObject("Minimap");
        go.transform.SetParent(_hudPanel.transform, false);
        var img = go.AddComponent<Image>();
        // Desenho da ilha (grama + borda de praia): antes o minimapa era
        // só um quadrado escuro — os dots e o círculo da zona flutuavam
        // sem referência de mapa.
        img.sprite = IslandSprite();
        img.color = new Color(1f, 1f, 1f, 0.85f);
        _mapPanel = go.GetComponent<RectTransform>();
        _mapPanel.anchorMin = new Vector2(1f, 1f);
        _mapPanel.anchorMax = new Vector2(1f, 1f);
        _mapPanel.anchoredPosition = new Vector2(-90f, -120f);
        _mapPanel.sizeDelta = new Vector2(150f, 150f);

        // Círculo da zona no minimapa.
        var zoneGo = new GameObject("MapZone");
        zoneGo.transform.SetParent(go.transform, false);
        _mapZone = zoneGo.AddComponent<Image>();
        _mapZone.sprite = RingSprite();
        _mapZone.color = Color.white;
        var zrt = zoneGo.GetComponent<RectTransform>();
        zrt.anchorMin = new Vector2(0.5f, 0.5f);
        zrt.anchorMax = new Vector2(0.5f, 0.5f);
        zrt.sizeDelta = new Vector2(150f, 150f);

        _mapPlayerDot = MakeDot(go.transform, new Color(1f, 0.65f, 0f), 10f);
        for (int i = 0; i < 23; i++)
            _mapDots.Add(MakeDot(go.transform, new Color(1f, 0.3f, 0.3f), 6f));
    }

    private Image MakeDot(Transform parent, Color c, float size)
    {
        var go = new GameObject("Dot");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = c;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        return img;
    }

    // Sprite da ilha para o fundo do minimapa: grama com manchas e
    // borda de areia (o painel 150x150 cobre exatamente a ilha 400x400).
    private Sprite IslandSprite()
    {
        int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
        Color grass = new Color(0.35f, 0.65f, 0.3f);
        Color grassDark = new Color(0.28f, 0.55f, 0.26f);
        Color sand = new Color(0.85f, 0.78f, 0.55f);
        var rng = new System.Random(1234);
        for (int x = 0; x < s; x++)
        {
            for (int y = 0; y < s; y++)
            {
                int edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                Color c = edge < 4 ? sand : (rng.Next(100) < 12 ? grassDark : grass);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f));
    }

    // Sprite de anel branco (borda de círculo) gerado por código.
    private Sprite RingSprite()
    {
        int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int x = 0; x < s; x++)
            for (int y = 0; y < s; y++)
            {
                float dx = (x - s / 2f) / (s / 2f);
                float dy = (y - s / 2f) / (s / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, (d > 0.92f && d <= 1f) ? Color.white : clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f));
    }

    private void BuildTouchControls()
    {
        // Joystick (canto inferior esquerdo).
        var stickGo = new GameObject("Joystick");
        stickGo.transform.SetParent(_hudPanel.transform, false);
        var stickImg = stickGo.AddComponent<Image>();
        stickImg.color = new Color(1f, 1f, 1f, 0.15f);
        var srt = stickGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(0f, 0f);
        srt.anchoredPosition = new Vector2(110f, 110f);
        srt.sizeDelta = new Vector2(180f, 180f);
        _stick = stickGo.AddComponent<Joystick>();

        // Área de olhar (lado direito da tela).
        var lookGo = new GameObject("LookArea");
        lookGo.transform.SetParent(_hudPanel.transform, false);
        var lookImg = lookGo.AddComponent<Image>();
        lookImg.color = new Color(0f, 0f, 0f, 0f);
        var lrt = lookGo.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0.5f, 0f);
        lrt.anchorMax = new Vector2(1f, 1f);
        lrt.anchoredPosition = new Vector2(-160f, 0f);
        lrt.sizeDelta = new Vector2(0f, 0f);
        _lookArea = lookGo.AddComponent<TouchLookArea>();

        // Botões à direita.
        var fireBtn = MakeButton(_hudPanel, "FireBtn", "ATIRAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-110f, 110f),
            new Vector2(120f, 120f), new Color(0.9f, 0.2f, 0.15f, 0.85f));
        var fireHold = fireBtn.gameObject.AddComponent<HoldButton>();
        fireHold.OnDown = () =>
        {
            if (_playerCtrl == null) return;
            _playerCtrl.TouchFire = true;
            _playerCtrl.TouchFireHeld = true;
        };
        fireHold.OnUp = () => { if (_playerCtrl != null) _playerCtrl.TouchFireHeld = false; };

        var jumpBtn = MakeButton(_hudPanel, "JumpBtn", "PULAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 90f),
            new Vector2(90f, 90f), new Color(0.2f, 0.6f, 0.9f, 0.85f));
        var jumpHold = jumpBtn.gameObject.AddComponent<HoldButton>();
        jumpHold.OnDown = () => { if (_playerCtrl != null) _playerCtrl.TouchJump = true; };

        var crouchBtn = MakeButton(_hudPanel, "CrouchBtn", "AGACHAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-110f, 250f),
            new Vector2(120f, 60f), new Color(0.5f, 0.5f, 0.5f, 0.85f), 20);
        crouchBtn.onClick.AddListener(() =>
        {
            if (_player != null) _player.SetCrouch(!_player.Crouching);
        });

        var reloadBtn = MakeButton(_hudPanel, "ReloadBtn", "RECARREGAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 200f),
            new Vector2(150f, 60f), new Color(0.5f, 0.5f, 0.5f, 0.85f), 20);
        reloadBtn.onClick.AddListener(() =>
        {
            if (_player != null) _player.Shooting.StartReload();
        });

        var healBtn = MakeButton(_hudPanel, "HealBtn", "CURAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-110f, 330f),
            new Vector2(90f, 60f), new Color(0.2f, 0.8f, 0.3f, 0.85f));
        healBtn.onClick.AddListener(() =>
        {
            if (_playerCtrl != null) _playerCtrl.TryHeal();
        });

        // Mira (ADS) no toque: segurar aproxima a câmera e reduz o espalhamento.
        var adsBtn = MakeButton(_hudPanel, "ADSBtn", "MIRA",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 300f),
            new Vector2(90f, 60f), new Color(0.9f, 0.65f, 0.1f, 0.85f));
        var adsHold = adsBtn.gameObject.AddComponent<HoldButton>();
        adsHold.OnDown = () => { if (_playerCtrl != null) _playerCtrl.TouchADS = true; };
        adsHold.OnUp = () => { if (_playerCtrl != null) _playerCtrl.TouchADS = false; };
    }

    private void BuildDrop()
    {
        _dropPanel = Panel("Drop", new Color(0f, 0f, 0f, 0f));
        MakeText(_dropPanel, "DropHint", "Toque em SALTAR para cair na ilha",
            24, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-100f, 100f), 900f, TextAnchor.MiddleCenter);
        var btn = MakeButton(_dropPanel, "JumpBtn", "SALTAR",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(260f, 80f), new Color(0.9f, 0.45f, 0f));
        btn.onClick.AddListener(() =>
        {
            if (_player != null) _player.JumpFromPlane();
        });
    }

    private void BuildEnd()
    {
        _endPanel = Panel("End", new Color(0.04f, 0.04f, 0.08f, 0.95f));
        _endText = MakeText(_endPanel, "EndText", "", 40, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-100f, 80f),
            900f, TextAnchor.MiddleCenter);
        var btn = MakeButton(_endPanel, "AgainBtn", "JOGAR NOVAMENTE",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -80f), new Vector2(320f, 70f), new Color(0.9f, 0.45f, 0f));
        btn.onClick.AddListener(() =>
            SceneManager.LoadScene(SceneManager.GetActiveScene().name));
    }

    // ---------- Estados ----------

    // Botão JOGAR do lobby (público para o AutoTest).
    public void ClickStart()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Click();
        _game.StartMatch();
        _dropPanel.SetActive(true);
        _lobbyPanel.SetActive(false);
    }

    private void OnStartClicked()
    {
        ClickStart();
    }

    public void ShowLobby()
    {
        _lobbyPanel.SetActive(true);
        _hudPanel.SetActive(false);
        _dropPanel.SetActive(false);
        _endPanel.SetActive(false);
        int best = PlayerPrefs.GetInt("UZ_Best", 99);
        int wins = PlayerPrefs.GetInt("UZ_Wins", 0);
        _lobbyBestText.text = best >= 99
            ? "Primeira partida — boa sorte!"
            : "Melhor colocação: #" + best + "  |  Vitórias: " + wins;
    }

    public void ShowGameHUD()
    {
        _hudPanel.SetActive(true);
    }

    public void ShowEnd(bool won, int placement, int kills, float time)
    {
        _hudPanel.SetActive(false);
        _dropPanel.SetActive(false);
        _endPanel.SetActive(true);
        int m = (int)time / 60;
        int s = (int)time % 60;
        _endText.text = won
            ? "#1 — ÚLTIMA ZONA!\nVocê venceu!"
            : "#" + placement + " de 24\nEliminado.";
        _endText.text += "\nKills: " + kills + "   Tempo: " + m + ":" + s.ToString("D2");
    }

    // ---------- Atualização por frame ----------

    private void Update()
    {
        if (_game == null) return;
        if (_player != null && _playerCtrl != null)
        {
            // Entrada do joystick -> PlayerController.
            _playerCtrl.TouchMove = _stick != null ? _stick.Value : Vector2.zero;
            if (_lookArea != null && _lookArea.Delta.sqrMagnitude > 0.01f)
            {
                _playerCtrl.TouchLookDelta = _lookArea.Delta;
                _lookArea.Delta = Vector2.zero;
            }
        }
        if (!_hudPanel.activeSelf) return;
        if (_player == null) return;

        // Vida.
        _hpText.text = _player.Health.HP + " HP" +
            (_player.Health.HasVest ? " + Colete " + _player.Health.VestDurability : "") +
            (_player.Health.Medkits > 0 ? " | Kit x" + _player.Health.Medkits : "") +
            (_player.Health.Bandages > 0 ? " | Band x" + _player.Health.Bandages : "");
        if (_hpBar != null)
        {
            float frac = (float)_player.Health.HP / _player.Health.MaxHP;
            var rt = _hpBar.GetComponent<RectTransform>();
            rt.anchorMax = new Vector2(frac, 1f);
        }
        // Munição.
        if (_player.Shooting.HasWeapon)
        {
            _ammoText.text = _player.Shooting.Weapon.Name + "\n" +
                _player.Shooting.AmmoInMag + " / " + _player.Shooting.ReserveAmmo +
                (_player.Shooting.IsReloading ? "  RECARREGANDO..." : "");
        }
        else
        {
            _ammoText.text = "Sem arma\nprocure loot!";
        }
        _aliveText.text = "Vivos: " + _game.AliveCount;
        if (_game.Zone != null)
        {
            string z = _game.Zone.IsShrinking
                ? "Zona encolhendo!"
                : "Zona em " + Mathf.CeilToInt(_game.Zone.TimeToNext) + "s";
            _zoneText.text = z;
        }
        // Kill feed.
        string feed = "";
        foreach (string line in _game.KillFeed) feed += line + "\n";
        _killFeedText.text = feed;

        // Esconde o painel de salto depois que o jogador salta ou pousa.
        if (_dropPanel.activeSelf && _player.State != Fighter.DropState.InPlane)
            _dropPanel.SetActive(false);

        // Minimapa (4x por segundo).
        _mapTimer += Time.deltaTime;
        if (_mapTimer >= 0.25f)
        {
            _mapTimer = 0f;
            UpdateMinimap();
        }
    }

    private Vector2 MapPos(Vector3 world)
    {
        // Ilha 400x400 -> painel 150x150.
        return new Vector2(world.x / 400f * 150f, world.z / 400f * 150f);
    }

    private void UpdateMinimap()
    {
        if (_mapPanel == null || _player == null) return;
        _mapPlayerDot.GetComponent<RectTransform>().anchoredPosition = MapPos(_player.transform.position);
        int i = 0;
        foreach (Fighter f in _game.Fighters)
        {
            if (f == _player || !f.IsAlive || i >= _mapDots.Count) continue;
            _mapDots[i].GetComponent<RectTransform>().anchoredPosition = MapPos(f.transform.position);
            _mapDots[i].gameObject.SetActive(true);
            i++;
        }
        for (; i < _mapDots.Count; i++) _mapDots[i].gameObject.SetActive(false);
        if (_game.Zone != null)
        {
            var zrt = _mapZone.GetComponent<RectTransform>();
            zrt.anchoredPosition = MapPos(_game.Zone.Center);
            float size = _game.Zone.Radius / 400f * 150f * 2f;
            zrt.sizeDelta = new Vector2(size, size);
        }
    }

    // ---------- Controles de toque ----------

    // Joystick virtual: arrastar dentro do círculo move o jogador.
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        private RectTransform _rt;

        private void Awake() { _rt = GetComponent<RectTransform>(); }

        public void OnPointerDown(PointerEventData e) { OnDrag(e); }

        public void OnDrag(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rt, e.position, e.pressEventCamera, out local)) return;
            Vector2 v = local / (_rt.sizeDelta.x * 0.5f);
            if (v.sqrMagnitude > 1f) v.Normalize();
            Value = v;
        }

        public void OnPointerUp(PointerEventData e) { Value = Vector2.zero; }
    }

    // Área de olhar: arrastar gira a câmera.
    public class TouchLookArea : MonoBehaviour, IDragHandler
    {
        public Vector2 Delta { get; set; }
        public void OnDrag(PointerEventData e) { Delta += e.delta; }
    }

    // Botão que dispara eventos ao pressionar/soltar (ex.: ATIRAR segurado).
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action OnDown;
        public System.Action OnUp;
        public void OnPointerDown(PointerEventData e) { if (OnDown != null) OnDown(); }
        public void OnPointerUp(PointerEventData e) { if (OnUp != null) OnUp(); }
    }
}
