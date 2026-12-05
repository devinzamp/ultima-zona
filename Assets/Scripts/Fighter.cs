using UnityEngine;

// Combatente (jogador ou bot): movimento, paraquedas, agachar e integração
// entre HealthSystem, Shooting, CharacterRig e GameManager.
// Visual: personagem 3D real (Quaternius, CC0) com animações UAL; fallback
// procedural se o FBX não existir. A arma 3D aparece ao equipar.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(HealthSystem))]
[RequireComponent(typeof(Shooting))]
public class Fighter : MonoBehaviour
{
    public string FighterName;
    public bool IsHuman;
    public bool IsAlive { get { return !Health.IsDead; } }

    // Estado de queda: InPlane (no avião), Falling (paraquedas), Playing.
    public enum DropState { InPlane, Falling, Playing }
    public DropState State = DropState.InPlane;

    public float WalkSpeed = 6f;
    public float RunSpeed = 9f;
    public float JumpForce = 7f;
    public bool Crouching;
    public bool Aiming; // mira (ADS): PlayerController / BotAI preenchem

    public HealthSystem Health { get; private set; }
    public Shooting Shooting { get; private set; }
    public CharacterController Controller { get; private set; }
    public GameManager Game { get; private set; }
    public CharacterRig Rig { get; private set; }

    private Vector3 _velocity;
    private float _gravity = -20f;
    private GameObject _parachute;
    private WeaponView _weaponView;
    private WeaponDef _weaponViewDef;
    private bool _moving;
    private bool _running;
    private float _stepTimer;

    public Vector3 EyePosition { get { return transform.position + Vector3.up * 1.5f; } }
    public Transform GunTip { get { return _weaponView != null ? _weaponView.GunTip : null; } }

    private void Awake()
    {
        Health = GetComponent<HealthSystem>();
        Shooting = GetComponent<Shooting>();
        Controller = GetComponent<CharacterController>();
        Controller.height = 1.8f;
        Controller.radius = 0.35f;
        Controller.center = new Vector3(0f, 0.9f, 0f);
    }

    public void Setup(GameManager game, string fighterName, bool isHuman,
        Color shirt, Color pants, bool female)
    {
        Game = game;
        FighterName = fighterName;
        IsHuman = isHuman;
        _dead = false;
        Shooting.Setup(game);
        Rig = gameObject.AddComponent<CharacterRig>();
        Rig.Setup(female, shirt);
        // Hitbox para raycast de tiro (CharacterController não recebe Raycast).
        var hitbox = new GameObject("Hitbox");
        hitbox.transform.parent = transform;
        hitbox.transform.localPosition = new Vector3(0f, 1.0f, 0f);
        var cap = hitbox.AddComponent<CapsuleCollider>();
        cap.center = Vector3.zero;
        cap.radius = 0.45f;
        cap.height = 1.8f;
        hitbox.layer = LayerMask.NameToLayer("Fighter");
        gameObject.layer = LayerMask.NameToLayer("Fighter");
        // Paraquedas (disco acima, escondido até a queda).
        _parachute = MeshFactory.Cylinder("Parachute",
            new Vector3(0f, 2.6f, 0f), new Vector3(2.4f, 0.08f, 2.4f),
            new Color(1f, 0.65f, 0f), transform);
        _parachute.SetActive(false);
    }

    // Solta do avião: começa a queda com paraquedas.
    public void JumpFromPlane()
    {
        if (State != DropState.InPlane) return;
        State = DropState.Falling;
        _parachute.SetActive(true);
        _velocity = Vector3.zero;
    }

