using UnityEngine;
public class Player : MonoBehaviour
{
    public int health;
    public int maxHealth;
    public HealthBar healthBar;
    public Inventory inventory;
    public int Calcium { get; private set; }
    public int Hearty { get; private set; }
    bool doubleNextTurn;
    public int SatiationMultiplier { get; private set; } = 1;
    public void QueueDoubleSatiation() => doubleNextTurn = true;
    public void BeginCookingTurn()
    {
        SatiationMultiplier = doubleNextTurn ? 2 : 1;
        doubleNextTurn = false;
    }
    public void EndCookingTurn() => SatiationMultiplier = 1;

    public int Spicy { get; private set; }
    public void AddSpicy(int amount) => Spicy += Mathf.Max(0, amount);

    public void RemoveSpicy(int amount) => Spicy = Mathf.Max(0, Spicy - Mathf.Max(0, amount));

    public void TickSpicy()
    {
        if (Spicy <= 0) return;
        int damage = Spicy--;
        TakeDamage(damage);
    }

    public void GainCalcium(int amount) => Calcium += Mathf.Max(0, amount);
    public void GainHearty(int amount) => Hearty += Mathf.Max(0, amount);
    public void ExpireCalcium() => Calcium = 0;

    public int ConsumeHearty()
    {
        int bonus = Hearty;
        Hearty = 0;
        return bonus;
    }

    public void ReceiveAttack(int damage)
    {
        int blocked = Mathf.Min(Calcium, Mathf.Max(0, damage));
        Calcium -= blocked;
        TakeDamage(damage - blocked);
    }

    private int burnTurnsRemaining = 0;
    private int burnDamagePerTurn = 0;

    private void Start() => healthBar.SetHealth(health, maxHealth);

    // Method to heal the player
    public void Heal(int amount)
    {
        int before = health;
        health = Mathf.Min(health + amount, maxHealth);
        if (health > before && FloatingTextManager.Instance)
            FloatingTextManager.Instance.ShowHealth(health - before, healthBar.transform.position);
        Debug.Log($"Player healed for {amount}. Current Health: {health}");
        healthBar.SetHealth(health, maxHealth);
    }

    public event System.Action Hit;

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || health <= 0) return;
        health = Mathf.Max(0, health - amount);
        Hit?.Invoke();
        Debug.Log($"Player took {amount} damage. Current Health: {health}");
        healthBar.SetHealth(health, maxHealth);

        // Show floating text for damage above the player
        if (FloatingTextManager.Instance != null)
        {
            FloatingTextManager.Instance.ShowHealth(-amount, healthBar.transform.position);
        }
        else
        {
            Debug.LogError("FloatingTextManager instance is null!");
        }
    }

    // Apply burn damage at the start of the player's turn
    public void ApplyBurnDamage()
    {
        if (burnTurnsRemaining > 0)
        {
            TakeDamage(burnDamagePerTurn);
            burnTurnsRemaining--;
            Debug.Log($"Player took {burnDamagePerTurn} burn damage. {burnTurnsRemaining} turns remaining.");
        }
    }

    // Call this method to set burn details
    public void SetBurnEffect(int damagePerTurn, int turns)
    {
        burnDamagePerTurn = damagePerTurn;
        burnTurnsRemaining = turns;
    }

}
