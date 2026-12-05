using UnityEngine;

// Tiro hitscan de um combatente: cadência, pente, recarga, spread e dano.
// Usado pelo jogador (via PlayerController) e pelos bots (via BotAI).
[RequireComponent(typeof(HealthSystem))]
public class Shooting : MonoBehaviour
{
    public WeaponDef Weapon { get; private set; }
    public int AmmoInMag { get; private set; }
    public int ReserveAmmo { get; private set; }
    public bool IsReloading { get; private set; }
    public Transform GunTip;

    private float _cooldown;
    private float _reloadTimer;
    private GameManager _game;

    public bool HasWeapon { get { return Weapon != null; } }

    public void Setup(GameManager game)
    {
        _game = game;
    }

    public void Equip(WeaponDef w, int reserveAmmo)
    {
        Weapon = w;
        AmmoInMag = w.MagSize;
        ReserveAmmo = reserveAmmo;
        IsReloading = false;
    }

    public void AddAmmo(int amount) { ReserveAmmo += amount; }

    public void Tick(float dt)
    {
        if (_cooldown > 0f) _cooldown -= dt;
        if (IsReloading)
        {
            _reloadTimer -= dt;
            if (_reloadTimer <= 0f)
            {
                IsReloading = false;
                int need = Weapon.MagSize - AmmoInMag;
                int take = Mathf.Min(need, ReserveAmmo);
                AmmoInMag += take;
                ReserveAmmo -= take;
            }
        }
    }

    public void StartReload()
    {
        if (Weapon == null || IsReloading) return;
        if (AmmoInMag >= Weapon.MagSize || ReserveAmmo <= 0) return;
        IsReloading = true;
        _reloadTimer = Weapon.ReloadTime;
        if (AudioManager.Instance != null) AudioManager.Instance.Reload();
    }

    // Atira a partir de origin na direção dir. spread em graus.
    // Retorna o Fighter atingido (ou null).
    public Fighter Fire(Vector3 origin, Vector3 dir, float spreadDeg)
    {
        if (Weapon == null || IsReloading || _cooldown > 0f) return null;
        if (AmmoInMag <= 0)
        {
            StartReload();
            return null;
        }
        _cooldown = Weapon.FireRate;
        AmmoInMag--;
        if (AudioManager.Instance != null) AudioManager.Instance.Shot(Weapon);

        Fighter hitFighter = null;
        int mask = LayerMask.GetMask("Fighter", "Obstacle", "Ground");
        for (int p = 0; p < Weapon.Pellets; p++)
        {
            Vector3 d = dir;
            if (spreadDeg > 0f)
            {
                d = Quaternion.Euler(
                    Random.Range(-spreadDeg, spreadDeg),
                    Random.Range(-spreadDeg, spreadDeg), 0f) * dir;
            }
            // CAUSA RAIZ DO TIRO QUE NÃO ACERTAVA NADA: o raio saía da
            // câmera (7 m atrás do jogador) e o PRIMEIRO colisor no caminho
            // era o hitbox do próprio atirador — o projétil parava nele
            // (break) e nunca chegava ao alvo. Agora varre todos os hits
            // em ordem de distância e ignora o próprio corpo.
            RaycastHit[] hits = Physics.RaycastAll(origin, d, Weapon.Range, mask);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            bool blocked = false;
            foreach (RaycastHit hit in hits)
            {
                var f = hit.collider.GetComponentInParent<Fighter>();
                if (f != null && f == GetComponent<Fighter>()) continue;
                blocked = true;
                DrawTracer(origin, hit.point, Weapon.TracerColor);
                if (f != null && !f.Health.IsDead)
                {
                    hitFighter = f;
                    bool died = f.Health.TakeDamage(Weapon.Damage);
                    if (AudioManager.Instance != null) AudioManager.Instance.Hit();
                    if (died && _game != null)
                        _game.RegisterKill(GetComponent<Fighter>(), f);
                }
                break; // um projétil para no primeiro obstáculo (que não seja eu)
            }
            if (!blocked)
            {
                DrawTracer(origin, origin + d * Weapon.Range, Weapon.TracerColor);
            }
        }
        return hitFighter;
    }

    // Traçador barato: LineRenderer que some em 0,06 s.
    private void DrawTracer(Vector3 from, Vector3 to, Color c)
    {
        var go = new GameObject("Tracer");
        var lr = go.AddComponent<LineRenderer>();
        lr.material = MeshFactory.Mat(c);
        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        Object.Destroy(go, 0.06f);
    }
}
