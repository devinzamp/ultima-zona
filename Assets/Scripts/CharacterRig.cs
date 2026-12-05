using UnityEngine;
using System.Collections.Generic;

// Visual do combatente: personagem 3D real (Quaternius base character +
// Universal Animation Library, CC0) com fallback procedural.
// O FBX é carregado de Resources; as animações usam o componente
// Animator + UZAnimator.controller (estados por ação, clips UAL).
// Motivo: nem o legacy Animation nem o SampleAnimation manual aplicam
// as curvas no player Linux — o tempo avançava e os ossos ficavam na
// bind pose (T-pose). O Animator é o caminho padrão de runtime e o
// controller referencia os clips, forçando o build a incluir as curvas.
// O Avatar do modelo é gerado no import (CreateFromThisModel).
// Se o FBX não existir, usa o personagem procedural de primitivas + swing.
public class CharacterRig : MonoBehaviour
{
    public bool UsesFbx { get; private set; }
    public Transform HandR { get; private set; }
    public Transform Head { get; private set; }

    private GameObject _model;
    // Animator + controller (UZAnimator.controller, gerado por
    // BuildUZAnimator): ação -> clip (só para durações/diagnóstico).
    private Animator _animator;
    private Dictionary<string, AnimationClip> _actionClips =
        new Dictionary<string, AnimationClip>();
    private Dictionary<string, AnimationClip> _clips =
        new Dictionary<string, AnimationClip>();
    private string _current;
    // One-shot (tiro/recarga/dano): sobrepõe a animação de estado até acabar.
    private string _oneShotAction;
    private float _oneShotEnd;
    private float _deathTime = -1f;
    private bool _dead;
    private Color _shirtTint;
    // Camisa procedural sobre o FBX (o modelo Quaternius é pele — peito
    // nu — então a cor da camisa do lobby precisa de uma peça visível).
    private GameObject _shirtBox;

    // Fallback procedural.
    private Transform _armL, _armR, _legL, _legR;
    private float _walkPhase;

    private static readonly string[] ClipKeys =
    {
        "Idle", "Walk", "Run", "Jump", "Crouch", "CrouchWalk",
        "Aim", "Shoot", "Reload", "Hit", "Death"
    };

    private static readonly string[] ClipSearch =
    {
        "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Jump_Loop",
        "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Pistol_Aim_Neutral",
        "Pistol_Shoot", "Pistol_Reload", "Hit_Chest", "Death01"
    };

    public void Setup(bool female, Color shirtTint)
    {
        _shirtTint = shirtTint;
        string path = female ? AssetRegistry.CharFemale : AssetRegistry.CharMale;
        GameObject prefab = AssetRegistry.LoadModel(path);
        if (prefab != null)
        {
            BuildFbx(prefab, female);
        }
        else
        {
            BuildProcedural(shirtTint);
        }
        ApplyShirtTint(shirtTint);
    }

