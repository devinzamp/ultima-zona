using UnityEngine;
using System.Collections.Generic;

// Loot espalhado pela ilha + airdrops. Itens são pegos por proximidade
// (trigger) pelo jogador ou pelos bots.
public class LootSpawner : MonoBehaviour
{
    public enum LootKind { Weapon, Ammo, Medkit, Bandage, Vest }

    // Item de loot no mundo.
    public class LootItem : MonoBehaviour
    {
        public LootKind Kind;
        public WeaponDef Weapon;
        public int Amount;
        private float _bobT;

        public void Setup(LootKind kind, WeaponDef weapon, int amount)
        {
            Kind = kind;
            Weapon = weapon;
            Amount = amount;
            // Visual: caixa colorida por tipo + flutuação.
            Color c = Color.white;
            switch (kind)
            {
                case LootKind.Weapon: c = new Color(1f, 0.65f, 0f); break;
                case LootKind.Ammo: c = new Color(1f, 0.85f, 0.3f); break;
                case LootKind.Medkit: c = new Color(1f, 0.3f, 0.3f); break;
                case LootKind.Bandage: c = new Color(1f, 0.6f, 0.6f); break;
                case LootKind.Vest: c = new Color(0.3f, 0.6f, 1f); break;
            }
            if (kind == LootKind.Weapon && weapon != null)
            {
                // Arma 3D real (Quaternius, CC0) girando sobre uma base.
                var gun = WeaponView.BuildLootModel(weapon);
                gun.transform.parent = transform;
                gun.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                var glow = MeshFactory.Box("LootGlow", Vector3.zero,
                    new Vector3(0.5f, 0.08f, 0.5f), c, transform);
                glow.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            }
            else
            {
                var box = MeshFactory.Box("LootMesh", Vector3.zero,
                    new Vector3(0.5f, 0.35f, 0.5f), c, transform);
                box.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            }
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.6f;
        }

        private void Update()
        {
            _bobT += Time.deltaTime;
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            Vector3 p = transform.position;
            p.y = 0.5f + Mathf.Sin(_bobT * 2f) * 0.15f;
            transform.position = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            var f = other.GetComponentInParent<Fighter>();
            if (f == null || !f.IsAlive || f.State != Fighter.DropState.Playing) return;
            ApplyTo(f);
            Destroy(gameObject);
        }

        private void ApplyTo(Fighter f)
        {
            switch (Kind)
            {
                case LootKind.Weapon:
                    if (!f.Shooting.HasWeapon)
                    {
                        f.Shooting.Equip(Weapon, 30);
                    }
                    else
                    {
                        // Já tem arma: vira munição.
                        f.Shooting.AddAmmo(30);
                    }
                    break;
                case LootKind.Ammo:
                    f.Shooting.AddAmmo(Amount);
                    break;
                case LootKind.Medkit:
                    f.Health.GiveMedkit();
                    break;
                case LootKind.Bandage:
                    f.Health.GiveBandage();
                    break;
                case LootKind.Vest:
                    f.Health.GiveVest();
                    break;
            }
            if (f.IsHuman && AudioManager.Instance != null)
                AudioManager.Instance.Pickup();
        }
    }

    private GameManager _game;
    private System.Random _rng;
    private float _airdropTimer = 90f;
    private int _airdropsDone;

    public void Setup(GameManager game, List<Vector3> lootPoints, int seed)
    {
        _game = game;
        _rng = new System.Random(seed);
        foreach (Vector3 p in lootPoints)
        {
            SpawnAt(p);
        }
    }

    private void Update()
    {
        if (_game == null || _game.State != GameManager.MatchState.Playing) return;
        _airdropTimer -= Time.deltaTime;
        if (_airdropTimer <= 0f && _airdropsDone < 3)
        {
            _airdropsDone++;
            _airdropTimer = 90f;
            DropAirdrop();
        }
    }

    private void SpawnAt(Vector3 pos)
    {
        int roll = _rng.Next(100);
        LootKind kind;
        WeaponDef w = null;
        int amount = 0;
        if (roll < 35) { kind = LootKind.Weapon; w = WeaponDef.RandomLoot(_rng); }
        else if (roll < 60) { kind = LootKind.Ammo; amount = 30; }
        else if (roll < 75) { kind = LootKind.Medkit; }
        else if (roll < 90) { kind = LootKind.Bandage; }
        else { kind = LootKind.Vest; }
        CreateLoot(pos, kind, w, amount);
    }

    private void CreateLoot(Vector3 pos, LootKind kind, WeaponDef w, int amount)
    {
        var go = new GameObject("Loot_" + kind);
        go.transform.position = new Vector3(pos.x, 0.5f, pos.z);
        var item = go.AddComponent<LootItem>();
        item.Setup(kind, w, amount);
    }

    // Airdrop: caixa que cai de paraquedas com rifle + kit + colete.
    private void DropAirdrop()
    {
        Vector3 center = _game.Zone != null ? _game.Zone.Center : Vector3.zero;
        float r = _game.Zone != null ? _game.Zone.Radius * 0.5f : 50f;
        Vector2 off = Random.insideUnitCircle * r;
        Vector3 pos = center + new Vector3(off.x, 0f, off.y);
        var go = new GameObject("Airdrop");
        go.transform.position = new Vector3(pos.x, 60f, pos.z);
        MeshFactory.Box("Crate", Vector3.zero,
            new Vector3(1.2f, 1.2f, 1.2f), new Color(0.9f, 0.2f, 0.2f), go.transform);
        MeshFactory.Cylinder("Chute", new Vector3(0f, 1.2f, 0f),
            new Vector3(2f, 0.08f, 2f), Color.white, go.transform);
        var drop = go.AddComponent<AirdropFall>();
        drop.Setup(_game, pos);
        _game.RegisterAirdrop(pos);
    }

    private class AirdropFall : MonoBehaviour
    {
        private GameManager _game;
        private Vector3 _target;

        public void Setup(GameManager game, Vector3 target)
        {
            _game = game;
            _target = target;
        }

        private void Update()
        {
            Vector3 p = transform.position;
            p.y -= 6f * Time.deltaTime;
            transform.position = p;
            if (p.y <= 1f)
            {
                // Virou loot no chão: rifle + medkit + colete (3 itens).
                var spawner = _game.GetComponent<LootSpawner>();
                spawner.CreateLoot(_target, LootKind.Weapon, WeaponDef.Rifle, 0);
                spawner.CreateLoot(_target + new Vector3(1.5f, 0f, 0f), LootKind.Medkit, null, 0);
                spawner.CreateLoot(_target + new Vector3(-1.5f, 0f, 0f), LootKind.Vest, null, 0);
                Destroy(gameObject);
            }
        }
    }
}
