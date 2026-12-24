
using UnityEngine;

[RequireComponent(typeof(EnemyStats))]
public class EnemyHealth : MonoBehaviour
{
    private EnemyStats stats;
    private int currentHealth;
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => stats.MaxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        currentHealth = stats.MaxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        Debug.Log(
            gameObject.name +
            " took " + damage +
            " damage. Remaining HP: " +
            currentHealth
        );

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(gameObject.name + " was defeated.");

        BasicEnemyAI basicAI =
            GetComponent<BasicEnemyAI>();

        EnemyAttack basicAttack =
            GetComponent<EnemyAttack>();

        SelfDestructEnemyAI selfDestructAI =
            GetComponent<SelfDestructEnemyAI>();

        SelfDestructAttack selfDestructAttack =
            GetComponent<SelfDestructAttack>();

        WindCasterEnemyAI windCasterAI =
            GetComponent<WindCasterEnemyAI>();

        WindCasterAttack windCasterAttack =
            GetComponent<WindCasterAttack>();

        if (basicAI != null)
            basicAI.enabled = false;

        if (basicAttack != null)
            basicAttack.enabled = false;

        if (selfDestructAI != null)
            selfDestructAI.enabled = false;

        if (selfDestructAttack != null)
            selfDestructAttack.enabled = false;

        if (windCasterAI != null)
            windCasterAI.enabled = false;

        if (windCasterAttack != null)
            windCasterAttack.enabled = false;

        Collider[] colliders =
            GetComponentsInChildren<Collider>();

        foreach (Collider enemyCollider in colliders)
        {
            enemyCollider.enabled = false;
        }

        EnemyReward reward =
            GetComponent<EnemyReward>();

        if (reward != null)
        {
            reward.GrantReward();
        }

        Destroy(gameObject);
    }
}