    private void BuildFbx(GameObject prefab, bool female)
    {
        UsesFbx = true;
        _model = Instantiate(prefab, transform);
        _model.name = "BodyFBX";
        _model.transform.localPosition = Vector3.zero;
        _model.transform.localRotation = Quaternion.identity;
        // Normaliza a altura para 1,82 m (independente da escala de importação).
        AssetRegistry.NormalizeToHeight(_model, 1.82f);
        // Texturas do modelo (sem elas o material fica branco = cinza).
        ApplyBodyTextures(female);
        // Camisa sobre o torso (o modelo é pele — sem ela a cor do lobby
        // não aparece em lugar nenhum).
        AddShirt();

        HandR = AssetRegistry.FindDeep(_model.transform, "hand_r");
        Head = AssetRegistry.FindDeep(_model.transform, "Head");
        if (Head == null) Head = AssetRegistry.FindDeep(_model.transform, "head");

        // Clips do UAL (sub-assets do FBX de animações).
        AnimationClip[] all = Resources.LoadAll<AnimationClip>(AssetRegistry.AnimLibrary);
        foreach (AnimationClip c in all)
        {
            if (c != null && !_clips.ContainsKey(c.name))
                _clips[c.name] = c;
        }
        // Mapeia ação -> clip por nome EXATO (sem o prefixo "Armature|").
        // Antes a busca era por substring e o dicionário podia devolver
        // o clip errado (ex.: "Idle" -> "Swim_Idle_Loop").
        var map = new Dictionary<string, string>();
        for (int i = 0; i < ClipKeys.Length; i++)
        {
            string want = ClipSearch[i];
            AnimationClip found = null;
            if (_clips.TryGetValue(want, out found))
            {
                map[ClipKeys[i]] = want;
                continue;
            }
            if (_clips.TryGetValue("Armature|" + want, out found))
            {
                map[ClipKeys[i]] = "Armature|" + want;
                continue;
            }
            foreach (var kv in _clips)
            {
                string shortName = kv.Key;
                int pipe = shortName.IndexOf('|');
                if (pipe >= 0) shortName = shortName.Substring(pipe + 1);
                if (shortName.Equals(want, System.StringComparison.OrdinalIgnoreCase))
                {
                    map[ClipKeys[i]] = kv.Key;
                    break;
                }
            }
        }
        // Fallbacks sensatos quando um clip não existe.
        if (!map.ContainsKey("Run") && map.ContainsKey("Walk")) map["Run"] = map["Walk"];
        if (!map.ContainsKey("CrouchWalk") && map.ContainsKey("Crouch")) map["CrouchWalk"] = map["Crouch"];
        if (!map.ContainsKey("Aim") && map.ContainsKey("Idle")) map["Aim"] = map["Idle"];

        // Ação -> clip (durações dos one-shots e da morte).
        foreach (var kv in map)
        {
            AnimationClip clip;
            if (!_clips.TryGetValue(kv.Value, out clip)) continue;
            _actionClips[kv.Key] = clip;
        }

        // Animator + controller (o caminho padrão de runtime). O legacy
        // Animation e o SampleAnimation manual NÃO aplicam as curvas no
        // player Linux (tempo avança, ossos na bind pose = T-pose).
        // ATENÇÃO: o FBX importado JÁ TRAZ um Animator (o importador o
        // adiciona quando avatarSetup=CreateFromThisModel) — AddComponent
        // de novo retorna null e quebra tudo com NullReferenceException.
        // Por isso GetComponent primeiro, AddComponent só se não houver.
        _animator = _model.GetComponent<Animator>();
        if (_animator == null) _animator = _model.AddComponent<Animator>();
        _animator.runtimeAnimatorController =
            Resources.Load<RuntimeAnimatorController>("UZ/Chars/UZAnimator");
        _animator.applyRootMotion = false;
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // Avatar do modelo (sub-asset do FBX, gerado com avatarSetup=
        // CreateFromThisModel). Sem Avatar o Animator não anima. O
        // Animator importado já vem com o Avatar; só carrega se faltar.
        if (_animator.avatar == null)
        {
            Avatar[] avatars = Resources.LoadAll<Avatar>(female
                ? AssetRegistry.CharFemale : AssetRegistry.CharMale);
            if (avatars != null && avatars.Length > 0) _animator.avatar = avatars[0];
        }
        Play("Idle");
        Debug.Log("[CharacterRig] FBX OK: " + prefab.name +
            ", clips: " + _actionClips.Count +
            ", controller=" + (_animator.runtimeAnimatorController != null) +
            ", avatar=" + (_animator.avatar != null));
    }

    // Texturas CC0 do modelo (Resources/UZ/Chars/): o FBX foi copiado
    // sem elas e os materiais importados ficaram brancos — por isso o
    // personagem aparecia todo cinza no lobby. Atribui em runtime
    // (instância por fighter) para não depender do importador.
    private void ApplyBodyTextures(bool female)
    {
        Texture2D body = Resources.Load<Texture2D>(female
            ? "UZ/Chars/T_Superhero_Female_Dark_BaseColor"
            : "UZ/Chars/T_Superhero_Male_Dark");
        Texture2D hair = Resources.Load<Texture2D>(female
            ? "UZ/Chars/T_Hair_2_BaseColor" : "UZ/Chars/T_Hair_1_BaseColor");
        Texture2D eyes = Resources.Load<Texture2D>("UZ/Chars/T_Eye_Brown");
        if (_model == null) return;
        foreach (Renderer r in _model.GetComponentsInChildren<Renderer>())
        {
            string n = r.name.ToLower();
            Texture2D tex = null;
            if (n.Contains("superhero") || n.Contains("mannequin")) tex = body;
            else if (n.Contains("eyebrow") || n.Contains("hair")) tex = hair;
            else if (n.Contains("eye")) tex = eyes;
            if (tex != null) r.material.mainTexture = tex;
        }
    }

