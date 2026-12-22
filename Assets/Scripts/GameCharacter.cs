using Microlight.MicroBar;
using UnityEngine;

public abstract class GameCharacter : MonoBehaviour
{
    public CharacterStats Stats;
    private Microlight.MicroBar.MicroBar _healthBar; // Reference to the health bar

    private HPBar _hpBarInstance; // Reference to the HP bar instance

    protected virtual void Awake()
    {
        if (Stats == null)
        {
            Debug.LogError("CharacterStats is not assigned for " + gameObject.name);
            return;
        }
        Stats = Instantiate(Stats); // Create a unique instance of the stats for this character
        Stats.CurrentHealth = Stats.MaxHealth;
        // spawn the health bar
        HPBar hpBarPrefab = Resources.Load<HPBar>("Prefabs/HPBar");
        if (hpBarPrefab != null)
        {
            _hpBarInstance = Instantiate(hpBarPrefab);
            _hpBarInstance.Target = transform; // Set the target of the HP bar to this character
            _healthBar = _hpBarInstance.GetComponentInChildren<Microlight.MicroBar.MicroBar>(); // Get the MicroBar component from the HP bar instance
            if (_healthBar != null)
            {
                _healthBar.Initialize(Stats.MaxHealth); // Initialize the health bar with the max health of the character
            }
        }
    }

    /// <summary>Applies a signed health change. Positive values heal and negative values deal damage.</summary>
    public virtual void ChangeHealth(float amount)
    {
        if (!gameObject.activeInHierarchy)
            return;

        float previousHealth = Stats.CurrentHealth;
        float currentHealth = Mathf.Clamp(previousHealth + amount, 0f, Stats.MaxHealth);
        if (currentHealth == previousHealth)
        {
            return;
        }

        Stats.CurrentHealth = currentHealth;
        GameStageManager.Instance?.RecordHealthChange(this, currentHealth - previousHealth);
        if (_healthBar != null)
        {
            UpdateAnim animation = currentHealth > previousHealth ? UpdateAnim.Heal : UpdateAnim.Damage;
            _healthBar.UpdateBar(currentHealth, animation);
        }
        if (currentHealth == 0f)
        {
            Die();
        }
    }

    void OnDestroy()
    {
        // Clean up the HP bar instance when the character is destroyed
        if (_hpBarInstance != null)
        {
            Destroy(_hpBarInstance.gameObject);
        }
        if (Stats != null)
        {
            Destroy(Stats); // Clean up the stats instance when the character is destroyed
        }
    }

    public void ApplyHealthBonus(float bonus)
    {
        Stats.MaxHealth += bonus;
        Stats.CurrentHealth = Mathf.Min(Stats.CurrentHealth + bonus, Stats.MaxHealth);
        if (_healthBar != null)
        {
            _healthBar.Initialize(Stats.MaxHealth);
            _healthBar.UpdateBar(Stats.CurrentHealth, Microlight.MicroBar.UpdateAnim.Heal);
        }
    }

    protected abstract void Die();
}
