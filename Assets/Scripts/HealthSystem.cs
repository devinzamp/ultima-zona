using UnityEngine;

// Vida, colete e cura de um combatente (jogador ou bot).
public class HealthSystem : MonoBehaviour
{
    public int MaxHP = 100;
    public int HP { get; private set; }
    public int VestDurability { get; private set; } // 0 = sem colete
    public bool IsDead { get { return HP <= 0; } }

    public int Medkits { get; private set; }
    public int Bandages { get; private set; }

    // Cura em andamento: 0 = nenhuma, >0 = segundos restantes.
    public float HealingRemaining { get; private set; }
    private int _healAmount;

    private void Awake()
    {
        HP = MaxHP;
    }

    public bool HasVest { get { return VestDurability > 0; } }

    public void GiveVest() { VestDurability = 50; }
    public void GiveMedkit() { Medkits++; }
    public void GiveBandage() { Bandages++; }

    // Morte instantânea (ex.: RegisterKill): zera a vida direto.
    public void Kill()
    {
        HP = 0;
        VestDurability = 0;
        HealingRemaining = 0f;
    }

    // Dano com absorção do colete (30%). Retorna true se morreu.
    public bool TakeDamage(int amount)
    {
        if (IsDead) return true;
        int rest = amount;
        if (VestDurability > 0)
        {
            int absorbed = Mathf.Min((int)(amount * 0.3f), VestDurability);
            VestDurability -= absorbed;
            rest -= absorbed;
        }
        HP = Mathf.Max(0, HP - rest);
        return IsDead;
    }

    public bool StartHeal()
    {
        if (HealingRemaining > 0f || HP >= MaxHP || IsDead) return false;
        if (Medkits > 0)
        {
            Medkits--;
            _healAmount = MaxHP - HP;
            HealingRemaining = 4f;
            return true;
        }
        if (Bandages > 0)
        {
            Bandages--;
            _healAmount = 25;
            HealingRemaining = 2f;
            return true;
        }
        return false;
    }

    // Chamado todo frame pelo Fighter: avança a cura.
    public void TickHeal(float dt)
    {
        if (HealingRemaining <= 0f) return;
        HealingRemaining -= dt;
        if (HealingRemaining <= 0f)
        {
            HealingRemaining = 0f;
            HP = Mathf.Min(MaxHP, HP + _healAmount);
            _healAmount = 0;
        }
    }
}
