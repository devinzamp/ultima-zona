using UnityEngine;

// Controle do jogador humano: teclado/mouse (teste na VM) + toque
// (joystick e botões do UIManager). Câmera em 3ª pessoa com órbita.
[RequireComponent(typeof(Fighter))]
public class PlayerController : MonoBehaviour
{
    public float MouseSensitivity = 2.5f;
    public float TouchSensitivity = 0.35f;

    private Fighter _fighter;
    private Camera _cam;
    private float _yaw;
    private float _pitch = 18f;
    private float _camDist = 7f;
    private bool _aiming;

    // Entrada de toque (preenchida pelo UIManager).
    public Vector2 TouchMove;
    public Vector2 TouchLookDelta;
    public bool TouchFire;
    public bool TouchFireHeld;
    public bool TouchJump;
    public bool TouchADS;

    private void Awake()
    {
        _fighter = GetComponent<Fighter>();
    }

    private void Start()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        if (_fighter.Game == null || _fighter.Game.State != GameManager.MatchState.Playing)
            return;
        if (!_fighter.IsAlive) return;

        // --- Olhar (mouse ou toque) ---
        float lookX = Input.GetAxis("Mouse X") * MouseSensitivity;
        float lookY = Input.GetAxis("Mouse Y") * MouseSensitivity;
        if (TouchLookDelta.sqrMagnitude > 0.01f)
        {
            lookX = TouchLookDelta.x * TouchSensitivity;
            lookY = TouchLookDelta.y * TouchSensitivity;
            TouchLookDelta = Vector2.zero;
        }
        _yaw += lookX;
        _pitch = Mathf.Clamp(_pitch - lookY, -10f, 55f);

        // --- Movimento (WASD ou joystick) ---
        Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        if (TouchMove.sqrMagnitude > 0.01f) input = TouchMove;
        Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        Vector3 wish = (forward * input.y + right * input.x);
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool jump = Input.GetKeyDown(KeyCode.Space) || TouchJump;
        TouchJump = false;
        if (Input.GetKeyDown(KeyCode.C)) _fighter.SetCrouch(!_fighter.Crouching);
        if (Input.GetKeyDown(KeyCode.R)) _fighter.Shooting.StartReload();
        if (Input.GetKeyDown(KeyCode.H)) TryHeal();

        // Mira (ADS): botão direito do mouse ou botão MIRA no toque.
        // Fecha o FOV, aproxima a câmera e reduz o espalhamento.
        bool aiming = Input.GetMouseButton(1) || TouchADS;
        _fighter.Aiming = aiming;
        _aiming = aiming;

        _fighter.Move(wish, run, jump);

        // --- Atirar (mouse ou botão de toque) ---
        bool fireHeld = Input.GetMouseButton(0) || TouchFireHeld;
        bool firePressed = Input.GetMouseButtonDown(0) || TouchFire;
        TouchFire = false;
        if (_fighter.Shooting.HasWeapon && (fireHeld && _fighter.Shooting.Weapon.Auto || firePressed))
        {
            Vector3 origin = _cam.transform.position;
            Vector3 dir = _cam.transform.forward;
            float spread = _aiming ? 0.5f : (_fighter.Crouching ? 0.6f : 1.5f);
            _fighter.Shooting.Fire(origin, dir, spread);
        }

        // --- Câmera ---
        UpdateCamera();
    }

    // Queda: usa o mesmo input de movimento para guiar o paraquedas.
    public void FallInput()
    {
        Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        if (TouchMove.sqrMagnitude > 0.01f) input = TouchMove;
        Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        Vector3 steer = forward * input.y + right * input.x;
        _fighter.FallTick(steer);
        UpdateCamera();
    }

    public void TryHeal()
    {
        if (_fighter.Health.StartHeal() && AudioManager.Instance != null)
            AudioManager.Instance.Heal();
    }

    // --- API de debug (AutoTest) ---
    public void DebugMove(Vector2 v) { TouchMove = v; }
    public void DebugFire(bool held) { TouchFireHeld = held; TouchFire = held; }
    public void DebugJump() { TouchJump = true; }

    // Aponta a câmera (yaw/pitch) para um ponto do mundo.
    public void DebugAimAt(Vector3 worldPos)
    {
        Vector3 eye = transform.position + Vector3.up * 1.8f;
        Vector3 d = worldPos - eye;
        _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
        _pitch = Mathf.Clamp(-Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, -10f, 55f);
    }

    private void UpdateCamera()
    {
        if (_cam == null) return;
        // ADS: aproxima a câmera e fecha o FOV (suave).
        float targetDist = _aiming ? 4.2f : 7f;
        _camDist = Mathf.Lerp(_camDist, targetDist, Time.deltaTime * 10f);
        float targetFov = _aiming ? 42f : 60f;
        _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 10f);
        Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 target = transform.position + Vector3.up * 1.8f;
        Vector3 pos = target - rot * Vector3.forward * _camDist;
        // Nunca abaixo do chão (+ margem): a câmera não entra no subsolo
        // atrás de ladeiras ou quando o jogador está numa borda.
        float ground = MapBuilder.GroundHeight(pos.x, pos.z);
        pos.y = Mathf.Max(pos.y, ground + 0.6f);
        _cam.transform.position = pos;
        _cam.transform.LookAt(target);
    }

    // Queda: câmera persegue o avião enquanto o jogador está dentro dele
    // (antes a câmera ficava parada na posição do lobby e o jogador nem
    // aparecia na tela de queda).
    public void UpdatePlaneCamera(Vector3 planePos, Vector3 planeForward)
    {
        if (_cam == null) return;
        Vector3 target = transform.position + Vector3.up * 1.5f;
        Vector3 pos = target - planeForward * 14f + Vector3.up * 5f;
        _cam.transform.position = pos;
        _cam.transform.LookAt(target);
    }
}
