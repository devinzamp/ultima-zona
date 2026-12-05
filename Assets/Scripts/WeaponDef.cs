using UnityEngine;

// Definição de arma (dados puros — sem MonoBehaviour).
// ModelPath: FBX CC0 em Resources/UZ (Quaternius 50 Low Poly Guns).
// ModelLength: comprimento real da arma em metros (normalização por bounds).
public class WeaponDef
{
    public string Name;
    public int Damage;
    public float FireRate;   // segundos entre tiros
    public int MagSize;
    public float ReloadTime;
    public float Range;
    public bool Auto;
    public int Pellets;      // 1 = bala única, 3 = escopeta
    public Color TracerColor;
    public string ModelPath;
    public float ModelLength;

    public WeaponDef(string name, int damage, float fireRate, int magSize,
        float reloadTime, float range, bool auto, int pellets, Color tracer,
        string modelPath, float modelLength)
    {
        Name = name; Damage = damage; FireRate = fireRate; MagSize = magSize;
        ReloadTime = reloadTime; Range = range; Auto = auto; Pellets = pellets;
        TracerColor = tracer; ModelPath = modelPath; ModelLength = modelLength;
    }

    public static readonly WeaponDef Pistol = new WeaponDef(
        "Falcon-9", 18, 0.25f, 12, 1.1f, 40f, false, 1, new Color(1f, 0.85f, 0.3f),
        AssetRegistry.GunPistol, 0.22f);
    public static readonly WeaponDef Rifle = new WeaponDef(
        "Tempestade", 22, 0.11f, 30, 1.6f, 80f, true, 1, new Color(1f, 0.5f, 0.2f),
        AssetRegistry.GunRifle, 0.9f);
    public static readonly WeaponDef Shotgun = new WeaponDef(
        "Trovão", 12, 0.9f, 6, 2.2f, 25f, false, 3, new Color(1f, 0.3f, 0.3f),
        AssetRegistry.GunShotgun, 1.0f);
    public static readonly WeaponDef SMG = new WeaponDef(
        "Vespa", 14, 0.08f, 25, 1.4f, 45f, true, 1, new Color(0.5f, 0.9f, 1f),
        AssetRegistry.GunSMG, 0.55f);
    public static readonly WeaponDef Sniper = new WeaponDef(
        "Falcão", 80, 1.2f, 5, 2.5f, 120f, false, 1, new Color(0.7f, 1f, 0.7f),
        AssetRegistry.GunSniper, 1.2f);

    public static WeaponDef[] All = { Pistol, Rifle, Shotgun, SMG, Sniper };

    // Escolhe uma arma por raridade (sniper bem raro, rifle/smg médios).
    public static WeaponDef RandomLoot(System.Random rng)
    {
        int roll = rng.Next(100);
        if (roll < 30) return Pistol;
        if (roll < 58) return Rifle;
        if (roll < 80) return SMG;
        if (roll < 94) return Shotgun;
        return Sniper;
    }
}
