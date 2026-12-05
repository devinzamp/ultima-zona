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
        int size, Color c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = size;
        t.color = c;
        t.alignment = TextAnchor.MiddleLeft;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400f, size + 10f);
        return t;
    }

    private Button MakeButton(GameObject parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size,
        Color bg)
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
        txt.fontSize = 22;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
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
        _lobbyPanel = Panel("Lobby", new Color(0.04f, 0.08f, 0.05f, 0.95f));
        MakeText(_lobbyPanel, "Title", "ÚLTIMA ZONA", 64,
            new Color(1f, 0.65f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200f, 120f));
        MakeText(_lobbyPanel, "Sub", "24 combatentes. 1 sobrevivente. Zona que não perdoa.",
            22, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200f, 60f));
        _lobbyBestText = MakeText(_lobbyPanel, "Best", "", 20,
            new Color(0.8f, 0.9f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200f, 20f));
        var btn = MakeButton(_lobbyPanel, "StartBtn", "INICIAR PARTIDA",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -60f), new Vector2(320f, 70f), new Color(0.9f, 0.45f, 0f));
        btn.onClick.AddListener(OnStartClicked);
        MakeText(_lobbyPanel, "Hint",
            "WASD mover | Mouse mirar | Clique atirar | Espaço pular | C agachar | R recarregar | H curar",
            16, new Color(0.7f, 0.7f, 0.7f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-200f, -140f));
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
        _ammoText = MakeText(_hudPanel, "Ammo", "-- / --", 26, Color.white,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-160f, 130f));

        BuildMinimap();
        BuildTouchControls();
    }

    private void BuildMinimap()
    {
        var go = new GameObject("Minimap");
        go.transform.SetParent(_hudPanel.transform, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.05f, 0.15f, 0.08f, 0.7f);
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
            new Vector2(90f, 60f), new Color(0.5f, 0.5f, 0.5f, 0.85f));
        crouchBtn.onClick.AddListener(() =>
        {
            if (_player != null) _player.SetCrouch(!_player.Crouching);
        });

        var reloadBtn = MakeButton(_hudPanel, "ReloadBtn", "RECARREGAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-240f, 200f),
            new Vector2(110f, 60f), new Color(0.5f, 0.5f, 0.5f, 0.85f));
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
    }

    private void BuildDrop()
    {
        _dropPanel = Panel("Drop", new Color(0f, 0f, 0f, 0f));
        MakeText(_dropPanel, "DropHint", "Toque em SALTAR para cair na ilha",
            24, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200f, 100f));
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
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, 80f));
        var btn = MakeButton(_endPanel, "AgainBtn", "JOGAR NOVAMENTE",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -80f), new Vector2(320f, 70f), new Color(0.9f, 0.45f, 0f));
        btn.onClick.AddListener(() =>
            SceneManager.LoadScene(SceneManager.GetActiveScene().name));
    }

    // ---------- Estados ----------

    private void OnStartClicked()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Click();
        _game.StartMatch();
        _dropPanel.SetActive(true);
        _lobbyPanel.SetActive(false);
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

        // Esconde o painel de salto depois que o jogador pousa.
        if (_dropPanel.activeSelf && _player.State == Fighter.DropState.Playing)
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