    // Movimento no chão (chamado por PlayerController / BotAI).
    public void Move(Vector3 wishDir, bool run, bool jump)
    {
        if (State != DropState.Playing || !IsAlive) return;
        _moving = wishDir.sqrMagnitude > 0.01f;
        _running = run;
        float speed = (run ? RunSpeed : WalkSpeed) * (Crouching ? 0.5f : 1f);
        Vector3 move = wishDir * speed;
        if (Controller.isGrounded)
        {
            _velocity.y = -1f;
            if (jump)
            {
                _velocity.y = JumpForce;
            }
        }
        else
        {
            _velocity.y += _gravity * Time.deltaTime;
        }
        move.y = _velocity.y;
        Controller.Move(move * Time.deltaTime);
        if (wishDir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(
                new Vector3(wishDir.x, 0f, wishDir.z));
            transform.rotation = Quaternion.Slerp(transform.rotation, target,
                Time.deltaTime * 10f);
        }
        // Passos (só o jogador ouve os próprios).
        if (IsHuman && _moving && Controller.isGrounded)
        {
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = run ? 0.32f : 0.45f;
                if (AudioManager.Instance != null) AudioManager.Instance.Step();
            }
        }
    }

    // Queda de paraquedas: desce devagar e desliza na direção do input.
    public void FallTick(Vector3 steer)
    {
        if (State != DropState.Falling) return;
        Vector3 pos = transform.position;
        pos += steer * 12f * Time.deltaTime;
        pos.y -= 8f * Time.deltaTime;
        // Limites da ilha.
        pos.x = Mathf.Clamp(pos.x, -195f, 195f);
        pos.z = Mathf.Clamp(pos.z, -195f, 195f);
        transform.position = pos;
        float ground = MapBuilder.GroundHeight(pos.x, pos.z);
        if (pos.y <= ground + 0.1f)
        {
            pos.y = ground + 0.05f;
            transform.position = pos;
            State = DropState.Playing;
            _parachute.SetActive(false);
        }
    }

    public void SetCrouch(bool c) { Crouching = c; }

    // Debug/AutoTest: pousa o combatente no chão na posição dada.
    // CORREÇÃO: antes fixava y=0, que é ABAIXO do topo do terreno em
    // relevo — o jogador caía no subsolo. Agora amostra a altura real.
    public void DebugTeleportToGround(Vector3 pos)
    {
        float ground = MapBuilder.GroundHeight(pos.x, pos.z);
        transform.position = new Vector3(pos.x, ground + 0.05f, pos.z);
        State = DropState.Playing;
        if (_parachute != null) _parachute.SetActive(false);
        _velocity = Vector3.zero;
    }

    // BUG DA V1: ninguém chamava Tick() — recarga e cura nunca avançavam.
    // Agora o próprio Fighter se atualiza todo frame.
    private void Update()
    {
        Tick(Time.deltaTime);
    }

    public void Tick(float dt)
    {
        if (!IsAlive) return;
        Shooting.Tick(dt);
        Health.TickHeal(dt);
        // Arma 3D na mão: cria/troca quando equipar.
        if (Shooting.HasWeapon && (_weaponView == null || _weaponViewDef != Shooting.Weapon))
        {
            if (_weaponView != null) Object.Destroy(_weaponView.gameObject);
            Transform hand = Rig != null ? Rig.HandR : null;
            _weaponView = WeaponView.Attach(hand, transform, Shooting.Weapon);
            _weaponViewDef = Shooting.Weapon;
        }
        if (Rig != null)
        {
            // No lobby o jogador nunca chama Move() — o CharacterController
            // nunca registra isGrounded e o rig tocava "Jump" para sempre.
            // No lobby o personagem está parado no chão: trata como grounded.
            bool grounded = Controller != null &&
                (Controller.isGrounded ||
                 (Game != null && Game.State == GameManager.MatchState.Lobby));
            Rig.Tick(_moving, _running, Crouching, Aiming, grounded, 0f);
        }
        _moving = false;
    }

    // Morte: animação de morte (FBX) ou tomba o corpo (procedural).
    // Idempotente: RegisterKill e o dano da zona podem chamar duas vezes.
    private bool _dead;
    public void Die()
    {
        if (_dead) return;
        _dead = true;
        if (Rig != null) Rig.Die();
        if (Rig == null || !Rig.UsesFbx)
        {
            transform.rotation = Quaternion.Euler(90f, transform.rotation.eulerAngles.y, 0f);
        }
        Controller.enabled = false;
        var ai = GetComponent<BotAI>();
        if (ai != null) ai.enabled = false;
        var pc = GetComponent<PlayerController>();
        if (pc != null) pc.enabled = false;
    }
}
