using UnityEngine;

// Combatente (jogador ou bot): movimento, paraquedas, agachar e integração
// entre HealthSystem, Shooting e GameManager.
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

    public HealthSystem Health { get; private set; }
    public Shooting Shooting { get; private set; }
    public CharacterController Controller { get; private set; }
    public GameManager Game { get; private set; }

    private Vector3 _velocity;
    private float _gravity = -20f;
    private GameObject _parachute;
    private Transform _gunTip;

    public Vector3 EyePosition { get { return transform.position + Vector3.up * 1.5f; } }
    public Transform GunTip { get { return _gunTip; } }

    private void Awake()
    {
        Health = GetComponent<HealthSystem>();
        Shooting = GetComponent<Shooting>();
        Controller = GetComponent<CharacterController>();
        Controller.height = 1.7f;
        Controller.radius = 0.35f;
        Controller.center = new Vector3(0f, 0.85f, 0f);
    }

    public void Setup(GameManager game, string fighterName, bool isHuman,
        Color shirt, Color pants)
    {
        Game = game;
        FighterName = fighterName;
        IsHuman = isHuman;
        Shooting.Setup(game);
        Transform head;
        var body = MeshFactory.BuildCharacter(fighterName + "_Body", shirt, pants,
            out _gunTip, out head);
        body.transform.parent = transform;
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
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
        if (pos.y <= 0.1f)
        {
            pos.y = 0f;
            transform.position = pos;
            State = DropState.Playing;
            _parachute.SetActive(false);
        }
    }

    public void SetCrouch(bool c) { Crouching = c; }

    public void Tick(float dt)
    {
        if (!IsAlive) return;
        Shooting.Tick(dt);
        Health.TickHeal(dt);
    }

    // Morte: tomba o corpo e desativa o controle.
    public void Die()
    {
        transform.rotation = Quaternion.Euler(90f, transform.rotation.eulerAngles.y, 0f);
        Controller.enabled = false;
        var ai = GetComponent<BotAI>();
        if (ai != null) ai.enabled = false;
        var pc = GetComponent<PlayerController>();
        if (pc != null) pc.enabled = false;
    }
}