    // Camisa sobre o torso: caixa procedural presa à coluna (spine_02)
    // para acompanhar a animação. O modelo Quaternius é pele (peito nu),
    // então sem esta peça a cor da camisa escolhida no lobby não aparece.
    private void AddShirt()
    {
        Transform spine = AssetRegistry.FindDeep(_model.transform, "spine_02");
        if (spine == null) spine = AssetRegistry.FindDeep(_model.transform, "spine_01");
        _shirtBox = MeshFactory.Box("Shirt", Vector3.zero,
            new Vector3(0.5f, 0.55f, 0.3f), _shirtTint, null);
        // Peito, ~1,22 m de altura, na pose atual (T-pose no Setup).
        _shirtBox.transform.position = transform.position + Vector3.up * 1.22f;
        _shirtBox.transform.rotation = transform.rotation;
        // worldPositionStays=true: mantém a pose e passa a seguir o osso.
        if (spine != null) _shirtBox.transform.SetParent(spine, true);
        else _shirtBox.transform.SetParent(_model.transform, true);
    }

    private void BuildProcedural(Color shirtTint)
    {
        UsesFbx = false;
        Transform gunTip, head;
        var body = MeshFactory.BuildCharacter("BodyProc",
            shirtTint, new Color(0.2f, 0.25f, 0.35f), out gunTip, out head);
        body.transform.parent = transform;
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        _model = body;
        Head = head;
        // A arma procedural do BuildCharacter sai: a arma 3D entra via
        // WeaponView quando o combatente equipar (sem duplicar).
        Transform oldGun = AssetRegistry.FindDeep(body.transform, "Gun");
        if (oldGun != null) Object.Destroy(oldGun.gameObject);
        _armL = AssetRegistry.FindDeep(body.transform, "ArmL");
        _armR = AssetRegistry.FindDeep(body.transform, "ArmR");
        _legL = AssetRegistry.FindDeep(body.transform, "LegL");
        _legR = AssetRegistry.FindDeep(body.transform, "LegR");
        // A arma procedural fica no braço direito.
        HandR = _armR != null ? _armR : body.transform;
        Debug.LogWarning("[CharacterRig] FBX ausente — fallback procedural.");
    }

    // Reconstrói o visual ao vivo (troca de personagem/cor no lobby).
    // Só é seguro no lobby: o jogador ainda não tem arma equipada.
    public void Rebuild(bool female, Color shirtTint)
    {
        if (_model != null) Object.Destroy(_model);
        _model = null;
        _shirtBox = null;
        _animator = null;
        _actionClips.Clear();
        _current = null;
        _oneShotAction = null;
        _deathTime = -1f;
        _clips.Clear();
        _current = null;
        _dead = false;
        HandR = null;
        Head = null;
        Setup(female, shirtTint);
    }

    // Pinta a camisa: no FBX é a caixa procedural sobre o torso (o modelo
    // é pele — tingir o material do corpo pintaria a pele junto); no
    // fallback procedural pinta o corpo (material com nome óbvio).
    private void ApplyShirtTint(Color tint)
    {
        _shirtTint = tint;
        if (_shirtBox != null)
        {
            Renderer sr = _shirtBox.GetComponent<Renderer>();
            if (sr != null) sr.material.color = tint;
            return;
        }
        if (_model == null) return;
        foreach (Renderer r in _model.GetComponentsInChildren<Renderer>())
        {
            string n = r.sharedMaterial != null ? r.sharedMaterial.name.ToLower() : "";
            if (n.Contains("shirt") || n.Contains("top") || n.Contains("body") ||
                n.Contains("torso") || n.Contains("cloth"))
            {
                // Instância própria para não pintar todos os fighters.
                r.material.color = tint;
            }
        }
    }

