using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1)]
    private int maxHealth = 100;

    [Header("Movement Settings")]
    [SerializeField, Min(0f)]
    private float moveSpeed = 3.5f;

    [Header("Attack Settings")]
    [SerializeField, Min(1)]
    private int attackDamage = 10;

    [SerializeField, Min(0.1f)]
    private float attackRange = 1.5f;

    [SerializeField, Min(0.1f)]
    private float attackCooldown = 1.5f;

    [Header("Reward Settings")]
    [SerializeField, Min(0f)]
    private float crystalReward = 18f;

    public int MaxHealth => maxHealth;

    // Strong gravity takes priority over electric slowing.
    public float MoveSpeed =>
        GravityFieldLock.IsMovementLocked(gameObject)
            ? 0f
            : moveSpeed *
                ElectricSlowStatus.GetMultiplier(gameObject);

    public int AttackDamage => attackDamage;

    public float AttackRange => attackRange;

    public float AttackCooldown => attackCooldown;

    public float CrystalReward => crystalReward;
}