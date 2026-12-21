using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health Settings")]

    [Tooltip("Maximum health of the character.")]
    [SerializeField, Min(1)]
    private int maxHealth = 100;

    [SerializeField]
    private int currentHealth;

    private float shieldEndTime;

    public int MaxHealth => maxHealth;

    public int CurrentHealth => currentHealth;

    public bool IsDead => currentHealth <= 0;

    public bool IsShieldActive =>
        !IsDead && Time.time < shieldEndTime;

    public float ShieldRemainingTime =>
        IsShieldActive
        ? Mathf.Max(0f, shieldEndTime - Time.time)
        : 0f;


    private void Awake()
    {
        currentHealth = maxHealth;
        shieldEndTime = 0f;
    }


    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        // Block incoming damage while protected.
        if (IsShieldActive)
        {
            Debug.Log("Damage blocked by gravity shield.");
            return;
        }

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        if (IsDead)
        {
            Die();
        }
    }


    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + amount
        );
    }


    public bool TryActivateShield(float duration)
    {
        if (IsDead ||
            IsShieldActive ||
            duration <= 0f)
        {
            return false;
        }

        shieldEndTime = Time.time + duration;

        Debug.Log("Gravity shield activated.");

        return true;
    }


    private void Die()
    {
        shieldEndTime = 0f;

        Debug.Log(gameObject.name + " is dead.");
    }
}