using UnityEngine;

// IA dos bots: lootar, engajar, fugir da zona, curar-se.
// Sem pathfinding: movimento direto com desvio simples de obstáculos.
[RequireComponent(typeof(Fighter))]
public class BotAI : MonoBehaviour
{
    private Fighter _fighter;
    private GameManager _game;
    private SafeZone _zone;

    private enum Mode { Loot, Engage, FleeZone, Heal }
    private Mode _mode = Mode.Loot;

    private Vector3 _targetPos;
    private float _repathTimer;
    private float _thinkTimer;
    private float _shootTimer;
    private float _skill; // 0,4 (ruim) .. 0,85 (bom): precisão e reação
    private System.Random _rng;

    private void Awake()
    {
        _fighter = GetComponent<Fighter>();
    }

    public void Setup(GameManager game, SafeZone zone, int seed)
    {
        _game = game;
        _zone = zone;
        _rng = new System.Random(seed);
        _skill = 0.4f + (float)_rng.NextDouble() * 0.45f;
        PickLootTarget();
    }

    private void Update()
    {
        if (_game == null) return;
        // Bots caem durante Dropping; jogador só joga após pousar.
        if (_game.State != GameManager.MatchState.Playing
            && _game.State != GameManager.MatchState.Dropping) return;
        if (!_fighter.IsAlive) return;
        if (_fighter.State == Fighter.DropState.Falling)
        {
            // Bots guiam o paraquedas para perto do alvo de loot.
            Vector3 to = _targetPos - transform.position;
            to.y = 0f;
            _fighter.FallTick(to.sqrMagnitude > 4f ? to.normalized : Vector3.zero);
            return;
        }
        if (_fighter.State != Fighter.DropState.Playing) return;

        _thinkTimer -= Time.deltaTime;
        _repathTimer -= Time.deltaTime;

        // --- Decisão de modo ---
        Fighter enemy = NearestEnemy(35f);
        bool outsideZone = !_zone.IsInside(transform.position);
        if (_fighter.Health.HP < 40 && (_fighter.Health.Medkits > 0 || _fighter.Health.Bandages > 0)
            && enemy == null)
        {
            _mode = Mode.Heal;
        }
        else if (outsideZone)
        {
            _mode = Mode.FleeZone;
        }
        else if (enemy != null && _fighter.Shooting.HasWeapon)
        {
            _mode = Mode.Engage;
        }
        else
        {
            _mode = Mode.Loot;
        }

        switch (_mode)
        {
            case Mode.Heal:
                if (_fighter.Health.StartHeal() && AudioManager.Instance != null)
                    AudioManager.Instance.Heal();
                _fighter.Move(Vector3.zero, false, false);
                break;
            case Mode.FleeZone:
                MoveToward(_zone.Center, true);
                break;
            case Mode.Engage:
                Engage(enemy);
                break;
            case Mode.Loot:
            default:
                if (_repathTimer <= 0f || Reached(_targetPos, 2f))
                {
                    PickLootTarget();
                    _repathTimer = 6f;
                }
                MoveToward(_targetPos, false);
                break;
        }
    }

    private void Engage(Fighter enemy)
    {
        Vector3 to = enemy.transform.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        // Mantém distância ideal de 12–20 m: aproxima se longe, recua se perto.
        Vector3 wish = Vector3.zero;
        if (dist > 20f) wish = to.normalized;
        else if (dist < 10f) wish = -to.normalized;
        else wish = Vector3.Cross(to.normalized, Vector3.up) * 0.5f; // strafe
        _fighter.Move(wish, false, false);
        // Mira no peito do inimigo com erro proporcional à skill.
        _shootTimer -= Time.deltaTime;
        if (_shootTimer <= 0f)
        {
            _shootTimer = Mathf.Lerp(0.9f, 0.35f, _skill);
            Vector3 origin = _fighter.EyePosition;
            Vector3 target = enemy.transform.position + Vector3.up * 1.2f;
            Vector3 dir = (target - origin).normalized;
            float spread = Mathf.Lerp(6f, 1.5f, _skill);
            _fighter.Shooting.Fire(origin, dir, spread);
        }
    }

    private void MoveToward(Vector3 dest, bool run)
    {
        Vector3 to = dest - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 1f)
        {
            _fighter.Move(Vector3.zero, false, false);
            return;
        }
        Vector3 dir = to.normalized;
        // Desvio simples: se há obstáculo à frente, anda na diagonal.
        RaycastHit hit;
        int mask = LayerMask.GetMask("Obstacle");
        if (Physics.Raycast(transform.position + Vector3.up * 1f, dir, out hit, 2.5f, mask))
        {
            dir = Quaternion.Euler(0f, 45f, 0f) * dir;
        }
        _fighter.Move(dir, run, false);
    }

    private bool Reached(Vector3 p, float r)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        return d.sqrMagnitude < r * r;
    }

    private void PickLootTarget()
    {
        if (_game.LootPoints.Count == 0)
        {
            _targetPos = new Vector3(Random.Range(-150f, 150f), 0f, Random.Range(-150f, 150f));
            return;
        }
        _targetPos = _game.LootPoints[_rng.Next(_game.LootPoints.Count)];
    }

    private Fighter NearestEnemy(float maxDist)
    {
        Fighter best = null;
        float bestD = maxDist * maxDist;
        foreach (Fighter f in _game.Fighters)
        {
            if (f == _fighter || !f.IsAlive) continue;
            if (f.State != Fighter.DropState.Playing) continue;
            Vector3 d = f.transform.position - transform.position;
            float sq = d.sqrMagnitude;
            if (sq < bestD)
            {
                // Linha de visão: sem obstáculo entre os dois.
                int mask = LayerMask.GetMask("Obstacle");
                if (!Physics.Raycast(transform.position + Vector3.up * 1.5f,
                    d.normalized, Mathf.Sqrt(sq), mask))
                {
                    bestD = sq;
                    best = f;
                }
            }
        }
        return best;
    }
}
