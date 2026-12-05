using UnityEngine;

// Modelo 3D da arma preso à mão do personagem (Quaternius 50 Low Poly
// Guns, CC0). O modelo é normalizado pelo comprimento real e alinhado
// com o cano para frente (+Z do combatente). Fallback: caixa procedural.
// A arma acompanha a posição da mão; a rotação é mantida para frente
// todo frame (o braço anima, a arma não gira junto).
public class WeaponView : MonoBehaviour
{
    public Transform GunTip { get; private set; }

    private Transform _fighterRoot;
    private GameObject _gunRoot;

    // Anexa a arma da WeaponDef à mão. fighterRoot é o root do combatente
    // (para manter a arma apontando para frente).
    public static WeaponView Attach(Transform hand, Transform fighterRoot, WeaponDef def)
    {
        var viewGo = new GameObject("WeaponView");
        viewGo.transform.parent = fighterRoot;
        viewGo.transform.localPosition = Vector3.zero;
        viewGo.transform.localRotation = Quaternion.identity;
        var view = viewGo.AddComponent<WeaponView>();
        view._fighterRoot = fighterRoot;
        view.Setup(hand, def);
        return view;
    }

    private void Setup(Transform hand, WeaponDef def)
    {
        Transform mount = hand != null ? hand : transform;
        _gunRoot = new GameObject("GunRoot");
        _gunRoot.transform.parent = mount;
        _gunRoot.transform.localPosition = Vector3.zero;
        _gunRoot.transform.localRotation = Quaternion.identity;

        GameObject model = AssetRegistry.InstantiateModel(def.ModelPath, _gunRoot.transform);
        if (model != null)
        {
            // Alinha o eixo mais longo com +Z e normaliza o comprimento.
            AssetRegistry.AlignLongestToForward(model);
            AssetRegistry.NormalizeToLength(model, def.ModelLength);
            model.transform.localPosition = new Vector3(0f, -0.02f, def.ModelLength * 0.28f);
        }
        else
        {
            // Fallback procedural: caixa escura.
            var gun = MeshFactory.Box("Gun", Vector3.zero,
                new Vector3(0.09f, 0.09f, def.ModelLength),
                new Color(0.12f, 0.12f, 0.14f), _gunRoot.transform);
            gun.transform.localPosition = new Vector3(0f, 0f, def.ModelLength * 0.3f);
        }
        // Ponta do cano (para efeitos): à frente da arma.
        GunTip = new GameObject("GunTip").transform;
        GunTip.parent = _gunRoot.transform;
        GunTip.localPosition = new Vector3(0f, 0f, def.ModelLength * 0.55f);
        GunTip.localRotation = Quaternion.identity;
    }

    // Mantém a arma apontando para onde o combatente olha (a mão anima).
    private void LateUpdate()
    {
        if (_gunRoot == null || _fighterRoot == null) return;
        _gunRoot.transform.rotation = Quaternion.Euler(
            0f, _fighterRoot.rotation.eulerAngles.y, 0f);
    }

    // Modelo de loot no chão: arma deitada, girando devagar.
    public static GameObject BuildLootModel(WeaponDef def)
    {
        var root = new GameObject("LootGun_" + def.Name);
        GameObject model = AssetRegistry.InstantiateModel(def.ModelPath, root.transform);
        if (model != null)
        {
            AssetRegistry.AlignLongestToForward(model);
            AssetRegistry.NormalizeToLength(model, def.ModelLength);
            model.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            model.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        }
        else
        {
            MeshFactory.Box("Gun", new Vector3(0f, 0.12f, 0f),
                new Vector3(0.09f, 0.09f, def.ModelLength),
                new Color(0.12f, 0.12f, 0.14f), root.transform);
        }
        return root;
    }
}
