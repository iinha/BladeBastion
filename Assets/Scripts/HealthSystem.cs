using System;
using UnityEngine;

public class HealthSystem : MonoBehaviour
{
    [Min(1)] public int maxHealth = 100;
    public int currentHealth;
    public bool destroyOnDeath = true;

    private bool isDead = false;

    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;
    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damageAmount)
    {
        if (isDead || damageAmount <= 0) return;

        currentHealth = Mathf.Max(currentHealth - damageAmount, 0);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth == 0) Die();
        else AudioManager.Instance.PlaySound(SoundKeys.Hit);
    }

    public void ResetHealth()
    {
        isDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void HealFull()
    {
        if (isDead || currentHealth == maxHealth) return;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        isDead = true;
        AudioManager.Instance.PlaySound(SoundKeys.Die);
        OnDied?.Invoke();
        if (destroyOnDeath) Destroy(gameObject);
    }
}