    private void Play(string action)
    {
        if (_animator == null) return;
        if (_dead && action != "Death") return;
        if (_current == action) return;
        _animator.CrossFade(action, 0.12f, 0);
        _current = action;
    }

    // Chamado todo frame pelo Fighter: escolhe a animação pelo estado.
    public void Tick(bool moving, bool running, bool crouching, bool aiming,
        bool grounded, float speed)
    {
        if (_model == null) return;
        if (_dead)
        {
            // Morte: o clip Death01 é Loop no import — congela o Animator
            // na pose final quando o clip termina (senão o corpo levanta
            // e cai de novo em loop).
            if (_animator != null && _deathTime >= 0f)
            {
                AnimationClip death;
                float len = _actionClips.TryGetValue("Death", out death) && death != null
                    ? death.length : 1.5f;
                if (Time.time - _deathTime >= len) _animator.speed = 0f;
            }
            return;
        }
        // One-shot ativo sobrepõe a animação de estado até terminar.
        if (_oneShotAction != null)
        {
            if (Time.time >= _oneShotEnd) _oneShotAction = null;
            else return;
        }
        if (_animator != null)
        {
            if (!grounded) { Play("Jump"); return; }
            if (aiming && !moving) { Play("Aim"); return; }
            if (crouching) { Play(moving ? "CrouchWalk" : "Crouch"); return; }
            if (moving) { Play(running ? "Run" : "Walk"); return; }
            Play("Idle");
            return;
        }
        // Fallback procedural: balanço de braços/pernas.
        if (moving && grounded)
        {
            _walkPhase += Time.deltaTime * (running ? 11f : 8f);
            float s = Mathf.Sin(_walkPhase) * 0.55f;
            if (_armL != null) _armL.localRotation = Quaternion.Euler(s * 57f, 0f, 0f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(-s * 57f, 0f, 0f);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-s * 57f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(s * 57f, 0f, 0f);
        }
        else if (_armL != null)
        {
            _armL.localRotation = Quaternion.identity;
            _armR.localRotation = Quaternion.identity;
            _legL.localRotation = Quaternion.identity;
            _legR.localRotation = Quaternion.identity;
        }
    }

    private void PlayOneShot(string action)
    {
        if (_animator == null) return;
        AnimationClip clip;
        if (!_actionClips.TryGetValue(action, out clip) || clip == null) return;
        _animator.CrossFade(action, 0.05f, 0);
        _current = action;
        _oneShotAction = action;
        _oneShotEnd = Time.time + clip.length;
    }

    public void PlayShoot() { PlayOneShot("Shoot"); }
    public void PlayReload() { PlayOneShot("Reload"); }
    public void PlayHit() { PlayOneShot("Hit"); }

    // Diagnóstico (AutoTest): o Animator está tocando de verdade?
    public string DebugAnimState()
    {
        if (_model == null) return "anim=NULL";
        Transform arm = AssetRegistry.FindDeep(_model.transform, "upperarm_l");
        string rot = arm != null ? arm.localEulerAngles.ToString() : "?";
        string cur = _current ?? "?";
        float t = -1f;
        bool playing = false;
        if (_animator != null)
        {
            AnimatorStateInfo st = _animator.GetCurrentAnimatorStateInfo(0);
            t = st.normalizedTime;
            playing = (_current != null && st.IsName(_current)) ||
                _animator.IsInTransition(0);
        }
        return "clip=" + cur + " playing=" + playing + " time=" + t.ToString("0.00") +
            " upperarm_l=" + rot + " count=" + _actionClips.Count +
            " enabled=" + (_animator != null ? _animator.enabled : false) +
            " goActive=" + gameObject.activeInHierarchy;
    }

    public void Die()
    {
        _dead = true;
        _oneShotAction = null;
        _deathTime = Time.time;
        if (_animator != null) _animator.speed = 1f;
        Play("Death");
    }
}
