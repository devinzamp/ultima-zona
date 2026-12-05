using UnityEngine;

// Zona segura: círculo que encolhe em fases e causa dano fora dele.
public class SafeZone : MonoBehaviour
{
    public Vector3 Center { get; private set; }
    public float Radius { get; private set; }

    // Fases: raio alvo de cada fase.
    private readonly float[] _phaseRadius = { 200f, 120f, 70f, 35f, 12f };
    private readonly float _waitTime = 20f;
    private readonly float _shrinkTime = 15f;
    private readonly float[] _dps = { 2f, 4f, 8f, 12f, 16f };

    private int _phase; // 0 = antes da 1ª fase
    private float _timer;
    private bool _shrinking;
    private Vector3 _fromCenter;
    private float _fromRadius;
    private Vector3 _toCenter;
    private float _toRadius;
    private float _shrinkT;

    private GameObject _wall; // cilindro translúcido
    private LineRenderer _ring;
    private GameManager _game;

    public int Phase { get { return _phase; } }
    public float TimeToNext { get { return _timer; } }
    public bool IsShrinking { get { return _shrinking; } }
    public float CurrentDps { get { return _dps[Mathf.Min(_phase, _dps.Length - 1)]; } }

    public void Setup(GameManager game)
    {
        _game = game;
        Center = Vector3.zero;
        Radius = _phaseRadius[0];
        _phase = 0;
        _timer = _waitTime;
        _shrinking = false;

        // Parede: cilindro aberto translúcido azul.
        _wall = MeshFactory.Cylinder("ZoneWall", Vector3.zero,
            new Vector3(1f, 1f, 1f), new Color(0.2f, 0.5f, 1f), transform);
        var mat = MeshFactory.TransparentMat(new Color(0.2f, 0.5f, 1f), 0.12f);
        _wall.GetComponent<Renderer>().material = mat;
        _wall.GetComponent<Renderer>().shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        UpdateWall();

        // Anel no chão.
        var ringGo = new GameObject("ZoneRing");
        ringGo.transform.parent = transform;
        _ring = ringGo.AddComponent<LineRenderer>();
        _ring.material = MeshFactory.Mat(Color.white);
        _ring.startWidth = 0.6f;
        _ring.endWidth = 0.6f;
        _ring.loop = true;
        _ring.positionCount = 64;
        _ring.useWorldSpace = false;
        UpdateRing();
    }

    public bool IsInside(Vector3 pos)
    {
        Vector3 d = pos - Center;
        d.y = 0f;
        return d.sqrMagnitude <= Radius * Radius;
    }

    // Debug/AutoTest: salta direto para a fase dada (parede/anel atualizados).
    public void DebugSetPhase(int phase)
    {
        _phase = Mathf.Clamp(phase, 0, _phaseRadius.Length - 1);
        Radius = _phaseRadius[_phase];
        _shrinking = false;
        _timer = _waitTime;
        UpdateWall();
        UpdateRing();
        Debug.Log("[SafeZone] fase forçada: " + _phase + ", raio " + Radius);
    }

    private void Update()
    {
        if (_game == null || _game.State != GameManager.MatchState.Playing) return;
        _timer -= Time.deltaTime;

        if (!_shrinking)
        {
            if (_timer <= 0f && _phase < _phaseRadius.Length - 1)
            {
                // Começa o encolhimento para a próxima fase.
                _shrinking = true;
                _shrinkT = 0f;
                _fromCenter = Center;
                _fromRadius = Radius;
                _toRadius = _phaseRadius[_phase + 1];
                // Novo centro: dentro do círculo atual, deslocado até 40%.
                Vector2 off = Random.insideUnitCircle * _fromRadius * 0.4f;
                _toCenter = _fromCenter + new Vector3(off.x, 0f, off.y);
                _toCenter.x = Mathf.Clamp(_toCenter.x, -180f + _toRadius, 180f - _toRadius);
                _toCenter.z = Mathf.Clamp(_toCenter.z, -180f + _toRadius, 180f - _toRadius);
                _timer = _shrinkTime;
                if (AudioManager.Instance != null) AudioManager.Instance.ZoneWarn();
            }
        }
        else
        {
            _shrinkT += Time.deltaTime / _shrinkTime;
            float t = Mathf.Clamp01(_shrinkT);
            Center = Vector3.Lerp(_fromCenter, _toCenter, t);
            Radius = Mathf.Lerp(_fromRadius, _toRadius, t);
            UpdateWall();
            UpdateRing();
            if (t >= 1f)
            {
                _shrinking = false;
                _phase++;
                _timer = _waitTime;
            }
        }
    }

    private void UpdateWall()
    {
        _wall.transform.position = Center + Vector3.up * 25f;
        _wall.transform.localScale = new Vector3(Radius * 2f, 50f, Radius * 2f);
    }

    private void UpdateRing()
    {
        for (int i = 0; i < 64; i++)
        {
            float a = (float)i / 64f * Mathf.PI * 2f;
            _ring.SetPosition(i, Center + new Vector3(Mathf.Cos(a) * Radius, 0.15f, Mathf.Sin(a) * Radius));
        }
    }
}
