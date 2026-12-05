using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// Teste automatizado end-to-end (rodar o player com -autotest):
// lobby -> jogar -> queda -> movimento/tiro -> zona -> HUD -> vitória
// -> recarrega a cena -> derrota. Salva screenshots em Tests/screenshots/.
// Ativado só com o argumento -autotest; sem ele, o componente se desliga.
public class AutoTest : MonoBehaviour
{
    private static int _pass = 1; // 1 = caminho da vitória, 2 = derrota
    private string _shotDir;
    private GameManager _game;
    private UIManager _ui;
    private Fighter _player;
    private PlayerController _ctrl;
    private SafeZone _zone;

    private void Awake()
    {
        bool auto = false;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-autotest") auto = true;
            if (args[i] == "-shotdir" && i + 1 < args.Length)
                _shotDir = args[i + 1];
        }
        if (!auto)
        {
            enabled = false;
            Destroy(this);
            return;
        }
        if (string.IsNullOrEmpty(_shotDir))
            _shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Tests/screenshots");
        Directory.CreateDirectory(_shotDir);
        Debug.Log("[AutoTest] ativo, passo " + _pass + ", screenshots em " + _shotDir);
    }

    private void Start()
    {
        StartCoroutine(Run());
    }

    private IEnumerator Shot(string name)
    {
        // Espera o fim do frame para a captura pegar o frame renderizado.
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(_shotDir, name);
        ScreenCapture.CaptureScreenshot(path);
        // A captura é assíncrona: espera alguns frames para gravar.
        yield return new WaitForSecondsRealtime(0.8f);
        Debug.Log("[AutoTest] screenshot: " + path +
            (File.Exists(path) ? " OK (" + new FileInfo(path).Length + " bytes)" : " FALHOU"));
    }

    private IEnumerator Run()
    {
        // Espera o bootstrap montar tudo.
        yield return new WaitForSecondsRealtime(1f);
        _game = FindObjectOfType<GameManager>();
        _ui = FindObjectOfType<UIManager>();
        _zone = FindObjectOfType<SafeZone>();
        if (_game == null || _ui == null)
        {
            Debug.LogError("[AutoTest] FAIL: GameManager/UIManager não encontrados.");
            Application.Quit();
            yield break;
        }
        // Prova de shader: o shader usado pelos materiais existe no player?
        Shader s = MeshFactory.StandardShader();
        Debug.Log("[AutoTest] shader de materiais no player: " +
            (s != null ? s.name : "NULL — TELA ROSA!"));

        // VERIFICAÇÃO DURA DE INPUT (bug do iPhone): sem EventSystem nenhum
        // toque/botão funciona no aparelho — e chamar ClickStart() direto
        // nunca pegaria isso. Se não houver EventSystem, FAIL e aborta.
        if (EventSystem.current == null)
        {
            Debug.LogError("[AutoTest] FAIL: EventSystem.current == null — " +
                "nenhum toque funciona no iPhone!");
            Application.Quit();
            yield break;
        }
        Debug.Log("[AutoTest] EventSystem OK: " +
            EventSystem.current.GetType().Name + " (input module: " +
            (EventSystem.current.currentInputModule != null
                ? EventSystem.current.currentInputModule.GetType().Name
                : "NULL") + ")");

        if (_pass == 1)
        {
            // Estado da animação no lobby (diagnóstico do T-pose).
            if (_game.Player != null && _game.Player.Rig != null)
                Debug.Log("[AutoTest] anim lobby: " + _game.Player.Rig.DebugAnimState());
            yield return RunWinPath();
        }
        else
        {
            yield return RunLosePath();
        }
    }

    private IEnumerator WaitState(GameManager.MatchState want, float timeout)
    {
        float t = 0f;
        while (_game.State != want && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Debug.Log("[AutoTest] estado=" + _game.State + " (esperado " + want + ")");
    }

    private IEnumerator LandPlayer()
    {
        _player = _game.Player;
        _ctrl = _player.GetComponent<PlayerController>();
        _player.DebugTeleportToGround(new Vector3(0f, 0f, 20f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return WaitState(GameManager.MatchState.Playing, 5f);
    }

    // Simula um clique REAL no botão INICIAR PARTIDA pelo mesmo caminho
    // que um toque no iPhone percorre: PointerEventData -> RaycastAll do
    // EventSystem (GraphicRaycaster) -> ExecuteEvents.pointerClickHandler
    // no botão. Chamar _ui.ClickStart() direto NÃO prova que a UI recebe
    // input — foi assim que o bug "nenhum toque funciona" passou no teste.
    private IEnumerator ClickStartReal()
    {
        Button btn = null;
        foreach (Button b in FindObjectsOfType<Button>())
        {
            Text t = b.GetComponentInChildren<Text>();
            if (t != null && t.text == "INICIAR PARTIDA") { btn = b; break; }
        }
        if (btn == null)
        {
            Debug.LogError("[AutoTest] FAIL: botão INICIAR PARTIDA não encontrado.");
            Application.Quit();
            yield break;
        }
        // 1) Raycast do EventSystem no centro do botão.
        var eventData = new PointerEventData(EventSystem.current);
        eventData.position = RectTransformUtility.WorldToScreenPoint(null,
            btn.GetComponent<RectTransform>().position);
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        bool hit = false;
        foreach (RaycastResult r in results)
            if (r.gameObject == btn.gameObject) { hit = true; break; }
        Debug.Log("[AutoTest] clique real: raycast no botão INICIAR PARTIDA = " +
            (hit ? "HIT (" + results.Count + " hits)" : "MISS"));
        if (!hit)
        {
            Debug.LogError("[AutoTest] FAIL: EventSystem não atingiu o botão " +
                "INICIAR PARTIDA (GraphicRaycaster/EventSystem quebrado).");
            Application.Quit();
            yield break;
        }
        // 2) Dispara o clique de verdade (Button.OnPointerClick -> onClick).
        ExecuteEvents.Execute(btn.gameObject, eventData,
            ExecuteEvents.pointerClickHandler);
        yield return null;
        yield return new WaitForSecondsRealtime(0.5f);
        Debug.Log("[AutoTest] após clique real: estado=" + _game.State +
            " (esperado Dropping)");
        if (_game.State != GameManager.MatchState.Dropping)
        {
            Debug.LogError("[AutoTest] FAIL: clique real no INICIAR PARTIDA " +
                "não iniciou a partida.");
            Application.Quit();
            yield break;
        }
        Debug.Log("[AutoTest] clique real OK: partida iniciada pelo EventSystem.");
    }

    private IEnumerator RunWinPath()
    {
        // 01 — lobby.
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("01-lobby.png");

        // 02 — aperta JOGAR (clique REAL via EventSystem), salta do avião
        // e cai de paraquedas.
        // Antes a captura era feita com o jogador ainda DENTRO do avião
        // (salto automático só aos 5 s) e a câmera parada no lobby — não
        // se via personagem nem paraquedas. Agora salta na hora.
        yield return ClickStartReal();
        if (_game.State != GameManager.MatchState.Dropping) yield break;
        yield return new WaitForSecondsRealtime(0.5f);
        _player = _game.Player;
        _player.JumpFromPlane();
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("02-queda.png");

        // Pouso forçado + arma.
        yield return LandPlayer();
        // Diagnóstico: o tempo do clip avança? (4 leituras, 0,5 s cada)
        for (int i = 0; i < 4; i++)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (_player.Rig != null)
                Debug.Log("[AutoTest] anim t+" + ((i + 1) * 0.5f) + "s: " +
                    _player.Rig.DebugAnimState());
        }
        _player.Shooting.Equip(WeaponDef.Rifle, 120);

        // 03 — movimento + tiro: anda, pula, agacha, mira num bot e atira.
        Fighter bot = NearestBot(60f);
        if (bot != null)
        {
            bot.DebugTeleportToGround(_player.transform.position +
                _player.transform.forward * 15f);
            _ctrl.DebugAimAt(bot.transform.position + Vector3.up * 1.2f);
        }
        _ctrl.DebugMove(new Vector2(0f, 1f));
        yield return new WaitForSecondsRealtime(1f);
        _ctrl.DebugJump();
        yield return new WaitForSecondsRealtime(0.4f);
        _player.SetCrouch(true);
        _ctrl.DebugFire(true);
        yield return new WaitForSecondsRealtime(0.8f);
        _ctrl.DebugFire(false);
        _player.SetCrouch(false);
        _ctrl.DebugMove(Vector2.zero);
        yield return new WaitForSecondsRealtime(0.3f);
        // Estado da animação em combate (diagnóstico do T-pose).
        if (_player.Rig != null)
            Debug.Log("[AutoTest] anim combate: " + _player.Rig.DebugAnimState());
        yield return Shot("03-combate.png");

        // Kill feed de exemplo (bot A elimina bot B) para o HUD.
        // Dois bots DISTINTOS: NearestBot duas vezes devolvia o mesmo.
        Fighter b1 = null, b2 = null;
        foreach (Fighter f in _game.Fighters)
        {
            if (f == _player || !f.IsAlive) continue;
            if (b1 == null) b1 = f;
            else if (b2 == null && f != b1) { b2 = f; break; }
        }
        if (b1 != null && b2 != null)
            _game.RegisterKill(b1, b2);

        // 04 — zona encolhendo (força fase 2, perto do jogador).
        _zone.DebugSetPhase(2);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("04-zona.png");

        // 07 — HUD/minimapa/kill feed.
        yield return Shot("07-hud.png");

        // 05 — vitória: jogador elimina todos os bots vivos.
        foreach (Fighter f in new System.Collections.Generic.List<Fighter>(_game.Fighters))
        {
            if (f != _player && f.IsAlive)
                _game.RegisterKill(_player, f);
        }
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("05-vitoria.png");
        Debug.Log("[AutoTest] fim do passo 1 (vitória). Recarregando cena para o passo 2.");
        _pass = 2;
        yield return new WaitForSecondsRealtime(0.5f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator RunLosePath()
    {
        // Sem screenshot de lobby de novo: vai direto à derrota.
        yield return ClickStartReal();
        if (_game.State != GameManager.MatchState.Dropping) yield break;
        yield return new WaitForSecondsRealtime(1f);
        yield return LandPlayer();
        // 06 — derrota: um bot elimina o jogador.
        // Sem dano prévio: o RegisterKill é o único ponto de morte
        // (antes o TakeDamage antes do registro fazia o kill retornar
        // cedo e a tela de derrota nunca aparecia).
        Fighter killer = NearestBot(80f);
        if (killer == null) killer = _game.Fighters[1];
        _game.RegisterKill(killer, _player);
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("06-derrota.png");
        Debug.Log("[AutoTest] DONE — todos os testes executados.");
        yield return new WaitForSecondsRealtime(0.5f);
        Application.Quit();
    }

    private Fighter NearestBot(float maxDist)
    {
        Fighter best = null;
        float bestD = maxDist * maxDist;
        foreach (Fighter f in _game.Fighters)
        {
            if (f == _player || !f.IsAlive) continue;
            float d = (f.transform.position - _player.transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = f; }
        }
        return best;
    }
}
