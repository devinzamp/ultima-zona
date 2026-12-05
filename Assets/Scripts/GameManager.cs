using UnityEngine;
using System.Collections.Generic;

// Fluxo da partida: lobby -> queda -> combate -> vitória/derrota.
// Centraliza fighters, pontos de loot, kill feed e dano da zona.
public class GameManager : MonoBehaviour
{
    public enum MatchState { Lobby, Dropping, Playing, Won, Lost }
    public MatchState State { get; private set; }

    public List<Fighter> Fighters = new List<Fighter>();
    public List<Vector3> LootPoints = new List<Vector3>();
    public SafeZone Zone { get; private set; }
    public Fighter Player { get; private set; }
    public int PlayerKills { get; private set; }
    public float MatchTime { get; private set; }

    private UIManager _ui;
    private float _zoneDamageTimer;
    private List<string> _killFeed = new List<string>();
    private List<Vector3> _airdropMarks = new List<Vector3>();

    public List<string> KillFeed { get { return _killFeed; } }
    public List<Vector3> AirdropMarks { get { return _airdropMarks; } }

    public int AliveCount
    {
        get
        {
            int n = 0;
            foreach (Fighter f in Fighters) if (f.IsAlive) n++;
            return n;
        }
    }

    public void Setup(SafeZone zone, LootSpawner loot, UIManager ui)
    {
        Zone = zone;
        _ui = ui;
        State = MatchState.Lobby;
    }

    public void RegisterFighter(Fighter f)
    {
        Fighters.Add(f);
        if (f.IsHuman) Player = f;
    }

    public void RegisterAirdrop(Vector3 pos) { _airdropMarks.Add(pos); }

    public void StartMatch()
    {
        State = MatchState.Dropping;
        MatchTime = 0f;
        PlayerKills = 0;
        _ui.ShowGameHUD();
    }

    // Chamado quando um fighter morre por tiro.
    public void RegisterKill(Fighter killer, Fighter victim)
    {
        if (State != MatchState.Playing && State != MatchState.Dropping) return;
        if (victim == null) return;
        if (!victim.IsAlive)
        {
            // A vítima já estava morta (ex.: dano aplicado antes do
            // registro): ainda assim encerra a partida se for o jogador,
            // senão a tela de derrota nunca aparece.
            if (victim.IsHuman) EndMatch(false);
            return;
        }
        // CAUSA RAIZ DA VITÓRIA QUE NÃO APARECIA: Die() só tocava a
        // animação e desligava componentes — nunca zerava o HP. IsAlive
        // (= HP > 0) ficava true, AliveCount travava em 24 e o CheckWin
        // nunca disparava. Agora a morte é real antes de animar.
        victim.Health.Kill();
        victim.Die();
        string msg = killer.FighterName + " eliminou " + victim.FighterName;
        _killFeed.Insert(0, msg);
        if (_killFeed.Count > 4) _killFeed.RemoveAt(_killFeed.Count - 1);
        if (killer != null && killer.IsHuman) PlayerKills++;
        if (victim.IsHuman)
        {
            EndMatch(false);
        }
        else
        {
            CheckWin();
        }
    }

    private void CheckWin()
    {
        if (State != MatchState.Playing) return;
        if (AliveCount == 1 && Player != null && Player.IsAlive)
        {
            EndMatch(true);
        }
    }

    private void EndMatch(bool won)
    {
        State = won ? MatchState.Won : MatchState.Lost;
        int placement = won ? 1 : AliveCount;
        if (won && AudioManager.Instance != null) AudioManager.Instance.Win();
        if (!won && AudioManager.Instance != null) AudioManager.Instance.Lose();
        // Progressão local.
        int best = PlayerPrefs.GetInt("UZ_Best", 99);
        if (placement < best) PlayerPrefs.SetInt("UZ_Best", placement);
        if (won) PlayerPrefs.SetInt("UZ_Wins", PlayerPrefs.GetInt("UZ_Wins", 0) + 1);
        PlayerPrefs.Save();
        _ui.ShowEnd(won, placement, PlayerKills, MatchTime);
    }

    private void Update()
    {
        if (State == MatchState.Playing || State == MatchState.Dropping)
        {
            MatchTime += Time.deltaTime;
        }
        if (State != MatchState.Playing)
        {
            // Transição queda -> jogo: quando o jogador pousa.
            if (State == MatchState.Dropping && Player != null
                && Player.State == Fighter.DropState.Playing)
            {
                State = MatchState.Playing;
                // O último bot pode ter morrido durante a queda: revalida.
                CheckWin();
            }
            return;
        }
        _zoneDamageTimer += Time.deltaTime;
        if (_zoneDamageTimer >= 1f)
        {
            _zoneDamageTimer = 0f;
            foreach (Fighter f in Fighters)
            {
                if (!f.IsAlive || f.State != Fighter.DropState.Playing) continue;
                if (!Zone.IsInside(f.transform.position))
                {
                    bool died = f.Health.TakeDamage((int)Zone.CurrentDps);
                    if (f.IsHuman && AudioManager.Instance != null)
                        AudioManager.Instance.Hurt();
                    if (died)
                    {
                        f.Die();
                        string msg = f.FighterName + " caiu para a zona";
                        _killFeed.Insert(0, msg);
                        if (_killFeed.Count > 4) _killFeed.RemoveAt(_killFeed.Count - 1);
                        if (f.IsHuman) EndMatch(false);
                        else CheckWin();
                    }
                }
            }
        }

    }
}
